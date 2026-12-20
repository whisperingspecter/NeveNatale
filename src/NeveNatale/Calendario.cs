namespace NeveNatale
{
    // ------------------------------------------------------------------ conto alla rovescia (la data arriva da fuori: così si può provare)
    static class Calendario
    {
        public static int GiorniANatale(DateTime giorno)
        {
            var oggi = giorno.Date;
            var natale = new DateTime(oggi.Year, 12, 25);
            if (oggi > natale) natale = natale.AddYears(1);
            return (natale - oggi).Days;
        }

        public static bool VigiliaONatale(DateTime giorno) { return giorno.Month == 12 && (giorno.Day == 24 || giorno.Day == 25); }

        public static string Messaggio(DateTime giorno)
        {
            if (giorno.Month == 12 && giorno.Day == 25) return "Buon Natale!";
            if (giorno.Month == 12 && giorno.Day == 24) return "È la Vigilia di Natale!";
            if (giorno.Month == 12 && giorno.Day > 25) return "Buone Feste!";
            if (giorno.Month == 1 && giorno.Day <= 6) return "Buone Feste e buon anno!";
            return "Mancano " + GiorniANatale(giorno) + " giorni a Natale";
        }
    }
}
