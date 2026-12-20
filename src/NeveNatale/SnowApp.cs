namespace NeveNatale
{
    // ================================================================== APPLICAZIONE
    partial class SnowApp : ApplicationContext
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
    }
}
