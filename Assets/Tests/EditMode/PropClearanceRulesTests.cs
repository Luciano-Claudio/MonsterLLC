using NUnit.Framework;

// Badlands com espaço (2026-12-08): monstros presos entre obstáculos e água no mapa 2. Folga entre props com
// collider e distância até a água configuráveis por grupo de tier (mapa).
public class PropClearanceRulesTests
{
    [Test] public void GapUsaOValorDoGrupo() => Assert.AreEqual(4f, PropClearanceRules.Gap(new[] { 1.5f, 4f }, 1, 1.5f));

    [Test] public void GapForaDoArrayUsaOPadrao()
    {
        Assert.AreEqual(1.5f, PropClearanceRules.Gap(new[] { 1.5f, 4f }, 3, 1.5f));
        Assert.AreEqual(1.5f, PropClearanceRules.Gap(null, 1, 1.5f));
    }

    [Test] public void AguaDentroDoRaioBloqueia() =>
        Assert.IsFalse(PropClearanceRules.RingClear(0, 0, 3, (x, y) => x == 3 && y == 0));

    [Test] public void AguaForaDoRaioLibera() =>
        Assert.IsTrue(PropClearanceRules.RingClear(0, 0, 3, (x, y) => x == 4 && y == 0));

    [Test] public void DiagonalContaComoDistanciaDeChebyshev() =>
        Assert.IsFalse(PropClearanceRules.RingClear(0, 0, 3, (x, y) => x == 3 && y == -3));

    [Test] public void RaioZeroSoOlhaAPropriaCelula()
    {
        Assert.IsTrue(PropClearanceRules.RingClear(0, 0, 0, (x, y) => x == 1 && y == 0));
        Assert.IsFalse(PropClearanceRules.RingClear(0, 0, 0, (x, y) => x == 0 && y == 0));
    }
}
