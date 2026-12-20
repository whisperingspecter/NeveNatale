namespace NeveNatale
{
    partial class SnowApp
    {
        // ---------------------------------------------------- disegno di un fotogramma, dal fondo al primo piano
        void Render()
        {
            var g = canvas.G;
            g.Clear(Color.Transparent);

            if (cfg.OnWindows)
                foreach (var s in surfList) { SnowPainter.Pile(g, s, S, time); SnowPainter.Gifts(g, s, S); }
            if (cfg.OnGround)
                foreach (var s in grounds) { SnowPainter.Pile(g, s, S, time); SnowPainter.Snowman(g, s, S, time); SnowPainter.Gifts(g, s, S); }

            Surface active;
            if (cfg.Lights && surfs.TryGetValue(fgHwnd, out active)) LightsPainter.Draw(g, active, S, time, musicLevel, beatFlash);

            foreach (var f in flakes) DrawCentered(g, f.Sprite(), f.X, f.Y);
            foreach (var p in sparkles) DrawCentered(g, Art.Spark[p.Col, p.Sz, Math.Min(3, (int)(p.Life / p.Max * 4))], p.X, p.Y);

            if (santa != null)
            {
                if (banner != null) SantaPainter.Banner(g, banner, santa, S);
                SantaPainter.Draw(g, santa, S);
            }
            canvas.Present(overlay.Handle);
        }

        static void DrawCentered(Graphics g, Bitmap b, float x, float y)
        {
            g.DrawImage(b, new Rectangle((int)x - b.Width / 2, (int)y - b.Height / 2, b.Width, b.Height));
        }
    }
}
