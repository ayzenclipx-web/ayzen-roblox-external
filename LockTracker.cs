using System;

namespace RobloxExternalAimbot
{
    // Patch tracker used between detector frames (and for the F5 manual lock). Samples the square
    // under the tracked point every 2nd pixel and finds it again in the next frame by mean absolute
    // RGB difference, so it does not depend on any particular player colour. Pure byte-buffer logic.
    //
    // Speed: a 1 px local search around the previous position runs first; the wide coarse search is
    // only started when the local window fails or the match lands on its edge.
    // Precision: the winning integer match is refined to a sub-pixel offset with a parabola fit.
    // Edges: samples that fall outside the frame are masked out instead of refusing the template,
    // so a target close to the FOV border can still be locked and tracked right up to the edge.
    internal sealed class LockTracker
    {
        public const int SampleStep = 2;
        private const int LocalSearchRadius = 10;

        private int cols;
        private int full;
        private byte[] tpl;
        private byte[] mask;
        private int samples;
        private int dxMin, dxMax, dyMin, dyMax;

        public bool HasTemplate { get { return tpl != null; } }
        public int Full { get { return full; } }
        public int Cols { get { return cols; } }

        public void Clear()
        {
            tpl = null;
            mask = null;
        }

        // Snapshots the patch centred on (cx, cy) of a BGRA frame (w x h). Refuses all-black frames,
        // which is what GDI returns when the game blocks screen capture. Samples outside the frame
        // are masked out; at least a quarter of the patch must be inside and non-black.
        public bool Create(byte[] bits, int w, int h, double cx, double cy, int templateSize)
        {
            return Create(bits, w, h, (int)Math.Round(cx), (int)Math.Round(cy), templateSize);
        }

        public bool Create(byte[] bits, int w, int h, int cx, int cy, int templateSize)
        {
            if (bits == null || w <= 1 || h <= 1) return false;
            if (cx < 0) cx = 0; else if (cx >= w) cx = w - 1;
            if (cy < 0) cy = 0; else if (cy >= h) cy = h - 1;

            int c = templateSize / SampleStep;
            if (c < 4) c = 4;
            int f = c * SampleStep;
            int half = f / 2;

            byte[] t = new byte[c * c * 3];
            byte[] m = new byte[c * c];
            int valid = 0;
            int nonBlack = 0;
            int firstCol = -1, lastCol = -1, firstRow = -1, lastRow = -1;
            for (int row = 0; row < c; row++)
            {
                int py = cy - half + row * SampleStep;
                if (py < 0 || py >= h) continue;
                for (int col = 0; col < c; col++)
                {
                    int px = cx - half + col * SampleStep;
                    if (px < 0 || px >= w) continue;
                    int p = (py * w + px) * 4;
                    byte b = bits[p];
                    byte g = bits[p + 1];
                    byte r = bits[p + 2];
                    int ti = (row * c + col) * 3;
                    t[ti] = r;
                    t[ti + 1] = g;
                    t[ti + 2] = b;
                    m[row * c + col] = 1;
                    valid++;
                    if (r != 0 || g != 0 || b != 0) nonBlack++;
                    if (firstCol < 0 || col < firstCol) firstCol = col;
                    if (col > lastCol) lastCol = col;
                    if (firstRow < 0 || row < firstRow) firstRow = row;
                    if (row > lastRow) lastRow = row;
                }
            }
            if (firstCol < 0 || valid < (c * c) / 4 || nonBlack < valid / 4) return false;

            cols = c;
            full = f;
            tpl = t;
            mask = m;
            samples = valid * 3;
            dxMin = -half + firstCol * SampleStep;
            dxMax = -half + lastCol * SampleStep;
            dyMin = -half + firstRow * SampleStep;
            dyMax = -half + lastRow * SampleStep;
            return true;
        }

        // Sum of absolute RGB differences between the template and the frame at (cx, cy).
        // Stops as soon as the candidate cannot beat cutoff, which is the caller's current best sum.
        private int ScoreAt(byte[] bits, int w, int cx, int cy, int cutoff)
        {
            int half = full / 2;
            int c = cols;
            int step = SampleStep;
            int sum = 0;
            int top = cy - half;
            int left = cx - half;
            byte[] t = tpl;
            byte[] m = mask;
            int mi = 0;
            for (int row = 0; row < c; row++)
            {
                int p = ((top + row * step) * w + left) * 4;
                int ti = row * c * 3;
                for (int col = 0; col < c; col++)
                {
                    if (m[mi] != 0)
                    {
                        int dr = bits[p + 2] - t[ti];
                        int dg = bits[p + 1] - t[ti + 1];
                        int db = bits[p] - t[ti + 2];
                        if (dr < 0) dr = -dr;
                        if (dg < 0) dg = -dg;
                        if (db < 0) db = -db;
                        sum += dr + dg + db;
                        if (sum >= cutoff) return sum;
                    }
                    p += step * 4;
                    ti += 3;
                    mi++;
                }
            }
            return sum;
        }

        // Slowly folds the newly matched patch into the template so animation and lighting changes
        // do not cause the match to drift off the player.
        private void Blend(byte[] bits, int w, int cx, int cy)
        {
            int half = full / 2;
            int c = cols;
            int step = SampleStep;
            int top = cy - half;
            int left = cx - half;
            byte[] t = tpl;
            byte[] m = mask;
            int mi = 0;
            for (int row = 0; row < c; row++)
            {
                int p = ((top + row * step) * w + left) * 4;
                int ti = row * c * 3;
                for (int col = 0; col < c; col++)
                {
                    if (m[mi] != 0)
                    {
                        t[ti] = (byte)((t[ti] * 3 + bits[p + 2]) / 4);
                        t[ti + 1] = (byte)((t[ti + 1] * 3 + bits[p + 1]) / 4);
                        t[ti + 2] = (byte)((t[ti + 2] * 3 + bits[p]) / 4);
                    }
                    p += step * 4;
                    ti += 3;
                    mi++;
                }
            }
        }

        // Square window scan around (px, py); keeps only candidates strictly better than bestSum.
        private int Search(byte[] bits, int w, int px, int py, int minX, int maxX, int minY, int maxY,
            int radius, int step, int bestSum, ref int bx, ref int by)
        {
            for (int oy = -radius; oy <= radius; oy += step)
            {
                int cy = py + oy;
                if (cy < minY || cy > maxY) continue;
                for (int ox = -radius; ox <= radius; ox += step)
                {
                    int cx = px + ox;
                    if (cx < minX || cx > maxX) continue;
                    int sum = ScoreAt(bits, w, cx, cy, bestSum);
                    if (sum < bestSum)
                    {
                        bestSum = sum;
                        bx = cx;
                        by = cy;
                    }
                }
            }
            return bestSum;
        }

        // Parabola through (-1, s0), (0, s1), (+1, s2) gives the fractional minimum along one axis.
        private double Subpixel(byte[] bits, int w, int bx, int by, int s0, bool horizontal,
            int minX, int maxX, int minY, int maxY)
        {
            int mx1 = bx, my1 = by, mx2 = bx, my2 = by;
            if (horizontal)
            {
                mx1 = bx - 1;
                mx2 = bx + 1;
                if (mx1 < minX || mx2 > maxX) return 0.0;
            }
            else
            {
                my1 = by - 1;
                my2 = by + 1;
                if (my1 < minY || my2 > maxY) return 0.0;
            }
            int sm = ScoreAt(bits, w, mx1, my1, int.MaxValue);
            int sp = ScoreAt(bits, w, mx2, my2, int.MaxValue);
            int denom = sm + sp - 2 * s0;
            if (denom <= 0) return 0.0;
            double off = 0.5 * (sm - sp) / denom;
            if (off > 0.5) off = 0.5;
            else if (off < -0.5) off = -0.5;
            return off;
        }

        // Tracks the template around (centreX, centreY) inside a square of +-searchRadius.
        // On success the centre is moved to the sub-pixel match, and the mean channel difference
        // is returned in score. The template is only blended on a near match so a wide recovery
        // search cannot fold the wrong patch into it. On failure the centre is left untouched.
        public bool Track(byte[] bits, int w, int h, ref double centreX, ref double centreY,
            int searchRadius, int threshold, out int score)
        {
            score = 0;
            if (tpl == null || mask == null || bits == null || w <= 0 || h <= 0) return false;

            int minX = -dxMin;
            int maxX = w - 1 - dxMax;
            int minY = -dyMin;
            int maxY = h - 1 - dyMax;
            if (minX > maxX || minY > maxY) return false;

            int px = (int)Math.Round(centreX);
            int py = (int)Math.Round(centreY);
            if (px < minX) px = minX; else if (px > maxX) px = maxX;
            if (py < minY) py = minY; else if (py > maxY) py = maxY;

            int limitSum = threshold * samples;
            int bestSum = limitSum + 1;
            int bx = px, by = py;

            int localR = searchRadius < LocalSearchRadius ? searchRadius : LocalSearchRadius;
            bestSum = Search(bits, w, px, py, minX, maxX, minY, maxY, localR, 1, bestSum, ref bx, ref by);

            bool edge = Math.Abs(bx - px) >= localR || Math.Abs(by - py) >= localR;
            if (localR < searchRadius && (bestSum > limitSum || edge))
            {
                int gx = px, gy = py;
                int gBest = bestSum;
                gBest = Search(bits, w, px, py, minX, maxX, minY, maxY, searchRadius, 2, gBest, ref gx, ref gy);
                if (gBest < bestSum)
                {
                    bestSum = gBest;
                    bx = gx;
                    by = gy;
                }
            }
            if (bestSum > limitSum) return false;

            // 1 px refinement around the coarse winner (and no-op when the local pass already ran).
            int rbx = bx, rby = by;
            bestSum = Search(bits, w, bx, by, minX, maxX, minY, maxY, 2, 1, bestSum, ref rbx, ref rby);

            bool near = Math.Abs(rbx - px) <= localR + 1 && Math.Abs(rby - py) <= localR + 1;
            double subX = Subpixel(bits, w, rbx, rby, bestSum, true, minX, maxX, minY, maxY);
            double subY = Subpixel(bits, w, rbx, rby, bestSum, false, minX, maxX, minY, maxY);
            if (near) Blend(bits, w, rbx, rby);
            centreX = rbx + subX;
            centreY = rby + subY;
            if (centreX < minX) centreX = minX;
            else if (centreX > maxX) centreX = maxX;
            if (centreY < minY) centreY = minY;
            else if (centreY > maxY) centreY = maxY;
            score = bestSum / samples;
            return true;
        }
    }
}
