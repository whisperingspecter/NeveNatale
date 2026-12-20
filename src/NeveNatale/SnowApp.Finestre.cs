namespace NeveNatale
{
    partial class SnowApp
    {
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

        internal static List<int[]> Subtract(List<int[]> segs, int a, int b)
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
    }
}
