using System.Drawing;

namespace NeveNatale.Test;

// dove il bordo è coperto da altre finestre, e dove atterra un fiocco
[TestClass]
public sealed class FinestreTest
{
    static string Resto(int a, int b) =>
        string.Join(" ", SnowApp.Subtract([[0, 100]], a, b).Select(s => s[0] + "-" + s[1]));

    [TestMethod]
    [DataRow(40, 60, "0-40 60-100", DisplayName = "coperta in mezzo")]
    [DataRow(-10, 30, "30-100", DisplayName = "coperta a sinistra")]
    [DataRow(70, 200, "0-70", DisplayName = "coperta a destra")]
    [DataRow(-10, 200, "", DisplayName = "coperta tutta")]
    [DataRow(100, 200, "0-100", DisplayName = "solo accostata")]
    public void RestaVisibileSoloLaParteNonCoperta(int a, int b, string atteso) => Assert.AreEqual(atteso, Resto(a, b));

    static Surface Bordo(int y)
    {
        var s = new Surface(1, new Rectangle(0, y, 300, 200), y, 14, false, 0, 0);
        s.Vis.Add([0, 300]);
        return s;
    }

    static Surface Colpita(float x, float prima, float dopo, Surface ignora, params Surface[] superfici)
    {
        Surface hit = null; float y = float.MaxValue;
        var f = new Flake { X = x, Ignore = ignora };
        foreach (var s in superfici) SnowApp.CheckHit(s, f, dopo, prima, ref hit, ref y);
        return hit;
    }

    [TestMethod]
    public void IlFioccoAtterraQuandoAttraversaIlBordo()
    {
        var s = Bordo(100);
        Assert.AreSame(s, Colpita(150, 98, 102, null, s));
        Assert.IsNull(Colpita(150, 90, 95, null, s));     // ancora sopra
        Assert.IsNull(Colpita(150, 120, 125, null, s));   // già passato sotto
        Assert.IsNull(Colpita(400, 98, 102, null, s));    // di lato
    }

    [TestMethod]
    public void ConDueBordiVinceIlPiuAlto()
    {
        Surface alto = Bordo(100), basso = Bordo(103);
        Assert.AreSame(alto, Colpita(150, 98, 106, null, basso, alto));
    }

    [TestMethod]
    public void LaNeveCadutaNonRiatterraDaDoveVieneNeDoveIlBordoECoperto()
    {
        var s = Bordo(100);
        Assert.IsNull(Colpita(150, 98, 102, s, s));
        s.Vis = [[0, 100], [200, 300]];
        Assert.IsNull(Colpita(150, 98, 102, null, s));
        Assert.AreSame(s, Colpita(250, 98, 102, null, s));
    }
}
