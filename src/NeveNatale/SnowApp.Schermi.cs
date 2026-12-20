namespace NeveNatale
{
    partial class SnowApp
    {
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
    }
}
