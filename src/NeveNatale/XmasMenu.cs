namespace NeveNatale
{
    // ------------------------------------------------------------------ menu in stile natalizio
    class XmasColors : ProfessionalColorTable
    {
        static readonly Color Bg = Color.FromArgb(20, 56, 34), Margin = Color.FromArgb(14, 42, 25),
                              Sel = Color.FromArgb(168, 28, 40), Gold = Color.FromArgb(212, 175, 55);
        public override Color ToolStripDropDownBackground { get { return Bg; } }
        public override Color ImageMarginGradientBegin { get { return Margin; } }
        public override Color ImageMarginGradientMiddle { get { return Margin; } }
        public override Color ImageMarginGradientEnd { get { return Margin; } }
        public override Color MenuBorder { get { return Gold; } }
        public override Color MenuItemBorder { get { return Gold; } }
        public override Color MenuItemSelected { get { return Sel; } }
        public override Color MenuItemSelectedGradientBegin { get { return Sel; } }
        public override Color MenuItemSelectedGradientEnd { get { return Sel; } }
        public override Color MenuItemPressedGradientBegin { get { return Sel; } }
        public override Color MenuItemPressedGradientEnd { get { return Sel; } }
        public override Color SeparatorDark { get { return Color.FromArgb(150, Gold); } }
        public override Color SeparatorLight { get { return Bg; } }
        public override Color CheckBackground { get { return Sel; } }
        public override Color CheckSelectedBackground { get { return Sel; } }
        public override Color CheckPressedBackground { get { return Sel; } }
    }

    class XmasRenderer : ToolStripProfessionalRenderer
    {
        public XmasRenderer() : base(new XmasColors()) { RoundedEdges = false; }
        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            if ((e.Item.Tag as string) == "header") e.TextColor = Color.FromArgb(245, 205, 95);
            else e.TextColor = e.Item.Selected ? Color.White : Color.FromArgb(245, 240, 225);
            base.OnRenderItemText(e);
        }
        protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
        {
            e.ArrowColor = Color.FromArgb(245, 205, 95);
            base.OnRenderArrow(e);
        }
        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
        {
            var r = e.ImageRectangle;
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var b = new SolidBrush(Color.FromArgb(168, 28, 40))) g.FillEllipse(b, r.Left + 1, r.Top + 1, r.Width - 2, r.Height - 2);
            using (var p = new Pen(Color.White, Math.Max(1.6f, r.Width / 9f)))
            {
                p.StartCap = p.EndCap = LineCap.Round;
                g.DrawLines(p, new[] {
                    new PointF(r.Left + r.Width * 0.27f, r.Top + r.Height * 0.52f),
                    new PointF(r.Left + r.Width * 0.44f, r.Top + r.Height * 0.70f),
                    new PointF(r.Left + r.Width * 0.75f, r.Top + r.Height * 0.32f) });
            }
        }
    }
}
