namespace NeveNatale
{
    partial class SnowApp
    {
        // ---------------------------------------------------- pupazzo di neve
        void UpdateSnowman(Surface g, float dt)
        {
            if (!cfg.Snowman || !cfg.OnGround) { g.SnowmanP = Math.Max(0, g.SnowmanP - dt / 4f); return; }
            float avg = g.Average() / g.Cap;
            if (avg > 0.55f)
            {
                if (g.SnowmanP <= 0) g.SnowmanX = g.Left + (g.Right - g.Left) * Rand(0.62f, 0.9f);
                g.SnowmanP = Math.Min(1, g.SnowmanP + dt / 14f);
            }
            else if (avg < 0.2f) g.SnowmanP = Math.Max(0, g.SnowmanP - dt / 30f);
        }

        // ---------------------------------------------------- Babbo Natale
        static bool IsChristmasTime()
        {
            var d = DateTime.Today;
            return d.Month == 12 && (d.Day == 24 || d.Day == 25);
        }

        void ScheduleSanta() { nextSanta = time + (IsChristmasTime() ? Rand(60, 120) : Rand(150, 330)); }

        void StartSanta()
        {
            if (santa != null) return;
            EnsureBanner();
            var pb = Screen.PrimaryScreen.Bounds;
            santa = new SantaRun();
            santa.X = virt.Left - 260 * S;
            santa.BaseY = pb.Top + pb.Height * Rand(0.10f, 0.22f);
            santa.Y = santa.BaseY;
            santa.Speed = Rand(210, 260) * S;
            int n = 1 + rnd.Next(3);
            for (int i = 0; i < n; i++) santa.Drops.Add(Rand(virt.Left + virt.Width * 0.1f, virt.Right - virt.Width * 0.1f));
            santa.Drops.Sort();
        }

        void UpdateSanta(float dt)
        {
            if (santa == null)
            {
                if (cfg.Santa && time >= nextSanta) StartSanta();
                return;
            }
            santa.T += dt;
            santa.X += santa.Speed * dt;
            santa.Y = santa.BaseY + (float)Math.Sin(santa.T * 1.5) * 20 * S;

            sparkAcc += dt * 50;
            while (sparkAcc >= 1 && sparkles.Count < 500)
            {
                sparkAcc -= 1;
                sparkles.Add(new Sparkle {
                    X = santa.X + Rand(-8, 6) * S, Y = santa.Y + Rand(-28, 2) * S,
                    VX = Rand(-50, -10) * S, VY = Rand(5, 40) * S,
                    Max = Rand(1.0f, 2.2f), Col = rnd.Next(3) == 0 ? 1 : 0, Sz = rnd.Next(4) == 0 ? 1 : 0 });
            }
            while (santa.Drops.Count > 0 && santa.X >= santa.Drops[0])
            {
                santa.Drops.RemoveAt(0);
                flakes.Add(new Flake { Kind = 2, Sprite = rnd.Next(Art.Gifts.Length),
                    X = santa.X + 12 * S, Y = santa.Y - 40 * S, VX = santa.Speed * 0.35f, VY = -30 * S });
            }
            float bw = banner != null ? banner.Width : 0;
            if (santa.X - bw - 120 * S > virt.Right) { santa = null; ScheduleSanta(); }
        }

        void EnsureBanner()
        {
            if (banner != null && bannerText == cfg.Banner) return;
            if (banner != null) banner.Dispose();
            bannerText = cfg.Banner;
            using (var font = new Font("Georgia", 19 * S, FontStyle.Bold | FontStyle.Italic, GraphicsUnit.Pixel))
            {
                SizeF sz;
                using (var tmp = new Bitmap(1, 1))
                using (var tg = Graphics.FromImage(tmp)) sz = tg.MeasureString(bannerText, font);
                int w = (int)(sz.Width + 56 * S), h = (int)(sz.Height + 14 * S);
                banner = new Bitmap(w, h, PixelFormat.Format32bppPArgb);
                using (var g = Graphics.FromImage(banner))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                    var rect = new RectangleF(2, 2, w - 4, h - 4);
                    using (var br = new LinearGradientBrush(rect, Color.FromArgb(205, 32, 42), Color.FromArgb(135, 14, 24), 90f)) g.FillRectangle(br, rect);
                    using (var p = new Pen(Color.FromArgb(230, 190, 70), 2 * S)) g.DrawRectangle(p, rect.X + S, rect.Y + S, rect.Width - 2 * S, rect.Height - 2 * S);
                    using (var p = new Pen(Color.White, 1.6f * S))
                    {
                        p.StartCap = p.EndCap = LineCap.Round;
                        Art.DrawCrystal(g, p, 15 * S, h / 2f, 7 * S, 90, 0);
                        Art.DrawCrystal(g, p, w - 15 * S, h / 2f, 7 * S, 90, 0);
                    }
                    var fmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                    using (var b = new SolidBrush(Color.FromArgb(150, 60, 0, 0))) g.DrawString(bannerText, font, b, new RectangleF(1.5f * S, 1.5f * S, w, h), fmt);
                    using (var b = new SolidBrush(Color.FromArgb(255, 222, 120))) g.DrawString(bannerText, font, b, new RectangleF(0, 0, w, h), fmt);
                }
            }
        }
    }
}
