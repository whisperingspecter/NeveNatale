using System.Drawing;

namespace NeveNatale.Test;

[TestClass]
public sealed class SurfaceTest
{
    // finestra larga 300 con il bordo a y=100; "Terra" è uguale ma senza angoli
    static Surface Finestra(float raggio = 8) => new(1, new Rectangle(0, 100, 300, 200), 100, 14, false, raggio, 0);
    static Surface Terra() => new(2, new Rectangle(0, 0, 300, 100), 100, 24, true, 0, 0);

    [TestMethod]
    public void UnFioccoAlCentroSiDistribuisceSuTreCelleSenzaPerdersi()
    {
        var s = Finestra();
        s.Deposit(150, 4);
        int c = s.Cell(150);
        Assert.AreEqual(2f, s.H[c], 0.001f);
        Assert.AreEqual(1f, s.H[c - 1], 0.001f);
        Assert.AreEqual(1f, s.H[c + 1], 0.001f);
        Assert.AreEqual(4f, s.H.Sum(), 0.001f);
    }

    [TestMethod]
    public void IlCumuloNonSuperaMaiIlLimiteDellaSuaCella()
    {
        var s = Finestra();
        for (int giro = 0; giro < 200; giro++)
            for (float x = 0; x < 300; x += 3) s.Deposit(x, 5);
        for (int i = 0; i < s.H.Length; i++) Assert.IsLessThanOrEqualTo(s.CapAt(i), s.H[i]);
        Assert.AreEqual(14f, s.HeightAt(150), 0.001f);
    }

    [TestMethod]
    public void SugliAngoliRestaMenoNeveCheAlCentro()
    {
        var s = Finestra();
        Assert.AreEqual(14f, s.CapAt(s.H.Length / 2));
        Assert.IsLessThan(14f / 10, s.CapAt(0));   // meno di un decimo del centro
        Assert.AreEqual(s.CapAt(0), s.CapAt(s.H.Length - 1));
        Assert.AreEqual(24f, Terra().CapAt(0));   // a terra gli angoli non ci sono
    }

    [TestMethod]
    public void IlBordoSegueGliAngoliArrotondati()
    {
        var s = Finestra(8);
        Assert.AreEqual(100f, s.BaseAt(150));
        Assert.AreEqual(108f, s.BaseAt(0), 0.001f);
        Assert.AreEqual(108f, s.BaseAt(300), 0.001f);
        Assert.AreEqual(100f, Finestra(0).BaseAt(0));
    }

    [TestMethod]
    public void UnMucchioRipidoFranaSenzaPerdereNeve()
    {
        var s = Terra();
        s.H[50] = 20;
        for (int i = 0; i < 500; i++) s.Relax(0.025f, 0);
        Assert.AreEqual(20f, s.H.Sum(), 0.01f);
        for (int i = 1; i < s.H.Length; i++) Assert.IsLessThanOrEqualTo(1.5f, Math.Abs(s.H[i] - s.H[i - 1]));
    }

    [TestMethod]
    public void LaNeveSiScioglieFinoAZeroEMaiSotto()
    {
        var s = Terra();
        s.Deposit(150, 4);
        for (int i = 0; i < 100; i++) s.Relax(0.1f, 1);
        Assert.IsTrue(s.H.All(h => h == 0));
    }

    [TestMethod]
    public void FiocchiFuoriDaiBordiEFinestreMinusconeNonDannoErrori()
    {
        var s = Finestra();
        s.Deposit(-50, 4);
        s.Deposit(9999, 4);
        var stretta = new Surface(3, new Rectangle(0, 100, 1, 10), 100, 14, false, 8, 0);
        stretta.Deposit(0, 4);
        stretta.Relax(0.025f, 0.02f);
        Assert.HasCount(1, stretta.H);
    }

    [TestMethod]
    public void SpostandoLaFinestraRipartePulita()
    {
        var s = Finestra();
        s.Deposit(150, 4);
        s.Gifts.Add(new Gift());
        s.Reset(new Rectangle(50, 80, 600, 200), 80, 8, 0);
        Assert.AreEqual(0f, s.H.Sum());
        Assert.IsEmpty(s.Gifts);
        Assert.HasCount(200, s.H);
    }
}
