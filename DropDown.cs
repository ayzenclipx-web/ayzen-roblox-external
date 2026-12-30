using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace RobloxExternalAimbot
{
    internal sealed class DarkMenuColorTable : ProfessionalColorTable
    {
        private static readonly Color Back = Color.FromArgb(255, 248, 252);
        private static readonly Color Sel = Color.FromArgb(255, 205, 226);
        private static readonly Color Border = Color.FromArgb(255, 170, 205);

        public override Color ToolStripDropDownBackground { get { return Back; } }
        public override Color ImageMarginGradientBegin { get { return Back; } }
        public override Color ImageMarginGradientMiddle { get { return Back; } }
        public override Color ImageMarginGradientEnd { get { return Back; } }
        public override Color MenuBorder { get { return Border; } }
        public override Color MenuItemBorder { get { return Sel; } }
        public override Color MenuItemSelected { get { return Sel; } }
        public override Color MenuItemSelectedGradientBegin { get { return Sel; } }
        public override Color MenuItemSelectedGradientEnd { get { return Sel; } }
    }

    internal sealed class DarkMenuRenderer : ToolStripProfessionalRenderer
    {
        public DarkMenuRenderer() : base(new DarkMenuColorTable()) { }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = Color.FromArgb(86, 48, 70);
            base.OnRenderItemText(e);
        }
    }

    internal sealed class FlatDropDown : Control
    {
        private static readonly Color InputBack = Color.FromArgb(255, 255, 255);
        private static readonly Color TextColor = Color.FromArgb(86, 48, 70);
        private static readonly Color MutedColor = Color.FromArgb(184, 124, 152);
        private static readonly Color Accent = Color.FromArgb(255, 92, 158);
        private static readonly Color BorderColor = Color.FromArgb(255, 196, 219);

        private readonly List<string> items = new List<string>();
        private readonly ContextMenuStrip menu = new ContextMenuStrip();
        private readonly Timer animTimer = new Timer();
        private int selectedIndex = -1;
        private double hoverT;
        private double hoverTarget;

        public event EventHandler SelectedIndexChanged;

        public FlatDropDown()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Color.FromArgb(255, 250, 252);
            Font = new Font("Segoe UI", 9f);
            Cursor = Cursors.Hand;
            TabStop = false;
            menu.Renderer = new DarkMenuRenderer();
            menu.ShowCheckMargin = false;
            menu.ShowImageMargin = false;
            menu.Padding = new Padding(4);
            animTimer.Interval = 15;
            animTimer.Tick += AnimTimer_Tick;
        }

        private void AnimTimer_Tick(object sender, EventArgs e)
        {
            double diff = hoverTarget - hoverT;
            if (Math.Abs(diff) <= 0.02)
            {
                hoverT = hoverTarget;
                animTimer.Stop();
            }
            else
            {
                hoverT += diff * 0.26;
            }
            Invalidate();
        }

        public int ItemCount { get { return items.Count; } }

        public int SelectedIndex
        {
            get { return selectedIndex; }
            set
            {
                int v = value;
                if (v < -1) v = -1;
                if (v >= items.Count) v = items.Count - 1;
                if (selectedIndex == v) return;
                selectedIndex = v;
                Invalidate();
                EventHandler h = SelectedIndexChanged;
                if (h != null) h(this, EventArgs.Empty);
            }
        }

        public void AddItem(string text)
        {
            items.Add(text);
            Invalidate();
        }

        public string GetItem(int index)
        {
            if (index < 0 || index >= items.Count) return "";
            return items[index];
        }

        public void SetItem(int index, string text)
        {
            if (index < 0 || index >= items.Count) return;
            if (items[index] == text) return;
            items[index] = text;
            Invalidate();
        }

        public void ClearItems()
        {
            items.Clear();
            selectedIndex = -1;
            Invalidate();
        }

        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            menu.Items.Clear();
            menu.Font = Font;
            menu.MinimumSize = new Size(Width, 0);
            for (int i = 0; i < items.Count; i++)
            {
                int idx = i;
                ToolStripMenuItem mi = new ToolStripMenuItem(items[i]);
                mi.ForeColor = TextColor;
                mi.Font = Font;
                mi.Padding = new Padding(6, 5, 6, 5);
                mi.Click += delegate { SelectedIndex = idx; };
                menu.Items.Add(mi);
            }
            menu.Show(this, new Point(0, Height + 2));
            Streamproof.ApplyIfEnabled(menu.Handle);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            g.Clear(BackColor);

            double hv = Ui.EaseOut(hoverT);
            Color fill = Ui.Blend(InputBack, Ui.Lighten(InputBack, 0.04), hv);
            Color border = Ui.Blend(BorderColor, Accent, hv);
            using (GraphicsPath p = Ui.RoundedPath(new Rectangle(0, 0, Width - 1, Height - 1), 8))
            {
                using (SolidBrush b = new SolidBrush(fill)) g.FillPath(b, p);
                using (Pen pen = new Pen(border, 1.25f)) g.DrawPath(pen, p);
            }

            string text = (selectedIndex >= 0 && selectedIndex < items.Count) ? items[selectedIndex] : "";
            Rectangle tr = new Rectangle(12, 0, Width - 38, Height);
            TextRenderer.DrawText(g, text, Font, tr, TextColor,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);

            int ax = Width - 21;
            int ay = Height / 2 - 2;
            using (Pen pen = new Pen(Ui.Blend(MutedColor, Accent, hv), 1.6f))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                g.DrawLines(pen, new Point[]
                {
                    new Point(ax, ay), new Point(ax + 4, ay + 4), new Point(ax + 8, ay)
                });
            }
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            hoverTarget = 1.0;
            if (IsHandleCreated && !animTimer.Enabled) animTimer.Start();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            hoverTarget = 0.0;
            if (IsHandleCreated && !animTimer.Enabled) animTimer.Start();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                animTimer.Stop();
                animTimer.Dispose();
                menu.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
