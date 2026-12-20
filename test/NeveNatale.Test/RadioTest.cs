using System.Drawing;
using NeveNatale.Musica;

namespace NeveNatale.Test;

[TestClass]
public sealed class RadioTest
{
    static readonly DateTime Ora = new(2026, 12, 20, 15, 0, 0, DateTimeKind.Utc);

    [TestMethod]
    public void MentreSuonaLaPosizioneAvanzaInPausaNo()
    {
        var st = new MediaState { Playing = true, Pos = 60, Dur = 200, Stamp = Ora };
        Assert.AreEqual(70, st.PositionAt(Ora.AddSeconds(10)), 0.001);
        st.Playing = false;
        Assert.AreEqual(60, st.PositionAt(Ora.AddSeconds(10)), 0.001);
        // senza un orario valido resta la posizione letta
        Assert.AreEqual(5, new MediaState { Playing = true, Pos = 5 }.PositionAt(Ora), 0.001);
    }

    [TestMethod]
    [DataRow(200, 50, 0.25f)]
    [DataRow(200, 999, 1f)]
    [DataRow(200, -5, 0f)]
    [DataRow(0, 50, 0f)]   // diretta: durata sconosciuta
    public void LaBarraRestaTraZeroEUno(double durata, double posizione, float atteso) =>
        Assert.AreEqual(atteso, new MediaState { Dur = durata }.Fraction(posizione));

    [TestMethod]
    public void SpotifyVinceAncheInPausaPoiContaChiSuona()
    {
        Assert.IsGreaterThan(Media.Score("Chrome", true), Media.Score("SpotifyAB.Spotify", false));
        Assert.IsGreaterThan(Media.Score("Chrome", false), Media.Score("Chrome", true));
        Assert.AreEqual(0, Media.Score(null, false));
    }

    [TestMethod]
    public void LaCopertinaRettangolareVieneRitagliataAlCentro()
    {
        using var img = new Bitmap(300, 100);
        using (var g = Graphics.FromImage(img))
        {
            g.Clear(Color.Red);
            g.FillRectangle(Brushes.Lime, 100, 0, 100, 100);
        }
        using var c = Media.SquareCover(img);
        Assert.AreEqual(new Size(96, 96), c.Size);
        foreach (int x in new[] { 5, 48, 90 }) Assert.AreEqual(Color.Lime.ToArgb(), c.GetPixel(x, 48).ToArgb());
    }

    [TestMethod]
    public void LaCopertinaSiLeggeUnaVoltaPerBranoERiprovaSeManca()
    {
        using var img = new Bitmap(1, 1);
        var cache = new CoverCache();
        int letture = 0;
        Bitmap Leggi(Bitmap b) { letture++; return b; }
        Assert.IsNull(cache.For("A", () => Leggi(null)));
        Assert.AreSame(img, cache.For("A", () => Leggi(img)));
        Assert.AreSame(img, cache.For("A", () => Leggi(null)));
        Assert.AreEqual(2, letture);
        Assert.IsNull(cache.For("B", () => Leggi(null)));
    }

    [TestMethod]
    [DataRow(140f, 90f, 0)]
    [DataRow(176f, 90f, 1)]
    [DataRow(212f, 90f, 2)]
    [DataRow(192f, 90f, 1, DisplayName = "bordo di play")]
    [DataRow(56f, 56f, -1, DisplayName = "sul disco: si trascina")]
    public void IPulsantiRispondonoDoveSonoDisegnati(float x, float y, int atteso) => Assert.AreEqual(atteso, PlayerPainter.HitButton(x, y));

    [TestMethod]
    [DataRow(0, "0:00")]
    [DataRow(65.9, "1:05")]
    [DataRow(3600, "60:00")]
    [DataRow(-3, "0:00")]
    [DataRow(double.NaN, "0:00")]
    public void IlTempoSiLeggeInMinutiESecondi(double secondi, string atteso) => Assert.AreEqual(atteso, PlayerPainter.Clock(secondi));

    static int Diversi(MediaState a, MediaState b, Rectangle zona, int hoverB = -1)
    {
        using var p = new PlayerPainter();
        using var ta = new Tela(360, 112); using var tb = new Tela(360, 112);
        p.Draw(ta.G, a, 0, -1); p.Draw(tb.G, b, 0, hoverB);
        int n = 0;
        for (int y = zona.Top; y < zona.Bottom; y++) for (int x = zona.Left; x < zona.Right; x++) if (ta[x, y] != tb[x, y]) n++;
        return n;
    }

    [TestMethod]
    public void IlGiradischiMostraCopertinaAvanzamentoEPulsanteAttivo()
    {
        using var verde = new Bitmap(96, 96);
        using (var g = Graphics.FromImage(verde)) g.Clear(Color.Lime);
        MediaState Stato(double pos = 0, Bitmap cover = null) => new() { HasSession = true, Title = "Titolo", Dur = 200, Pos = pos, Cover = cover };
        Assert.IsGreaterThan(500, Diversi(Stato(), Stato(cover: verde), new Rectangle(37, 37, 38, 38)));
        Assert.IsGreaterThan(200, Diversi(Stato(), Stato(pos: 100), new Rectangle(116, 64, 174, 6)));
        Assert.IsGreaterThan(200, Diversi(Stato(), Stato(), new Rectangle(160, 74, 32, 32), hoverB: 1));
        Assert.AreEqual(0, Diversi(Stato(), Stato(), new Rectangle(0, 0, 360, 112)));
    }

    [TestMethod]
    public void UnTitoloLunghissimoNonEsceDalPannello()
    {
        var corto = new MediaState { HasSession = true, Title = "A" };
        var lungo = new MediaState { HasSession = true, Title = new string('W', 300) };
        Assert.IsGreaterThan(500, Diversi(corto, lungo, new Rectangle(116, 22, 232, 22)));
        Assert.AreEqual(0, Diversi(corto, lungo, new Rectangle(349, 0, 11, 112)));
        Assert.AreEqual(0, Diversi(corto, lungo, new Rectangle(0, 0, 115, 112)));
    }
}
