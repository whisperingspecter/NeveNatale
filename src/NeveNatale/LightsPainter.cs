namespace NeveNatale
{
    // ------------------------------------------------------------------ lampadine sul bordo della finestra attiva
    static class LightsPainter
    {
        public const int Chase = 0, Alternate = 1, Twinkle = 2, Breathe = 3, Music = 4;

        public static void Draw(Graphics g, Surface s, float S, float time, float music, float beat)
        {
            float width = s.Right - s.Left;
            if (width < 150 * S) return;
            float spacing = 34 * S;
            int n = (int)((width - 20 * S) / spacing) + 1;
            if (n < 2) return;
            float start = s.Left + (width - (n - 1) * spacing) / 2f;
            Wire(g, s, S, start, spacing, n);

            int mode = ModeAt(time, music), step = (int)(time / (mode == Music ? 0.12f : 0.45f));
            for (int k = 0; k < n; k++)
            {
                float x = start + k * spacing;
                if (s.Visible(x)) Bulb(g, x, s.Top, S, k % Art.BulbColors.Length, GlowOf(mode, k, step, time, music, beat));
            }
        }

        // con la musica le luci vanno a tempo, altrimenti cambiano gioco ogni 8 secondi
        internal static int ModeAt(float time, float music) { return music > 0.02f ? Music : (int)(time / 8f) % 4; }

        // alone della lampadina k (indice in Art.Glow), oppure -1 se è spenta
        internal static int GlowOf(int mode, int k, int step, float time, float music, float beat)
        {
            switch (mode)
            {
                case Chase: return (k + step) % 3 != 0 ? 0 : -1;
                case Alternate: return k % 2 == step % 2 ? 0 : -1;
                case Twinkle: return (k * 7919 + step * 104729) % 7 > 2 ? 0 : -1;
                case Breathe: return Math.Sin(time * 2 + k * 0.5) > 0 ? 0 : 1;
                default:
                    if (beat > 0.25f) return 2;                                        // colpo forte: tutte accese
                    if ((k * 7919 + step * 104729) % 100 >= music * 170) return -1;    // più volume, più lampadine
                    return music > 0.3f ? 0 : 1;
            }
        }

        // filo doppio intrecciato
        static void Wire(Graphics g, Surface s, float S, float start, float spacing, int n)
        {
            float top = s.Top;
            using (var wire = new Pen(Color.FromArgb(235, 22, 70, 36), 1.3f * S))
            using (var wire2 = new Pen(Color.FromArgb(200, 40, 105, 55), 1.0f * S))
                for (int k = 1; k < n; k++)
                {
                    float x0 = start + (k - 1) * spacing, x1 = start + k * spacing;
                    if (!s.Visible(x0) || !s.Visible(x1)) continue;
                    g.DrawBezier(wire, x0, top + S, x0 + spacing * 0.33f, top + 7 * S, x0 + spacing * 0.66f, top + 7 * S, x1, top + S);
                    g.DrawBezier(wire2, x0, top + 1.6f * S, x0 + spacing * 0.33f, top + 6.2f * S, x0 + spacing * 0.66f, top + 7.8f * S, x1, top + 1.6f * S);
                }
        }

        static void Bulb(Graphics g, float x, float top, float S, int color, int glow)
        {
            var bulb = Art.Bulb[color, glow >= 0 ? 0 : 1];
            float by = top + 1.2f * S, cy = by + bulb.Height * 0.55f;
            if (glow >= 0)
            {
                var gb = Art.Glow[color, glow];
                g.DrawImage(gb, new Rectangle((int)(x - gb.Width / 2), (int)(cy - gb.Height / 2), gb.Width, gb.Height));
            }
            g.DrawImage(bulb, new Rectangle((int)(x - bulb.Width / 2f), (int)by, bulb.Width, bulb.Height));
        }
    }
}
