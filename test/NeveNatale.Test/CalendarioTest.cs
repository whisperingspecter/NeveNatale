namespace NeveNatale.Test;

[TestClass]
public sealed class CalendarioTest
{
    [TestMethod]
    [DataRow("2026-12-20", "Mancano 5 giorni a Natale")]
    [DataRow("2026-12-23", "Mancano 2 giorni a Natale")]
    [DataRow("2026-12-24", "È la Vigilia di Natale!")]
    [DataRow("2026-12-25", "Buon Natale!")]
    [DataRow("2026-12-26", "Buone Feste!")]
    [DataRow("2027-01-06", "Buone Feste e buon anno!")]
    [DataRow("2027-01-07", "Mancano 352 giorni a Natale")]
    public void IlMessaggioSegueLaData(string giorno, string atteso) =>
        Assert.AreEqual(atteso, Calendario.Messaggio(DateTime.Parse(giorno)));

    [TestMethod]
    [DataRow("2026-12-25T18:30", 0)]
    [DataRow("2026-12-26", 364)]
    [DataRow("2027-12-26", 365)]   // il 2028 è bisestile
    public void DopoNataleSiContaVersoIlProssimo(string giorno, int atteso) =>
        Assert.AreEqual(atteso, Calendario.GiorniANatale(DateTime.Parse(giorno)));
}
