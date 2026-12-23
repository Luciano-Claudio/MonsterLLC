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

    // 2026-12-23 — feedback: Dreadwood (e às vezes outros mapas) com obstáculos colados um no outro e na água; herói
    // grande não passava. Todo mapa usa a folga do Badlands: 4 células entre props com collider e 3 até a água.
    [Test] public void TodoMapaDeixaPassagemEntreObstaculos()
    {
        var s = UnityEditor.AssetDatabase.LoadAssetAtPath<WorldGenerationSettings>("Assets/Settings/WorldGenerationSettings.asset");
        Assert.IsNotNull(s);
        for (int g = 0; g < MapCatalog.Maps.Length; g++)
        {
            Assert.GreaterOrEqual(PropClearanceRules.Gap(s.colliderPropGapByGroup, g, s.minPropSpacing), 4f, MapCatalog.Maps[g]);
            Assert.GreaterOrEqual(PropClearanceRules.Ring(s.colliderPropWaterClearanceByGroup, g), 3, MapCatalog.Maps[g]);
        }
    }
}
