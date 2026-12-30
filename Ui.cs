using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using System.Windows.Forms;

namespace RobloxExternalAimbot
{
    internal static class Ui
    {
        // Hello Kitty pastel skin: white-pink cards, candy pink accents, glossy highlights.
        public static readonly Color Bg = Color.FromArgb(255, 239, 246);
        public static readonly Color Card = Color.FromArgb(255, 250, 252);
        public static readonly Color Input = Color.FromArgb(255, 255, 255);
        public static readonly Color Text = Color.FromArgb(86, 48, 70);
        public static readonly Color Muted = Color.FromArgb(184, 124, 152);
        public static readonly Color Accent = Color.FromArgb(255, 92, 158);
        public static readonly Color AccentSoft = Color.FromArgb(255, 149, 194);
        public static readonly Color AccentInk = Color.FromArgb(255, 255, 255);
        public static readonly Color AccentHover = Color.FromArgb(255, 122, 180);
        public static readonly Color Ghost = Color.FromArgb(255, 228, 239);
        public static readonly Color GhostHover = Color.FromArgb(255, 208, 227);
        public static readonly Color Border = Color.FromArgb(255, 196, 219);

        public static GraphicsPath RoundedPath(Rectangle r, int radius)
        {
            GraphicsPath path = new GraphicsPath();
            int d = radius * 2;
            if (d > r.Width) d = r.Width;
            if (d > r.Height) d = r.Height;
            if (d <= 0)
            {
                path.AddRectangle(r);
                return path;
            }
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        public static double Clamp01(double t)
        {
            if (t < 0.0) return 0.0;
            if (t > 1.0) return 1.0;
            return t;
        }

        public static double EaseOut(double t)
        {
            t = Clamp01(t);
            double u = 1.0 - t;
            return 1.0 - u * u * u;
        }

        public static double EaseInOut(double t)
        {
            t = Clamp01(t);
            if (t < 0.5) return 4.0 * t * t * t;
            double u = -2.0 * t + 2.0;
            return 1.0 - (u * u * u) / 2.0;
        }

        public static Color Blend(Color a, Color b, double t)
        {
            if (t <= 0.0) return a;
            if (t >= 1.0) return b;
            double u = 1.0 - t;
            return Color.FromArgb(
                (int)Math.Round(a.A * u + b.A * t),
                (int)Math.Round(a.R * u + b.R * t),
                (int)Math.Round(a.G * u + b.G * t),
                (int)Math.Round(a.B * u + b.B * t));
        }

        public static Color WithAlpha(Color c, int alpha)
        {
            if (alpha < 0) alpha = 0;
            if (alpha > 255) alpha = 255;
            return Color.FromArgb(alpha, c.R, c.G, c.B);
        }

        public static Color Lighten(Color c, double amount) { return Blend(c, Color.White, amount); }
        public static Color Darken(Color c, double amount) { return Blend(c, Color.Black, amount); }

        // Glossy glossy rounded rectangle: vertical gradient + white top sheen + soft border.
        public static void FillGloss(Graphics g, RectangleF r, int radius, Color top, Color bottom, Color border)
        {
            if (r.Width < 2f || r.Height < 2f) return;
            Rectangle rr = Rectangle.Round(r);
            if (rr.Width < 1) rr.Width = 1;
            if (rr.Height < 1) rr.Height = 1;
            using (GraphicsPath p = RoundedPath(rr, radius))
            {
                using (LinearGradientBrush b = new LinearGradientBrush(rr, top, bottom, LinearGradientMode.Vertical))
                {
                    g.FillPath(b, p);
                }
                // glossy white highlight on the upper half
                RectangleF sheen = new RectangleF(r.X + 2f, r.Y + 1.5f, Math.Max(0f, r.Width - 4f), Math.Max(2f, r.Height * 0.46f));
                using (GraphicsPath sp = RoundedPath(Rectangle.Round(sheen), Math.Max(1, radius - 2)))
                using (SolidBrush sb = new SolidBrush(Color.FromArgb(70, 255, 255, 255)))
                {
                    g.FillPath(sb, sp);
                }
                if (border.A > 0)
                {
                    using (Pen pen = new Pen(border, 1f))
                    {
                        g.DrawPath(pen, p);
                    }
                }
            }
        }

        // Four point sparkle glint.
        public static void DrawSparkle(Graphics g, float cx, float cy, float radius, Color color)
        {
            if (radius <= 0.5f) return;
            float inner = radius * 0.30f;
            PointF[] pts = new PointF[]
            {
                new PointF(cx, cy - radius),
                new PointF(cx + inner, cy - inner),
                new PointF(cx + radius, cy),
                new PointF(cx + inner, cy + inner),
                new PointF(cx, cy + radius),
                new PointF(cx - inner, cy + inner),
                new PointF(cx - radius, cy),
                new PointF(cx - inner, cy - inner)
            };
            using (SolidBrush b = new SolidBrush(color))
            {
                g.FillPolygon(b, pts);
            }
        }

        // Hello Kitty style bow: two oval loops + center knot + highlight.
        public static void DrawBow(Graphics g, float cx, float cy, float size, Color color)
        {
            if (size <= 1f) return;
            float w = size, h = size * 0.62f;
            using (SolidBrush b = new SolidBrush(color))
            using (SolidBrush hl = new SolidBrush(Color.FromArgb(120, 255, 255, 255)))
            using (Pen outline = new Pen(Darken(color, 0.22), Math.Max(1f, size * 0.07f)))
            {
                RectangleF left = new RectangleF(cx - w * 0.95f, cy - h * 0.55f, w * 0.88f, h);
                RectangleF right = new RectangleF(cx + w * 0.07f, cy - h * 0.55f, w * 0.88f, h);
                g.FillEllipse(b, left);
                g.FillEllipse(b, right);
                g.DrawEllipse(outline, left);
                g.DrawEllipse(outline, right);
                g.FillEllipse(hl, cx - w * 0.68f, cy - h * 0.32f, w * 0.30f, h * 0.30f);
                g.FillEllipse(hl, cx + w * 0.38f, cy - h * 0.32f, w * 0.30f, h * 0.30f);
                float k = size * 0.36f;
                g.FillEllipse(b, cx - k / 2f, cy - k / 2f, k, k);
                g.DrawEllipse(outline, cx - k / 2f, cy - k / 2f, k, k);
            }
        }

        // Simple kitty face watermark: white head, ears, whiskers, eyes, nose, bow.
        public static void DrawKitty(Graphics g, float cx, float cy, float size, int alpha)
        {
            if (size < 8f) return;
            float r = size * 0.5f;
            Color ink = Color.FromArgb(alpha, 86, 48, 70);
            Color white = Color.FromArgb(alpha, 255, 255, 255);
            Color pink = Color.FromArgb(Math.Min(255, alpha + 40), 255, 92, 158);
            using (SolidBrush wb = new SolidBrush(white))
            using (Pen op = new Pen(ink, Math.Max(1.2f, size * 0.035f)))
            {
                // ears
                PointF[] earL = new PointF[]
                {
                    new PointF(cx - r * 0.92f, cy - r * 0.44f),
                    new PointF(cx - r * 0.74f, cy - r * 1.12f),
                    new PointF(cx - r * 0.28f, cy - r * 0.78f)
                };
                PointF[] earR = new PointF[]
                {
                    new PointF(cx + r * 0.92f, cy - r * 0.44f),
                    new PointF(cx + r * 0.74f, cy - r * 1.12f),
                    new PointF(cx + r * 0.28f, cy - r * 0.78f)
                };
                g.FillPolygon(wb, earL);
                g.FillPolygon(wb, earR);
                g.DrawPolygon(op, earL);
                g.DrawPolygon(op, earR);
                // head
                RectangleF head = new RectangleF(cx - r, cy - r * 0.86f, size, size * 0.84f);
                g.FillEllipse(wb, head);
                g.DrawEllipse(op, head);
                // eyes + nose
                using (SolidBrush eb = new SolidBrush(ink))
                {
                    g.FillEllipse(eb, cx - r * 0.48f, cy - r * 0.16f, r * 0.20f, r * 0.26f);
                    g.FillEllipse(eb, cx + r * 0.28f, cy - r * 0.16f, r * 0.20f, r * 0.26f);
                    g.FillEllipse(eb, cx - r * 0.11f, cy + r * 0.14f, r * 0.22f, r * 0.14f);
                }
                // whiskers
                g.DrawLine(op, cx - r * 0.50f, cy + r * 0.10f, cx - r * 1.12f, cy + r * 0.02f);
                g.DrawLine(op, cx - r * 0.50f, cy + r * 0.24f, cx - r * 1.10f, cy + r * 0.34f);
                g.DrawLine(op, cx + r * 0.50f, cy + r * 0.10f, cx + r * 1.12f, cy + r * 0.02f);
                g.DrawLine(op, cx + r * 0.50f, cy + r * 0.24f, cx + r * 1.10f, cy + r * 0.34f);
            }
            // bow on the right ear
            DrawBow(g, cx + size * 0.34f, cy - size * 0.38f, size * 0.34f, pink);
        }
    }

    internal sealed class CardPanel : Panel
    {
        private readonly Color cardColor;
        private readonly Color borderColor;

        public CardPanel()
            : this(Ui.Card, Ui.Border)
        {
        }

        public CardPanel(Color card, Color border)
        {
            cardColor = card;
            borderColor = border;
            BackColor = card;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        protected override void OnResize(EventArgs eventargs)
        {
            base.OnResize(eventargs);
            if (Width > 0 && Height > 0)
            {
                using (GraphicsPath p = Ui.RoundedPath(new Rectangle(0, 0, Width, Height), 16))
                {
                    Region old = Region;
                    Region = new Region(p);
                    if (old != null) old.Dispose();
                }
                Invalidate();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(cardColor);
            Rectangle r = new Rectangle(0, 0, Width, Height);
            if (Width > 1 && Height > 1)
            {
                Color top = Ui.Blend(cardColor, Color.White, 0.75);
                Color bottom = Ui.Blend(cardColor, Ui.AccentSoft, 0.10);
                using (LinearGradientBrush grad = new LinearGradientBrush(r, top, bottom, LinearGradientMode.Vertical))
                {
                    g.FillRectangle(grad, r);
                }
            }
            // Top glossy band.
            if (Height > 8)
            {
                using (GraphicsPath gp = Ui.RoundedPath(new Rectangle(3, 2, Math.Max(1, Width - 6), Math.Min(22, Height / 3)), 10))
                using (SolidBrush sb = new SolidBrush(Color.FromArgb(90, 255, 255, 255)))
                {
                    g.FillPath(sb, gp);
                }
            }
            using (GraphicsPath p = Ui.RoundedPath(new Rectangle(0, 0, Width - 1, Height - 1), 15))
            using (Pen pen = new Pen(borderColor, 1.4f))
            {
                g.DrawPath(pen, p);
            }
            // Kawaii corner: little bow + sparkles on normal-height cards.
            if (Height >= 90 && Width >= 180)
            {
                Ui.DrawBow(g, Width - 26f, 21f, 13f, Color.FromArgb(210, 255, 92, 158));
                Ui.DrawSparkle(g, Width - 46f, 12f, 5f, Color.FromArgb(190, 255, 92, 158));
                Ui.DrawSparkle(g, Width - 16f, 36f, 3.5f, Color.FromArgb(160, 255, 149, 194));
                Ui.DrawSparkle(g, 10f, Height - 10f, 4f, Color.FromArgb(130, 255, 149, 194));
            }
        }
    }

    internal sealed class FlatButton : Button
    {
        private readonly Timer animTimer = new Timer();
        private Color backColor = Ui.Ghost;
        private Color hoverColor = Ui.GhostHover;
        private double hoverT;
        private double pressT;
        private double hoverTarget;
        private double pressTarget;

        public FlatButton()
        {
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            UseVisualStyleBackColor = false;
            Cursor = Cursors.Hand;
            TabStop = false;
            Font = new Font("Segoe UI", 8.75f, FontStyle.Bold);
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            animTimer.Interval = 15;
            animTimer.Tick += AnimTimer_Tick;
        }

        public void SetColors(Color back, Color fore, Color hover)
        {
            backColor = back;
            hoverColor = hover;
            ForeColor = fore;
            BackColor = back;
            Invalidate();
        }

        private void AnimTimer_Tick(object sender, EventArgs e)
        {
            bool moving = Step(ref hoverT, hoverTarget, 0.26, 0.02);
            moving |= Step(ref pressT, pressTarget, 0.34, 0.03);
            if (!moving) animTimer.Stop();
            Invalidate();
        }

        private static bool Step(ref double value, double target, double factor, double snap)
        {
            double diff = target - value;
            if (Math.Abs(diff) <= snap)
            {
                value = target;
                return false;
            }
            value += diff * factor;
            return true;
        }

        private void Kick()
        {
            if (!animTimer.Enabled) animTimer.Start();
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            hoverTarget = 1.0;
            Kick();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            hoverTarget = 0.0;
            pressTarget = 0.0;
            Kick();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            pressTarget = 1.0;
            Kick();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            pressTarget = 0.0;
            Kick();
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            if (!Enabled) { hoverTarget = 0.0; pressTarget = 0.0; }
            Kick();
            Invalidate();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            UpdateRegion();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            UpdateRegion();
        }

        private void UpdateRegion()
        {
            if (Width <= 0 || Height <= 0) return;
            using (GraphicsPath p = Ui.RoundedPath(new Rectangle(0, 0, Width, Height), 10))
            {
                Region old = Region;
                Region = new Region(p);
                if (old != null) old.Dispose();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(backColor);

            double hv = Ui.EaseOut(hoverT);
            double pv = Ui.EaseOut(pressT);
            Color fill = Ui.Blend(backColor, hoverColor, hv);
            if (!Enabled) fill = Ui.Blend(fill, Color.White, 0.45);

            Color top = Ui.Blend(fill, Color.White, 0.34);
            Color bottom = pv > 0.0 ? Ui.Darken(fill, pv * 0.10) : Ui.Darken(fill, 0.05);
            using (GraphicsPath p = Ui.RoundedPath(new Rectangle(0, 0, Width, Height), 10))
            {
                using (LinearGradientBrush b = new LinearGradientBrush(new Rectangle(0, 0, Math.Max(1, Width), Math.Max(1, Height)), top, bottom, LinearGradientMode.Vertical))
                {
                    g.FillPath(b, p);
                }
                // glossy top highlight pill
                if (Height > 8)
                {
                    Rectangle gl = new Rectangle(3, 2, Math.Max(1, Width - 6), Math.Max(2, Height / 2 - 2));
                    using (GraphicsPath gp = Ui.RoundedPath(gl, Math.Max(2, gl.Height / 2)))
                    using (SolidBrush sb = new SolidBrush(Color.FromArgb(85, 255, 255, 255)))
                    {
                        g.FillPath(sb, gp);
                    }
                }
                Color border = Ui.Blend(Ui.Darken(fill, 0.14), Color.White, 0.20 * hv);
                using (Pen pen = new Pen(border, 1f))
                {
                    g.DrawPath(pen, p);
                }
            }
            if (hv > 0.05 && Width > 22)
            {
                Ui.DrawSparkle(g, 10f, 8f, 3.2f + (float)hv * 1.6f, Ui.WithAlpha(Color.White, (int)(150 + 100 * hv)));
            }

            Color textColor = Enabled ? ForeColor : Ui.Blend(ForeColor, fill, 0.55);
            Rectangle tr = new Rectangle(4, 0, Math.Max(0, Width - 8), Height);
            TextRenderer.DrawText(g, Text, Font, tr, textColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                animTimer.Stop();
                animTimer.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    internal sealed class ToggleSwitch : Control
    {
        private readonly Timer animTimer = new Timer();
        private bool _checked;
        private double anim;
        private Color onColor = Ui.Accent;
        private Color offColor = Color.FromArgb(255, 216, 231);

        public event EventHandler CheckedChanged;

        public ToggleSwitch()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Ui.Card;
            Size = new Size(40, 20);
            Cursor = Cursors.Hand;
            TabStop = false;
            animTimer.Interval = 15;
            animTimer.Tick += AnimTimer_Tick;
        }

        public Color OnColor
        {
            get { return onColor; }
            set { onColor = value; Invalidate(); }
        }

        public bool Checked
        {
            get { return _checked; }
            set
            {
                if (_checked == value) return;
                _checked = value;
                if (IsHandleCreated)
                {
                    if (!animTimer.Enabled) animTimer.Start();
                }
                else
                {
                    anim = _checked ? 1.0 : 0.0;
                }
                Invalidate();
                EventHandler h = CheckedChanged;
                if (h != null) h(this, EventArgs.Empty);
            }
        }

        private void AnimTimer_Tick(object sender, EventArgs e)
        {
            double target = _checked ? 1.0 : 0.0;
            double diff = target - anim;
            if (Math.Abs(diff) <= 0.015)
            {
                anim = target;
                animTimer.Stop();
            }
            else
            {
                anim += diff * 0.24;
            }
            Invalidate();
        }

        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            Checked = !Checked;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);

            int h = Math.Min(18, Height - 2);
            int w = Width - 2;
            int ty = (Height - h) / 2;
            double t = Ui.EaseInOut(anim);

            Color track = Ui.Blend(offColor, onColor, t);
            Rectangle trackR = new Rectangle(1, ty, w, h);
            using (GraphicsPath p = Ui.RoundedPath(trackR, h / 2))
            {
                using (LinearGradientBrush b = new LinearGradientBrush(trackR, Ui.Lighten(track, 0.30), Ui.Darken(track, 0.06), LinearGradientMode.Vertical))
                {
                    g.FillPath(b, p);
                }
                using (Pen pen = new Pen(Ui.Blend(Color.FromArgb(255, 178, 210), onColor, t), 1f))
                {
                    g.DrawPath(pen, p);
                }
            }

            int d = h - 4;
            double x = 3.0 + t * (Width - d - 6.0);
            int kx = (int)Math.Round(x);
            int ky = (Height - d) / 2;
            using (SolidBrush kb = new SolidBrush(Color.White))
            {
                g.FillEllipse(kb, kx, ky, d, d);
            }
            using (Pen ring = new Pen(Ui.Blend(Color.FromArgb(255, 178, 210), onColor, t), 1.2f))
            {
                g.DrawEllipse(ring, kx, ky, d, d);
            }
            using (SolidBrush sheen = new SolidBrush(Color.FromArgb(210, 255, 200, 226)))
            {
                g.FillEllipse(sheen, kx + 2, ky + 1.5f, d * 0.42f, d * 0.34f);
            }
            if (t > 0.5)
            {
                Ui.DrawSparkle(g, kx + d - 2f, ky + 2f, 3.0f, Color.FromArgb((int)(220 * t), 255, 255, 255));
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                animTimer.Stop();
                animTimer.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    internal sealed class StatusPill : Control
    {
        private static readonly Color ActiveFill = Color.FromArgb(255, 92, 158);
        private static readonly Color ActiveBorder = Color.FromArgb(232, 58, 128);
        private static readonly Color ActiveFg = Color.FromArgb(255, 255, 255);
        private static readonly Color IdleFill = Color.FromArgb(255, 233, 205);
        private static readonly Color IdleBorder = Color.FromArgb(255, 186, 120);
        private static readonly Color IdleFg = Color.FromArgb(176, 96, 36);

        private readonly Timer animTimer = new Timer();
        private readonly Font pillFont = new Font("Segoe UI", 8.25f, FontStyle.Bold);
        private bool _active = true;
        private double anim = 1.0;
        private double pulse;

        public StatusPill()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Ui.Bg;
            Size = new Size(110, 32);
            animTimer.Interval = 33;
            animTimer.Tick += AnimTimer_Tick;
            animTimer.Start();
        }

        public bool Active
        {
            get { return _active; }
            set
            {
                if (_active == value) return;
                _active = value;
                if (IsHandleCreated && !animTimer.Enabled) animTimer.Start();
                if (!IsHandleCreated) anim = _active ? 1.0 : 0.0;
                Invalidate();
            }
        }

        private void AnimTimer_Tick(object sender, EventArgs e)
        {
            double target = _active ? 1.0 : 0.0;
            double diff = target - anim;
            if (Math.Abs(diff) <= 0.015) anim = target;
            else anim += diff * 0.22;
            if (_active)
            {
                pulse += 0.16;
                if (pulse > Math.PI * 2.0) pulse -= Math.PI * 2.0;
            }
            else
            {
                pulse = 0.0;
            }
            if (!_active && Math.Abs(target - anim) <= 0.015)
            {
                anim = target;
                animTimer.Stop();
            }
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            g.Clear(BackColor);

            double t = Ui.EaseInOut(anim);
            Color fill = Ui.Blend(IdleFill, ActiveFill, t);
            Color border = Ui.Blend(IdleBorder, ActiveBorder, t);
            Color fg = Ui.Blend(IdleFg, ActiveFg, t);

            Ui.FillGloss(g, new RectangleF(0f, 0f, Width - 1f, Height - 1f), (Height - 1) / 2,
                Ui.Lighten(fill, 0.30), fill, border);

            int cy = Height / 2;
            if (_active)
            {
                int glowAlpha = (int)(45 + 45 * (0.5 + 0.5 * Math.Sin(pulse)));
                using (SolidBrush glow = new SolidBrush(Ui.WithAlpha(Color.White, glowAlpha)))
                {
                    g.FillEllipse(glow, 8, cy - 8, 16, 16);
                }
            }
            using (SolidBrush db = new SolidBrush(fg))
            {
                g.FillEllipse(db, 12, cy - 3, 7, 7);
            }
            using (SolidBrush tb = new SolidBrush(fg))
            {
                string label = Lang.T(_active ? "ACTIF" : "EN PAUSE");
                SizeF sz = g.MeasureString(label, pillFont);
                g.DrawString(label, pillFont, tb, 25f, (Height - sz.Height) / 2f);
            }
            // tiny glint riding the pulse while active
            if (t > 0.4)
            {
                float sx = Width - 13f;
                float sy = (float)(9.0 + 2.0 * Math.Sin(pulse));
                Ui.DrawSparkle(g, sx, sy, (float)(3.2 + 1.2 * Math.Sin(pulse)), Ui.WithAlpha(Color.White, (int)(150 + 90 * t)));
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                animTimer.Stop();
                animTimer.Dispose();
                pillFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    internal sealed class SliderRow : Control
    {
        private const int Pad = 6;
        private const int TrackY = 30;

        private readonly Timer animTimer = new Timer();
        private double _value;
        private double targetT;
        private double displayT;
        private double hoverT;
        private double hoverTarget;
        private bool dragging;

        public double Minimum = 0;
        public double Maximum = 100;
        public double Step = 1;
        public string Format = "0";
        public string Suffix = "";
        public Color LabelColor = Ui.Text;
        public Color ValueColor = Ui.Accent;
        public Color TrackColor = Color.FromArgb(255, 214, 230);
        public Color FillColor = Ui.Accent;

        public event EventHandler ValueChanged;

        public SliderRow()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Ui.Card;
            Font = new Font("Segoe UI", 9f);
            Cursor = Cursors.Hand;
            Height = 46;
            TabStop = false;
            animTimer.Interval = 15;
            animTimer.Tick += AnimTimer_Tick;
        }

        public double Value
        {
            get { return _value; }
            set
            {
                double v = Snap(value);
                if (Math.Abs(v - _value) < 1e-9) return;
                _value = v;
                targetT = Fraction(_value);
                if (!IsHandleCreated) displayT = targetT;
                else if (!animTimer.Enabled) animTimer.Start();
                Invalidate();
                EventHandler h = ValueChanged;
                if (h != null) h(this, EventArgs.Empty);
            }
        }

        private double Fraction(double v)
        {
            double t = (Maximum > Minimum) ? (v - Minimum) / (Maximum - Minimum) : 0;
            if (t < 0) t = 0;
            if (t > 1) t = 1;
            return t;
        }

        private double Snap(double v)
        {
            if (v < Minimum) v = Minimum;
            if (v > Maximum) v = Maximum;
            if (Step > 0) v = Minimum + Math.Round((v - Minimum) / Step) * Step;
            if (v < Minimum) v = Minimum;
            if (v > Maximum) v = Maximum;
            return v;
        }

        private void AnimTimer_Tick(object sender, EventArgs e)
        {
            bool moving = false;
            double diff = targetT - displayT;
            if (Math.Abs(diff) > 0.002)
            {
                displayT += diff * 0.26;
                moving = true;
            }
            else
            {
                displayT = targetT;
            }
            double hd = hoverTarget - hoverT;
            if (Math.Abs(hd) > 0.02)
            {
                hoverT += hd * 0.28;
                moving = true;
            }
            else
            {
                hoverT = hoverTarget;
            }
            if (!moving) animTimer.Stop();
            Invalidate();
        }

        private void Kick()
        {
            if (IsHandleCreated && !animTimer.Enabled) animTimer.Start();
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            hoverTarget = 1.0;
            Kick();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            hoverTarget = 0.0;
            Kick();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            g.Clear(BackColor);

            using (SolidBrush lb = new SolidBrush(LabelColor))
            {
                g.DrawString(Text, Font, lb, 0f, 0f);
            }
            string vs = _value.ToString(Format, CultureInfo.InvariantCulture) + Suffix;
            using (SolidBrush vb = new SolidBrush(ValueColor))
            {
                SizeF sz = g.MeasureString(vs, Font, new PointF(0, 0), StringFormat.GenericTypographic);
                g.DrawString(vs, Font, vb, Width - sz.Width - 2f, 0f, StringFormat.GenericTypographic);
            }

            double t = Ui.EaseOut(displayT);
            double hv = Ui.EaseInOut(hoverT);
            int x0 = Pad;
            int x1 = Width - Pad;
            int cy = TrackY;

            Rectangle trackR = new Rectangle(x0, cy - 3, x1 - x0, 6);
            using (GraphicsPath tp = Ui.RoundedPath(trackR, 3))
            {
                Color tc = Ui.Blend(TrackColor, Color.FromArgb(255, 198, 222), hv);
                using (LinearGradientBrush tb = new LinearGradientBrush(trackR, Ui.Darken(tc, 0.05), Ui.Lighten(tc, 0.40), LinearGradientMode.Vertical))
                {
                    g.FillPath(tb, tp);
                }
                using (Pen edge = new Pen(Color.FromArgb(255, 190, 216), 1f))
                {
                    g.DrawPath(edge, tp);
                }
            }
            int tx = x0 + (int)Math.Round(t * (x1 - x0));
            if (tx > x0 + 2)
            {
                Rectangle fr = new Rectangle(x0, cy - 3, tx - x0, 6);
                using (GraphicsPath fp = Ui.RoundedPath(fr, 3))
                using (LinearGradientBrush fb = new LinearGradientBrush(fr, Ui.Lighten(FillColor, 0.35), FillColor, LinearGradientMode.Vertical))
                {
                    g.FillPath(fb, fp);
                }
                // moving shine on the filled part
                using (SolidBrush shine = new SolidBrush(Color.FromArgb(110, 255, 255, 255)))
                {
                    g.FillEllipse(shine, fr.X + 2, fr.Y + 1, Math.Max(2, fr.Width - 4), 2);
                }
            }

            double d = 13.0 + 2.0 * hv;
            double r = d / 2.0;
            using (SolidBrush halo = new SolidBrush(Ui.WithAlpha(FillColor, (int)(60 * hv))))
            {
                if (hv > 0.01) g.FillEllipse(halo, (float)(tx - r - 5), (float)(cy - r - 5), (float)(d + 10), (float)(d + 10));
            }
            using (Pen shadow = new Pen(Color.FromArgb(70, 255, 120, 175), 1.5f))
            {
                g.DrawEllipse(shadow, (float)(tx - r), (float)(cy - r + 0.8), (float)d, (float)d);
            }
            using (SolidBrush thumb = new SolidBrush(Color.White))
            {
                g.FillEllipse(thumb, (float)(tx - r), (float)(cy - r), (float)d, (float)d);
            }
            using (SolidBrush ring = new SolidBrush(FillColor))
            {
                double rd = 6.0 + hv;
                g.FillEllipse(ring, (float)(tx - rd / 2.0), (float)(cy - rd / 2.0), (float)rd, (float)rd);
            }
            using (SolidBrush dot = new SolidBrush(Color.FromArgb(190, 255, 255, 255)))
            {
                g.FillEllipse(dot, (float)(tx - 1.5f), (float)(cy - 1.5f), 3f, 3f);
            }
            using (Pen edge = new Pen(Ui.Blend(Color.FromArgb(255, 176, 210), FillColor, hv), 1.2f))
            {
                g.DrawEllipse(edge, (float)(tx - r), (float)(cy - r), (float)d, (float)d);
            }
            if (hv > 0.05)
            {
                Ui.DrawSparkle(g, (float)(tx + r + 1), (float)(cy - r), 2.6f + (float)hv * 1.4f, Ui.WithAlpha(Color.White, (int)(120 + 120 * hv)));
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left)
            {
                dragging = true;
                hoverTarget = 1.0;
                Capture = true;
                SetFromX(e.X);
                Kick();
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (dragging) SetFromX(e.X);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (dragging)
            {
                dragging = false;
                Capture = false;
            }
        }

        private void SetFromX(int x)
        {
            double span = Math.Max(1, Width - 2 * Pad);
            double t = (x - Pad) / span;
            if (t < 0) t = 0;
            if (t > 1) t = 1;
            Value = Minimum + t * (Maximum - Minimum);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                animTimer.Stop();
                animTimer.Dispose();
                if (Font != null) Font.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    // Hello Kitty category bar: glossy pink pill with a bow and sparkles.
    internal sealed class TabBar : Control
    {
        private readonly Timer animTimer = new Timer();
        private string[] labels = new string[0];
        private int selectedIndex;
        private int hoverIndex = -1;
        private double pillPos;
        private double pillTarget;
        private bool initialized;

        public event EventHandler SelectedIndexChanged;

        public TabBar()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Ui.Card;
            Cursor = Cursors.Hand;
            TabStop = false;
            Font = new Font("Segoe UI", 8.25f, FontStyle.Bold);
            animTimer.Interval = 15;
            animTimer.Tick += AnimTimer_Tick;
        }

        public string[] Labels
        {
            get { return labels; }
            set
            {
                labels = value ?? new string[0];
                if (selectedIndex >= labels.Length) selectedIndex = Math.Max(0, labels.Length - 1);
                pillPos = selectedIndex;
                pillTarget = selectedIndex;
                initialized = true;
                Invalidate();
            }
        }

        public int SelectedIndex
        {
            get { return selectedIndex; }
            set
            {
                if (labels.Length == 0) return;
                if (value < 0) value = 0;
                if (value >= labels.Length) value = labels.Length - 1;
                if (value == selectedIndex) return;
                selectedIndex = value;
                pillTarget = value;
                if (!initialized) pillPos = value;
                if (IsHandleCreated && !animTimer.Enabled) animTimer.Start();
                Invalidate();
                EventHandler h = SelectedIndexChanged;
                if (h != null) h(this, EventArgs.Empty);
            }
        }

        public void SnapPill()
        {
            pillTarget = selectedIndex;
            pillPos = selectedIndex;
            if (animTimer.Enabled) animTimer.Stop();
            Invalidate();
        }

        private void AnimTimer_Tick(object sender, EventArgs e)
        {
            double diff = pillTarget - pillPos;
            if (Math.Abs(diff) < 0.002)
            {
                pillPos = pillTarget;
                animTimer.Stop();
            }
            else
            {
                pillPos += diff * 0.30;
            }
            Invalidate();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            UpdateRegion();
            Invalidate();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            UpdateRegion();
        }

        private void UpdateRegion()
        {
            if (Width <= 0 || Height <= 0) return;
            using (GraphicsPath p = Ui.RoundedPath(new Rectangle(0, 0, Width, Height), 12))
            {
                Region old = Region;
                Region = new Region(p);
                if (old != null) old.Dispose();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            g.Clear(Ui.Card);
            Rectangle full = new Rectangle(0, 0, Math.Max(1, Width), Math.Max(1, Height));
            using (LinearGradientBrush bg = new LinearGradientBrush(full, Color.White, Color.FromArgb(255, 236, 245), LinearGradientMode.Vertical))
            {
                g.FillRectangle(bg, full);
            }
            using (GraphicsPath outline = Ui.RoundedPath(new Rectangle(0, 0, Width - 1, Height - 1), 12))
            using (Pen pen = new Pen(Ui.Border, 1.2f))
            {
                g.DrawPath(pen, outline);
            }
            int n = labels.Length;
            if (n == 0) return;
            float slot = Width / (float)n;

            // Animated glossy pink pill behind the active tab.
            float px = (float)(pillPos * slot) + 4f;
            RectangleF pill = new RectangleF(px, 4f, slot - 8f, Height - 8f);
            Ui.FillGloss(g, pill, (pill.Height >= 20f ? 10 : 8), Ui.Lighten(Ui.Accent, 0.35), Ui.Accent, Ui.Darken(Ui.Accent, 0.14));
            Ui.DrawBow(g, px + 15f, 4f + (Height - 8f) / 2f, 10f, Color.White);
            Ui.DrawSparkle(g, px + slot - 20f, 11f, 3.4f, Color.FromArgb(230, 255, 255, 255));

            for (int i = 0; i < n; i++)
            {
                float x = i * slot;
                RectangleF tr = new RectangleF(x, 0f, slot, Height);
                bool sel = i == selectedIndex;
                bool hov = i == hoverIndex;
                Color col = sel ? Color.White : (hov ? Ui.Accent : Ui.Text);
                using (SolidBrush tb = new SolidBrush(col))
                using (StringFormat sf = new StringFormat())
                {
                    sf.Alignment = StringAlignment.Center;
                    sf.LineAlignment = StringAlignment.Center;
                    sf.FormatFlags = StringFormatFlags.NoWrap;
                    g.DrawString(labels[i], Font, tb, tr, sf);
                }
            }
        }

        private int HitIndex(int x)
        {
            int n = labels.Length;
            if (n == 0 || Width <= 0) return -1;
            int idx = (int)(x / (Width / (float)n));
            if (idx < 0) idx = 0;
            if (idx >= n) idx = n - 1;
            return idx;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int idx = HitIndex(e.X);
            if (idx != hoverIndex)
            {
                hoverIndex = idx;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (hoverIndex != -1)
            {
                hoverIndex = -1;
                Invalidate();
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            int idx = HitIndex(e.X);
            if (idx >= 0 && idx != selectedIndex) SelectedIndex = idx;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                animTimer.Stop();
                animTimer.Dispose();
                if (Font != null) Font.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
