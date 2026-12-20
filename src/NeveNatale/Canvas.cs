namespace NeveNatale
{
    // ------------------------------------------------------------------ superficie di disegno a schermo intero (finestra layered)
    class Canvas : IDisposable
    {
        public int X, Y, W, H;
        public Bitmap Bmp;
        public Graphics G;
        IntPtr memDC, hBmp, oldBmp, bits;

        public Canvas(Rectangle r)
        {
            X = r.X; Y = r.Y; W = Math.Max(1, r.Width); H = Math.Max(1, r.Height);
            var bi = new Native.BITMAPINFOHEADER();
            bi.biSize = Marshal.SizeOf(typeof(Native.BITMAPINFOHEADER));
            bi.biWidth = W; bi.biHeight = -H; bi.biPlanes = 1; bi.biBitCount = 32;
            IntPtr screen = Native.GetDC(IntPtr.Zero);
            memDC = Native.CreateCompatibleDC(screen);
            hBmp = Native.CreateDIBSection(screen, ref bi, 0, out bits, IntPtr.Zero, 0);
            Native.ReleaseDC(IntPtr.Zero, screen);
            oldBmp = Native.SelectObject(memDC, hBmp);
            Bmp = new Bitmap(W, H, W * 4, PixelFormat.Format32bppPArgb, bits);
            G = Graphics.FromImage(Bmp);
            G.SmoothingMode = SmoothingMode.AntiAlias;
            G.InterpolationMode = InterpolationMode.NearestNeighbor;
            G.PixelOffsetMode = PixelOffsetMode.Half;
            G.CompositingQuality = CompositingQuality.HighSpeed;
            G.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            G.TranslateTransform(-X, -Y);   // si disegna in coordinate schermo
        }

        public void Present(IntPtr hwnd) { Present(hwnd, X, Y); }

        public void Present(IntPtr hwnd, int x, int y)
        {
            G.Flush(FlushIntention.Sync);
            var dst = new Native.POINT(x, y);
            var sz = new Native.SIZE(W, H);
            var src = new Native.POINT(0, 0);
            var bf = new Native.BLENDFUNCTION { BlendOp = 0, BlendFlags = 0, SourceConstantAlpha = 255, AlphaFormat = 1 };
            Native.UpdateLayeredWindow(hwnd, IntPtr.Zero, ref dst, ref sz, memDC, ref src, 0, ref bf, 2);
        }

        public void Dispose()
        {
            G.Dispose(); Bmp.Dispose();
            Native.SelectObject(memDC, oldBmp);
            Native.DeleteObject(hBmp);
            Native.DeleteDC(memDC);
        }
    }
}
