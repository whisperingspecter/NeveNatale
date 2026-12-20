namespace NeveNatale
{
    // ------------------------------------------------------------------ grafica pre-renderizzata
    static class Art
    {
        public static float S = 1f;
        public static readonly int[] BaseSizes = { 2, 3, 4, 5, 7, 9, 11, 14 };
        public static Bitmap[][] Flakes;
        public static Bitmap[] Clumps, Gifts;
        public static Bitmap[,] Glow, Bulb;
        public static Bitmap[, ,] Spark;
        public static Bitmap RudolphGlow;
        public static readonly Color[] BulbColors = {
            Color.FromArgb(255, 45, 45), Color.FromArgb(255, 196, 40), Color.FromArgb(40, 215, 90),
            Color.FromArgb(70, 150, 255), Color.FromArgb(255, 120, 30) };

        public static void Build(float s)
        {
            S = s;
            Flakes = new Bitmap[BaseSizes.Length][];
            for (int i = 0; i < BaseSizes.Length; i++)
            {
                Flakes[i] = new Bitmap[6];
                float px = BaseSizes[i] * s;
                int alpha = Math.Min(255, 150 + i * 16);   // i fiocchi piccoli (lontani) sono più trasparenti
                if (BaseSizes[i] <= 5)
                {
                    var b = Round(px, alpha);
                    for (int r = 0; r < 6; r++) Flakes[i][r] = b;
                }
                else for (int r = 0; r < 6; r++) Flakes[i][r] = Crystal(px, r * 10f, i % 3, alpha);
            }
            Clumps = new Bitmap[4];
            for (int i = 0; i < 4; i++) Clumps[i] = Round((2 + i) * s, 250);

            var giftCols = new[] {
                new[] { Color.FromArgb(200, 30, 40), Color.FromArgb(255, 210, 70) },
                new[] { Color.FromArgb(30, 140, 60), Color.FromArgb(220, 30, 40) },
                new[] { Color.FromArgb(40, 90, 200), Color.FromArgb(230, 230, 240) },
                new[] { Color.FromArgb(230, 180, 40), Color.FromArgb(200, 25, 35) },
                new[] { Color.FromArgb(245, 245, 250), Color.FromArgb(210, 30, 40) } };
            Gifts = new Bitmap[giftCols.Length];
            for (int i = 0; i < giftCols.Length; i++) Gifts[i] = MakeGift(giftCols[i][0], giftCols[i][1], 14 * s);

            Glow = new Bitmap[BulbColors.Length, 3];
            Bulb = new Bitmap[BulbColors.Length, 2];
            for (int i = 0; i < BulbColors.Length; i++)
            {
                Glow[i, 0] = MakeGlow(BulbColors[i], (int)(28 * s), 175);
                Glow[i, 1] = MakeGlow(BulbColors[i], (int)(22 * s), 70);
                Glow[i, 2] = MakeGlow(BulbColors[i], (int)(44 * s), 215);   // colpo di musica
                Bulb[i, 0] = MakeBulb(BulbColors[i], true, s);
                Bulb[i, 1] = MakeBulb(BulbColors[i], false, s);
            }
            RudolphGlow = MakeGlow(Color.FromArgb(255, 40, 30), (int)(20 * s), 220);

            Spark = new Bitmap[2, 2, 4];
            var sc = new[] { Color.FromArgb(255, 215, 90), Color.FromArgb(255, 255, 255) };
            int[] al = { 255, 185, 115, 50 };
            for (int c = 0; c < 2; c++)
                for (int z = 0; z < 2; z++)
                    for (int a = 0; a < 4; a++)
                        Spark[c, z, a] = MakeStar(sc[c], (z == 0 ? 7 : 12) * s, al[a]);
        }

        static Bitmap NewBmp(int w, int h) { return new Bitmap(Math.Max(1, w), Math.Max(1, h), PixelFormat.Format32bppPArgb); }

        static Bitmap Round(float px, int alpha)
        {
            int d = (int)Math.Ceiling(px) + 4;
            var bmp = NewBmp(d, d);
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                float c = d / 2f, r = px / 2f;
                // alone scuro leggerissimo: la neve si vede anche sulle finestre bianche
                using (var b = new SolidBrush(Color.FromArgb(alpha / 4, 50, 80, 125))) g.FillEllipse(b, c - r - 1f, c - r - 1f, 2 * r + 2f, 2 * r + 2f);
                using (var b = new SolidBrush(Color.FromArgb(alpha, 255, 255, 255))) g.FillEllipse(b, c - r, c - r, 2 * r, 2 * r);
            }
            return bmp;
        }

        public static void DrawCrystal(Graphics g, Pen p, float cx, float cy, float r, float rotDeg, int variant)
        {
            float bpos = variant == 1 ? 0.45f : 0.58f, bl = r * (variant == 2 ? 0.45f : 0.33f);
            for (int i = 0; i < 6; i++)
            {
                double a = (rotDeg + i * 60) * Math.PI / 180;
                float ex = cx + (float)Math.Cos(a) * r, ey = cy + (float)Math.Sin(a) * r;
                g.DrawLine(p, cx, cy, ex, ey);
                float bx = cx + (float)Math.Cos(a) * r * bpos, by = cy + (float)Math.Sin(a) * r * bpos;
                for (int sg = -1; sg <= 1; sg += 2)
                {
                    double b = a + sg * Math.PI / 3;
                    g.DrawLine(p, bx, by, bx + (float)Math.Cos(b) * bl, by + (float)Math.Sin(b) * bl);
                }
            }
        }

        static Bitmap Crystal(float px, float rot, int variant, int alpha)
        {
            int d = (int)Math.Ceiling(px) + 6;
            var bmp = NewBmp(d, d);
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                float c = d / 2f, r = px / 2f;
                using (var dark = new Pen(Color.FromArgb(alpha / 3, 45, 75, 120), Math.Max(2.4f, px / 5.5f)))
                using (var light = new Pen(Color.FromArgb(alpha, 255, 255, 255), Math.Max(1.1f, px / 11f)))
                {
                    dark.StartCap = dark.EndCap = LineCap.Round;
                    light.StartCap = light.EndCap = LineCap.Round;
                    DrawCrystal(g, dark, c, c, r, rot, variant);
                    DrawCrystal(g, light, c, c, r, rot, variant);
                }
                using (var b = new SolidBrush(Color.FromArgb(alpha, 235, 245, 255))) g.FillEllipse(b, c - px / 9f, c - px / 9f, px / 4.5f, px / 4.5f);
            }
            return bmp;
        }

        static Bitmap MakeGift(Color box, Color ribbon, float s)
        {
            int w = (int)(s + 4), h = (int)(s + 8);
            var bmp = NewBmp(w, h);
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                float top = h - s - 1, x0 = 2;
                using (var b = new SolidBrush(box)) g.FillRectangle(b, x0, top, s, s);
                using (var p = new Pen(Color.FromArgb(160, 40, 20, 20), 1f)) g.DrawRectangle(p, x0, top, s, s);
                using (var b = new SolidBrush(ribbon))
                {
                    g.FillRectangle(b, x0 + s / 2 - s * 0.1f, top, s * 0.2f, s);
                    g.FillRectangle(b, x0, top + s / 2 - s * 0.1f, s, s * 0.2f);
                }
                using (var p = new Pen(ribbon, Math.Max(1.2f, s / 9f)))
                {
                    float cx = x0 + s / 2;
                    g.DrawEllipse(p, cx - s * 0.38f, top - s * 0.32f, s * 0.36f, s * 0.3f);
                    g.DrawEllipse(p, cx + s * 0.02f, top - s * 0.32f, s * 0.36f, s * 0.3f);
                }
            }
            return bmp;
        }

        static Bitmap MakeGlow(Color c, int d, int alpha)
        {
            var bmp = NewBmp(d, d);
            using (var g = Graphics.FromImage(bmp))
            using (var path = new GraphicsPath())
            {
                path.AddEllipse(0, 0, d, d);
                using (var pg = new PathGradientBrush(path))
                {
                    pg.CenterColor = Color.FromArgb(alpha, c);
                    pg.SurroundColors = new[] { Color.FromArgb(0, c) };
                    g.FillEllipse(pg, 0, 0, d, d);
                }
            }
            return bmp;
        }

        static Color Mix(Color a, Color b, float t)
        {
            return Color.FromArgb(255, (int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));
        }

        // lampadina di vetro stile anni '60: attacco dorato, vetro sfumato, riflesso
        static Bitmap MakeBulb(Color c, bool lit, float s)
        {
            int w = (int)Math.Ceiling(9 * s), h = (int)Math.Ceiling(15 * s);
            var bmp = NewBmp(w, h);
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                float cx = w / 2f;
                using (var path = new GraphicsPath())
                {
                    // vetro a goccia: largo in alto, punta in basso
                    path.AddBezier(cx, 3.2f * s, cx + 4.2f * s, 3.4f * s, cx + 4.4f * s, 9.5f * s, cx, 14.2f * s);
                    path.AddBezier(cx, 14.2f * s, cx - 4.4f * s, 9.5f * s, cx - 4.2f * s, 3.4f * s, cx, 3.2f * s);
                    path.CloseFigure();
                    using (var pg = new PathGradientBrush(path))
                    {
                        pg.CenterPoint = new PointF(cx - 0.8f * s, 7.5f * s);
                        pg.CenterColor = lit ? Mix(c, Color.White, 0.6f) : Mix(c, Color.Black, 0.45f);
                        pg.SurroundColors = new[] { lit ? c : Mix(c, Color.Black, 0.68f) };
                        g.FillPath(pg, path);
                    }
                    using (var p = new Pen(Color.FromArgb(lit ? 90 : 150, 20, 10, 10), Math.Max(0.8f, 0.6f * s))) g.DrawPath(p, path);
                }
                using (var b = new SolidBrush(Color.FromArgb(lit ? 210 : 90, 255, 255, 255)))
                    g.FillEllipse(b, cx - 2.4f * s, 5f * s, 1.5f * s, 3.6f * s);
                using (var b = new LinearGradientBrush(new PointF(cx - 2.2f * s, 0), new PointF(cx + 2.2f * s, 0), Color.FromArgb(255, 150, 120, 40), Color.FromArgb(255, 245, 215, 120)))
                    g.FillRectangle(b, cx - 2.1f * s, 0.2f * s, 4.2f * s, 3.6f * s);
                using (var p = new Pen(Color.FromArgb(160, 90, 70, 20), Math.Max(0.6f, 0.5f * s)))
                {
                    g.DrawLine(p, cx - 2.1f * s, 1.4f * s, cx + 2.1f * s, 1.4f * s);
                    g.DrawLine(p, cx - 2.1f * s, 2.6f * s, cx + 2.1f * s, 2.6f * s);
                }
            }
            return bmp;
        }

        static Bitmap MakeStar(Color col, float size, int alpha)
        {
            int d = (int)Math.Ceiling(size) + 2;
            var bmp = NewBmp(d, d);
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                float c = d / 2f, r = size / 2f, w = r * 0.22f;
                using (var b = new SolidBrush(Color.FromArgb(alpha, col)))
                {
                    g.FillPolygon(b, new[] { new PointF(c, c - r), new PointF(c + w, c), new PointF(c, c + r), new PointF(c - w, c) });
                    g.FillPolygon(b, new[] { new PointF(c - r, c), new PointF(c, c - w), new PointF(c + r, c), new PointF(c, c + w) });
                }
            }
            return bmp;
        }

        public static Icon MakeIcon()
        {
            var bmp = new Bitmap(32, 32, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (var br = new LinearGradientBrush(new Rectangle(0, 0, 32, 32), Color.FromArgb(225, 35, 50), Color.FromArgb(120, 10, 20), 45f))
                    g.FillEllipse(br, 1, 1, 30, 30);
                using (var p = new Pen(Color.FromArgb(255, 215, 90), 1.6f)) g.DrawEllipse(p, 1.5f, 1.5f, 29, 29);
                using (var p = new Pen(Color.White, 2.2f))
                {
                    p.StartCap = p.EndCap = LineCap.Round;
                    DrawCrystal(g, p, 16, 16, 10.5f, 90, 0);
                }
            }
            return Icon.FromHandle(bmp.GetHicon());
        }
    }
}
