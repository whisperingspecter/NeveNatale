namespace NeveNatale.Test;

// lavora solo su righe in memoria: non legge né scrive il file vero dell'utente
[TestClass]
public sealed class SettingsTest
{
    static Settings Da(params string[] righe) { var s = new Settings(); s.Leggi(righe); return s; }

    [TestMethod]
    public void SalvareERileggereDaLeStesseImpostazioni()
    {
        var s = new Settings
        {
            Intensity = 2, Wind = 0, OnWindows = false, OnGround = false, Lights = false, Santa = false, Snowman = false,
            MouseWind = false, Banner = "Auguri = è festa!", Player = false, PlayerX = -120, PlayerY = 858, Playlist = "spotify:playlist:prova"
        };
        CollectionAssert.AreEqual(s.Righe(), Da(s.Righe()).Righe());
        Assert.AreEqual("Auguri = è festa!", Da(s.Righe()).Banner);
        CollectionAssert.AreNotEqual(new Settings().Righe(), s.Righe());
    }

    [TestMethod]
    public void RigheSconosciuteVuoteOCommentiNonCambianoNulla() =>
        CollectionAssert.AreEqual(new Settings().Righe(), Da("", "# luci=no", "senza uguale", "=no", "altro=1", "striscione=", "playlist=calc.exe").Righe());

    [TestMethod]
    public void IValoriFuoriScalaVengonoLimitati()
    {
        var s = Da("intensita=99", "vento=-5");
        Assert.AreEqual(2, s.Intensity);
        Assert.AreEqual(0, s.Wind);
    }

    [TestMethod]
    public void UnNumeroIllegibileLasciaIlValorePredefinito()
    {
        var s = Da("intensita=tanta", "vento=", "radio_x=1e9");
        Assert.AreEqual(1, s.Intensity);
        Assert.AreEqual(3, s.Wind);
        Assert.AreEqual(int.MinValue, s.PlayerX);
    }

    [TestMethod]
    [DataRow("si", true)]
    [DataRow("Sì", true)]
    [DataRow("1", true)]
    [DataRow("true", true)]
    [DataRow("no", false)]
    [DataRow("0", false)]
    public void SiENoSiScrivonoInPiuModi(string valore, bool atteso) => Assert.AreEqual(atteso, Da("luci=" + valore).Lights);
}
