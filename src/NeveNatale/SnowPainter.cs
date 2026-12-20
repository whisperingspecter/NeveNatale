namespace NeveNatale
{
    // profilo di un cumulo lungo un tratto visibile del bordo: linea alta (morbida, con piccoli grumi) e linea bassa,
    // che segue il bordo (anche la curva degli angoli) e sporge un poco oltre lo spigolo, come un cornicione
    class PileProfile
    {
        public const float MaxDrape = 2.6f;
        public PointF[] Top, Bottom;
        public int FirstCell;
        public float MaxHeight;
        public int Cells { get { return Top.Length - 2; } }

        // null se nel tratto c'è troppo poca neve per disegnarla
        public static PileProfile From(Surface s, int left, int right, float S)
        {
            int i0 = s.Cell(left), i1 = s.Cell(right - 1);
            if (i1 <= i0) return null;
            float max = 0;
            for (int i = i0; i <= i1; i++) if (s.H[i] > max) max = s.H[i];
            if (max < 0.6f) return null;
            float xa = Math.Max(left, s.Left), xb = Math.Min(right, s.Right);
            if (xb - xa < 2) return null;

            int n = i1 - i0 + 1;
            var top = new PointF[n + 2];
            var bot = new PointF[n + 2];
            top[0] = bot[0] = new PointF(xa, s.BaseAt(xa));
            for (int k = 0; k < n; k++)
            {
                int i = i0 + k;
                float x = s.Left + i * Surface.CELL + Surface.CELL * 0.5f;
                if (x < xa) x = xa; else if (x > xb) x = xb;
                float h = s.H[i], b = s.BaseAt(x);
                float lump = h > 1 ? s.Lump[i] * Math.Min(h * 0.12f, 0.9f * S) : 0;
                top[k + 1] = new PointF(x, b - h - lump);
                float drape = Math.Min(h * 0.22f, MaxDrape * S) * (0.8f + 0.2f * s.Lump[i]);
                bot[k + 1] = new PointF(x, b + (s.Ground ? drape * 0.6f : drape));
            }
            top[n + 1] = bot[n + 1] = new PointF(xb, s.BaseAt(xb));
            return new PileProfile { Top = top, Bottom = bot, FirstCell = i0, MaxHeight = max };
        }
    }

    // ------------------------------------------------------------------ neve ferma: cumuli, regali posati, pupazzo
    static class SnowPainter
    {
        const float Tension = 0.45f;

        public static void Pile(Graphics g, Surface s, float S, float time)
        {
            foreach (var seg in s.Vis)
            {
                var p = PileProfile.From(s, seg[0], seg[1], S);
                if (p == null) continue;
                FillPile(g, s, p, S);
                OutlinePile(g, p, S);
                Glitter(g, s, p, S, time);
            }
        }

        static void FillPile(Graphics g, Surface s, PileProfile p, float S)
        {
            using (var path = new GraphicsPath())
            {
                path.AddCurve(p.Top, Tension);
                var botRev = (PointF[])p.Bottom.Clone();
                Array.Reverse(botRev);
                path.AddCurve(botRev, Tension);
                path.CloseFigure();

                // ombra morbida sotto la neve (si vede sulle finestre chiare)
                using (var sh = (GraphicsPath)path.Clone())
                using (var m = new Matrix())
                {
                    m.Translate(0, 1.5f * S);
                    sh.Transform(m);
                    using (var b = new SolidBrush(Color.FromArgb(55, 25, 40, 75))) g.FillPath(b, sh);
                }
                // corpo: bianco in alto, azzurrino nella parte in ombra
                using (var br = new LinearGradientBrush(new PointF(0, s.Top - p.MaxHeight - 2), new PointF(0, s.Top + Math.Max(PileProfile.MaxDrape * S, s.Radius) + 1),
                                                        Color.FromArgb(255, 255, 255, 255), Color.FromArgb(255, 196, 214, 242)))
                    g.FillPath(br, path);
            }
        }

        // contorno leggerissimo sopra (visibile sulle finestre bianche) e lato inferiore in ombra
        static void OutlinePile(Graphics g, PileProfile p, float S)
        {
            using (var pen = new Pen(Color.FromArgb(70, 110, 140, 190), Math.Max(0.8f, 0.8f * S))) g.DrawCurve(pen, p.Top, Tension);
            using (var pen = new Pen(Color.FromArgb(110, 150, 175, 215), Math.Max(1f, 1.1f * S))) g.DrawCurve(pen, p.Bottom, Tension);
        }

        // luccichii: qualche cristallo che brilla al sole
        static void Glitter(Graphics g, Surface s, PileProfile p, float S, float time)
        {
            double tt = time * 2.5;
            int tick = (int)tt;
            float ph = (float)(tt - tick);
            int lvl = Math.Max(0, Math.Min(3, (int)(Math.Abs(ph - 0.5f) * 8)));
            for (int k = 0; k < p.Cells; k++)
            {
                int i = p.FirstCell + k;
                if (s.H[i] < 2.5f * S) continue;
                int hsh = ((i * 73856093) ^ (tick * 19349663) ^ (s.Left * 83492791)) & 0x7fffffff;
                if (hsh % 233 != 0) continue;
                var sp = Art.Spark[1, 0, lvl];
                var pt = p.Top[k + 1];
                g.DrawImage(sp, new Rectangle((int)pt.X - sp.Width / 2, (int)(pt.Y + 1.5f * S) - sp.Height / 2, sp.Width, sp.Height));
            }
        }

        public static void Gifts(Graphics g, Surface s, float S)
        {
            foreach (var gi in s.Gifts)
            {
                float gx = s.Left + gi.RelX;
                if (!s.Visible(gx)) continue;
                var b = Art.Gifts[gi.Sprite];
                float y = s.BaseAt(gx) - s.HeightAt(gx) * 0.75f - b.Height + 2 * S;
                g.DrawImage(b, new Rectangle((int)(gx - b.Width / 2), (int)y, b.Width, b.Height));
            }
        }

        // il pupazzo cresce una palla alla volta; braccia, viso e cappello arrivano quando è completo
        public static void Snowman(Graphics g, Surface s, float S, float time)
        {
            float p = s.SnowmanP;
            if (p <= 0.001f) return;
            float k1 = Clamp01(p * 3), k2 = Clamp01(p * 3 - 1), k3 = Clamp01(p * 3 - 2);
            var st = g.Save();
            g.TranslateTransform(s.SnowmanX, s.Top - s.HeightAt(s.SnowmanX) * 0.7f);
            g.ScaleTransform(S, S);
            float r1 = 16, r2 = 11.5f, r3 = 8.5f;
            float c2 = -2 * r1 - r2 + 5, c3 = c2 - r2 - r3 + 3;
            Ball(g, 0, -r1 * k1, r1 * k1);
            if (k2 > 0) Ball(g, 0, c2, r2 * k2);
            if (k3 > 0) Ball(g, 0, c3, r3 * k3);
            if (p >= 0.999f) SnowmanDetails(g, r2, r3, c2, c3, time);
            g.Restore(st);
        }

        static void SnowmanDetails(Graphics g, float r2, float r3, float c2, float c3, float time)
        {
            using (var stick = new Pen(Color.FromArgb(110, 70, 35), 1.7f))
            {
                stick.StartCap = stick.EndCap = LineCap.Round;
                g.DrawLine(stick, -r2 + 1, c2 - 1, -r2 - 12, c2 - 10);
                g.DrawLine(stick, -r2 - 8, c2 - 6.5f, -r2 - 9, c2 - 12);
                float wave = (float)Math.Sin(time * 4) * 3;
                g.DrawLine(stick, r2 - 1, c2 - 1, r2 + 12, c2 - 8 + wave);
                g.DrawLine(stick, r2 + 8, c2 - 5.5f + wave * 0.6f, r2 + 11, c2 - 11 + wave * 0.6f);
            }
            using (var black = new SolidBrush(Color.FromArgb(30, 30, 35)))
            {
                g.FillEllipse(black, 1.2f, c3 - 3.6f, 2.2f, 2.2f);
                g.FillEllipse(black, -3.6f, c3 - 3.6f, 2.2f, 2.2f);
                for (int i = 0; i < 4; i++) g.FillEllipse(black, -3f + i * 1.9f, c3 + 3.2f + (i == 1 || i == 2 ? 0.8f : 0), 1.2f, 1.2f);
                for (int i = 0; i < 3; i++) g.FillEllipse(black, -1.1f, c2 - 5 + i * 4.5f, 2.2f, 2.2f);
                g.FillRectangle(black, -9, c3 - r3 - 1, 18, 2.5f);          // falda cappello
                g.FillRectangle(black, -6, c3 - r3 - 11.5f, 12, 11);        // cilindro
            }
            using (var red = new SolidBrush(Color.FromArgb(205, 30, 40)))
            {
                g.FillRectangle(red, -6, c3 - r3 - 4, 12, 2.5f);
                g.FillRectangle(red, -9, c2 - r2 + 0.5f, 18, 3.5f);         // sciarpa
                g.FillPolygon(red, new[] { new PointF(3, c2 - r2 + 3), new PointF(8, c2 - r2 + 13), new PointF(11, c2 - r2 + 11), new PointF(7, c2 - r2 + 2) });
            }
            using (var green = new SolidBrush(Color.FromArgb(30, 130, 55)))
            {
                g.FillEllipse(green, 2, c3 - r3 - 5, 4, 2.4f);
                g.FillEllipse(green, 4.5f, c3 - r3 - 4, 4, 2.4f);
            }
            using (var orange = new SolidBrush(Color.FromArgb(245, 130, 30)))
                g.FillPolygon(orange, new[] { new PointF(0.5f, c3 - 1.2f), new PointF(0.5f, c3 + 1.4f), new PointF(9.5f, c3 + 0.6f) });
        }

        static float Clamp01(float v) { return v < 0 ? 0 : (v > 1 ? 1 : v); }

        static void Ball(Graphics g, float cx, float cy, float r)
        {
            if (r < 0.5f) return;
            using (var path = new GraphicsPath())
            {
                path.AddEllipse(cx - r, cy - r, 2 * r, 2 * r);
                using (var pg = new PathGradientBrush(path))
                {
                    pg.CenterPoint = new PointF(cx - r * 0.35f, cy - r * 0.4f);
                    pg.CenterColor = Color.White;
                    pg.SurroundColors = new[] { Color.FromArgb(255, 205, 220, 242) };
                    g.FillPath(pg, path);
                }
                using (var p = new Pen(Color.FromArgb(150, 130, 160, 205), 1f)) g.DrawPath(p, path);
            }
        }
    }
}
