namespace NeveNatale
{
    // ------------------------------------------------------------------ Babbo Natale: slitta, renne e striscione
    static class SantaPainter
    {
        public static void Draw(Graphics g, SantaRun santa, float S)
        {
            var st = g.Save();
            g.InterpolationMode = InterpolationMode.Bilinear;
            g.TranslateTransform(santa.X, santa.Y);
            g.ScaleTransform(S, S);
            Team(g, santa.T);
            Sack(g);
            SantaClaus(g);
            Sleigh(g);
            g.Restore(st);
        }

        // redini e renne; la prima è Rudolph
        static void Team(Graphics g, float t)
        {
            var hand = new PointF(60, -38);
            float[] dx = { 205, 152, 100 };
            using (var rein = new Pen(Color.FromArgb(230, 215, 170, 60), 1f))
                for (int i = 0; i < 3; i++)
                {
                    float oy = -16 + (float)Math.Sin(t * 9 + i * 1.3) * 2.5f;
                    g.DrawLine(rein, hand.X, hand.Y, dx[i] + 27, oy - 13);
                }
            for (int i = 0; i < 3; i++)
            {
                float oy = -16 + (float)Math.Sin(t * 9 + i * 1.3) * 2.5f;
                DrawDeer(g, dx[i], oy, t * 13 + i * 1.1f, i == 0, t);
            }
        }

        static void Sack(Graphics g)
        {
            using (var b = new SolidBrush(Color.FromArgb(125, 85, 45))) g.FillEllipse(b, 0, -52, 24, 26);
            using (var b = new SolidBrush(Color.FromArgb(30, 140, 60))) g.FillRectangle(b, 6, -59, 11, 9);
            using (var p = new Pen(Color.FromArgb(240, 200, 70), 1.4f)) { g.DrawLine(p, 11.5f, -59, 11.5f, -50); g.DrawLine(p, 6, -54.5f, 17, -54.5f); }
        }

        static void SantaClaus(Graphics g)
        {
            using (var red = new SolidBrush(Color.FromArgb(205, 28, 38)))
            {
                g.FillEllipse(red, 20, -48, 28, 28);
                g.FillPolygon(red, new[] { new PointF(29, -58), new PointF(46, -58), new PointF(37, -74), new PointF(24, -70) });
            }
            using (var b = new SolidBrush(Color.FromArgb(25, 25, 25))) g.FillRectangle(b, 21, -32, 26, 4);
            using (var p = new Pen(Color.FromArgb(240, 200, 70), 1.2f)) g.DrawRectangle(p, 32, -32.5f, 5, 5);
            using (var arm = new Pen(Color.FromArgb(205, 28, 38), 6f)) { arm.StartCap = arm.EndCap = LineCap.Round; g.DrawLine(arm, 38, -41, 57, -38); }
            using (var b = new SolidBrush(Color.FromArgb(25, 110, 50))) g.FillEllipse(b, 55, -42, 7, 7);
            using (var b = new SolidBrush(Color.FromArgb(255, 214, 186))) g.FillEllipse(b, 30, -63, 15, 15);
            using (var w = new SolidBrush(Color.White))
            {
                g.FillEllipse(w, 29, -56, 17, 13);          // barba
                g.FillRectangle(w, 28, -61.5f, 19, 4.5f);   // bordo del cappello
                g.FillEllipse(w, 20, -74, 7, 7);            // pon pon
                g.FillRectangle(w, 21, -22, 26, 3);
            }
            using (var b = new SolidBrush(Color.FromArgb(30, 30, 30))) g.FillEllipse(b, 40, -58.5f, 2, 2);
            using (var b = new SolidBrush(Color.FromArgb(240, 140, 140))) g.FillEllipse(b, 41.5f, -55.5f, 3, 2);
        }

        static void Sleigh(Graphics g)
        {
            using (var path = new GraphicsPath())
            {
                path.AddLines(new[] {
                    new PointF(-4, -10), new PointF(70, -10), new PointF(80, -16), new PointF(84, -28),
                    new PointF(78, -34), new PointF(72, -28), new PointF(66, -22), new PointF(22, -22),
                    new PointF(14, -30), new PointF(2, -36), new PointF(-6, -30) });
                path.CloseFigure();
                using (var br = new LinearGradientBrush(new PointF(0, -36), new PointF(0, -10), Color.FromArgb(215, 35, 45), Color.FromArgb(140, 12, 22)))
                    g.FillPath(br, path);
                using (var p = new Pen(Color.FromArgb(235, 195, 70), 1.5f)) g.DrawPath(p, path);
            }
            using (var p = new Pen(Color.FromArgb(235, 195, 70), 1.3f))
            {
                g.DrawArc(p, 4, -30, 12, 12, 90, 270);
                g.DrawArc(p, 70, -30, 9, 9, 180, 270);
            }
            using (var p = new Pen(Color.FromArgb(240, 200, 80), 2.4f))
            {
                p.StartCap = p.EndCap = LineCap.Round;
                g.DrawLine(p, -6, 0, 74, 0);
                g.DrawBezier(p, 74, 0, 86, 0, 92, -8, 84, -12);
                g.DrawLine(p, 8, -10, 8, 0);
                g.DrawLine(p, 56, -10, 56, 0);
            }
        }

        static void Leg(Graphics g, Pen p, float x, float y, float a)
        {
            g.DrawLine(p, x, y, x + (float)Math.Sin(a) * 13, y + (float)Math.Cos(a) * 13);
        }

        static void DrawDeer(Graphics g, float ox, float oy, float ph, bool rudolph, float t)
        {
            Color body = Color.FromArgb(150, 95, 50), dark = Color.FromArgb(92, 56, 28);
            using (var legP = new Pen(dark, 2.6f))
            {
                legP.StartCap = legP.EndCap = LineCap.Round;
                float a1 = (float)Math.Sin(ph) * 0.75f, a2 = (float)Math.Sin(ph + Math.PI) * 0.75f;
                Leg(g, legP, ox + 5, oy - 5, a1 + 0.5f);
                Leg(g, legP, ox + 9, oy - 5, a2 + 0.5f);
                Leg(g, legP, ox + 23, oy - 5, -a1 - 0.4f);
                Leg(g, legP, ox + 27, oy - 5, -a2 - 0.4f);
            }
            using (var b = new SolidBrush(body))
            {
                g.FillEllipse(b, ox, oy - 14, 32, 13);
                g.FillPolygon(b, new[] { new PointF(ox + 23, oy - 11), new PointF(ox + 29, oy - 24), new PointF(ox + 35, oy - 22), new PointF(ox + 31, oy - 6) });
                g.FillEllipse(b, ox + 28, oy - 29, 15, 9);
            }
            using (var b = new SolidBrush(Color.FromArgb(205, 165, 115))) g.FillEllipse(b, ox + 6, oy - 7.5f, 20, 4.5f);
            using (var b = new SolidBrush(Color.FromArgb(240, 235, 225))) g.FillEllipse(b, ox - 3, oy - 13, 6, 5);
            using (var b = new SolidBrush(dark)) g.FillPolygon(b, new[] { new PointF(ox + 30, oy - 27), new PointF(ox + 25, oy - 31), new PointF(ox + 32, oy - 29.5f) });
            using (var p = new Pen(Color.FromArgb(110, 75, 40), 1.6f))
            {
                p.StartCap = p.EndCap = LineCap.Round;
                g.DrawLine(p, ox + 32, oy - 28, ox + 28, oy - 40);
                g.DrawLine(p, ox + 29.8f, oy - 34, ox + 24, oy - 37);
                g.DrawLine(p, ox + 28.8f, oy - 37, ox + 31, oy - 43);
                g.DrawLine(p, ox + 35, oy - 28, ox + 36, oy - 40);
                g.DrawLine(p, ox + 35.6f, oy - 35, ox + 40, oy - 38);
            }
            using (var b = new SolidBrush(Color.Black)) g.FillEllipse(b, ox + 36, oy - 27.5f, 2, 2);
            using (var p = new Pen(Color.FromArgb(200, 30, 40), 2f)) g.DrawLine(p, ox + 25, oy - 17, ox + 30, oy - 9);
            using (var b = new SolidBrush(Color.FromArgb(245, 200, 60))) g.FillEllipse(b, ox + 26.5f, oy - 14, 3, 3);
            if (rudolph)
            {
                if (Math.Sin(t * 5) > -0.4)
                    g.DrawImage(Art.RudolphGlow, new RectangleF(ox + 43.5f - 10, oy - 24.5f - 10, 20, 20));
                using (var b = new SolidBrush(Color.FromArgb(255, 35, 30))) g.FillEllipse(b, ox + 41, oy - 27, 5, 5);
            }
            else using (var b = new SolidBrush(Color.FromArgb(40, 25, 15))) g.FillEllipse(b, ox + 41, oy - 26.5f, 3.5f, 3.5f);
        }

        // striscione trainato: a fettine, così sventola (di più in coda)
        public static void Banner(Graphics g, Bitmap b, SantaRun santa, float S)
        {
            float right = santa.X - 48 * S, cy = santa.Y - 20 * S, left = right - b.Width;
            int slice = Math.Max(4, (int)(6 * S));
            float endOff = 0;
            var oldInterp = g.InterpolationMode;
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            for (int sx = 0; sx < b.Width; sx += slice)
            {
                int w = Math.Min(slice, b.Width - sx);
                float amp = (1 + 5 * (1 - (float)sx / b.Width)) * S;    // sventola di più in coda
                float off = (float)Math.Sin(santa.T * 6 + sx * 0.035f / S) * amp;
                g.DrawImage(b, new RectangleF(left + sx, (int)(cy - b.Height / 2f + off), w + 0.5f, b.Height),
                            new RectangleF(sx, 0, w, b.Height), GraphicsUnit.Pixel);
                endOff = off;
            }
            g.InterpolationMode = oldInterp;
            using (var rope = new Pen(Color.FromArgb(220, 210, 180, 120), 1.5f * S))
                g.DrawLine(rope, santa.X - 4 * S, santa.Y - 12 * S, right, cy + endOff);
        }

        public static Bitmap MakeBanner(string text, float S)
        {
            using (var font = new Font("Georgia", 19 * S, FontStyle.Bold | FontStyle.Italic, GraphicsUnit.Pixel))
            using (var fmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                SizeF sz;
                using (var tmp = new Bitmap(1, 1))
                using (var tg = Graphics.FromImage(tmp)) sz = tg.MeasureString(text, font);
                int w = (int)(sz.Width + 56 * S), h = (int)(sz.Height + 14 * S);
                var banner = new Bitmap(w, h, PixelFormat.Format32bppPArgb);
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
                    using (var b = new SolidBrush(Color.FromArgb(150, 60, 0, 0))) g.DrawString(text, font, b, new RectangleF(1.5f * S, 1.5f * S, w, h), fmt);
                    using (var b = new SolidBrush(Color.FromArgb(255, 222, 120))) g.DrawString(text, font, b, new RectangleF(0, 0, w, h), fmt);
                }
                return banner;
            }
        }
    }
}
