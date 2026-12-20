namespace NeveNatale
{
    partial class SnowApp
    {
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

        internal static void CheckHit(Surface s, Flake f, float bot, float obot, ref Surface hit, ref float hitY)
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
    }
}
