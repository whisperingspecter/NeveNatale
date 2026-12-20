using System.Drawing;
using System.Drawing.Imaging;

namespace NeveNatale.Test;

// foglio trasparente in memoria su cui provare i disegni
sealed class Tela : IDisposable
{
    readonly Bitmap bmp;
    public readonly Graphics G;

    public Tela(int larghezza = 400, int altezza = 300)
    {
        bmp = new Bitmap(larghezza, altezza, PixelFormat.Format32bppPArgb);
        G = Graphics.FromImage(bmp);
    }

    public Color this[int x, int y] => bmp.GetPixel(x, y);

    // rettangolo che contiene tutto ciò che è stato disegnato (vuoto se non c'è niente)
    public Rectangle Area()
    {
        int x0 = bmp.Width, y0 = bmp.Height, x1 = -1, y1 = -1;
        for (int y = 0; y < bmp.Height; y++)
            for (int x = 0; x < bmp.Width; x++)
                if (bmp.GetPixel(x, y).A > 0) { x0 = Math.Min(x0, x); y0 = Math.Min(y0, y); x1 = Math.Max(x1, x); y1 = Math.Max(y1, y); }
        return x1 < 0 ? Rectangle.Empty : Rectangle.FromLTRB(x0, y0, x1 + 1, y1 + 1);
    }

    public int Conta(Func<Color, bool> quali)
    {
        int n = 0;
        for (int y = 0; y < bmp.Height; y++) for (int x = 0; x < bmp.Width; x++) if (quali(bmp.GetPixel(x, y))) n++;
        return n;
    }

    public void Dispose() { G.Dispose(); bmp.Dispose(); }
}

[TestClass]
public static class Preparazione
{
    [AssemblyInitialize]
    public static void Immagini(TestContext _) => Art.Build(1);
}
