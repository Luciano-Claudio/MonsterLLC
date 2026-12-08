using NUnit.Framework;

// 2026-12-08 — com a chama no nível 10 ("infinita") o timer de segurança do Mage ficava desligado pra TODA ação,
// inclusive a invocação do pet: evento de fim perdido = Mage travado pra sempre. Só a chama do primário é infinita.
public class MageActionRulesTests
{
    [Test]
    public void Invocacao_expira_mesmo_com_chama_infinita()
    {
        Assert.IsTrue(MageActionRules.FailsafeExpired(isPrimaryFlame: false, extraCycles: PrimaryDuration.Infinite, elapsed: 3f, maxDuration: 3f, cycleSeconds: 1f));
    }

    [Test]
    public void Chama_infinita_nao_expira()
    {
        Assert.IsFalse(MageActionRules.FailsafeExpired(true, PrimaryDuration.Infinite, 999f, 3f, 1f));
    }

    [Test]
    public void Chama_com_ciclos_extras_soma_ciclos()
    {
        Assert.IsFalse(MageActionRules.FailsafeExpired(true, 2, 4.9f, 3f, 1f));
        Assert.IsTrue(MageActionRules.FailsafeExpired(true, 2, 5f, 3f, 1f));
        Assert.IsTrue(MageActionRules.FailsafeExpired(false, 2, 3f, 3f, 1f), "fora da chama, ciclos extras não contam");
    }
}
