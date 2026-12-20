namespace NeveNatale
{
    // ------------------------------------------------------------------ finestra del giradischi (il disegno è in PlayerPainter)
    class PlayerForm : Form
    {
        readonly float S;
        readonly Canvas cv;
        readonly PlayerPainter painter = new PlayerPainter();
        int hover = -1;
        public event Action OpenPlaylist, Moved;

        public PlayerForm(float s)
        {
            S = s;
            int w = (int)Math.Ceiling(PlayerPainter.LW * s), h = (int)Math.Ceiling(PlayerPainter.LH * s);
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            AutoScaleMode = AutoScaleMode.None;
            Text = "Radio di Natale";
            Size = new Size(w, h);
            cv = new Canvas(new Rectangle(0, 0, w, h));
            cv.G.InterpolationMode = InterpolationMode.HighQualityBilinear;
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

        int HitButton(Point p) { return PlayerPainter.HitButton(p.X / S, p.Y / S); }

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
            Musica.Media.Command(b == 0 ? Musica.MediaCommand.Previous : b == 1 ? Musica.MediaCommand.PlayPause : Musica.MediaCommand.Next);
        }

        protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); hover = HitButton(e.Location); Cursor = hover >= 0 ? Cursors.Hand : Cursors.SizeAll; }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hover = -1; }

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            if (m.Msg == 0x0232 /*WM_EXITSIZEMOVE*/ && Moved != null) Moved();
        }

        public void Render(float dt, float level, float beat, float time)
        {
            var st = Musica.Media.State;
            painter.Advance(st, dt, level, beat, time);

            var g = cv.G;
            g.ResetTransform();
            g.Clear(Color.Transparent);
            g.ScaleTransform(S, S);
            painter.Draw(g, st, time, hover);

            Native.RECT wr;
            Native.GetWindowRect(Handle, out wr);
            cv.Present(Handle, wr.Left, wr.Top);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) { cv.Dispose(); painter.Dispose(); }
            base.Dispose(disposing);
        }
    }
}
