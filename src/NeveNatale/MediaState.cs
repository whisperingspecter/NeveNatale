namespace NeveNatale.Musica
{
    enum MediaCommand { PlayPause, Next, Previous }

    // fotografia di cosa sta suonando
    class MediaState
    {
        public string Title = "", Artist = "", App = "";
        public bool Playing, HasSession;
        public Bitmap Cover;
        public double Pos, Dur;   // secondi
        public DateTime Stamp;    // momento (UTC) a cui si riferisce Pos

        // Windows aggiorna la posizione di rado: mentre suona la si stima dal tempo passato
        public double PositionAt(DateTime utc) { return Playing && Stamp.Year > 2000 ? Pos + (utc - Stamp).TotalSeconds : Pos; }

        public float Fraction(double pos) { return Dur > 1 ? (float)Math.Max(0, Math.Min(1, pos / Dur)) : 0; }
    }
}
