// =====================================================================
//  NEVE DI NATALE - neve sul desktop di Windows
//  - la neve si posa sopra le finestre (solo dove il bordo è visibile)
//  - scrollando una finestra la sua neve cade giù
//  - spostando / chiudendo / minimizzando una finestra la neve cade
//  - luci natalizie sulla finestra attiva, Babbo Natale con slitta,
//    renne, striscione personalizzato e regali che si posano,
//    pupazzo di neve che si forma quando a terra c'è tanta neve,
//    vento col mouse e "spazzata" della neve passando veloci col cursore.
//  Si compila con: dotnet build (serve il .NET 10 SDK).
// =====================================================================
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;


namespace NeveNatale
{
    // ------------------------------------------------------------------ avvio
    static class Program
    {
        [STAThread]
        static void Main()
        {
            bool created;
            using (var mutex = new Mutex(true, "NeveNatale_IstanzaUnica_v1", out created))
            {
                if (!created)
                {
                    MessageBox.Show("Neve di Natale è già in esecuzione.\nCerca l'icona ❄ vicino all'orologio.", "Neve di Natale");
                    return;
                }
                Native.MakeDpiAware();
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.ThreadException += (s, e) => Log(e.Exception);
                AppDomain.CurrentDomain.UnhandledException += (s, e) => Log(e.ExceptionObject as Exception);
                Application.Run(new SnowApp());
            }
        }

        public static void Log(Exception ex)
        {
            try
            {
                Directory.CreateDirectory(Settings.Dir);
                File.AppendAllText(Path.Combine(Settings.Dir, "errori.log"),
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + ex + Environment.NewLine, Encoding.UTF8);
            }
            catch { }
        }
    }

    // ------------------------------------------------------------------ Win32
    static class Native
    {
        public const int WS_EX_TRANSPARENT = 0x20, WS_EX_TOOLWINDOW = 0x80, WS_EX_LAYERED = 0x80000,
                         WS_EX_NOACTIVATE = 0x08000000, WS_EX_TOPMOST = 0x8, WS_EX_APPWINDOW = 0x40000;
        public const int WS_CAPTION = 0x00C00000;

        [StructLayout(LayoutKind.Sequential)] public struct RECT { public int Left, Top, Right, Bottom; }
        [StructLayout(LayoutKind.Sequential)] public struct POINT { public int X, Y; public POINT(int x, int y) { X = x; Y = y; } }
        [StructLayout(LayoutKind.Sequential)] public struct SIZE { public int cx, cy; public SIZE(int x, int y) { cx = x; cy = y; } }
        [StructLayout(LayoutKind.Sequential, Pack = 1)] public struct BLENDFUNCTION { public byte BlendOp, BlendFlags, SourceConstantAlpha, AlphaFormat; }
        [StructLayout(LayoutKind.Sequential)]
        public struct BITMAPINFOHEADER
        {
            public int biSize, biWidth, biHeight; public short biPlanes, biBitCount;
            public int biCompression, biSizeImage, biXPelsPerMeter, biYPelsPerMeter, biClrUsed, biClrImportant;
        }
        [StructLayout(LayoutKind.Sequential)] public struct MSG { public IntPtr hwnd; public uint message; public IntPtr wParam, lParam; public uint time; public POINT pt; }
        [StructLayout(LayoutKind.Sequential)] public struct MSLLHOOKSTRUCT { public POINT pt; public uint mouseData, flags, time; public IntPtr extra; }

        public delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);
        public delegate IntPtr LowLevelProc(int code, IntPtr w, IntPtr l);

        [DllImport("user32.dll")] public static extern bool EnumWindows(EnumWindowsProc cb, IntPtr lParam);
        [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr h);
        [DllImport("user32.dll")] public static extern bool IsZoomed(IntPtr h);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetWindowTextLength(IntPtr h);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetClassName(IntPtr h, StringBuilder sb, int max);
        [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
        [DllImport("user32.dll", EntryPoint = "GetWindowLongW")] public static extern int GetWindowLong(IntPtr h, int idx);
        [DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(IntPtr h, int attr, out RECT r, int size);
        [DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(IntPtr h, int attr, out int v, int size);
        [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] public static extern bool GetCursorPos(out POINT p);
        [DllImport("user32.dll")] public static extern IntPtr GetDC(IntPtr h);
        [DllImport("user32.dll")] public static extern int ReleaseDC(IntPtr h, IntPtr dc);
        [DllImport("gdi32.dll")] public static extern IntPtr CreateCompatibleDC(IntPtr dc);
        [DllImport("gdi32.dll")] public static extern bool DeleteDC(IntPtr dc);
        [DllImport("gdi32.dll")] public static extern IntPtr SelectObject(IntPtr dc, IntPtr obj);
        [DllImport("gdi32.dll")] public static extern bool DeleteObject(IntPtr obj);
        [DllImport("gdi32.dll")] public static extern IntPtr CreateDIBSection(IntPtr dc, ref BITMAPINFOHEADER bmi, uint usage, out IntPtr bits, IntPtr section, uint offset);
        [DllImport("user32.dll")] public static extern bool UpdateLayeredWindow(IntPtr hwnd, IntPtr hdcDst, ref POINT pptDst, ref SIZE psize, IntPtr hdcSrc, ref POINT pptSrc, int crKey, ref BLENDFUNCTION pblend, int dwFlags);
        [DllImport("user32.dll")] public static extern IntPtr SetWindowsHookEx(int idHook, LowLevelProc fn, IntPtr hMod, uint threadId);
        [DllImport("user32.dll")] public static extern bool UnhookWindowsHookEx(IntPtr h);
        [DllImport("user32.dll")] public static extern IntPtr CallNextHookEx(IntPtr h, int code, IntPtr w, IntPtr l);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr GetModuleHandle(string name);
        [DllImport("kernel32.dll")] public static extern uint GetCurrentThreadId();
        [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
        [DllImport("user32.dll")] public static extern bool SetProcessDpiAwarenessContext(IntPtr v);
        [DllImport("user32.dll")] public static extern bool RegisterHotKey(IntPtr h, int id, uint mods, uint vk);
        [DllImport("user32.dll")] public static extern bool UnregisterHotKey(IntPtr h, int id);
        [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);
        [DllImport("user32.dll")] public static extern int GetMessage(out MSG m, IntPtr h, uint a, uint b);
        [DllImport("user32.dll")] public static extern bool TranslateMessage(ref MSG m);
        [DllImport("user32.dll")] public static extern IntPtr DispatchMessage(ref MSG m);
        [DllImport("user32.dll")] public static extern bool PostThreadMessage(uint tid, uint msg, IntPtr w, IntPtr l);
        [DllImport("user32.dll")] public static extern bool ReleaseCapture();
        [DllImport("user32.dll")] public static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr w, IntPtr l);

        public static void MakeDpiAware()
        {
            try { if (SetProcessDpiAwarenessContext(new IntPtr(-4))) return; } catch { }
            try { SetProcessDPIAware(); } catch { }
        }

        static readonly StringBuilder clsBuf = new StringBuilder(256);
        public static string ClassOf(IntPtr h)
        {
            clsBuf.Length = 0;
            GetClassName(h, clsBuf, 256);
            return clsBuf.ToString();
        }
    }

    // ------------------------------------------------------------------ hook rotellina (thread dedicato: non rallenta mai il mouse)
    static class MouseHook
    {
        public static readonly ConcurrentQueue<Point> Scrolls = new ConcurrentQueue<Point>();
        public static volatile bool Enabled = true;
        static Native.LowLevelProc proc = Hook;
        static IntPtr hook;
        static uint tid;

        public static void Start()
        {
            var th = new Thread(Run);
            th.IsBackground = true;
            th.Name = "NeveNatale-hook";
            th.Start();
        }

        static void Run()
        {
            tid = Native.GetCurrentThreadId();
            hook = Native.SetWindowsHookEx(14 /*WH_MOUSE_LL*/, proc, Native.GetModuleHandle(null), 0);
            Native.MSG m;
            while (Native.GetMessage(out m, IntPtr.Zero, 0, 0) > 0)
            {
                Native.TranslateMessage(ref m);
                Native.DispatchMessage(ref m);
            }
            if (hook != IntPtr.Zero) Native.UnhookWindowsHookEx(hook);
        }

        static IntPtr Hook(int code, IntPtr w, IntPtr l)
        {
            if (code >= 0 && Enabled)
            {
                int msg = w.ToInt32();
                if ((msg == 0x020A || msg == 0x020E) && Scrolls.Count < 64)
                {
                    var s = (Native.MSLLHOOKSTRUCT)Marshal.PtrToStructure(l, typeof(Native.MSLLHOOKSTRUCT));
                    Scrolls.Enqueue(new Point(s.pt.X, s.pt.Y));
                }
            }
            return Native.CallNextHookEx(hook, code, w, l);
        }

        public static void Stop()
        {
            if (tid != 0) Native.PostThreadMessage(tid, 0x0012 /*WM_QUIT*/, IntPtr.Zero, IntPtr.Zero);
        }
    }

    // ------------------------------------------------------------------ impostazioni
    class Settings
    {
        public int Intensity = 1;   // 0 leggera, 1 normale, 2 bufera
        public int Wind = 3;        // 0 nessuno, 1 leggero, 2 forte, 3 variabile
        public bool OnWindows = true, OnGround = true, Lights = true, Santa = true, Snowman = true, MouseWind = true;
        public string Banner = "Buon Natale!";
        public bool Player = true;
        public int PlayerX = int.MinValue, PlayerY = int.MinValue;
        public string Playlist = "https://open.spotify.com/search/canzoni%20natalizie";

        public static string Dir { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "NeveNatale"); } }
        static string FilePath { get { return Path.Combine(Dir, "impostazioni.ini"); } }

        static bool B(string v) { v = v.ToLowerInvariant(); return v == "1" || v == "si" || v == "sì" || v == "true"; }
        static string B(bool v) { return v ? "si" : "no"; }

        public static Settings Load()
        {
            var s = new Settings();
            try
            {
                if (!File.Exists(FilePath)) return s;
                foreach (var line in File.ReadAllLines(FilePath, Encoding.UTF8))
                {
                    if (line.StartsWith("#")) continue;
                    int i = line.IndexOf('=');
                    if (i <= 0) continue;
                    string k = line.Substring(0, i).Trim().ToLowerInvariant(), v = line.Substring(i + 1).Trim();
                    switch (k)
                    {
                        case "intensita": int.TryParse(v, out s.Intensity); break;
                        case "vento": int.TryParse(v, out s.Wind); break;
                        case "neve_finestre": s.OnWindows = B(v); break;
                        case "neve_terra": s.OnGround = B(v); break;
                        case "luci": s.Lights = B(v); break;
                        case "babbo_natale": s.Santa = B(v); break;
                        case "pupazzo": s.Snowman = B(v); break;
                        case "vento_mouse": s.MouseWind = B(v); break;
                        case "striscione": if (v.Length > 0) s.Banner = v; break;
                        case "radio": s.Player = B(v); break;
                        case "radio_x": int.TryParse(v, out s.PlayerX); break;
                        case "radio_y": int.TryParse(v, out s.PlayerY); break;
                        case "playlist": if (v.StartsWith("http") || v.StartsWith("spotify:")) s.Playlist = v; break;
                    }
                }
                s.Intensity = Math.Max(0, Math.Min(2, s.Intensity));
                s.Wind = Math.Max(0, Math.Min(3, s.Wind));
            }
            catch { }
            return s;
        }

        public void Save()
        {
            try
            {
                Directory.CreateDirectory(Dir);
                File.WriteAllLines(FilePath, new[] {
                    "# Neve di Natale - impostazioni (si possono cambiare anche dal menu dell'icona)",
                    "# intensita: 0 leggera, 1 normale, 2 bufera  |  vento: 0 nessuno, 1 leggero, 2 forte, 3 variabile",
                    "intensita=" + Intensity,
                    "vento=" + Wind,
                    "neve_finestre=" + B(OnWindows),
                    "neve_terra=" + B(OnGround),
                    "luci=" + B(Lights),
                    "babbo_natale=" + B(Santa),
                    "pupazzo=" + B(Snowman),
                    "vento_mouse=" + B(MouseWind),
                    "striscione=" + Banner,
                    "radio=" + B(Player),
                    "radio_x=" + PlayerX,
                    "radio_y=" + PlayerY,
                    "# playlist aperta dal tasto play quando non suona niente (link Spotify)",
                    "playlist=" + Playlist
                }, Encoding.UTF8);
            }
            catch { }
        }
    }

    static class AutoStart
    {
        const string Key = @"Software\Microsoft\Windows\CurrentVersion\Run", Name = "NeveDiNatale";
        public static bool Enabled
        {
            get { using (var k = Registry.CurrentUser.OpenSubKey(Key)) return k != null && k.GetValue(Name) != null; }
        }
        public static void Set(bool on)
        {
            using (var k = Registry.CurrentUser.CreateSubKey(Key))
            {
                if (on) k.SetValue(Name, "\"" + Application.ExecutablePath + "\"");
                else k.DeleteValue(Name, false);
            }
        }
    }

    // ------------------------------------------------------------------ modello
    class WinInfo { public IntPtr H; public Rectangle R; public bool CanHold; public float Radius; public int Inset; }
    class Gift { public float RelX; public int Sprite; }
    class Sparkle { public float X, Y, VX, VY, Life, Max; public int Col, Sz; }
    class SantaRun { public float X, Y, BaseY, T, Speed; public List<float> Drops = new List<float>(); }

    class Flake
    {
        public float X, Y, VX, VY, VT, Phase, SwayAmp, SwayFreq, Rot, RotSpeed, Depth;
        public int Kind;      // 0 fiocco, 1 grumo caduto da una finestra, 2 regalo
        public int SizeIdx, Sprite;
        public Surface Ignore; // superficie da cui è caduto: non ci riatterra
    }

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

    class Overlay : Form
    {
        public event Action<int> HotKey;
        public Overlay()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            AutoScaleMode = AutoScaleMode.None;
            Text = "Neve di Natale";
        }
        protected override CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                cp.ExStyle |= Native.WS_EX_LAYERED | Native.WS_EX_TRANSPARENT | Native.WS_EX_TOOLWINDOW | Native.WS_EX_NOACTIVATE | Native.WS_EX_TOPMOST;
                return cp;
            }
        }
        protected override bool ShowWithoutActivation { get { return true; } }
        protected override void OnPaintBackground(PaintEventArgs e) { }
        protected override void OnPaint(PaintEventArgs e) { }
        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x0312 && HotKey != null) HotKey(m.WParam.ToInt32());
            base.WndProc(ref m);
        }
    }

    // ------------------------------------------------------------------ menu in stile natalizio
    class XmasColors : ProfessionalColorTable
    {
        static readonly Color Bg = Color.FromArgb(20, 56, 34), Margin = Color.FromArgb(14, 42, 25),
                              Sel = Color.FromArgb(168, 28, 40), Gold = Color.FromArgb(212, 175, 55);
        public override Color ToolStripDropDownBackground { get { return Bg; } }
        public override Color ImageMarginGradientBegin { get { return Margin; } }
        public override Color ImageMarginGradientMiddle { get { return Margin; } }
        public override Color ImageMarginGradientEnd { get { return Margin; } }
        public override Color MenuBorder { get { return Gold; } }
        public override Color MenuItemBorder { get { return Gold; } }
        public override Color MenuItemSelected { get { return Sel; } }
        public override Color MenuItemSelectedGradientBegin { get { return Sel; } }
        public override Color MenuItemSelectedGradientEnd { get { return Sel; } }
        public override Color MenuItemPressedGradientBegin { get { return Sel; } }
        public override Color MenuItemPressedGradientEnd { get { return Sel; } }
        public override Color SeparatorDark { get { return Color.FromArgb(150, Gold); } }
        public override Color SeparatorLight { get { return Bg; } }
        public override Color CheckBackground { get { return Sel; } }
        public override Color CheckSelectedBackground { get { return Sel; } }
        public override Color CheckPressedBackground { get { return Sel; } }
    }

    class XmasRenderer : ToolStripProfessionalRenderer
    {
        public XmasRenderer() : base(new XmasColors()) { RoundedEdges = false; }
        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            if ((e.Item.Tag as string) == "header") e.TextColor = Color.FromArgb(245, 205, 95);
            else e.TextColor = e.Item.Selected ? Color.White : Color.FromArgb(245, 240, 225);
            base.OnRenderItemText(e);
        }
        protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
        {
            e.ArrowColor = Color.FromArgb(245, 205, 95);
            base.OnRenderArrow(e);
        }
        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
        {
            var r = e.ImageRectangle;
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var b = new SolidBrush(Color.FromArgb(168, 28, 40))) g.FillEllipse(b, r.Left + 1, r.Top + 1, r.Width - 2, r.Height - 2);
            using (var p = new Pen(Color.White, Math.Max(1.6f, r.Width / 9f)))
            {
                p.StartCap = p.EndCap = LineCap.Round;
                g.DrawLines(p, new[] {
                    new PointF(r.Left + r.Width * 0.27f, r.Top + r.Height * 0.52f),
                    new PointF(r.Left + r.Width * 0.44f, r.Top + r.Height * 0.70f),
                    new PointF(r.Left + r.Width * 0.75f, r.Top + r.Height * 0.32f) });
            }
        }
    }

    // ================================================================== MUSICA
    namespace Musica
    {
        using Windows.Foundation;
        using Windows.Media.Control;
        using Windows.Storage.Streams;

        class MediaState
        {
            public string Title = "", Artist = "", App = "";
            public bool Playing, HasSession;
            public Bitmap Cover;
            public double Pos, Dur;
            public DateTime Stamp;
        }

        // legge dai controlli multimediali di Windows cosa suona (Spotify desktop o web player nel browser)
        static class Media
        {
            public static volatile MediaState State = new MediaState();
            static readonly ConcurrentQueue<int> cmds = new ConcurrentQueue<int>();
            static readonly AutoResetEvent wake = new AutoResetEvent(false);
            public const int PlayPause = 1, Next = 2, Prev = 3;

            public static void Command(int c) { cmds.Enqueue(c); wake.Set(); }

            public static void Start()
            {
                var t = new Thread(Run);
                t.IsBackground = true;
                t.Name = "NeveNatale-musica";
                t.Start();
            }

            static R Wait<R>(IAsyncOperation<R> op)
            {
                for (int i = 0; i < 300 && op.Status == AsyncStatus.Started; i++) Thread.Sleep(10);
                return op.Status == AsyncStatus.Completed ? op.GetResults() : default(R);
            }

            static GlobalSystemMediaTransportControlsSession Pick(GlobalSystemMediaTransportControlsSessionManager mgr)
            {
                GlobalSystemMediaTransportControlsSession best = null;
                int bestScore = -1;
                foreach (var s in mgr.GetSessions())
                {
                    int score = 0;
                    string id = (s.SourceAppUserModelId ?? "").ToLowerInvariant();
                    if (id.Contains("spotify")) score += 4;
                    try { if (s.GetPlaybackInfo().PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing) score += 2; } catch { }
                    if (score > bestScore) { best = s; bestScore = score; }
                }
                return best;
            }

            static Bitmap ReadCover(IRandomAccessStreamReference r)
            {
                if (r == null) return null;
                try
                {
                    var stream = Wait(r.OpenReadAsync());
                    if (stream == null || stream.Size == 0 || stream.Size > 8000000) return null;
                    uint n = (uint)stream.Size;
                    var reader = new DataReader(stream.GetInputStreamAt(0));
                    Wait<uint>(reader.LoadAsync(n));
                    var bytes = new byte[n];
                    reader.ReadBytes(bytes);
                    using (var ms = new MemoryStream(bytes))
                    using (var img = Image.FromStream(ms))
                    {
                        var bmp = new Bitmap(96, 96, PixelFormat.Format32bppPArgb);
                        using (var g = Graphics.FromImage(bmp))
                        {
                            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                            // ritaglio quadrato centrale (il web player a volte dà immagini rettangolari)
                            int side = Math.Min(img.Width, img.Height);
                            g.DrawImage(img, new Rectangle(0, 0, 96, 96), new Rectangle((img.Width - side) / 2, (img.Height - side) / 2, side, side), GraphicsUnit.Pixel);
                        }
                        return bmp;
                    }
                }
                catch { return null; }
            }

            static void Run()
            {
                GlobalSystemMediaTransportControlsSessionManager mgr = null;
                string lastKey = null;
                Bitmap cover = null;
                while (true)
                {
                    try
                    {
                        if (mgr == null) mgr = Wait(GlobalSystemMediaTransportControlsSessionManager.RequestAsync());
                        if (mgr == null) { Thread.Sleep(3000); continue; }
                        var s = Pick(mgr);
                        int c;
                        while (cmds.TryDequeue(out c))
                        {
                            if (s == null) continue;
                            if (c == PlayPause) s.TryTogglePlayPauseAsync();
                            else if (c == Next) s.TrySkipNextAsync();
                            else if (c == Prev) s.TrySkipPreviousAsync();
                            Thread.Sleep(300);
                            s = Pick(mgr);
                        }
                        var st = new MediaState();
                        if (s != null)
                        {
                            st.HasSession = true;
                            st.App = s.SourceAppUserModelId ?? "";
                            st.Playing = s.GetPlaybackInfo().PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
                            var p = Wait(s.TryGetMediaPropertiesAsync());
                            if (p != null)
                            {
                                st.Title = p.Title ?? "";
                                st.Artist = p.Artist ?? "";
                                string key = st.App + "|" + st.Title + "|" + st.Artist;
                                if (key != lastKey) { lastKey = key; cover = null; }
                                if (cover == null) cover = ReadCover(p.Thumbnail);
                                st.Cover = cover;
                            }
                            var tl = s.GetTimelineProperties();
                            st.Pos = tl.Position.TotalSeconds;
                            st.Dur = (tl.EndTime - tl.StartTime).TotalSeconds;
                            st.Stamp = tl.LastUpdatedTime.UtcDateTime;
                        }
                        else { lastKey = null; cover = null; }
                        State = st;
                    }
                    catch (Exception ex) { Program.Log(ex); mgr = null; Thread.Sleep(3000); }
                    wake.WaitOne(700);
                }
            }
        }

        // volume istantaneo dell'uscita audio di Windows (per far ballare luci ed equalizzatore)
        static class AudioMeter
        {
            [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class MMDeviceEnumeratorCo { }

            [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
            interface IMMDeviceEnumerator
            {
                [PreserveSig] int EnumAudioEndpoints(int flow, int mask, out IntPtr devices);
                [PreserveSig] int GetDefaultAudioEndpoint(int flow, int role, out IMMDevice dev);
            }

            [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
            interface IMMDevice
            {
                [PreserveSig] int Activate(ref Guid iid, int ctx, IntPtr p, [MarshalAs(UnmanagedType.IUnknown)] out object o);
            }

            [ComImport, Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
            interface IAudioMeterInformation
            {
                [PreserveSig] int GetPeakValue(out float v);
            }

            static IAudioMeterInformation meter;
            static double nextTry, refreshAt;

            public static float Peak(double now)
            {
                if (meter != null && now > refreshAt) meter = null;   // segue il cambio cuffie/casse
                if (meter == null)
                {
                    if (now < nextTry) return 0;
                    nextTry = now + 5;
                    try
                    {
                        var en = (IMMDeviceEnumerator)new MMDeviceEnumeratorCo();
                        IMMDevice dev;
                        if (en.GetDefaultAudioEndpoint(0, 1, out dev) != 0 || dev == null) return 0;
                        Guid iid = typeof(IAudioMeterInformation).GUID;
                        object o;
                        if (dev.Activate(ref iid, 23, IntPtr.Zero, out o) != 0) return 0;
                        meter = (IAudioMeterInformation)o;
                        refreshAt = now + 15;
                    }
                    catch { return 0; }
                }
                try
                {
                    float v;
                    if (meter.GetPeakValue(out v) != 0) { meter = null; return 0; }
                    return v;
                }
                catch { meter = null; return 0; }
            }
        }
    }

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

    // ================================================================== APPLICAZIONE
    class SnowApp : ApplicationContext
    {
        readonly Settings cfg;
        readonly Overlay overlay;
        Canvas canvas;
        readonly NotifyIcon tray;
        readonly System.Windows.Forms.Timer timer;
        readonly Random rnd = new Random();
        readonly Stopwatch sw = Stopwatch.StartNew();
        double lastT, nextEnum, nextTopmost;
        float time, S;

        readonly List<Flake> flakes = new List<Flake>();
        readonly Dictionary<IntPtr, Surface> surfs = new Dictionary<IntPtr, Surface>();
        readonly List<Surface> surfList = new List<Surface>();
        readonly List<Surface> grounds = new List<Surface>();
        readonly List<WinInfo> wins = new List<WinInfo>();
        readonly List<Sparkle> sparkles = new List<Sparkle>();
        Rectangle virt;
        Rectangle[] screens = new Rectangle[0];
        string screenSig = "";
        volatile bool displayChanged;
        readonly Native.EnumWindowsProc enumCb;

        bool paused, hiddenFullscreen, wasCleared;
        IntPtr fgHwnd;
        Native.POINT lastMouse; bool haveMouse;
        float wind, gustTime, gustValue, spawnAcc, sparkAcc;
        SantaRun santa; double nextSanta;
        Bitmap banner; string bannerText;

        PlayerForm player;
        System.Windows.Forms.Timer musicTimer;
        float musicLevel, musicAvg, beatFlash;
        double lastBeat, lastMusicT;

        ToolStripMenuItem miPause, miHeader, miAuto;
        ToolStripMenuItem[] miIntensity, miWind;

        public SnowApp()
        {
            cfg = Settings.Load();
            using (var g = Graphics.FromHwnd(IntPtr.Zero)) S = Math.Max(1f, Math.Min(3f, g.DpiX / 96f));
            Art.Build(S);
            enumCb = EnumWin;

            overlay = new Overlay();
            Rebuild();
            overlay.Bounds = virt;
            overlay.HotKey += OnHotKey;
            overlay.Show();
            Native.RegisterHotKey(overlay.Handle, 1, 0x2 | 0x1 | 0x4000, (uint)'N');  // Ctrl+Alt+N pausa
            Native.RegisterHotKey(overlay.Handle, 2, 0x2 | 0x1 | 0x4000, (uint)'B');  // Ctrl+Alt+B Babbo Natale

            SystemEvents.DisplaySettingsChanged += OnDisplayChanged;
            MouseHook.Start();

            tray = new NotifyIcon();
            tray.Icon = Art.MakeIcon();
            tray.Text = TrayText();
            tray.ContextMenuStrip = BuildMenu();
            tray.Visible = true;
            tray.DoubleClick += (s, e) => TogglePause();
            tray.ShowBalloonTip(5000, "Neve di Natale ❄", Countdown() + "\nScrolla una finestra per far cadere la sua neve.\nCtrl+Alt+N pausa · Ctrl+Alt+B Babbo Natale", ToolTipIcon.None);

            Musica.Media.Start();
            player = new PlayerForm(S);
            player.Location = PlayerStartPos();
            player.ContextMenuStrip = tray.ContextMenuStrip;
            player.OpenPlaylist += OpenPlaylist;
            player.Moved += () => { cfg.PlayerX = player.Left; cfg.PlayerY = player.Top; cfg.Save(); };
            if (cfg.Player) player.Show();
            musicTimer = new System.Windows.Forms.Timer();
            musicTimer.Interval = 33;
            musicTimer.Tick += MusicTick;
            musicTimer.Start();

            nextSanta = 25;
            foreach (var a in Environment.GetCommandLineArgs())
                if (a.Equals("/babbo", StringComparison.OrdinalIgnoreCase)) nextSanta = 3;   // fa passare subito Babbo Natale
            timer = new System.Windows.Forms.Timer();
            timer.Interval = 25;
            timer.Tick += Tick;
            timer.Start();
        }

        float Rand(float a, float b) { return a + (float)rnd.NextDouble() * (b - a); }

        // ---------------------------------------------------- musica
        Point PlayerStartPos()
        {
            var wa = Screen.PrimaryScreen.WorkingArea;
            var p = new Point(cfg.PlayerX, cfg.PlayerY);
            foreach (var sc in Screen.AllScreens)
                if (cfg.PlayerX != int.MinValue && sc.WorkingArea.Contains(p.X + 40, p.Y + 20)) return p;
            return new Point(wa.Right - player.Width - (int)(24 * S), wa.Bottom - player.Height - (int)(40 * S));
        }

        void OpenPlaylist()
        {
            try { Process.Start(new ProcessStartInfo(cfg.Playlist) { UseShellExecute = true }); }
            catch (Exception ex) { Program.Log(ex); }
        }

        void MusicTick(object sender, EventArgs e)
        {
            try
            {
                double now = sw.Elapsed.TotalSeconds;
                float dt = (float)Math.Min(0.1, now - lastMusicT);
                lastMusicT = now;
                var st = Musica.Media.State;
                float peak = st.Playing ? Musica.AudioMeter.Peak(now) : 0;
                musicLevel = Math.Max(peak, musicLevel - dt * 1.4f);
                musicAvg += (peak - musicAvg) * Math.Min(1, dt * 1.5f);
                if (st.Playing && peak > musicAvg * 1.35f + 0.04f && now - lastBeat > 0.22)
                {
                    lastBeat = now;
                    beatFlash = 1;
                    if (!paused)   // sul colpo di grancassa la neve fa un piccolo balzo
                        foreach (var f in flakes)
                            if (f.Kind == 0) f.VX += Rand(-28, 28) * S * (0.4f + f.Depth);
                }
                beatFlash = Math.Max(0, beatFlash - dt * 5);
                if (player.Visible) player.Render(dt, musicLevel, beatFlash, (float)now);
            }
            catch (Exception ex) { Program.Log(ex); }
        }

        // ---------------------------------------------------- schermi
        void OnDisplayChanged(object sender, EventArgs e) { displayChanged = true; }

        static string ScreenSignature()
        {
            var sb = new StringBuilder();
            foreach (var sc in Screen.AllScreens) sb.Append(sc.Bounds).Append(sc.WorkingArea).Append('|');
            return sb.ToString();
        }

        void Rebuild()
        {
            virt = SystemInformation.VirtualScreen;
            if (canvas != null) canvas.Dispose();
            canvas = new Canvas(virt);
            var all = Screen.AllScreens;
            screens = new Rectangle[all.Length];
            var oldGrounds = new List<Surface>(grounds);
            grounds.Clear();
            for (int i = 0; i < all.Length; i++)
            {
                screens[i] = all[i].Bounds;
                var wa = all[i].WorkingArea;
                var gs = new Surface(new IntPtr(-100 - i), wa, wa.Bottom, 24 * S, true, 0, 0);
                gs.Vis.Add(new[] { wa.Left, wa.Right });
                // conserva la neve a terra se lo schermo non è cambiato
                foreach (var og in oldGrounds)
                    if (og.Rect == wa) { gs.H = og.H; gs.Gifts = og.Gifts; gs.SnowmanP = og.SnowmanP; gs.SnowmanX = og.SnowmanX; }
                grounds.Add(gs);
            }
            screenSig = ScreenSignature();
            wasCleared = false;
        }

        // ---------------------------------------------------- finestre
        bool EnumWin(IntPtr h, IntPtr l)
        {
            if (h == overlay.Handle) return true;
            if (!Native.IsWindowVisible(h) || Native.IsIconic(h)) return true;
            if (player != null && h == player.Handle)   // anche sul giradischi si posa la neve
            {
                Native.RECT pr;
                Native.GetWindowRect(h, out pr);
                var prc = Rectangle.FromLTRB(pr.Left, pr.Top, pr.Right, pr.Bottom);
                var psc = Screen.FromPoint(new Point(prc.Left + prc.Width / 2, prc.Top + 2)).Bounds;
                // il pannello del giradischi ha angoli di raggio 18 ed è rientrato di 1,5 dal bordo della finestra
                wins.Add(new WinInfo { H = h, R = prc, CanHold = prc.Top > psc.Top + 4, Radius = 18 * S, Inset = (int)Math.Round(1.5f * S) });
                return true;
            }
            int cloaked;
            if (Native.DwmGetWindowAttribute(h, 14 /*DWMWA_CLOAKED*/, out cloaked, 4) == 0 && cloaked != 0) return true;
            int ex = Native.GetWindowLong(h, -20);
            if ((ex & Native.WS_EX_TRANSPARENT) != 0) return true;
            if ((ex & Native.WS_EX_TOOLWINDOW) != 0 && (ex & Native.WS_EX_APPWINDOW) == 0) return true;
            if (Native.GetWindowTextLength(h) == 0) return true;
            string cls = Native.ClassOf(h);
            if (cls == "Progman" || cls == "WorkerW" || cls == "Shell_TrayWnd" || cls == "Shell_SecondaryTrayWnd") return true;
            Native.RECT r;
            if (Native.DwmGetWindowAttribute(h, 9 /*DWMWA_EXTENDED_FRAME_BOUNDS*/, out r, 16) != 0) Native.GetWindowRect(h, out r);
            var rc = Rectangle.FromLTRB(r.Left, r.Top, r.Right, r.Bottom);
            if (rc.Width < 60 || rc.Height < 30) return true;
            var scr = Screen.FromPoint(new Point(rc.Left + rc.Width / 2, rc.Top + 2)).Bounds;
            var w = new WinInfo { H = h, R = rc };
            // una finestra massimizzata (bordo in cima allo schermo) non trattiene neve: la neve le cade davanti fino a terra
            w.CanHold = !Native.IsZoomed(h) && rc.Top > scr.Top + 4 && rc.Top < scr.Bottom - 40 && rc.Width >= 100;
            if (w.CanHold) w.Radius = WindowRadius(h);
            wins.Add(w);
            return true;
        }

        static List<int[]> Subtract(List<int[]> segs, int a, int b)
        {
            var res = new List<int[]>(segs.Count + 1);
            foreach (var s in segs)
            {
                if (b <= s[0] || a >= s[1]) { res.Add(s); continue; }
                if (a > s[0]) res.Add(new[] { s[0], a });
                if (b < s[1]) res.Add(new[] { b, s[1] });
            }
            return res;
        }

        // Windows 11 arrotonda gli angoli delle finestre (8 px, 4 px se "piccoli", 0 se l'app li vuole squadrati)
        static readonly bool isWin11 = DetectWin11();
        static bool DetectWin11()
        {
            try
            {
                using (var k = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion"))
                {
                    int build;
                    return k != null && int.TryParse(k.GetValue("CurrentBuildNumber") as string, out build) && build >= 22000;
                }
            }
            catch { return false; }
        }

        float WindowRadius(IntPtr h)
        {
            if (!isWin11) return 0;
            int pref;
            if (Native.DwmGetWindowAttribute(h, 33 /*DWMWA_WINDOW_CORNER_PREFERENCE*/, out pref, 4) == 0)
            {
                if (pref == 1) return 0;          // squadrati
                if (pref == 3) return 4 * S;      // arrotondati piccoli
            }
            return 8 * S;
        }

        bool IsFullscreen(IntPtr h)
        {
            if (h == IntPtr.Zero || Native.IsZoomed(h)) return false;
            // la finestra trasparente della neve copre tutto lo schermo: se finisce in primo piano non è "un film"
            if (h == overlay.Handle || (player != null && h == player.Handle)) return false;
            string cls = Native.ClassOf(h);
            if (cls == "Progman" || cls == "WorkerW" || cls == "Shell_TrayWnd") return false;
            if ((Native.GetWindowLong(h, -16) & Native.WS_CAPTION) == Native.WS_CAPTION) return false;
            Native.RECT r;
            if (!Native.GetWindowRect(h, out r)) return false;
            var rc = Rectangle.FromLTRB(r.Left, r.Top, r.Right, r.Bottom);
            var b = Screen.FromRectangle(rc).Bounds;
            return rc.Left <= b.Left && rc.Top <= b.Top && rc.Right >= b.Right && rc.Bottom >= b.Bottom;
        }

        void RefreshWindows()
        {
            wins.Clear();
            Native.EnumWindows(enumCb, IntPtr.Zero);   // ordine Z: dalla più in alto alla più in basso
            fgHwnd = Native.GetForegroundWindow();
            hiddenFullscreen = IsFullscreen(fgHwnd);

            foreach (var s in surfList) s.Seen = false;
            for (int i = 0; i < wins.Count; i++)
            {
                var w = wins[i];
                if (!w.CanHold) continue;
                Surface s;
                if (surfs.TryGetValue(w.H, out s))
                {
                    if (s.Rect != w.R)
                    {
                        bool sameTop = s.Rect.Left == w.R.Left && s.Rect.Top == w.R.Top && s.Rect.Width == w.R.Width;
                        if (sameTop) s.Rect = w.R;              // ridimensionata solo dal basso: la neve resta
                        else { Shake(s, s.Left, s.Right, 0); s.Reset(w.R, w.R.Top, w.Radius, w.Inset); } // spostata: la neve cade
                    }
                }
                else
                {
                    s = new Surface(w.H, w.R, w.R.Top, 14 * S, false, w.Radius, w.Inset);
                    surfs[w.H] = s;
                }
                s.Seen = true;
                // parti del bordo superiore coperte da finestre sopra: lì la neve non si posa
                var vis = new List<int[]> { new[] { w.R.Left, w.R.Right } };
                int top = w.R.Top;
                for (int j = 0; j < i && vis.Count > 0; j++)
                {
                    var o = wins[j].R;
                    if (o.Top < top + 1 && o.Bottom > top - (int)(6 * S)) vis = Subtract(vis, o.Left, o.Right);
                }
                s.Vis = vis;
            }

            var dead = new List<IntPtr>();
            foreach (var kv in surfs) if (!kv.Value.Seen) dead.Add(kv.Key);
            foreach (var h in dead)
            {
                var s = surfs[h];
                Shake(s, s.Left, s.Right, 0);   // chiusa / minimizzata / massimizzata: la neve cade
                surfs.Remove(h);
            }
            surfList.Clear();
            surfList.AddRange(surfs.Values);
        }

        WinInfo TopWindowAt(Point p)
        {
            foreach (var w in wins) if (w.R.Contains(p)) return w;
            return null;
        }

        // ---------------------------------------------------- la neve cade da una superficie
        void Shake(Surface s, float x0, float x1, float pushVX)
        {
            int i0 = s.Cell(x0), i1 = s.Cell(x1 - 1);
            float total = 0;
            for (int i = i0; i <= i1; i++) total += s.H[i];
            if (total > 0.5f && flakes.Count < 4000)
            {
                int budget = Math.Min(450, (int)(total * Surface.CELL / (6f * S * S)) + 1);
                float per = total / budget, acc = 0;
                for (int i = i0; i <= i1; i++)
                {
                    float h = s.H[i];
                    acc += h;
                    while (acc >= per)
                    {
                        acc -= per;
                        var f = new Flake();
                        f.Kind = 1;
                        f.SizeIdx = Math.Min(3, (int)(h / (4 * S)) + rnd.Next(2));
                        f.X = s.Left + i * Surface.CELL + Rand(0, Surface.CELL);
                        f.Y = s.BaseAt(f.X) - Rand(0, h);
                        f.VX = pushVX + Rand(-55, 55) * S;
                        f.VY = -Rand(0, 90) * S;
                        f.Ignore = s;
                        flakes.Add(f);
                    }
                    s.H[i] = 0;
                }
            }
            for (int k = s.Gifts.Count - 1; k >= 0; k--)
            {
                var gi = s.Gifts[k];
                float gx = s.Left + gi.RelX;
                if (gx < x0 || gx >= x1) continue;
                var f = new Flake { Kind = 2, Sprite = gi.Sprite, X = gx, Y = s.SurfaceY(gx) - 8 * S,
                                    VX = pushVX * 0.5f + Rand(-40, 40) * S, VY = -Rand(60, 140) * S, Ignore = s };
                flakes.Add(f);
                s.Gifts.RemoveAt(k);
            }
        }

        void ShakeEverything()
        {
            foreach (var s in surfList) Shake(s, s.Left, s.Right, 0);
            foreach (var g in grounds) Shake(g, g.Left, g.Right, 0);
        }

        // ---------------------------------------------------- ciclo principale
        void Tick(object sender, EventArgs e)
        {
            try
            {
                double now = sw.Elapsed.TotalSeconds;
                float dt = (float)Math.Min(0.05, now - lastT);
                lastT = now;
                time += dt;

                if (displayChanged) { displayChanged = false; Rebuild(); }
                if (now >= nextTopmost)
                {
                    nextTopmost = now + 2;
                    Native.SetWindowPos(overlay.Handle, new IntPtr(-1), 0, 0, 0, 0, 0x0002 | 0x0001 | 0x0010 | 0x0200);
                    if (ScreenSignature() != screenSig) Rebuild();
                    tray.Text = TrayText();
                }
                if (now >= nextEnum) { RefreshWindows(); nextEnum = now + 0.12; }
                // anche il giradischi si fa da parte durante film e giochi a schermo intero
                bool wantPlayer = cfg.Player && !hiddenFullscreen;
                if (wantPlayer != player.Visible) { if (wantPlayer) player.Show(); else player.Hide(); }

                if (hiddenFullscreen)   // film / giochi a schermo intero: la neve si fa da parte
                {
                    Point dummy; while (MouseHook.Scrolls.TryDequeue(out dummy)) { }
                    if (!wasCleared) { canvas.G.Clear(Color.Transparent); canvas.Present(overlay.Handle); wasCleared = true; }
                    return;
                }
                wasCleared = false;
                Step(dt);
                Render();
            }
            catch (Exception ex) { Program.Log(ex); }
        }

        int TargetFlakes()
        {
            float area = (float)virt.Width * virt.Height / (1920f * 1080f);
            area = Math.Max(0.7f, Math.Min(2.5f, area));
            int baseN = cfg.Intensity == 0 ? 130 : cfg.Intensity == 1 ? 320 : 760;
            return (int)(baseN * area);
        }

        void SpawnFlake()
        {
            int total = 0;
            foreach (var r in screens) total += r.Width;
            int pick = rnd.Next(Math.Max(1, total));
            Rectangle b = screens.Length > 0 ? screens[0] : virt;
            foreach (var r in screens) { if (pick < r.Width) { b = r; break; } pick -= r.Width; }

            var f = new Flake();
            float t = (float)Math.Pow(rnd.NextDouble(), 1.8);
            f.SizeIdx = Math.Min(Art.BaseSizes.Length - 1, (int)(t * Art.BaseSizes.Length));
            f.Depth = f.SizeIdx / (float)(Art.BaseSizes.Length - 1);
            f.X = Rand(b.Left - 40 * S, b.Right + 40 * S);
            f.Y = b.Top - Rand(8, 40) * S;
            f.VT = (28 + f.Depth * 80) * S * Rand(0.85f, 1.15f);
            f.VY = f.VT;
            f.VX = wind;
            f.Phase = Rand(0, 6.28f);
            f.SwayAmp = Rand(6, 22) * S * (0.6f + f.Depth * 0.6f);
            f.SwayFreq = Rand(0.8f, 2.2f);
            f.Rot = Rand(0, 60);
            f.RotSpeed = Rand(-45, 45);
            flakes.Add(f);
        }

        void UpdateWind(float dt)
        {
            float target;
            switch (cfg.Wind)
            {
                case 0: target = 0; break;
                case 1: target = 14; break;
                case 2: target = 55; break;
                default:
                    target = (float)(Math.Sin(time * 0.11) * 22 + Math.Sin(time * 0.37 + 1) * 10);
                    gustTime -= dt;
                    if (gustTime <= -Rand(12, 35)) { gustTime = Rand(2, 4); gustValue = Rand(-90, 90); }
                    if (gustTime > 0) target += gustValue;
                    break;
            }
            wind += (target * S - wind) * Math.Min(1, dt * 0.6f);
        }

        void Step(float dt)
        {
            UpdateWind(dt);

            // rotellina: la neve di quella finestra cade
            Point sp;
            while (MouseHook.Scrolls.TryDequeue(out sp))
            {
                var w = TopWindowAt(sp);
                Surface s;
                if (w != null && surfs.TryGetValue(w.H, out s)) Shake(s, s.Left, s.Right, 0);
            }

            // mouse: vento + spazzata
            Native.POINT mp;
            Native.GetCursorPos(out mp);
            if (haveMouse && dt > 0)
            {
                float mvx = (mp.X - lastMouse.X) / dt, mvy = (mp.Y - lastMouse.Y) / dt;
                float speed = (float)Math.Sqrt(mvx * mvx + mvy * mvy);
                if (cfg.MouseWind && speed > 60 * S)
                {
                    float R = 130 * S, R2 = R * R;
                    foreach (var f in flakes)
                    {
                        if (f.Kind != 0) continue;
                        float dx = f.X - mp.X, dy = f.Y - mp.Y, d2 = dx * dx + dy * dy;
                        if (d2 > R2) continue;
                        float fall = 1 - (float)Math.Sqrt(d2) / R;
                        f.VX = Math.Max(-700 * S, Math.Min(700 * S, f.VX + mvx * 0.05f * fall));
                        f.VY = Math.Max(-250 * S, f.VY + mvy * 0.03f * fall);
                    }
                }
                if (speed > 1100 * S)   // passata veloce sopra un cumulo: lo spazza via
                {
                    float half = 18 * S;
                    foreach (var s in surfList) TrySweep(s, mp, mvx, half);
                    foreach (var s in grounds) TrySweep(s, mp, mvx, half);
                }
            }
            lastMouse = mp; haveMouse = true;

            // nuovi fiocchi (all'avvio comincia a nevicare piano piano)
            int target = TargetFlakes(), snowCount = 0;
            foreach (var f in flakes) if (f.Kind == 0) snowCount++;
            spawnAcc = Math.Min(8, spawnAcc + dt * target / 7f);
            while (spawnAcc >= 1 && snowCount < target) { spawnAcc -= 1; SpawnFlake(); snowCount++; }

            float landBoost = cfg.Intensity == 2 ? 1.25f : 1f;
            int last;
            for (int i = flakes.Count - 1; i >= 0; i--)
            {
                var f = flakes[i];
                float oy = f.Y, rad;
                if (f.Kind == 0)
                {
                    f.VY += (f.VT - f.VY) * Math.Min(1, dt * 2f);
                    f.VX += (wind * (0.4f + f.Depth * 0.8f) - f.VX) * Math.Min(1, dt * 0.9f);
                    f.Phase += f.SwayFreq * dt;
                    f.X += (f.VX + (float)Math.Sin(f.Phase) * f.SwayAmp) * dt;
                    f.Y += f.VY * dt;
                    f.Rot += f.RotSpeed * dt;
                    if (f.Rot >= 360) f.Rot -= 360; else if (f.Rot < 0) f.Rot += 360;
                    rad = Art.BaseSizes[f.SizeIdx] * S * 0.25f;
                }
                else
                {
                    float term = (f.Kind == 2 ? 240 : 320) * S;
                    f.VY = Math.Min(f.VY + 560 * S * dt, term);
                    f.VX *= (float)Math.Pow(0.35, dt);
                    f.X += (f.VX + wind * 0.3f) * dt;
                    f.Y += f.VY * dt;
                    rad = f.Kind == 2 ? 6 * S : 1.5f * S;
                }

                bool remove = false;
                if (f.VY > 0)
                {
                    Surface hit = null; float hitY = float.MaxValue;
                    float bot = f.Y + rad, obot = oy + rad;
                    if (cfg.OnWindows) foreach (var s in surfList) CheckHit(s, f, bot, obot, ref hit, ref hitY);
                    if (cfg.OnGround) foreach (var s in grounds) CheckHit(s, f, bot, obot, ref hit, ref hitY);
                    if (hit != null) { Land(f, hit, landBoost); remove = true; }
                }
                if (!remove && f.Y > virt.Bottom + 40 * S) remove = true;
                if (!remove)
                {
                    if (f.X < virt.Left - 80 * S) f.X = virt.Right + 60 * S;
                    else if (f.X > virt.Right + 80 * S) f.X = virt.Left - 60 * S;
                }
                if (remove)
                {
                    last = flakes.Count - 1;
                    flakes[i] = flakes[last];
                    flakes.RemoveAt(last);
                }
            }

            foreach (var s in surfList) s.Relax(dt, 0.02f * S);
            foreach (var g in grounds)
            {
                g.Relax(dt, 0.008f * S);
                UpdateSnowman(g, dt);
            }

            UpdateSanta(dt);
            for (int i = sparkles.Count - 1; i >= 0; i--)
            {
                var p = sparkles[i];
                p.Life += dt; p.X += p.VX * dt; p.Y += p.VY * dt;
                if (p.Life >= p.Max) { sparkles[i] = sparkles[sparkles.Count - 1]; sparkles.RemoveAt(sparkles.Count - 1); }
            }
        }

        void TrySweep(Surface s, Native.POINT mp, float mvx, float half)
        {
            if (mp.X < s.Left || mp.X >= s.Right || !s.Visible(mp.X)) return;
            float h = s.HeightAt(mp.X);
            if (h < 1) return;
            float baseY = s.BaseAt(mp.X);
            if (mp.Y < baseY - h - 6 * S || mp.Y > baseY + 4 * S) return;
            Shake(s, mp.X - half, mp.X + half, mvx * 0.35f);
        }

        static void CheckHit(Surface s, Flake f, float bot, float obot, ref Surface hit, ref float hitY)
        {
            if (f.X < s.Left || f.X >= s.Right || s == f.Ignore) return;
            float sy = s.SurfaceY(f.X);
            if (obot <= sy + 0.5f && bot >= sy && sy < hitY && s.Visible(f.X)) { hit = s; hitY = sy; }
        }

        void Land(Flake f, Surface s, float boost)
        {
            if (f.Kind == 2)
            {
                s.Gifts.Add(new Gift { RelX = f.X - s.Left, Sprite = f.Sprite });
                int max = s.Ground ? 7 : 4;
                while (s.Gifts.Count > max) s.Gifts.RemoveAt(0);
                return;
            }
            float amt = f.Kind == 0 ? (1.0f + Art.BaseSizes[f.SizeIdx] * 0.35f) * boost : (0.6f + f.SizeIdx * 0.45f);
            s.Deposit(f.X, amt * S);
        }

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
        static bool IsChristmasTime()
        {
            var d = DateTime.Today;
            return d.Month == 12 && (d.Day == 24 || d.Day == 25);
        }

        void ScheduleSanta() { nextSanta = time + (IsChristmasTime() ? Rand(60, 120) : Rand(150, 330)); }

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
                flakes.Add(new Flake { Kind = 2, Sprite = rnd.Next(Art.Gifts.Length),
                    X = santa.X + 12 * S, Y = santa.Y - 40 * S, VX = santa.Speed * 0.35f, VY = -30 * S });
            }
            float bw = banner != null ? banner.Width : 0;
            if (santa.X - bw - 120 * S > virt.Right) { santa = null; ScheduleSanta(); }
        }

        void EnsureBanner()
        {
            if (banner != null && bannerText == cfg.Banner) return;
            if (banner != null) banner.Dispose();
            bannerText = cfg.Banner;
            using (var font = new Font("Georgia", 19 * S, FontStyle.Bold | FontStyle.Italic, GraphicsUnit.Pixel))
            {
                SizeF sz;
                using (var tmp = new Bitmap(1, 1))
                using (var tg = Graphics.FromImage(tmp)) sz = tg.MeasureString(bannerText, font);
                int w = (int)(sz.Width + 56 * S), h = (int)(sz.Height + 14 * S);
                banner = new Bitmap(w, h, PixelFormat.Format32bppPArgb);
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
                    var fmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                    using (var b = new SolidBrush(Color.FromArgb(150, 60, 0, 0))) g.DrawString(bannerText, font, b, new RectangleF(1.5f * S, 1.5f * S, w, h), fmt);
                    using (var b = new SolidBrush(Color.FromArgb(255, 222, 120))) g.DrawString(bannerText, font, b, new RectangleF(0, 0, w, h), fmt);
                }
            }
        }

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

        // ---------------------------------------------------- menu e icona
        static int DaysToChristmas()
        {
            var today = DateTime.Today;
            var xmas = new DateTime(today.Year, 12, 25);
            if (today > xmas) xmas = xmas.AddYears(1);
            return (xmas - today).Days;
        }

        static string Countdown()
        {
            var d = DateTime.Today;
            if (d.Month == 12 && d.Day == 25) return "Buon Natale!";
            if (d.Month == 12 && d.Day == 24) return "È la Vigilia di Natale!";
            if (d.Month == 12 && d.Day > 25) return "Buone Feste!";
            if (d.Month == 1 && d.Day <= 6) return "Buone Feste e buon anno!";
            int n = DaysToChristmas();
            return n == 1 ? "Domani è Natale!" : "Mancano " + n + " giorni a Natale";
        }

        string TrayText()
        {
            string t = "Neve di Natale ❄ " + Countdown() + (paused ? " (in pausa)" : "");
            return t.Length > 63 ? t.Substring(0, 63) : t;
        }

        ToolStripMenuItem Item(string text, bool check, EventHandler click)
        {
            var mi = new ToolStripMenuItem(text);
            mi.Checked = check;
            mi.Click += click;
            return mi;
        }

        ContextMenuStrip BuildMenu()
        {
            ToolStripManager.Renderer = new XmasRenderer();
            var m = new ContextMenuStrip();
            m.RenderMode = ToolStripRenderMode.ManagerRenderMode;
            m.Font = new Font("Segoe UI", 10f);
            m.ShowImageMargin = false;
            m.ShowCheckMargin = true;

            miHeader = new ToolStripMenuItem("★ " + Countdown() + " ★");
            miHeader.Tag = "header";
            miHeader.Font = new Font("Segoe UI", 10.5f, FontStyle.Bold);
            m.Items.Add(miHeader);
            m.Items.Add(new ToolStripSeparator());

            miPause = Item("Pausa   (Ctrl+Alt+N)", false, (s, e) => TogglePause());
            m.Items.Add(miPause);

            var intens = new ToolStripMenuItem("❄  Quanta neve");
            string[] iNames = { "Leggera", "Normale", "Bufera!" };
            miIntensity = new ToolStripMenuItem[3];
            for (int i = 0; i < 3; i++)
            {
                int v = i;
                miIntensity[i] = Item(iNames[i], cfg.Intensity == i, (s, e) => { cfg.Intensity = v; for (int k = 0; k < 3; k++) miIntensity[k].Checked = k == v; cfg.Save(); });
                intens.DropDownItems.Add(miIntensity[i]);
            }
            m.Items.Add(intens);

            var wnd = new ToolStripMenuItem("≋  Vento");
            string[] wNames = { "Nessuno", "Leggero", "Forte", "Variabile (raffiche)" };
            miWind = new ToolStripMenuItem[4];
            for (int i = 0; i < 4; i++)
            {
                int v = i;
                miWind[i] = Item(wNames[i], cfg.Wind == i, (s, e) => { cfg.Wind = v; for (int k = 0; k < 4; k++) miWind[k].Checked = k == v; cfg.Save(); });
                wnd.DropDownItems.Add(miWind[i]);
            }
            m.Items.Add(wnd);
            m.Items.Add(new ToolStripSeparator());

            m.Items.Add(Toggle("Neve sopra le finestre", () => cfg.OnWindows, v => { cfg.OnWindows = v; if (!v) foreach (var s in surfList) Shake(s, s.Left, s.Right, 0); }));
            m.Items.Add(Toggle("Neve a terra", () => cfg.OnGround, v => { cfg.OnGround = v; if (!v) foreach (var s in grounds) Shake(s, s.Left, s.Right, 0); }));
            m.Items.Add(Toggle("Luci sulla finestra attiva", () => cfg.Lights, v => cfg.Lights = v));
            m.Items.Add(Toggle("Babbo Natale di passaggio", () => cfg.Santa, v => cfg.Santa = v));
            m.Items.Add(Toggle("Pupazzo di neve", () => cfg.Snowman, v => cfg.Snowman = v));
            m.Items.Add(Toggle("Vento col mouse", () => cfg.MouseWind, v => cfg.MouseWind = v));
            m.Items.Add(new ToolStripSeparator());

            m.Items.Add(Toggle("♫  Radio di Natale (giradischi)", () => cfg.Player, v => { cfg.Player = v; if (v) player.Show(); else player.Hide(); }));
            m.Items.Add(Item("♫  Apri la playlist natalizia su Spotify", false, (s, e) => OpenPlaylist()));
            m.Items.Add(new ToolStripSeparator());
            m.Items.Add(Item("☃  Chiama Babbo Natale   (Ctrl+Alt+B)", false, (s, e) => CallSanta()));
            m.Items.Add(Item("✶  Fai cadere tutta la neve", false, (s, e) => ShakeEverything()));
            m.Items.Add(Item("✎  Testo dello striscione…", false, (s, e) => EditBanner()));
            m.Items.Add(new ToolStripSeparator());

            miAuto = Item("Avvia con Windows", false, (s, e) =>
            {
                try { AutoStart.Set(!AutoStart.Enabled); } catch (Exception ex) { Program.Log(ex); }
                miAuto.Checked = AutoStart.Enabled;
            });
            m.Items.Add(miAuto);
            m.Items.Add(Item("Esci", false, (s, e) => Quit()));

            m.Opening += (s, e) =>
            {
                miHeader.Text = "★ " + Countdown() + " ★";
                try { miAuto.Checked = AutoStart.Enabled; } catch { }
            };
            return m;
        }

        ToolStripMenuItem Toggle(string text, Func<bool> get, Action<bool> set)
        {
            var mi = new ToolStripMenuItem(text);
            mi.Checked = get();
            mi.Click += (s, e) => { set(!get()); mi.Checked = get(); cfg.Save(); };
            return mi;
        }

        void CallSanta()
        {
            if (paused) TogglePause();
            if (santa == null) StartSanta();
        }

        void EditBanner()
        {
            string v = Microsoft.VisualBasic.Interaction.InputBox(
                "Cosa deve scrivere lo striscione trainato da Babbo Natale?", "Neve di Natale", cfg.Banner);
            if (string.IsNullOrEmpty(v)) return;
            cfg.Banner = v.Trim();
            cfg.Save();
            CallSanta();
        }

        void OnHotKey(int id)
        {
            if (id == 1) TogglePause();
            else if (id == 2) CallSanta();
        }

        void TogglePause()
        {
            paused = !paused;
            miPause.Checked = paused;
            MouseHook.Enabled = !paused;
            if (paused)
            {
                timer.Stop();
                canvas.G.Clear(Color.Transparent);
                canvas.Present(overlay.Handle);
            }
            else
            {
                Point dummy; while (MouseHook.Scrolls.TryDequeue(out dummy)) { }
                lastT = sw.Elapsed.TotalSeconds;
                haveMouse = false;
                timer.Start();
            }
            tray.Text = TrayText();
        }

        void Quit()
        {
            timer.Stop();
            musicTimer.Stop();
            player.Close();
            MouseHook.Stop();
            SystemEvents.DisplaySettingsChanged -= OnDisplayChanged;
            Native.UnregisterHotKey(overlay.Handle, 1);
            Native.UnregisterHotKey(overlay.Handle, 2);
            tray.Visible = false;
            tray.Dispose();
            overlay.Close();
            canvas.Dispose();
            ExitThread();
        }
    }
}
