// =====================================================================
//  NEVE DI NATALE - neve sul desktop di Windows
//  - la neve si posa sopra le finestre (solo dove il bordo è visibile)
//  - scrollando una finestra la sua neve cade giù
//  - spostando / chiudendo / minimizzando una finestra la neve cade
//  - luci natalizie sulla finestra attiva, Babbo Natale con slitta,
//    renne, striscione personalizzato e regali che si posano,
//    pupazzo di neve che si forma quando a terra c'è tanta neve,
//    vento col mouse e "spazzata" della neve passando veloci col cursore.
//  Si compila con: dotnet build (serve il .NET 10 SDK).
namespace NeveNatale
{
    // ------------------------------------------------------------------ avvio
    static class Program
    {
        [STAThread]
        static void Main()
        {
            bool created;
            using (var mutex = new Mutex(true, "NeveNatale_IstanzaUnica_v1", out created))
            {
                if (!created)
                {
                    MessageBox.Show("Neve di Natale è già in esecuzione.\nCerca l'icona ❄ vicino all'orologio.", "Neve di Natale");
                    return;
                }
                Native.MakeDpiAware();
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.ThreadException += (s, e) => Log(e.Exception);
                AppDomain.CurrentDomain.UnhandledException += (s, e) => Log(e.ExceptionObject as Exception);
                Application.Run(new SnowApp());
            }
        }

        public static void Log(Exception ex)
        {
            try
            {
                Directory.CreateDirectory(Settings.Dir);
                File.AppendAllText(Path.Combine(Settings.Dir, "errori.log"),
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + ex + Environment.NewLine, Encoding.UTF8);
            }
            catch { }
        }
    }
}
