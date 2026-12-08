using NUnit.Framework;

// Pacote alpha 0.2 (Task 5): no Shift do Barbarian, cada inimigo atingido pelo golpe direto cura 5% da vida máxima, até 5 por golpe.
public class ShiftHealRulesTests
{
    [Test] public void NenhumInimigo_naoCura() => Assert.AreEqual(0f, ShiftHealRules.Amount(60f, 0), 1e-4f);
    [Test] public void UmInimigo_cura5PorCento() => Assert.AreEqual(3f, ShiftHealRules.Amount(60f, 1), 1e-4f);
    [Test] public void CincoInimigos_cura25PorCento() => Assert.AreEqual(15f, ShiftHealRules.Amount(60f, 5), 1e-4f);
    [Test] public void MaisDeCinco_paraNoTeto() => Assert.AreEqual(15f, ShiftHealRules.Amount(60f, 12), 1e-4f);
}
