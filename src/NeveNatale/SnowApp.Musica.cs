namespace NeveNatale
{
    partial class SnowApp
    {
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
            try { Process.Start(new ProcessStartInfo(SpotifyLink.Best(cfg.Playlist, SpotifyLink.AppInstalled())) { UseShellExecute = true }); }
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
                            if (f.Kind == FlakeKind.Snow) f.VX += Rand(-28, 28) * S * (0.4f + f.Depth);
                }
                beatFlash = Math.Max(0, beatFlash - dt * 5);
                if (player.Visible) player.Render(dt, musicLevel, beatFlash, (float)now);
            }
            catch (Exception ex) { Program.Log(ex); }
        }
    }
}
