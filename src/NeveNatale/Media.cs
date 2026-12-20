namespace NeveNatale.Musica
{
    using Windows.Foundation;
    using Windows.Media.Control;
    using Windows.Storage.Streams;
    using Session = Windows.Media.Control.GlobalSystemMediaTransportControlsSession;
    using SessionManager = Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager;

    // legge dai controlli multimediali di Windows cosa suona (Spotify desktop o web player nel browser)
    static class Media
    {
        const int CoverSize = 96;
        public static volatile MediaState State = new MediaState();
        static readonly ConcurrentQueue<MediaCommand> cmds = new ConcurrentQueue<MediaCommand>();
        static readonly AutoResetEvent wake = new AutoResetEvent(false);

        public static void Command(MediaCommand c) { cmds.Enqueue(c); wake.Set(); }

        public static void Start()
        {
            var t = new Thread(Run);
            t.IsBackground = true;
            t.Name = "NeveNatale-musica";
            t.Start();
        }

        static R Wait<R>(IAsyncOperation<R> op)
        {
            for (int i = 0; i < 300 && op.Status == AsyncStatus.Started; i++) Thread.Sleep(10);
            return op.Status == AsyncStatus.Completed ? op.GetResults() : default(R);
        }

        static bool IsPlaying(Session s)
        {
            return s.GetPlaybackInfo().PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
        }

        // tra più lettori aperti si preferisce Spotify, poi quello che sta suonando
        internal static int Score(string app, bool playing)
        {
            return ((app ?? "").ToLowerInvariant().Contains("spotify") ? 4 : 0) + (playing ? 2 : 0);
        }

        static Session Pick(SessionManager mgr)
        {
            Session best = null;
            int bestScore = -1;
            foreach (var s in mgr.GetSessions())
            {
                bool playing = false;
                try { playing = IsPlaying(s); } catch { }
                int score = Score(s.SourceAppUserModelId, playing);
                if (score > bestScore) { best = s; bestScore = score; }
            }
            return best;
        }

        static Bitmap ReadCover(IRandomAccessStreamReference r)
        {
            if (r == null) return null;
            try
            {
                using (var stream = Wait(r.OpenReadAsync()))
                {
                    if (stream == null || stream.Size == 0 || stream.Size > 8000000) return null;
                    uint n = (uint)stream.Size;
                    var bytes = new byte[n];
                    using (var reader = new DataReader(stream.GetInputStreamAt(0)))
                    {
                        Wait<uint>(reader.LoadAsync(n));
                        reader.ReadBytes(bytes);
                    }
                    using (var ms = new MemoryStream(bytes))
                    using (var img = Image.FromStream(ms)) return SquareCover(img);
                }
            }
            catch { return null; }
        }

        // ritaglio quadrato centrale (il web player a volte dà immagini rettangolari)
        internal static Bitmap SquareCover(Image img)
        {
            var bmp = new Bitmap(CoverSize, CoverSize, PixelFormat.Format32bppPArgb);
            using (var g = Graphics.FromImage(bmp))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                int side = Math.Min(img.Width, img.Height);
                g.DrawImage(img, new Rectangle(0, 0, CoverSize, CoverSize), new Rectangle((img.Width - side) / 2, (img.Height - side) / 2, side, side), GraphicsUnit.Pixel);
            }
            return bmp;
        }

        static void Run()
        {
            SessionManager mgr = null;
            var cover = new CoverCache();
            while (true)
            {
                try
                {
                    if (mgr == null) mgr = Wait(SessionManager.RequestAsync());
                    if (mgr == null) { Thread.Sleep(3000); continue; }
                    var s = RunCommands(mgr, Pick(mgr));
                    State = Read(s, cover);
                }
                catch (Exception ex) { Program.Log(ex); mgr = null; Thread.Sleep(3000); }
                wake.WaitOne(700);
            }
        }

        // esegue i comandi dei pulsanti; dopo ognuno ricontrolla qual è il lettore attivo
        static Session RunCommands(SessionManager mgr, Session s)
        {
            MediaCommand c;
            while (cmds.TryDequeue(out c))
            {
                if (s == null) continue;
                // non si aspetta la risposta: lo stato nuovo arriva con la lettura successiva
                if (c == MediaCommand.PlayPause) _ = s.TryTogglePlayPauseAsync();
                else if (c == MediaCommand.Next) _ = s.TrySkipNextAsync();
                else _ = s.TrySkipPreviousAsync();
                Thread.Sleep(300);
                s = Pick(mgr);
            }
            return s;
        }

        static MediaState Read(Session s, CoverCache cover)
        {
            var st = new MediaState();
            if (s == null) { cover.Clear(); return st; }
            st.HasSession = true;
            st.App = s.SourceAppUserModelId ?? "";
            st.Playing = IsPlaying(s);
            var p = Wait(s.TryGetMediaPropertiesAsync());
            if (p != null)
            {
                st.Title = p.Title ?? "";
                st.Artist = p.Artist ?? "";
                st.Cover = cover.For(st.App + "|" + st.Title + "|" + st.Artist, () => ReadCover(p.Thumbnail));
            }
            var tl = s.GetTimelineProperties();
            st.Pos = tl.Position.TotalSeconds;
            st.Dur = (tl.EndTime - tl.StartTime).TotalSeconds;
            st.Stamp = tl.LastUpdatedTime.UtcDateTime;
            return st;
        }
    }

    // tiene la copertina del brano corrente; se non è ancora arrivata riprova alla lettura dopo
    class CoverCache
    {
        string key;
        Bitmap cover;

        public Bitmap For(string song, Func<Bitmap> read)
        {
            if (song != key) { key = song; cover = null; }
            if (cover == null) cover = read();
            return cover;
        }

        public void Clear() { key = null; cover = null; }
    }
}
