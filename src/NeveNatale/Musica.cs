namespace NeveNatale
{
    // ================================================================== MUSICA
    namespace Musica
    {
        using Windows.Foundation;
        using Windows.Media.Control;
        using Windows.Storage.Streams;

        class MediaState
        {
            public string Title = "", Artist = "", App = "";
            public bool Playing, HasSession;
            public Bitmap Cover;
            public double Pos, Dur;
            public DateTime Stamp;
        }

        // legge dai controlli multimediali di Windows cosa suona (Spotify desktop o web player nel browser)
        static class Media
        {
            public static volatile MediaState State = new MediaState();
            static readonly ConcurrentQueue<int> cmds = new ConcurrentQueue<int>();
            static readonly AutoResetEvent wake = new AutoResetEvent(false);
            public const int PlayPause = 1, Next = 2, Prev = 3;

            public static void Command(int c) { cmds.Enqueue(c); wake.Set(); }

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

            static GlobalSystemMediaTransportControlsSession Pick(GlobalSystemMediaTransportControlsSessionManager mgr)
            {
                GlobalSystemMediaTransportControlsSession best = null;
                int bestScore = -1;
                foreach (var s in mgr.GetSessions())
                {
                    int score = 0;
                    string id = (s.SourceAppUserModelId ?? "").ToLowerInvariant();
                    if (id.Contains("spotify")) score += 4;
                    try { if (s.GetPlaybackInfo().PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing) score += 2; } catch { }
                    if (score > bestScore) { best = s; bestScore = score; }
                }
                return best;
            }

            static Bitmap ReadCover(IRandomAccessStreamReference r)
            {
                if (r == null) return null;
                try
                {
                    var stream = Wait(r.OpenReadAsync());
                    if (stream == null || stream.Size == 0 || stream.Size > 8000000) return null;
                    uint n = (uint)stream.Size;
                    var reader = new DataReader(stream.GetInputStreamAt(0));
                    Wait<uint>(reader.LoadAsync(n));
                    var bytes = new byte[n];
                    reader.ReadBytes(bytes);
                    using (var ms = new MemoryStream(bytes))
                    using (var img = Image.FromStream(ms))
                    {
                        var bmp = new Bitmap(96, 96, PixelFormat.Format32bppPArgb);
                        using (var g = Graphics.FromImage(bmp))
                        {
                            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                            // ritaglio quadrato centrale (il web player a volte dà immagini rettangolari)
                            int side = Math.Min(img.Width, img.Height);
                            g.DrawImage(img, new Rectangle(0, 0, 96, 96), new Rectangle((img.Width - side) / 2, (img.Height - side) / 2, side, side), GraphicsUnit.Pixel);
                        }
                        return bmp;
                    }
                }
                catch { return null; }
            }

            static void Run()
            {
                GlobalSystemMediaTransportControlsSessionManager mgr = null;
                string lastKey = null;
                Bitmap cover = null;
                while (true)
                {
                    try
                    {
                        if (mgr == null) mgr = Wait(GlobalSystemMediaTransportControlsSessionManager.RequestAsync());
                        if (mgr == null) { Thread.Sleep(3000); continue; }
                        var s = Pick(mgr);
                        int c;
                        while (cmds.TryDequeue(out c))
                        {
                            if (s == null) continue;
                            if (c == PlayPause) s.TryTogglePlayPauseAsync();
                            else if (c == Next) s.TrySkipNextAsync();
                            else if (c == Prev) s.TrySkipPreviousAsync();
                            Thread.Sleep(300);
                            s = Pick(mgr);
                        }
                        var st = new MediaState();
                        if (s != null)
                        {
                            st.HasSession = true;
                            st.App = s.SourceAppUserModelId ?? "";
                            st.Playing = s.GetPlaybackInfo().PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
                            var p = Wait(s.TryGetMediaPropertiesAsync());
                            if (p != null)
                            {
                                st.Title = p.Title ?? "";
                                st.Artist = p.Artist ?? "";
                                string key = st.App + "|" + st.Title + "|" + st.Artist;
                                if (key != lastKey) { lastKey = key; cover = null; }
                                if (cover == null) cover = ReadCover(p.Thumbnail);
                                st.Cover = cover;
                            }
                            var tl = s.GetTimelineProperties();
                            st.Pos = tl.Position.TotalSeconds;
                            st.Dur = (tl.EndTime - tl.StartTime).TotalSeconds;
                            st.Stamp = tl.LastUpdatedTime.UtcDateTime;
                        }
                        else { lastKey = null; cover = null; }
                        State = st;
                    }
                    catch (Exception ex) { Program.Log(ex); mgr = null; Thread.Sleep(3000); }
                    wake.WaitOne(700);
                }
            }
        }

        // volume istantaneo dell'uscita audio di Windows (per far ballare luci ed equalizzatore)
        static class AudioMeter
        {
            [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class MMDeviceEnumeratorCo { }

            [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
            interface IMMDeviceEnumerator
            {
                [PreserveSig] int EnumAudioEndpoints(int flow, int mask, out IntPtr devices);
                [PreserveSig] int GetDefaultAudioEndpoint(int flow, int role, out IMMDevice dev);
            }

            [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
            interface IMMDevice
            {
                [PreserveSig] int Activate(ref Guid iid, int ctx, IntPtr p, [MarshalAs(UnmanagedType.IUnknown)] out object o);
            }

            [ComImport, Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
            interface IAudioMeterInformation
            {
                [PreserveSig] int GetPeakValue(out float v);
            }

            static IAudioMeterInformation meter;
            static double nextTry, refreshAt;

            public static float Peak(double now)
            {
                if (meter != null && now > refreshAt) meter = null;   // segue il cambio cuffie/casse
                if (meter == null)
                {
                    if (now < nextTry) return 0;
                    nextTry = now + 5;
                    try
                    {
                        var en = (IMMDeviceEnumerator)new MMDeviceEnumeratorCo();
                        IMMDevice dev;
                        if (en.GetDefaultAudioEndpoint(0, 1, out dev) != 0 || dev == null) return 0;
                        Guid iid = typeof(IAudioMeterInformation).GUID;
                        object o;
                        if (dev.Activate(ref iid, 23, IntPtr.Zero, out o) != 0) return 0;
                        meter = (IAudioMeterInformation)o;
                        refreshAt = now + 15;
                    }
                    catch { return 0; }
                }
                try
                {
                    float v;
                    if (meter.GetPeakValue(out v) != 0) { meter = null; return 0; }
                    return v;
                }
                catch { meter = null; return 0; }
            }
        }
    }
}
