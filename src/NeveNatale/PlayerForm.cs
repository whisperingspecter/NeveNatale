namespace NeveNatale
{
    // ------------------------------------------------------------------ giradischi natalizio (mini player)
    class PlayerForm : Form
    {
        const float LW = 360, LH = 112;
        readonly float S;
        readonly int W, H;
        readonly Canvas cv;
        readonly Font fHead, fTitle, fArtist, fTime;
        float spin, marquee, arm;
        readonly float[] eq = new float[9];
        int hover = -1;
        readonly PointF[] dots;
        public event Action OpenPlaylist, Moved;

        public PlayerForm(float s)
        {
            S = s;
            W = (int)Math.Ceiling(LW * s); H = (int)Math.Ceiling(LH * s);
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            AutoScaleMode = AutoScaleMode.None;
            Text = "Radio di Natale";
            Size = new Size(W, H);
            cv = new Canvas(new Rectangle(0, 0, W, H));
            cv.G.InterpolationMode = InterpolationMode.HighQualityBilinear;
            fHead = new Font("Segoe UI", 9.5f, FontStyle.Bold, GraphicsUnit.Pixel);
            fTitle = new Font("Segoe UI Semibold", 15f, FontStyle.Regular, GraphicsUnit.Pixel);
            fArtist = new Font("Segoe UI", 12f, FontStyle.Regular, GraphicsUnit.Pixel);
            fTime = new Font("Segoe UI", 9.5f, FontStyle.Regular, GraphicsUnit.Pixel);
            var r = new Random(7);
            dots = new PointF[40];
            for (int i = 0; i < dots.Length; i++) dots[i] = new PointF(8 + (float)r.NextDouble() * (LW - 16), 8 + (float)r.NextDouble() * (LH - 16));
        }

        protected override CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                cp.ExStyle |= Native.WS_EX_LAYERED | Native.WS_EX_TOOLWINDOW | Native.WS_EX_NOACTIVATE | Native.WS_EX_TOPMOST;
                return cp;
            }
        }
        protected override bool ShowWithoutActivation { get { return true; } }
        protected override void OnPaintBackground(PaintEventArgs e) { }
        protected override void OnPaint(PaintEventArgs e) { }

        // pulsanti in coordinate locali (non scalate): prev, play, next
        static readonly float[] BtnX = { 140, 176, 212 };
        const float BtnY = 90;
        static float BtnR(int i) { return i == 1 ? 14 : 11; }

        int HitButton(Point p)
        {
            float x = p.X / S, y = p.Y / S;
            for (int i = 0; i < 3; i++)
            {
                float dx = x - BtnX[i], dy = y - BtnY, r = BtnR(i) + 3;
                if (dx * dx + dy * dy <= r * r) return i;
            }
            return -1;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left && HitButton(e.Location) < 0)
            {
                Native.ReleaseCapture();
                Native.SendMessage(Handle, 0xA1 /*WM_NCLBUTTONDOWN*/, new IntPtr(2) /*HTCAPTION*/, IntPtr.Zero);
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button != MouseButtons.Left) return;
            int b = HitButton(e.Location);
            if (b < 0) return;
            var st = Musica.Media.State;
            if (b == 1 && !st.HasSession) { if (OpenPlaylist != null) OpenPlaylist(); return; }
            Musica.Media.Command(b == 0 ? Musica.Media.Prev : b == 1 ? Musica.Media.PlayPause : Musica.Media.Next);
        }

        protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); hover = HitButton(e.Location); Cursor = hover >= 0 ? Cursors.Hand : Cursors.SizeAll; }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hover = -1; }

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            if (m.Msg == 0x0232 /*WM_EXITSIZEMOVE*/ && Moved != null) Moved();
        }

        static GraphicsPath RoundRect(float x, float y, float w, float h, float r)
        {
            var p = new GraphicsPath();
            float d = r * 2;
            p.AddArc(x, y, d, d, 180, 90);
            p.AddArc(x + w - d, y, d, d, 270, 90);
            p.AddArc(x + w - d, y + h - d, d, d, 0, 90);
            p.AddArc(x, y + h - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        static string Clock(double sec)
        {
            if (sec < 0 || double.IsNaN(sec)) sec = 0;
            int t = (int)sec;
            return (t / 60) + ":" + (t % 60).ToString("00");
        }

        public void Render(float dt, float level, float beat, float time)
        {
            var st = Musica.Media.State;
            if (st.Playing) spin = (spin + dt * 200) % 360;
            arm += ((st.Playing ? 1f : 0f) - arm) * Math.Min(1, dt * 4);
            marquee += dt;

            var g = cv.G;
            g.ResetTransform();
            g.Clear(Color.Transparent);
            g.ScaleTransform(S, S);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

            // pannello
            using (var path = RoundRect(1.5f, 1.5f, LW - 3, LH - 3, 18))
            {
                using (var br = new LinearGradientBrush(new PointF(0, 0), new PointF(0, LH), Color.FromArgb(245, 30, 84, 50), Color.FromArgb(245, 9, 36, 21)))
                    g.FillPath(br, path);
                var old = g.Clip;
                g.SetClip(path);
                using (var b = new SolidBrush(Color.FromArgb(38, 255, 255, 255)))
                    foreach (var d in dots) g.FillEllipse(b, d.X, d.Y, 2.2f, 2.2f);
                g.Clip = old;
                using (var p = new Pen(Color.FromArgb(255, 222, 182, 70), 2.2f)) g.DrawPath(p, path);
            }
            using (var path = RoundRect(5, 5, LW - 10, LH - 10, 14))
            using (var p = new Pen(Color.FromArgb(70, 222, 182, 70), 1f)) g.DrawPath(p, path);

            // agrifoglio nell'angolo
            using (var leaf = new SolidBrush(Color.FromArgb(255, 30, 125, 50)))
            {
                var stt = g.Save();
                g.TranslateTransform(LW - 22, 13); g.RotateTransform(-25); g.FillEllipse(leaf, -11, -3.5f, 11, 7); g.Restore(stt);
                stt = g.Save();
                g.TranslateTransform(LW - 22, 13); g.RotateTransform(20); g.FillEllipse(leaf, 0, -3.5f, 11, 7); g.Restore(stt);
            }
            using (var berry = new SolidBrush(Color.FromArgb(255, 215, 25, 35)))
            {
                g.FillEllipse(berry, LW - 26, 11, 5, 5); g.FillEllipse(berry, LW - 21.5f, 13.5f, 5, 5); g.FillEllipse(berry, LW - 24.5f, 15.5f, 4.5f, 4.5f);
            }

            // giradischi
            float vx = 56, vy = 56, vr = 44;
            using (var b = new SolidBrush(Color.FromArgb(255, 16, 16, 18))) g.FillEllipse(b, vx - vr, vy - vr, 2 * vr, 2 * vr);
            using (var p = new Pen(Color.FromArgb(255, 44, 44, 48), 0.8f))
                for (float r = vr - 3; r > 20; r -= 3) g.DrawEllipse(p, vx - r, vy - r, 2 * r, 2 * r);
            using (var b = new SolidBrush(Color.FromArgb(30, 255, 255, 255)))
            {
                g.FillPie(b, vx - vr + 2, vy - vr + 2, 2 * vr - 4, 2 * vr - 4, 200, 35);
                g.FillPie(b, vx - vr + 2, vy - vr + 2, 2 * vr - 4, 2 * vr - 4, 20, 35);
            }
            float lr = 19;
            var stv = g.Save();
            g.TranslateTransform(vx, vy);
            g.RotateTransform(spin);
            using (var clip = new GraphicsPath())
            {
                clip.AddEllipse(-lr, -lr, 2 * lr, 2 * lr);
                if (st.Cover != null)
                {
                    g.SetClip(clip);
                    g.DrawImage(st.Cover, new RectangleF(-lr, -lr, 2 * lr, 2 * lr));
                    g.ResetClip();
                }
                else
                {
                    using (var b = new SolidBrush(Color.FromArgb(255, 190, 25, 35))) g.FillPath(b, clip);
                    using (var p = new Pen(Color.FromArgb(255, 245, 210, 110), 1.6f)) { p.StartCap = p.EndCap = LineCap.Round; Art.DrawCrystal(g, p, 0, 0, 12, 0, 0); }
                }
                using (var p = new Pen(Color.FromArgb(200, 222, 182, 70), 1.2f)) g.DrawPath(p, clip);
            }
            g.Restore(stv);
            using (var b = new SolidBrush(Color.FromArgb(255, 20, 20, 20))) g.FillEllipse(b, vx - 2.2f, vy - 2.2f, 4.4f, 4.4f);
            // braccio del giradischi: si appoggia sul disco quando suona
            var sta = g.Save();
            g.TranslateTransform(100, 16);
            g.RotateTransform(arm * 30);
            using (var p = new Pen(Color.FromArgb(255, 210, 210, 215), 2.4f)) { p.StartCap = p.EndCap = LineCap.Round; g.DrawLine(p, 0, 0, 0, 40); }
            using (var b = new SolidBrush(Color.FromArgb(255, 222, 182, 70))) g.FillRectangle(b, -3, 38, 6, 8);
            g.Restore(sta);
            using (var b = new SolidBrush(Color.FromArgb(255, 222, 182, 70))) g.FillEllipse(b, 96, 12, 8, 8);

            // testi
            float tx = 116, tw = LW - tx - 12;
            string head = !st.HasSession ? "♫ RADIO DI NATALE" : st.Playing ? "♫ RADIO DI NATALE  •  IN ONDA" : "♫ RADIO DI NATALE  •  IN PAUSA";
            using (var b = new SolidBrush(Color.FromArgb(255, 235, 195, 85))) g.DrawString(head, fHead, b, tx, 10);
            string title = st.HasSession && st.Title.Length > 0 ? st.Title : "Canzoni di Natale";
            string artist = st.HasSession ? (st.Artist.Length > 0 ? st.Artist : "") : "Premi ▶ per aprire la playlist su Spotify";
            var tsz = g.MeasureString(title, fTitle);
            var oldClip = g.Clip;
            g.SetClip(new RectangleF(tx, 22, tw, 22));
            using (var b = new SolidBrush(Color.White))
            {
                if (tsz.Width <= tw) g.DrawString(title, fTitle, b, tx, 23);
                else
                {
                    float span = tsz.Width + 40, off = (Math.Max(0, marquee - 1.5f) * 28) % span;
                    g.DrawString(title, fTitle, b, tx - off, 23);
                    g.DrawString(title, fTitle, b, tx - off + span, 23);
                }
            }
            g.Clip = oldClip;
            using (var b = new SolidBrush(Color.FromArgb(255, 248, 222, 160)))
                g.DrawString(artist, fArtist, b, new RectangleF(tx, 44, tw, 16), new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap });

            // barra di avanzamento a bastoncino di zucchero
            float py = 64, pw = tw - 58;
            double pos = st.Pos;
            if (st.Playing && st.Stamp.Year > 2000) pos += (DateTime.UtcNow - st.Stamp).TotalSeconds;
            float frac = st.Dur > 1 ? (float)Math.Max(0, Math.Min(1, pos / st.Dur)) : 0;
            using (var path = RoundRect(tx, py, pw, 6, 3))
            {
                using (var b = new SolidBrush(Color.FromArgb(110, 0, 0, 0))) g.FillPath(b, path);
                if (frac > 0)
                {
                    var oc = g.Clip;
                    g.SetClip(path);
                    g.SetClip(new RectangleF(tx, py, pw * frac, 6), CombineMode.Intersect);
                    using (var b = new SolidBrush(Color.White)) g.FillRectangle(b, tx, py, pw, 6);
                    using (var p = new Pen(Color.FromArgb(255, 215, 30, 40), 2.6f))
                    {
                        float sh = (time * 12) % 8;
                        for (float x = tx - 10 + sh; x < tx + pw + 10; x += 8) g.DrawLine(p, x, py + 7, x + 6, py - 1);
                    }
                    g.Clip = oc;
                }
            }
            if (st.Dur > 1)
                using (var b = new SolidBrush(Color.FromArgb(220, 248, 222, 160)))
                    g.DrawString(Clock(pos) + " / " + Clock(st.Dur), fTime, b, tx + pw + 4, py - 5);

            // pulsanti
            for (int i = 0; i < 3; i++)
            {
                float bx = BtnX[i], r = BtnR(i);
                bool hv = hover == i;
                using (var path = new GraphicsPath())
                {
                    path.AddEllipse(bx - r, BtnY - r, 2 * r, 2 * r);
                    using (var pg = new PathGradientBrush(path))
                    {
                        pg.CenterPoint = new PointF(bx - r * 0.3f, BtnY - r * 0.35f);
                        pg.CenterColor = hv ? Color.FromArgb(255, 255, 240, 180) : Color.FromArgb(255, 250, 222, 130);
                        pg.SurroundColors = new[] { hv ? Color.FromArgb(255, 220, 160, 40) : Color.FromArgb(255, 190, 135, 30) };
                        g.FillPath(pg, path);
                    }
                    using (var p = new Pen(Color.FromArgb(160, 90, 60, 10), 1f)) g.DrawPath(p, path);
                }
                using (var b = new SolidBrush(Color.FromArgb(255, 20, 62, 36)))
                {
                    if (i == 1)
                    {
                        if (st.Playing) { g.FillRectangle(b, bx - 5, BtnY - 6, 3.6f, 12); g.FillRectangle(b, bx + 1.4f, BtnY - 6, 3.6f, 12); }
                        else g.FillPolygon(b, new[] { new PointF(bx - 4, BtnY - 7), new PointF(bx + 7, BtnY), new PointF(bx - 4, BtnY + 7) });
                    }
                    else
                    {
                        float dir = i == 0 ? -1 : 1;
                        g.FillPolygon(b, new[] { new PointF(bx - 4 * dir, BtnY - 5.5f), new PointF(bx + 3 * dir, BtnY), new PointF(bx - 4 * dir, BtnY + 5.5f) });
                        g.FillRectangle(b, dir > 0 ? bx + 3 : bx - 4.6f, BtnY - 5.5f, 1.8f, 11);
                    }
                }
            }

            // equalizzatore che balla con la musica
            float ex = 240, ebot = 103, ew = 8.5f, gap = 3.2f, emax = 24;
            for (int i = 0; i < eq.Length; i++)
            {
                float target = st.Playing
                    ? Math.Min(1, level * (0.45f + 0.55f * (float)(0.5 + 0.5 * Math.Sin(time * (5.3 + i * 1.7) + i * 2.1))) * 1.6f + beat * 0.3f)
                    : 0.06f;
                eq[i] += (target - eq[i]) * Math.Min(1, dt * (target > eq[i] ? 18 : 5));
                float h = Math.Max(2, eq[i] * emax);
                Color c = Art.BulbColors[i % 3 == 0 ? 0 : i % 3 == 1 ? 1 : 2];
                using (var b = new SolidBrush(c)) g.FillRectangle(b, ex + i * (ew + gap), ebot - h, ew, h);
                using (var b = new SolidBrush(Color.FromArgb(230, 255, 255, 255))) g.FillRectangle(b, ex + i * (ew + gap), ebot - h - 2.4f, ew, 1.8f);
            }

            Native.RECT wr;
            Native.GetWindowRect(Handle, out wr);
            cv.Present(Handle, wr.Left, wr.Top);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) cv.Dispose();
            base.Dispose(disposing);
        }
    }
}
