namespace NeveNatale
{
    partial class SnowApp
    {
        // ---------------------------------------------------- menu e icona
        static string Countdown() { return Calendario.Messaggio(DateTime.Today); }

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
            m.Opened += (s, e) => StackWindows();
            return m;
        }

        // ordine delle finestre in primo piano: menu (se aperto), neve, giradischi.
        // Va ripetuto mentre il menu è aperto, perché una finestra che ricompare torna davanti a tutte
        void StackWindows()
        {
            var menu = tray.ContextMenuStrip;
            if (menu == null || !menu.Visible) { PlaceAfter(overlay.Handle, new IntPtr(-1) /*HWND_TOPMOST*/); return; }
            PlaceAfter(overlay.Handle, menu.Handle);
            if (player != null && player.Visible) PlaceAfter(player.Handle, overlay.Handle);
        }

        static void PlaceAfter(IntPtr h, IntPtr above)
        {
            Native.SetWindowPos(h, above, 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0010 | 0x0200);   // senza spostare, ridimensionare o attivare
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
