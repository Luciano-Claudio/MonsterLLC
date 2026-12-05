using NUnit.Framework;

// 2026-12-05 (pedido do usuário): dava pra abrir o menu de pausa (Esc) na tela de loading. A pausa só abre
// dentro do jogo e só depois da escolha da especialização. Fechar a pausa aberta continua sempre liberado.
public class PauseGateRulesTests
{
    [Test]
    public void Opens_in_game_after_the_specialization_is_settled()
    {
        Assert.IsTrue(PauseGateRules.CanOpen(inGameplay: true, loadingVisible: false, heroPresent: true, specializationSettled: true));
    }

    [Test]
    public void Does_not_open_while_loading()
    {
        Assert.IsFalse(PauseGateRules.CanOpen(true, loadingVisible: true, true, true));
    }

    [Test]
    public void Does_not_open_outside_gameplay_state()
    {
        Assert.IsFalse(PauseGateRules.CanOpen(inGameplay: false, false, true, true));
    }

    [Test]
    public void Does_not_open_without_hero()
    {
        Assert.IsFalse(PauseGateRules.CanOpen(true, false, heroPresent: false, true));
    }

    [Test]
    public void Does_not_open_before_choosing_the_specialization()
    {
        Assert.IsFalse(PauseGateRules.CanOpen(true, false, true, specializationSettled: false));
    }

    [Test]
    public void Specialization_is_settled_when_chosen_or_when_the_hero_has_none_to_choose()
    {
        RunSpecialization.Reset();
        try
        {
            Assert.IsFalse(RunSpecialization.IsSettled);
            RunSpecialization.MarkNoneAvailable();
            Assert.IsTrue(RunSpecialization.IsSettled);
            RunSpecialization.Reset();
            Assert.IsFalse(RunSpecialization.IsSettled, "nova run começa sem escolha");
        }
        finally { RunSpecialization.Reset(); }
    }
}
