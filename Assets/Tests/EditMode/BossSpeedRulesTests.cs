using NUnit.Framework;

// Pacote alpha 0.2: boss +25% de velocidade base e 2x quando está longe do herói (mais de 10).
public class BossSpeedRulesTests
{
    [Test] public void PertoDoHeroiSoOsMais25() => Assert.AreEqual(1.25f, BossSpeedRules.Multiplier(5f), 1e-4f);
    [Test] public void LongeDoHeroiDobra() => Assert.AreEqual(2.5f, BossSpeedRules.Multiplier(11f), 1e-4f);
    [Test] public void ExatamenteNoLimiteAindaEPerto() => Assert.AreEqual(1.25f, BossSpeedRules.Multiplier(10f), 1e-4f);
}
