using NUnit.Framework;

// Pacote alpha 0.2 (Task 5): no Shift do Barbarian, cada inimigo atingido pelo golpe direto cura 5% da vida máxima, até 5 por golpe.
public class ShiftHealRulesTests
{
    [Test] public void NenhumInimigo_naoCura() => Assert.AreEqual(0f, ShiftHealRules.Amount(60f, 0), 1e-4f);
    [Test] public void UmInimigo_cura3PorCento() => Assert.AreEqual(18f, ShiftHealRules.Amount(600f, 1), 1e-4f);
    [Test] public void TresInimigos_cura9PorCento() => Assert.AreEqual(54f, ShiftHealRules.Amount(600f, 3), 1e-4f);
    [Test] public void MaisDeTres_paraNoTeto() => Assert.AreEqual(54f, ShiftHealRules.Amount(600f, 12), 1e-4f);
}
