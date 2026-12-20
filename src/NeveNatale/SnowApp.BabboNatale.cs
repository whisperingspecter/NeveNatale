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
        void ScheduleSanta() { nextSanta = time + (Calendario.VigiliaONatale(DateTime.Today) ? Rand(60, 120) : Rand(150, 330)); }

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
                flakes.Add(new Flake { Kind = FlakeKind.Gift, GiftIdx = rnd.Next(Art.Gifts.Length),
                    X = santa.X + 12 * S, Y = santa.Y - 40 * S, VX = santa.Speed * 0.35f, VY = -30 * S });
            }
            float bw = banner != null ? banner.Width : 0;
            if (santa.X - bw - 120 * S > virt.Right) { santa = null; ScheduleSanta(); }
        }

        // lo striscione si ridisegna solo quando cambia il testo
        void EnsureBanner()
        {
            if (banner != null && bannerText == cfg.Banner) return;
            if (banner != null) banner.Dispose();
            bannerText = cfg.Banner;
            banner = SantaPainter.MakeBanner(bannerText, S);
        }
    }
}
