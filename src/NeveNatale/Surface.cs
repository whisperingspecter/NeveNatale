namespace NeveNatale
{
    class Surface
    {
        public const int CELL = 3;
        public IntPtr Hwnd; public bool Ground; public Rectangle Rect;
        public int Left, Right, Top; public float Cap; public float[] H;
        public float Radius;      // raggio degli angoli arrotondati del bordo
        public float[] Lump;      // piccole irregolarità fisse della superficie della neve
        public List<int[]> Vis = new List<int[]>();
        public List<Gift> Gifts = new List<Gift>();
        public bool Seen;
        public float SnowmanP, SnowmanX;
        static readonly Random lumpRnd = new Random();

        public Surface(IntPtr h, Rectangle r, int top, float cap, bool ground, float radius, int inset)
        {
            Hwnd = h; Ground = ground; Cap = cap;
            Reset(r, top, radius, inset);
        }

        public void Reset(Rectangle r, int top, float radius, int inset)
        {
            Rect = r; Left = r.Left + inset; Right = r.Right - inset; Top = top + inset;
            Radius = Math.Max(0, Math.Min(radius, (Right - Left) / 2f));
            H = new float[Math.Max(1, (Right - Left + CELL - 1) / CELL)];
            Lump = new float[H.Length];
            for (int i = 0; i < Lump.Length; i++) Lump[i] = (float)(lumpRnd.NextDouble() * 2 - 1);
            for (int pass = 0; pass < 3; pass++)
                for (int i = 1; i < Lump.Length - 1; i++) Lump[i] = (Lump[i - 1] + Lump[i] * 2 + Lump[i + 1]) / 4f;
            for (int i = 0; i < Lump.Length; i++) Lump[i] *= 2.2f;
            Gifts.Clear();
        }

        // altezza del bordo nel punto x: piatta al centro, scende lungo la curva degli angoli
        public float BaseAt(float x)
        {
            if (Radius <= 0.5f) return Top;
            float dx = Math.Min(x - Left, Right - x);
            if (dx >= Radius) return Top;
            if (dx < 0) dx = 0;
            float u = Radius - dx;
            return Top + Radius - (float)Math.Sqrt(Math.Max(0, Radius * Radius - u * u));
        }
        public float SurfaceY(float x) { return BaseAt(x) - HeightAt(x); }

        public int Cell(float x) { int i = (int)((x - Left) / CELL); return i < 0 ? 0 : (i >= H.Length ? H.Length - 1 : i); }
        public float HeightAt(float x) { return H[Cell(x)]; }
        public bool Visible(float x)
        {
            for (int k = 0; k < Vis.Count; k++) if (x >= Vis[k][0] && x < Vis[k][1]) return true;
            return false;
        }
        // agli angoli la neve è più bassa (cumulo arrotondato), come su un tetto
        public float CapAt(int i)
        {
            if (Ground) return Cap;
            float dist = (Math.Min(i, H.Length - 1 - i) + 0.5f) * CELL;
            float c = Math.Min(Cap, 1.5f + dist * 0.45f);
            // sulla curva dell'angolo la pendenza è forte: lì la neve scivola via e ne resta poca
            if (Radius > 0.5f && dist < Radius) c = Math.Min(c, 0.3f + Cap * (float)Math.Pow(dist / Radius, 1.6));
            return c;
        }
        void Add(int i, float a) { if (i >= 0 && i < H.Length) H[i] = Math.Min(CapAt(i), H[i] + a); }
        public void Deposit(float x, float amt)
        {
            int i = Cell(x);
            Add(i, amt * 0.5f); Add(i - 1, amt * 0.25f); Add(i + 1, amt * 0.25f);
        }
        public float Average()
        {
            float t = 0; for (int i = 0; i < H.Length; i++) t += H[i];
            return t / H.Length;
        }
        public void Relax(float dt, float melt)
        {
            const float repose = 1.3f;
            for (int i = 0; i < H.Length - 1; i++)
            {
                float d = H[i] - H[i + 1];
                if (d > repose) { float m = (d - repose) * 0.3f; H[i] -= m; H[i + 1] += m; }
                else if (d < -repose) { float m = (-d - repose) * 0.3f; H[i + 1] -= m; H[i] += m; }
            }
            float mm = melt * dt;
            for (int i = 0; i < H.Length; i++)
            {
                float c = CapAt(i);
                float v = H[i] - mm;
                H[i] = v < 0 ? 0 : (v > c ? c : v);
            }
        }
    }
}
