using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace RobloxExternalAimbot
{
    internal sealed class HudForm : Form
    {
        // Overlay refresh is driven by a dedicated high-resolution thread instead of the old
        // 50 ms WinForms timer (20 Hz), which was the bottleneck that made the ESP follow look choppy.
        private const int WM_APP_REFRESH = 0x8000 + 0x51;
        private const double FramePeriodMs = 1000.0 / 120.0;

        private static readonly Color ColTxtEnemy = Color.FromArgb(255, 255, 110, 110);
        private static readonly Color ColTxtFriend = Color.FromArgb(255, 120, 240, 170);
        private static readonly Color ColTxtDist = Color.FromArgb(230, 226, 232, 244);

        [DllImport("user32.dll")]
        private static extern bool PostMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        private readonly AimbotEngine engine;
        private AimbotStats stats = new AimbotStats();
        private bool enabledHud = true;
        private bool suspended;

        private Thread renderThread;
        private volatile bool renderRunning;
        private volatile IntPtr renderHwnd;
        private int refreshPending;

        // Paint-rate counters, touched only by the UI thread.
        private int paintCount;
        private int paintRateStart = Environment.TickCount;
        private int paintFps;

        // GDI+ objects created once and reused every frame: per-frame allocation of pens,
        // brushes, fonts and paths was wasted time on the hot paint path.
        // Text goes through GDI+ DrawString with cached brushes: Graphics.DrawString measures
        // ~0.015 ms/call on the overlay bitmap where TextRenderer.DrawText (GDI) costs ~1.9 ms,
        // which would cap the 30-entity overlay around 4 Hz.
        private Font fName;
        private Font fDist;
        private Font fTitle;
        private Font fBody;
        private StringFormat sfCenter;
        private StringFormat sfLeft;
        private Pen fovPen;
        private Pen silentFovPen;
        private Pen curvePen;
        private SolidBrush curveHead;
        // Reused per-frame buffer for the curved bullet tracer polyline (33 samples).
        private PointF[] curvePts = new PointF[33];
        private Pen crossPen;
        private Pen targetPen;
        private Pen boxEnemy;
        private Pen boxFriend;
        private Pen boxOccluded;
        private Pen lineEnemy;
        private Pen lineFriend;
        private Pen lineOccluded;
        private SolidBrush txtOccludedBrush;
        private Pen hudBorder;
        private SolidBrush targetBrush;
        private SolidBrush shadowBrush;
        private SolidBrush bgBar;
        private SolidBrush hpGood;
        private SolidBrush hpMid;
        private SolidBrush hpLow;
        private SolidBrush hudBg;
        private SolidBrush txtEnemyBrush;
        private SolidBrush txtFriendBrush;
        private SolidBrush txtDistBrush;
        private SolidBrush hudGreen;
        private SolidBrush hudAmber;
        private SolidBrush hudRed;
        private SolidBrush hudText;
        private SolidBrush hudWhite;

        // Per-frame text batches: drawing every name with fName, then every distance with fDist,
        // keeps GDI+ from switching fonts 30+ times per frame (interleaved bold/regular draws
        // measured ~3 ms slower than two grouped passes).
        private string[] drawNames = new string[0];
        private RectangleF[] drawNameRects = new RectangleF[0];
        private SolidBrush[] drawNameBrushes = new SolidBrush[0];
        private string[] drawDists = new string[0];
        private RectangleF[] drawDistRects = new RectangleF[0];

        public HudForm(AimbotEngine engine)
        {
            this.engine = engine;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            TopMost = true;
            BackColor = Color.FromArgb(1, 2, 3);
            TransparencyKey = Color.FromArgb(1, 2, 3);
            DoubleBuffered = true;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint, true);
            Bounds = Screen.PrimaryScreen.Bounds;
            InitGraphics();

            // Force handle creation on the UI thread so the render thread always has a valid target.
            renderHwnd = Handle;
            renderRunning = true;
            renderThread = new Thread(RenderLoop);
            renderThread.IsBackground = true;
            renderThread.Name = "hud-overlay-render";
            renderThread.Start();
        }

        public bool EnabledHud
        {
            get { return enabledHud; }
            set
            {
                enabledHud = value;
                if (!value) Visible = false;
            }
        }

        public void Suspend()
        {
            suspended = true;
            Visible = false;
        }

        public void Resume()
        {
            suspended = false;
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Streamproof.ApplyIfEnabled(Handle);
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= 0x00000020 | 0x00000080 | 0x08000000 | 0x00080000;
                return cp;
            }
        }

        private static StringFormat Typographic()
        {
            StringFormat sf = (StringFormat)StringFormat.GenericTypographic.Clone();
            sf.FormatFlags |= StringFormatFlags.NoWrap;
            return sf;
        }

        private void InitGraphics()
        {
            fName = new Font("Segoe UI", 8.75f, FontStyle.Bold);
            fDist = new Font("Segoe UI", 8f, FontStyle.Regular);
            fTitle = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            fBody = new Font("Segoe UI", 9.25f, FontStyle.Regular);

            sfCenter = Typographic();
            sfCenter.Alignment = StringAlignment.Center;
            sfCenter.LineAlignment = StringAlignment.Center;
            sfLeft = Typographic();
            sfLeft.Alignment = StringAlignment.Near;
            sfLeft.LineAlignment = StringAlignment.Near;

            fovPen = new Pen(Color.FromArgb(190, 120, 156), 1f);
            silentFovPen = new Pen(Color.FromArgb(170, 242, 157, 196), 1.2f);
            curvePen = new Pen(Color.FromArgb(235, 248, 186, 214), 2.2f);
            curvePen.StartCap = LineCap.Round;
            curvePen.EndCap = LineCap.Round;
            curvePen.LineJoin = LineJoin.Round;
            curveHead = new SolidBrush(Color.FromArgb(255, 248, 186, 214));
            crossPen = new Pen(Color.FromArgb(205, 210, 220), 1f);
            targetPen = new Pen(Color.FromArgb(255, 128, 178), 2f);
            boxEnemy = new Pen(Color.FromArgb(240, 255, 86, 86), 1.6f);
            boxFriend = new Pen(Color.FromArgb(240, 86, 230, 140), 1.6f);
            boxOccluded = new Pen(Color.FromArgb(190, 130, 120, 135), 1.4f);
            lineEnemy = new Pen(Color.FromArgb(105, 255, 86, 86), 1f);
            lineFriend = new Pen(Color.FromArgb(105, 86, 230, 140), 1f);
            lineOccluded = new Pen(Color.FromArgb(80, 130, 120, 135), 1f);
            txtOccludedBrush = new SolidBrush(Color.FromArgb(210, 150, 140, 158));
            hudBorder = new Pen(Color.FromArgb(62, 46, 64), 1.25f);

            targetBrush = new SolidBrush(Color.FromArgb(255, 128, 178));
            shadowBrush = new SolidBrush(Color.FromArgb(190, 0, 0, 0));
            bgBar = new SolidBrush(Color.FromArgb(205, 10, 12, 18));
            hpGood = new SolidBrush(Color.FromArgb(240, 86, 230, 140));
            hpMid = new SolidBrush(Color.FromArgb(240, 242, 180, 62));
            hpLow = new SolidBrush(Color.FromArgb(240, 255, 86, 86));
            hudBg = new SolidBrush(Color.FromArgb(16, 12, 16));

            txtEnemyBrush = new SolidBrush(ColTxtEnemy);
            txtFriendBrush = new SolidBrush(ColTxtFriend);
            txtDistBrush = new SolidBrush(ColTxtDist);
            hudGreen = new SolidBrush(Color.FromArgb(248, 176, 208));
            hudAmber = new SolidBrush(Color.FromArgb(242, 163, 58));
            hudRed = new SolidBrush(Color.FromArgb(255, 110, 110));
            hudText = new SolidBrush(Color.FromArgb(200, 206, 220));
            hudWhite = new SolidBrush(Color.FromArgb(236, 240, 248));
        }

        private void DisposeGraphics()
        {
            if (fName != null) { fName.Dispose(); fName = null; }
            if (fDist != null) { fDist.Dispose(); fDist = null; }
            if (fTitle != null) { fTitle.Dispose(); fTitle = null; }
            if (fBody != null) { fBody.Dispose(); fBody = null; }
            if (sfCenter != null) { sfCenter.Dispose(); sfCenter = null; }
            if (sfLeft != null) { sfLeft.Dispose(); sfLeft = null; }
            if (fovPen != null) { fovPen.Dispose(); fovPen = null; }
            if (silentFovPen != null) { silentFovPen.Dispose(); silentFovPen = null; }
            if (curvePen != null) { curvePen.Dispose(); curvePen = null; }
            if (curveHead != null) { curveHead.Dispose(); curveHead = null; }
            if (crossPen != null) { crossPen.Dispose(); crossPen = null; }
            if (targetPen != null) { targetPen.Dispose(); targetPen = null; }
            if (boxEnemy != null) { boxEnemy.Dispose(); boxEnemy = null; }
            if (boxFriend != null) { boxFriend.Dispose(); boxFriend = null; }
            if (boxOccluded != null) { boxOccluded.Dispose(); boxOccluded = null; }
            if (lineEnemy != null) { lineEnemy.Dispose(); lineEnemy = null; }
            if (lineFriend != null) { lineFriend.Dispose(); lineFriend = null; }
            if (lineOccluded != null) { lineOccluded.Dispose(); lineOccluded = null; }
            if (txtOccludedBrush != null) { txtOccludedBrush.Dispose(); txtOccludedBrush = null; }
            if (hudBorder != null) { hudBorder.Dispose(); hudBorder = null; }
            if (targetBrush != null) { targetBrush.Dispose(); targetBrush = null; }
            if (shadowBrush != null) { shadowBrush.Dispose(); shadowBrush = null; }
            if (bgBar != null) { bgBar.Dispose(); bgBar = null; }
            if (hpGood != null) { hpGood.Dispose(); hpGood = null; }
            if (hpMid != null) { hpMid.Dispose(); hpMid = null; }
            if (hpLow != null) { hpLow.Dispose(); hpLow = null; }
            if (hudBg != null) { hudBg.Dispose(); hudBg = null; }
            if (txtEnemyBrush != null) { txtEnemyBrush.Dispose(); txtEnemyBrush = null; }
            if (txtFriendBrush != null) { txtFriendBrush.Dispose(); txtFriendBrush = null; }
            if (txtDistBrush != null) { txtDistBrush.Dispose(); txtDistBrush = null; }
            if (hudGreen != null) { hudGreen.Dispose(); hudGreen = null; }
            if (hudAmber != null) { hudAmber.Dispose(); hudAmber = null; }
            if (hudRed != null) { hudRed.Dispose(); hudRed = null; }
            if (hudText != null) { hudText.Dispose(); hudText = null; }
            if (hudWhite != null) { hudWhite.Dispose(); hudWhite = null; }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                renderRunning = false;
                Thread t = renderThread;
                renderThread = null;
                if (t != null && t.IsAlive)
                {
                    try { t.Join(250); }
                    catch { }
                }
                DisposeGraphics();
            }
            base.Dispose(disposing);
        }

        private void RenderLoop()
        {
            Stopwatch sw = Stopwatch.StartNew();
            double next = 0.0;
            while (renderRunning)
            {
                // Always post: the very first refresh is what tells Tick() to show the overlay,
                // so gating this loop on a visibility flag deadlocked the overlay off the screen.
                double now = sw.Elapsed.TotalMilliseconds;
                double wait = next - now;
                if (wait > 1.0)
                {
                    Thread.Sleep((int)(wait - 0.5));
                    continue;
                }
                if (wait > 0.0)
                {
                    Thread.Sleep(1);
                    continue;
                }

                // Skip frames instead of stacking them if the previous paint is still running.
                next = now + FramePeriodMs;
                if (Interlocked.CompareExchange(ref refreshPending, 1, 0) == 0)
                {
                    IntPtr h = renderHwnd;
                    if (h == IntPtr.Zero || !PostMessage(h, WM_APP_REFRESH, IntPtr.Zero, IntPtr.Zero))
                    {
                        Interlocked.Exchange(ref refreshPending, 0);
                    }
                }
            }
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_APP_REFRESH)
            {
                try { Tick(); }
                catch (Exception) { if (Visible) Visible = false; }
                finally { Interlocked.Exchange(ref refreshPending, 0); }
                return;
            }
            base.WndProc(ref m);
        }

        private void Tick()
        {
            if (suspended)
            {
                if (Visible) Visible = false;
                return;
            }
            stats = engine.GetStats();
            bool espWanted = stats.EspEnabled && stats.EspBound;
            bool show = (enabledHud || espWanted) && stats.GameForeground;
            if (!show)
            {
                if (Visible) Visible = false;
                return;
            }
            int mw = stats.MonRight - stats.MonLeft;
            int mh = stats.MonBottom - stats.MonTop;
            if (mw > 100 && mh > 100)
            {
                Rectangle want = new Rectangle(stats.MonLeft, stats.MonTop, mw, mh);
                if (Bounds != want) Bounds = want;
            }
            if (!Visible) Visible = true;
            Refresh();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            paintCount++;
            int now = Environment.TickCount;
            int elapsed = unchecked(now - paintRateStart);
            if (elapsed >= 1000)
            {
                paintFps = (int)Math.Round(paintCount * 1000.0 / elapsed);
                paintCount = 0;
                paintRateStart = now;
            }

            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            g.Clear(BackColor);

            // Overlay canvas is the monitor rectangle; convert screen coordinates to client coordinates.
            int ox = Left;
            int oy = Top;

            if (stats.GameForeground)
            {
                int cx = stats.CenterX - ox;
                int cy = stats.CenterY - oy;
                int r = stats.Fov;
                if (stats.ShowFovCircle && fovPen != null)
                {
                    g.DrawEllipse(fovPen, cx - r, cy - r, r * 2, r * 2);
                }
                int sr = stats.SilentFov;
                if (stats.SilentEnabled && stats.SilentShowFov && silentFovPen != null && sr > 0)
                {
                    g.DrawEllipse(silentFovPen, cx - sr, cy - sr, sr * 2, sr * 2);
                }
                g.DrawLine(crossPen, cx - 7, cy, cx - 2, cy);
                g.DrawLine(crossPen, cx + 2, cy, cx + 7, cy);
                g.DrawLine(crossPen, cx, cy - 7, cx, cy - 2);
                g.DrawLine(crossPen, cx, cy + 2, cx, cy + 7);

                // Memory ESP: boxes come from real game positions, so they show through walls.
                if (stats.EspEnabled && stats.EspEntities != null && stats.EspEntities.Count > 0)
                {
                    // A single bad entity must never take the overlay down.
                    try { DrawEsp(g, ox, oy); }
                    catch (ArgumentException) { }
                    catch (InvalidOperationException) { }
                }

                if (stats.TargetVisible)
                {
                    int tx = cx + (int)Math.Round(stats.Dx);
                    int ty = cy + (int)Math.Round(stats.Dy);
                    g.DrawEllipse(targetPen, tx - 9, ty - 9, 18, 18);
                    g.FillEllipse(targetBrush, tx - 2, ty - 2, 4, 4);
                }

                if (stats.CurveActive) DrawBulletCurve(g, ox, oy);
            }

            if (enabledHud)
            {
                SolidBrush[] brushes;
                string[] lines = BuildLines(out brushes);
                float maxW = 0f;
                for (int i = 0; i < lines.Length; i++)
                {
                    Font f = i == 0 ? fTitle : fBody;
                    SizeF sz = g.MeasureString(lines[i], f, 2048, sfLeft);
                    if (sz.Width > maxW) maxW = sz.Width;
                }
                float padX = 14f;
                float padY = 10f;
                float lineH = 21f;
                float cardW = (float)Math.Ceiling(maxW) + padX * 2f;
                float cardH = padY * 2f + lineH * lines.Length;
                Rectangle card = new Rectangle(14, 14, (int)cardW, (int)cardH);
                using (GraphicsPath path = Ui.RoundedPath(card, 10))
                {
                    g.FillPath(hudBg, path);
                    g.DrawPath(hudBorder, path);
                }
                for (int i = 0; i < lines.Length; i++)
                {
                    Font f = i == 0 ? fTitle : fBody;
                    g.DrawString(lines[i], f, brushes[i], card.X + padX, card.Y + padY + i * lineH, sfLeft);
                }
            }
        }

        // Curved bullet tracer: samples the shot's cubic Bezier from the weapon anchor up to
        // the current flight progress and draws it clipped at the moving head.
        private void DrawBulletCurve(Graphics g, int ox, int oy)
        {
            if (!stats.CurveEnabled || curvePen == null || curveHead == null || curvePts == null || curvePts.Length < 2) return;
            float prog = stats.CurveProgress;
            if (!IsFinite(prog)) return;
            if (prog < 0f) prog = 0f; else if (prog > 1f) prog = 1f;
            if (prog < 0.01f) return;
            float sx = stats.CurveStartX - ox;
            float sy = stats.CurveStartY - oy;
            float c1x = stats.CurveC1X - ox;
            float c1y = stats.CurveC1Y - oy;
            float c2x = stats.CurveC2X - ox;
            float c2y = stats.CurveC2Y - oy;
            float ex = stats.CurveEndX - ox;
            float ey = stats.CurveEndY - oy;
            if (!IsFinite(sx) || !IsFinite(sy) || !IsFinite(c1x) || !IsFinite(c1y) ||
                !IsFinite(c2x) || !IsFinite(c2y) || !IsFinite(ex) || !IsFinite(ey)) return;
            int n = curvePts.Length;
            for (int i = 0; i < n; i++)
            {
                float t = prog * i / (n - 1);
                float x, y;
                BulletCurve.Point(sx, sy, c1x, c1y, c2x, c2y, ex, ey, t, out x, out y);
                if (!IsFinite(x) || !IsFinite(y)) return;
                curvePts[i] = new PointF(x, y);
            }
            g.DrawLines(curvePen, curvePts);
            PointF head = curvePts[n - 1];
            g.FillEllipse(curveHead, head.X - 3.5f, head.Y - 3.5f, 7f, 7f);
            g.FillEllipse(curveHead, sx - 2.5f, sy - 2.5f, 5f, 5f);
        }

        private static bool IsFinite(float v)
        {
            return !float.IsNaN(v) && !float.IsInfinity(v);
        }

        private static float ClampCoord(float v, float lo, float hi)
        {
            if (v < lo) return lo;
            if (v > hi) return hi;
            return v;
        }

        private void DrawEsp(Graphics g, int ox, int oy)
        {
            RectangleF view = g.VisibleClipBounds;
            float vLeft = view.Left;
            float vTop = view.Top;
            float vRight = view.Right;
            float vBottom = view.Bottom;
            float bx = ClampCoord(stats.EspBaseX - ox, vLeft, vRight);
            float by = ClampCoord(stats.EspBaseY - oy, vTop, vBottom);
            if (!IsFinite(bx) || !IsFinite(by)) return;

            int count = stats.EspEntities.Count;
            if (drawNames.Length < count)
            {
                drawNames = new string[count];
                drawNameRects = new RectangleF[count];
                drawNameBrushes = new SolidBrush[count];
                drawDists = new string[count];
                drawDistRects = new RectangleF[count];
            }
            int nameCount = 0;
            int distCount = 0;

            for (int i = 0; i < count; i++)
            {
                EspEntity ent = stats.EspEntities[i];
                float rx1 = ent.X1 - ox;
                float ry1 = ent.Y1 - oy;
                float rx2 = ent.X2 - ox;
                float ry2 = ent.Y2 - oy;
                if (!IsFinite(rx1) || !IsFinite(ry1) || !IsFinite(rx2) || !IsFinite(ry2)) continue;
                float rw = rx2 - rx1;
                float rh = ry2 - ry1;
                if (!IsFinite(rw) || !IsFinite(rh)) continue;
                if (rw < 2f || rh < 5f) continue;
                // Drop boxes fully outside the canvas, then clamp partial ones to the viewport so
                // GDI+ never receives giant off-screen coordinates (it rejects them with ArgumentException).
                if (rx2 < vLeft || rx1 > vRight || ry2 < vTop || ry1 > vBottom) continue;
                float x1 = ClampCoord(rx1, vLeft, vRight);
                float y1 = ClampCoord(ry1, vTop, vBottom);
                float x2 = ClampCoord(rx2, vLeft, vRight);
                float y2 = ClampCoord(ry2, vTop, vBottom);
                float w = x2 - x1;
                float h = y2 - y1;
                if (w < 2f || h < 2f) continue;

                float cx = (x1 + x2) * 0.5f;
                bool occluded = stats.WallCheck && !ent.VisibleTorso && !ent.VisibleHead;
                SolidBrush txtBrush = occluded ? txtOccludedBrush : (ent.Friendly ? txtFriendBrush : txtEnemyBrush);
                Pen boxPen = occluded ? boxOccluded : (ent.Friendly ? boxFriend : boxEnemy);

                if (stats.EspShowLines)
                {
                    Pen linePen = occluded ? lineOccluded : (ent.Friendly ? lineFriend : lineEnemy);
                    g.DrawLine(linePen, bx, by, cx, y2);
                }

                if (stats.EspShowBox)
                {
                    g.DrawRectangle(boxPen, x1, y1, w, h);

                    // Health bar on the left edge, filling from the bottom up.
                    if (stats.EspShowHealth)
                    {
                        float ratio = 1f;
                        if (ent.MaxHealth > 0f) ratio = ent.Health / ent.MaxHealth;
                        if (ratio < 0f) ratio = 0f;
                        if (ratio > 1f) ratio = 1f;
                        float barX = x1 - 7f;
                        g.FillRectangle(bgBar, barX, y1, 4f, h);
                        float fillH = h * ratio;
                        SolidBrush hpBrush = ratio > 0.5f ? hpGood : (ratio > 0.25f ? hpMid : hpLow);
                        g.FillRectangle(hpBrush, barX, y1 + (h - fillH), 4f, fillH);
                    }
                }

                if (stats.EspShowName && ent.Name != null && ent.Name.Length > 0 && nameCount < drawNames.Length)
                {
                    float nameY = Math.Max(2f, y1 - 19f);
                    drawNames[nameCount] = ent.Name;
                    drawNameRects[nameCount] = new RectangleF(cx - 100f, nameY, 200f, 18f);
                    drawNameBrushes[nameCount] = txtBrush;
                    nameCount++;
                }

                if (stats.EspShowDistance && distCount < drawDists.Length)
                {
                    float distY = Math.Min(vBottom - 16f, y2 + 2f);
                    if (distY < vTop) distY = vTop;
                    drawDists[distCount] = string.Format(CultureInfo.InvariantCulture, "{0:0} studs", ent.Distance);
                    drawDistRects[distCount] = new RectangleF(cx - 60f, distY, 120f, 16f);
                    distCount++;
                }
            }

            // Grouped text passes: one font at a time so GDI+ keeps its glyph cache warm.
            for (int i = 0; i < nameCount; i++)
            {
                g.DrawString(drawNames[i], fName, drawNameBrushes[i], drawNameRects[i], sfCenter);
            }
            for (int i = 0; i < distCount; i++)
            {
                g.DrawString(drawDists[i], fDist, txtDistBrush, drawDistRects[i], sfCenter);
            }
        }

        private string[] BuildLines(out SolidBrush[] brushes)
        {
            string[] lines = new string[5];
            brushes = new SolidBrush[5];

            if (stats.Active)
            {
                lines[0] = Lang.T("AYZEN EXTERNAL  ·  ESP MÉMOIRE  ·  ACTIF");
                brushes[0] = hudGreen;
            }
            else
            {
                lines[0] = Lang.F("AYZEN EXTERNAL  ·  EN PAUSE ({0})", Lang.T(stats.PauseLabel));
                brushes[0] = hudAmber;
            }

            brushes[1] = hudText;
            switch (stats.Stage)
            {
                case AimbotEngine.StageTarget:
                    if (stats.TargetName.Length > 0)
                    {
                        lines[1] = Lang.F("CIBLE ESP {0}  dx {1:+0.0;-0.0}  dy {2:+0.0;-0.0}", stats.TargetName, stats.Dx, stats.Dy);
                    }
                    else
                    {
                        lines[1] = Lang.F("CIBLE ESP  dx {0:+0.0;-0.0}  dy {1:+0.0;-0.0}", stats.Dx, stats.Dy);
                    }
                    brushes[1] = hudGreen;
                    break;
                case AimbotEngine.StageWaiting:
                    if (stats.EspTargets > 0)
                    {
                        lines[1] = Lang.F("{0} cible(s) ESP  ·  maintiens {1} pour viser", stats.EspTargets, Lang.T(stats.ActivationLabel));
                    }
                    else
                    {
                        lines[1] = Lang.F("Prêt  ·  maintiens {0} pour viser", Lang.T(stats.ActivationLabel));
                    }
                    brushes[1] = hudAmber;
                    break;
                case AimbotEngine.StageNoTarget:
                    if (stats.EspTargets > 0)
                    {
                        lines[1] = Lang.T("Aucune cible ESP dans le champ de visée");
                    }
                    else
                    {
                        lines[1] = Lang.T("Aucune cible ESP à l'écran");
                    }
                    break;
                case AimbotEngine.StageNoGame:
                    lines[1] = Lang.T("Roblox non détecté au premier plan");
                    brushes[1] = hudAmber;
                    break;
                case AimbotEngine.StageAimDisabled:
                    lines[1] = Lang.T("Aimbot ESP désactivé");
                    brushes[1] = hudAmber;
                    break;
                case AimbotEngine.StageEspOff:
                    lines[1] = Lang.T("ESP mémoire désactivé");
                    brushes[1] = hudAmber;
                    break;
                case AimbotEngine.StageEspWaiting:
                    lines[1] = stats.EspStatus.Length > 0 ? Lang.T(stats.EspStatus) : Lang.T("ESP mémoire en attente de Roblox…");
                    brushes[1] = hudAmber;
                    break;
                case AimbotEngine.StageEspError:
                    lines[1] = stats.EspStatus.Length > 0 ? Lang.T("ESP : ") + Lang.T(stats.EspStatus) : Lang.T("ESP : erreur mémoire");
                    brushes[1] = hudRed;
                    break;
                default:
                    lines[1] = Lang.F("Aimbot en pause — {0} pour reprendre", Lang.T(stats.PauseLabel));
                    brushes[1] = hudAmber;
                    break;
            }

            lines[2] = Lang.F("Jeu : {0}  ·  Cibles ESP : {1}  ·  {2} Hz",
                stats.GameForeground ? stats.GameName : Lang.T("aucun"),
                stats.EspTargets, stats.Hz);
            brushes[2] = hudText;

            string espText = stats.EspStatus.Length > 0 ? Lang.T(stats.EspStatus) : Lang.T("en attente");
            if (!stats.EspEnabled) espText = Lang.T("désactivé");
            lines[3] = Lang.F("ESP mémoire  ·  {0}", espText);
            if (!stats.EspEnabled) brushes[3] = hudAmber;
            else if (stats.EspError) brushes[3] = hudRed;
            else if (stats.EspTargets > 0) brushes[3] = hudGreen;
            else if (stats.EspBound) brushes[3] = hudAmber;
            else brushes[3] = hudText;

            lines[4] = Lang.F("FOV {0} px  ·  Touche {1}  ·  {2} pause  ·  overlay {3} Hz",
                stats.Fov, Lang.T(stats.ActivationLabel), Lang.T(stats.PauseLabel), paintFps);
            brushes[4] = hudText;

            return lines;
        }
    }
}
