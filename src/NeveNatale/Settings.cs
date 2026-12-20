namespace NeveNatale
{
    // ------------------------------------------------------------------ impostazioni
    class Settings
    {
        public int Intensity = 1;   // 0 leggera, 1 normale, 2 bufera
        public int Wind = 3;        // 0 nessuno, 1 leggero, 2 forte, 3 variabile
        public bool OnWindows = true, OnGround = true, Lights = true, Santa = true, Snowman = true, MouseWind = true;
        public string Banner = "Buon Natale!";
        public bool Player = true;
        public int PlayerX = int.MinValue, PlayerY = int.MinValue;
        public string Playlist = "https://open.spotify.com/search/canzoni%20natalizie";

        public static string Dir { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "NeveNatale"); } }
        static string FilePath { get { return Path.Combine(Dir, "impostazioni.ini"); } }

        static bool B(string v) { v = v.ToLowerInvariant(); return v == "1" || v == "si" || v == "sì" || v == "true"; }
        static string B(bool v) { return v ? "si" : "no"; }
        // un numero illeggibile lascia il valore che c'era
        static void N(string v, ref int valore) { int n; if (int.TryParse(v, out n)) valore = n; }

        public static Settings Load()
        {
            var s = new Settings();
            try
            {
                if (File.Exists(FilePath)) s.Leggi(File.ReadAllLines(FilePath, Encoding.UTF8));
            }
            catch { }
            return s;
        }

        public void Save()
        {
            try
            {
                Directory.CreateDirectory(Dir);
                File.WriteAllLines(FilePath, Righe(), Encoding.UTF8);
            }
            catch { }
        }

        // applica le righe "chiave=valore"; quelle che non conosce le ignora
        public void Leggi(IEnumerable<string> righe)
        {
            foreach (var line in righe)
            {
                if (line.StartsWith("#")) continue;
                int i = line.IndexOf('=');
                if (i <= 0) continue;
                string k = line.Substring(0, i).Trim().ToLowerInvariant(), v = line.Substring(i + 1).Trim();
                switch (k)
                {
                    case "intensita": N(v, ref Intensity); break;
                    case "vento": N(v, ref Wind); break;
                    case "neve_finestre": OnWindows = B(v); break;
                    case "neve_terra": OnGround = B(v); break;
                    case "luci": Lights = B(v); break;
                    case "babbo_natale": Santa = B(v); break;
                    case "pupazzo": Snowman = B(v); break;
                    case "vento_mouse": MouseWind = B(v); break;
                    case "striscione": if (v.Length > 0) Banner = v; break;
                    case "radio": Player = B(v); break;
                    case "radio_x": N(v, ref PlayerX); break;
                    case "radio_y": N(v, ref PlayerY); break;
                    case "playlist": if (v.StartsWith("http") || v.StartsWith("spotify:")) Playlist = v; break;
                }
            }
            Intensity = Math.Max(0, Math.Min(2, Intensity));
            Wind = Math.Max(0, Math.Min(3, Wind));
        }

        // contenuto del file delle impostazioni
        public string[] Righe()
        {
            return new[] {
                "# Neve di Natale - impostazioni (si possono cambiare anche dal menu dell'icona)",
                "# intensita: 0 leggera, 1 normale, 2 bufera  |  vento: 0 nessuno, 1 leggero, 2 forte, 3 variabile",
                "intensita=" + Intensity,
                "vento=" + Wind,
                "neve_finestre=" + B(OnWindows),
                "neve_terra=" + B(OnGround),
                "luci=" + B(Lights),
                "babbo_natale=" + B(Santa),
                "pupazzo=" + B(Snowman),
                "vento_mouse=" + B(MouseWind),
                "striscione=" + Banner,
                "radio=" + B(Player),
                "radio_x=" + PlayerX,
                "radio_y=" + PlayerY,
                "# playlist aperta dal tasto play quando non suona niente (link Spotify)",
                "playlist=" + Playlist
            };
        }
    }
}
