namespace NeveNatale.Test;

[TestClass]
public sealed class FioccoTest
{
    static Flake Cade(Flake f, float secondi, float vento = 0)
    {
        for (float t = 0; t < secondi; t += 0.025f) f.Move(0.025f, vento, 1);
        return f;
    }

    [TestMethod]
    public void IlFioccoRaggiungeLaSuaVelocitaELeRestaFedele()
    {
        var f = Cade(new Flake { VT = 60 }, 10);
        Assert.AreEqual(60f, f.VY, 0.1f);
        Assert.AreEqual(0f, f.X, 0.001f);
    }

    [TestMethod]
    public void IlVentoSpingeDiPiuIFiocchiVicini()
    {
        float lontano = Cade(new Flake { VT = 60, Depth = 0 }, 5, vento: 50).X, vicino = Cade(new Flake { VT = 60, Depth = 1 }, 5, vento: 50).X;
        Assert.IsGreaterThan(0f, lontano);
        Assert.IsGreaterThan(lontano, vicino);
    }

    [TestMethod]
    public void GrumiERegaliHannoUnaVelocitaMassima()
    {
        Assert.AreEqual(320f, Cade(new Flake { Kind = FlakeKind.Clump }, 3).VY);
        Assert.AreEqual(240f, Cade(new Flake { Kind = FlakeKind.Gift }, 3).VY);
    }

    [TestMethod]
    [DataRow(45f)]
    [DataRow(-45f)]
    public void LaRotazioneHaSempreUnImmagine(float velocita)
    {
        var f = new Flake { SizeIdx = 7, RotSpeed = velocita };
        for (int i = 0; i < 1000; i++)
        {
            f.Move(0.025f, 0, 1);
            Assert.IsTrue(f.Rot is >= 0 and <= 360, $"rotazione {f.Rot}");
            Assert.IsNotNull(f.Sprite());
        }
    }
}
