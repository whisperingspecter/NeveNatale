namespace NeveNatale
{
    partial class SnowApp
    {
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
                        f.Kind = FlakeKind.Clump;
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
                var f = new Flake { Kind = FlakeKind.Gift, GiftIdx = gi.Sprite, X = gx, Y = s.SurfaceY(gx) - 8 * S,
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
    }
}
