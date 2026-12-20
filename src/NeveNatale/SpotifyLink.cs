namespace NeveNatale
{
    // ------------------------------------------------------------------ link di Spotify
    static class SpotifyLink
    {
        // da link web a link per l'app: https://open.spotify.com/playlist/ID?si=... -> spotify:playlist:ID
        // null se non è un link di Spotify
        public static string ToApp(string link)
        {
            if (link == null) return null;
            if (link.StartsWith("spotify:", StringComparison.OrdinalIgnoreCase)) return link;
            Uri u;
            if (!Uri.TryCreate(link, UriKind.Absolute, out u) || u.Host != "open.spotify.com") return null;
            var parti = new List<string>(u.AbsolutePath.Split(new[] { '/' }, StringSplitOptions.RemoveEmptyEntries));
            if (parti.Count > 0 && parti[0].StartsWith("intl-")) parti.RemoveAt(0);   // link con la lingua: /intl-it/playlist/...
            return parti.Count < 2 ? null : "spotify:" + parti[0] + ":" + parti[1];
        }

        // con l'app installata si apre solo quella: il link web aprirebbe il browser, che poi apre anche l'app
        public static string Best(string link, bool appInstalled)
        {
            return (appInstalled ? ToApp(link) : null) ?? link;
        }

        public static bool AppInstalled()
        {
            using (var k = Registry.ClassesRoot.OpenSubKey("spotify")) return k != null;
        }
    }
}
