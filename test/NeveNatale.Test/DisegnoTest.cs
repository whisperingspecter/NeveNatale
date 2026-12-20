using System.Drawing;

namespace NeveNatale.Test;

[TestClass]
public sealed class DisegnoTest
{
    static Surface Finestra(float neve, params int[][] visibile)
    {
        var s = new Surface(1, new Rectangle(50, 100, 300, 150), 100, 14, false, 0, 0);
        Array.Fill(s.H, neve);
        s.Vis.AddRange(visibile.Length > 0 ? visibile : [[50, 350]]);
        return s;
    }

    static Surface TerraConPupazzo(float crescita) =>
        new(2, new Rectangle(0, 0, 400, 250), 250, 24, true, 0, 0) { SnowmanP = crescita, SnowmanX = 200 };

    [TestMethod]
    public void SenzaNeveNonSiDisegnaNulla()
    {
        using var t = new Tela();
        SnowPainter.Pile(t.G, Finestra(0.5f), 1, 0);
        Assert.AreEqual(Rectangle.Empty, t.Area());
    }

    [TestMethod]
    public void IlCumuloStaSulBordoESoloDoveSiVede()
    {
        using var t = new Tela();
        SnowPainter.Pile(t.G, Finestra(10, [50, 150], [250, 350]), 1, 0);
        var a = t.Area();
        Assert.IsTrue(a.Top is > 85 and <= 91, $"cima a {a.Top}");
        Assert.IsTrue(a.Bottom is > 100 and < 108, $"fondo a {a.Bottom}");
        Assert.IsGreaterThan(200, (int)t[100, 95].A);
        Assert.AreEqual(0, t[200, 95].A);   // qui il bordo è coperto da un'altra finestra
    }

    [TestMethod]
    public void IlProfiloDelCumuloParteEFinisceSulBordo()
    {
        var p = PileProfile.From(Finestra(10), 50, 350, 1);
        Assert.AreEqual(new PointF(50, 100), p.Top[0]);
        Assert.AreEqual(new PointF(350, 100), p.Top[^1]);
        Assert.AreEqual(p.Top[0], p.Bottom[0]);
        for (int i = 1; i <= p.Cells; i++) Assert.IsLessThan(p.Bottom[i].Y, p.Top[i].Y);
    }

    [TestMethod]
    public void IlPupazzoCresceFinoAlCappello()
    {
        int Altezza(float crescita) { using var t = new Tela(); SnowPainter.Snowman(t.G, TerraConPupazzo(crescita), 1, 0); return t.Area().Height; }
        Assert.AreEqual(0, Altezza(0));
        Assert.IsTrue(0 < Altezza(0.3f) && Altezza(0.3f) < Altezza(0.6f) && Altezza(0.6f) < Altezza(0.99f) && Altezza(0.99f) < Altezza(1));
    }

    [TestMethod]
    public void LeLuciSonoSulBordoMaNonSulleFinestreStrette()
    {
        using var t = new Tela();
        var stretta = new Surface(1, new Rectangle(50, 100, 120, 100), 100, 14, false, 0, 0);
        stretta.Vis.Add([50, 170]);
        LightsPainter.Draw(t.G, stretta, 1, 0, 0, 0);
        Assert.AreEqual(Rectangle.Empty, t.Area());
        LightsPainter.Draw(t.G, Finestra(0), 1, 0, 0, 0);
        Assert.IsTrue(t.Area() is { Left: < 70, Right: > 330, Top: > 80, Bottom: < 130 }, t.Area().ToString());
    }

    [TestMethod]
    [DataRow(0f, 0f, LightsPainter.Chase)]
    [DataRow(9f, 0f, LightsPainter.Alternate)]
    [DataRow(17f, 0f, LightsPainter.Twinkle)]
    [DataRow(25f, 0f, LightsPainter.Breathe)]
    [DataRow(33f, 0f, LightsPainter.Chase)]
    [DataRow(9f, 0.5f, LightsPainter.Music)]
    public void IlGiocoDiLuciCambiaOgniOttoSecondiESegueLaMusica(float tempo, float musica, int atteso) =>
        Assert.AreEqual(atteso, LightsPainter.ModeAt(tempo, musica));

    [TestMethod]
    public void PiuVolumePiuLampadineESulColpoTutte()
    {
        int Accese(float volume, float colpo) => Enumerable.Range(0, 200).Count(k => LightsPainter.GlowOf(LightsPainter.Music, k, 3, 0, volume, colpo) >= 0);
        Assert.IsLessThan(Accese(0.5f, 0), Accese(0.1f, 0));
        Assert.AreEqual(200, Accese(0.05f, 1));
    }

    [TestMethod]
    public void BabboNataleERossoERestaVicinoAllaSuaPosizione()
    {
        using var t = new Tela();
        SantaPainter.Draw(t.G, new SantaRun { X = 60, Y = 200, T = 1 }, 1);
        Assert.IsTrue(t.Area() is { Left: >= 50, Right: <= 320, Top: >= 120, Bottom: <= 215 }, t.Area().ToString());
        Assert.IsGreaterThan(300, t.Conta(c => c.A > 200 && c.R > 150 && c.G < 60 && c.B < 70));
    }

    [TestMethod]
    public void LoStriscioneSiAllargaConIlTesto()
    {
        using var corto = SantaPainter.MakeBanner("Auguri", 1);
        using var lungo = SantaPainter.MakeBanner("Auguri a tutta la famiglia!", 1);
        Assert.IsGreaterThan(corto.Width, lungo.Width);
        Assert.AreEqual(corto.Height, lungo.Height);
    }
}
