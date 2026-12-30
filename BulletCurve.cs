using System;

namespace RobloxExternalAimbot
{
    // Screen-space tracer geometry for curved shots: the path leaves the weapon anchor near
    // the lower-right of the game view, bends according to the selected style and ends on the
    // target's aim point. HUD renders the cubic Bezier up to the current flight progress.
    internal static class BulletCurve
    {
        public const string StyleArc = "ARC";
        public const string StyleWave = "WAVE";
        public const string StyleSpiral = "SPIRAL";

        // Weapon anchor offset from the game view centre (client pixels). Positive X is right,
        // positive Y is down: the lower-right corner is where a first-person weapon sits.
        public const float WeaponOffsetX = 150f;
        public const float WeaponOffsetY = 110f;

        public static void WeaponAnchor(int centerX, int centerY, out float sx, out float sy)
        {
            sx = centerX + WeaponOffsetX;
            sy = centerY + WeaponOffsetY;
        }

        // Cubic Bezier control points from the weapon anchor S to the aim point E.
        // bendPercent 0 yields a straight line (controls on the S-E line); 100 yields the
        // widest bow for each style. The normal is biased upward on screen so an arc rises
        // over the crosshair instead of dipping below the view.
        public static void Build(string style, float sx, float sy, float ex, float ey, int bendPercent,
            out float c1x, out float c1y, out float c2x, out float c2y)
        {
            float dx = ex - sx;
            float dy = ey - sy;
            float len = (float)Math.Sqrt(dx * dx + dy * dy);
            if (!IsFinite(len) || len < 1f)
            {
                c1x = sx + dx / 3f; c1y = sy + dy / 3f;
                c2x = sx + dx * (2f / 3f); c2y = sy + dy * (2f / 3f);
                return;
            }

            int b = bendPercent;
            if (b < 0) b = 0;
            else if (b > 100) b = 100;
            float amp = len * (b / 100f) * 0.55f;

            float ux = dx / len;
            float uy = dy / len;
            float nx = -uy;
            float ny = ux;
            if (ny > 0f) { nx = -nx; ny = -ny; }

            if (style == StyleWave)
            {
                // S-curve: out to one side in the first half, back through the line, out the other.
                c1x = sx + dx * (1f / 3f) + nx * amp;
                c1y = sy + dy * (1f / 3f) + ny * amp;
                c2x = sx + dx * (2f / 3f) - nx * amp;
                c2y = sy + dy * (2f / 3f) - ny * amp;
            }
            else if (style == StyleSpiral)
            {
                // Loop: swing wide to one side early, then cross back to the opposite side late
                // so the path curls around itself before reaching the aim point.
                float loop = amp * 2.3f;
                c1x = sx + dx * 0.14f + nx * loop + ux * len * 0.12f;
                c1y = sy + dy * 0.14f + ny * loop + uy * len * 0.12f;
                c2x = sx + dx * 0.62f - nx * loop + ux * len * 0.10f;
                c2y = sy + dy * 0.62f - ny * loop + uy * len * 0.10f;
            }
            else
            {
                // Arc: quadratic bow converted exactly to cubic form.
                float qx = (sx + ex) * 0.5f + nx * (amp * 1.8f);
                float qy = (sy + ey) * 0.5f + ny * (amp * 1.8f);
                c1x = sx + (qx - sx) * (2f / 3f);
                c1y = sy + (qy - sy) * (2f / 3f);
                c2x = ex + (qx - ex) * (2f / 3f);
                c2y = ey + (qy - ey) * (2f / 3f);
            }
        }

        public static void Point(float sx, float sy, float c1x, float c1y, float c2x, float c2y, float ex, float ey,
            float t, out float x, out float y)
        {
            if (t < 0f) t = 0f;
            else if (t > 1f) t = 1f;
            float u = 1f - t;
            float uu = u * u;
            float tt = t * t;
            x = uu * u * sx + 3f * uu * t * c1x + 3f * u * tt * c2x + tt * t * ex;
            y = uu * u * sy + 3f * uu * t * c1y + 3f * u * tt * c2y + tt * t * ey;
        }

        private static bool IsFinite(float v)
        {
            return !float.IsNaN(v) && !float.IsInfinity(v);
        }
    }
}
