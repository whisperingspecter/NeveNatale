namespace NeveNatale
{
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
}
