namespace NeveNatale
{
    // ------------------------------------------------------------------ modello
    class WinInfo { public IntPtr H; public Rectangle R; public bool CanHold; public float Radius; public int Inset; }
    class Gift { public float RelX; public int Sprite; }
    class Sparkle { public float X, Y, VX, VY, Life, Max; public int Col, Sz; }
    class SantaRun { public float X, Y, BaseY, T, Speed; public List<float> Drops = new List<float>(); }

    enum FlakeKind { Snow, Clump, Gift }   // fiocco, grumo caduto da una finestra, regalo

    class Flake
    {
        public float X, Y, VX, VY, VT, Phase, SwayAmp, SwayFreq, Rot, RotSpeed, Depth;
        public FlakeKind Kind;
        public int SizeIdx, GiftIdx;
        public Surface Ignore; // superficie da cui è caduto: non ci riatterra

        public Bitmap Sprite()
        {
            switch (Kind)
            {
                case FlakeKind.Snow: return Art.Flakes[SizeIdx][((int)(Rot / 10f)) % 6];
                case FlakeKind.Clump: return Art.Clumps[SizeIdx];
                default: return Art.Gifts[GiftIdx];
            }
        }

        // sposta il fiocco di dt secondi e restituisce il suo raggio (serve per sapere dove tocca)
        public float Move(float dt, float wind, float S)
        {
            if (Kind == FlakeKind.Snow)   // scende dondolando, portato dal vento
            {
                VY += (VT - VY) * Math.Min(1, dt * 2f);
                VX += (wind * (0.4f + Depth * 0.8f) - VX) * Math.Min(1, dt * 0.9f);
                Phase += SwayFreq * dt;
                X += (VX + (float)Math.Sin(Phase) * SwayAmp) * dt;
                Y += VY * dt;
                Rot += RotSpeed * dt;
                if (Rot >= 360) Rot -= 360; else if (Rot < 0) Rot += 360;
                return Art.BaseSizes[SizeIdx] * S * 0.25f;
            }
            // grumi e regali cadono per gravità, fino a una velocità massima
            float term = (Kind == FlakeKind.Gift ? 240 : 320) * S;
            VY = Math.Min(VY + 560 * S * dt, term);
            VX *= (float)Math.Pow(0.35, dt);
            X += (VX + wind * 0.3f) * dt;
            Y += VY * dt;
            return Kind == FlakeKind.Gift ? 6 * S : 1.5f * S;
        }
    }
}
