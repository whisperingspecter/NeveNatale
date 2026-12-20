namespace NeveNatale
{
    // ------------------------------------------------------------------ modello
    class WinInfo { public IntPtr H; public Rectangle R; public bool CanHold; public float Radius; public int Inset; }
    class Gift { public float RelX; public int Sprite; }
    class Sparkle { public float X, Y, VX, VY, Life, Max; public int Col, Sz; }
    class SantaRun { public float X, Y, BaseY, T, Speed; public List<float> Drops = new List<float>(); }

    class Flake
    {
        public float X, Y, VX, VY, VT, Phase, SwayAmp, SwayFreq, Rot, RotSpeed, Depth;
        public int Kind;      // 0 fiocco, 1 grumo caduto da una finestra, 2 regalo
        public int SizeIdx, Sprite;
        public Surface Ignore; // superficie da cui è caduto: non ci riatterra
    }
}
