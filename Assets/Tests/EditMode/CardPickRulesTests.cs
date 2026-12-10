using NUnit.Framework;

// Feedback da alpha (2026-12-10): a confirmação da carta existia porque o clique de ATAQUE caía na tela.
// Com o ataque automático ligado ninguém está clicando pra atacar — clicou, pegou.
public class CardPickRulesTests
{
    [Test]
    public void Auto_attack_on_picks_without_confirmation()
    {
        Assert.IsFalse(CardPickRules.NeedsConfirm(autoAttackOn: true));
    }

    [Test]
    public void Auto_attack_off_keeps_confirmation()
    {
        Assert.IsTrue(CardPickRules.NeedsConfirm(autoAttackOn: false));
    }
}
