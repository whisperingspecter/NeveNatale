namespace NeveNatale.Test;

[TestClass]
public sealed class SpotifyLinkTest
{
    [TestMethod]
    [DataRow("https://open.spotify.com/playlist/abc123", "spotify:playlist:abc123")]
    [DataRow("https://open.spotify.com/playlist/abc123?si=xyz", "spotify:playlist:abc123")]
    [DataRow("https://open.spotify.com/intl-it/album/abc123", "spotify:album:abc123")]
    [DataRow("https://open.spotify.com/search/canzoni%20natalizie", "spotify:search:canzoni%20natalizie")]
    [DataRow("spotify:playlist:abc123", "spotify:playlist:abc123")]
    [DataRow("https://open.spotify.com/", null)]
    [DataRow("https://example.com/playlist/abc123", null)]
    [DataRow("non è un link", null)]
    [DataRow(null, null)]
    public void IlLinkWebDiventaUnLinkPerLApp(string link, string atteso) => Assert.AreEqual(atteso, SpotifyLink.ToApp(link));

    [TestMethod]
    public void SenzaAppOConUnAltroSitoSiUsaIlLinkOriginale()
    {
        const string web = "https://open.spotify.com/playlist/abc123", altro = "https://example.com/radio";
        Assert.AreEqual("spotify:playlist:abc123", SpotifyLink.Best(web, true));
        Assert.AreEqual(web, SpotifyLink.Best(web, false));
        Assert.AreEqual(altro, SpotifyLink.Best(altro, true));
    }
}
