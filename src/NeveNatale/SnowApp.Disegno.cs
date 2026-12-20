namespace NeveNatale
{
    partial class SnowApp
    {
        // ---------------------------------------------------- disegno
        void Render()
        {
            var g = canvas.G;
            g.Clear(Color.Transparent);

            if (cfg.OnWindows) foreach (var s in surfList) { DrawPile(g, s); DrawGifts(g, s); }
            if (cfg.OnGround) foreach (var s in grounds) { DrawPile(g, s); DrawSnowman(g, s); DrawGifts(g, s); }
            DrawLights(g);

            foreach (var f in flakes)
            {
                Bitmap b;
                if (f.Kind == 0) b = Art.Flakes[f.SizeIdx][((int)(f.Rot / 10f)) % 6];
                else if (f.Kind == 1) b = Art.Clumps[f.SizeIdx];
                else b = Art.Gifts[f.Sprite];
                g.DrawImage(b, new Rectangle((int)f.X - b.Width / 2, (int)f.Y - b.Height / 2, b.Width, b.Height));
            }

            foreach (var p in sparkles)
            {
                int lvl = Math.Min(3, (int)(p.Life / p.Max * 4));
                var b = Art.Spark[p.Col, p.Sz, lvl];
                g.DrawImage(b, new Rectangle((int)p.X - b.Width / 2, (int)p.Y - b.Height / 2, b.Width, b.Height));
            }

            if (santa != null)
            {
                DrawBanner(g);
                DrawSanta(g, santa.X, santa.Y, santa.T);
            }
            canvas.Present(overlay.Handle);
        }

        void DrawPile(Graphics g, Surface s)
        {
            foreach (var seg in s.Vis)
            {
                int i0 = s.Cell(seg[0]), i1 = s.Cell(seg[1] - 1);
                if (i1 <= i0) continue;
                float max = 0;
                for (int i = i0; i <= i1; i++) if (s.H[i] > max) max = s.H[i];
                if (max < 0.6f) continue;

                // profilo superiore (morbido, con piccoli grumi) e profilo inferiore: la neve segue il bordo
                // (anche la curva degli angoli) e sporge un poco oltre lo spigolo, come un cornicione
                float xa = Math.Max(seg[0], s.Left), xb = Math.Min(seg[1], s.Right);
                if (xb - xa < 2) continue;
                int n = i1 - i0 + 1;
                var top = new PointF[n + 2];
                var bot = new PointF[n + 2];
                float drapeMax = 2.6f * S;
                top[0] = bot[0] = new PointF(xa, s.BaseAt(xa));
                for (int k = 0; k < n; k++)
                {
                    int i = i0 + k;
                    float x = s.Left + i * Surface.CELL + Surface.CELL * 0.5f;
                    if (x < xa) x = xa; else if (x > xb) x = xb;
                    float h = s.H[i], b = s.BaseAt(x);
                    float lump = h > 1 ? s.Lump[i] * Math.Min(h * 0.12f, 0.9f * S) : 0;
                    top[k + 1] = new PointF(x, b - h - lump);
                    float drape = Math.Min(h * 0.22f, drapeMax) * (0.8f + 0.2f * s.Lump[i]);
                    bot[k + 1] = new PointF(x, b + (s.Ground ? drape * 0.6f : drape));
                }
                top[n + 1] = bot[n + 1] = new PointF(xb, s.BaseAt(xb));

                using (var path = new GraphicsPath())
                {
                    path.AddCurve(top, 0.45f);
                    var botRev = (PointF[])bot.Clone();
                    Array.Reverse(botRev);
                    path.AddCurve(botRev, 0.45f);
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
                    using (var br = new LinearGradientBrush(new PointF(0, s.Top - max - 2), new PointF(0, s.Top + Math.Max(drapeMax, s.Radius) + 1),
                                                            Color.FromArgb(255, 255, 255, 255), Color.FromArgb(255, 196, 214, 242)))
                        g.FillPath(br, path);
                }
                // contorno leggerissimo sopra (visibile sulle finestre bianche) e lato inferiore in ombra
                using (var p = new Pen(Color.FromArgb(70, 110, 140, 190), Math.Max(0.8f, 0.8f * S))) g.DrawCurve(p, top, 0.45f);
                using (var p = new Pen(Color.FromArgb(110, 150, 175, 215), Math.Max(1f, 1.1f * S))) g.DrawCurve(p, bot, 0.45f);

                // luccichii: qualche cristallo che brilla al sole
                double tt = time * 2.5;
                int tick = (int)tt;
                float ph = (float)(tt - tick);
                int lvl = Math.Max(0, Math.Min(3, (int)(Math.Abs(ph - 0.5f) * 8)));
                for (int k = 0; k < n; k++)
                {
                    int i = i0 + k;
                    if (s.H[i] < 2.5f * S) continue;
                    int hsh = ((i * 73856093) ^ (tick * 19349663) ^ (s.Left * 83492791)) & 0x7fffffff;
                    if (hsh % 233 != 0) continue;
                    var sp = Art.Spark[1, 0, lvl];
                    var pt = top[k + 1];
                    g.DrawImage(sp, new Rectangle((int)pt.X - sp.Width / 2, (int)(pt.Y + 1.5f * S) - sp.Height / 2, sp.Width, sp.Height));
                }
            }
        }

        void DrawGifts(Graphics g, Surface s)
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

        void DrawLights(Graphics g)
        {
            Surface s;
            if (!cfg.Lights || !surfs.TryGetValue(fgHwnd, out s)) return;
            float width = s.Right - s.Left;
            if (width < 150 * S) return;
            float spacing = 34 * S;
            int n = (int)((width - 20 * S) / spacing) + 1;
            if (n < 2) return;
            float start = s.Left + (width - (n - 1) * spacing) / 2f, top = s.Top;
            int step = (int)(time / 0.45f), mode = (int)(time / 8f) % 4;
            bool music = musicLevel > 0.02f;
            if (music) { mode = 4; step = (int)(time / 0.12f); }

            // filo doppio intrecciato
            using (var wire = new Pen(Color.FromArgb(235, 22, 70, 36), 1.3f * S))
            using (var wire2 = new Pen(Color.FromArgb(200, 40, 105, 55), 1.0f * S))
                for (int k = 1; k < n; k++)
                {
                    float x0 = start + (k - 1) * spacing, x1 = start + k * spacing;
                    if (!s.Visible(x0) || !s.Visible(x1)) continue;
                    g.DrawBezier(wire, x0, top + S, x0 + spacing * 0.33f, top + 7 * S, x0 + spacing * 0.66f, top + 7 * S, x1, top + S);
                    g.DrawBezier(wire2, x0, top + 1.6f * S, x0 + spacing * 0.33f, top + 6.2f * S, x0 + spacing * 0.66f, top + 7.8f * S, x1, top + 1.6f * S);
                }

            for (int k = 0; k < n; k++)
            {
                float x = start + k * spacing;
                if (!s.Visible(x)) continue;
                int ci = k % Art.BulbColors.Length;
                bool lit; int level = 0;
                switch (mode)
                {
                    case 0: lit = ((k + step) % 3) != 0; break;                          // rincorsa
                    case 1: lit = (k % 2) == (step % 2); break;                          // alternate
                    case 2: lit = ((k * 7919 + step * 104729) % 7) > 2; break;           // scintillio
                    case 3: lit = true; level = Math.Sin(time * 2 + k * 0.5) > 0 ? 0 : 1; break; // respiro
                    default:                                                             // a tempo di musica
                        lit = beatFlash > 0.25f || ((k * 7919 + step * 104729) % 100) < musicLevel * 170;
                        level = beatFlash > 0.25f ? 2 : (musicLevel > 0.3f ? 0 : 1);
                        break;
                }
                var bulb = Art.Bulb[ci, lit ? 0 : 1];
                float by = top + 1.2f * S, cy = by + bulb.Height * 0.55f;
                if (lit)
                {
                    var gb = Art.Glow[ci, level];
                    g.DrawImage(gb, new Rectangle((int)(x - gb.Width / 2), (int)(cy - gb.Height / 2), gb.Width, gb.Height));
                }
                g.DrawImage(bulb, new Rectangle((int)(x - bulb.Width / 2f), (int)by, bulb.Width, bulb.Height));
            }
        }

        void DrawSnowman(Graphics g, Surface s)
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
            if (p >= 0.999f)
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
            g.Restore(st);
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

        void DrawBanner(Graphics g)
        {
            if (banner == null) return;
            var b = banner;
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

        void DrawSanta(Graphics g, float x, float y, float t)
        {
            var st = g.Save();
            g.InterpolationMode = InterpolationMode.Bilinear;
            g.TranslateTransform(x, y);
            g.ScaleTransform(S, S);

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

            // sacco dei regali
            using (var b = new SolidBrush(Color.FromArgb(125, 85, 45))) g.FillEllipse(b, 0, -52, 24, 26);
            using (var b = new SolidBrush(Color.FromArgb(30, 140, 60))) g.FillRectangle(b, 6, -59, 11, 9);
            using (var p = new Pen(Color.FromArgb(240, 200, 70), 1.4f)) { g.DrawLine(p, 11.5f, -59, 11.5f, -50); g.DrawLine(p, 6, -54.5f, 17, -54.5f); }

            // Babbo Natale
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

            // slitta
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
            g.Restore(st);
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
    }
}
