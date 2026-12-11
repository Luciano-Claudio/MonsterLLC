using NUnit.Framework;

// Feedback alpha 0.3: DoT/aura no herói volta a tocar a animação de dano (pedido do usuário 2026-12-11) — o
// herói anda durante ela (AttackWalkSwap.CanMove), então não trava mais.
public class HeroHitReactionTests
{
    [Test] public void Dot_tick_plays_the_reaction() =>
        Assert.AreEqual(HeroHitReaction.Start, HeroHitReactionRules.For(attacking: false, trapped: false, reacting: false));

    [Test] public void Dot_tick_during_reaction_accelerates_it() =>
        Assert.AreEqual(HeroHitReaction.Accelerate, HeroHitReactionRules.For(attacking: false, trapped: false, reacting: true));

    [Test] public void Hit_while_attacking_only_flashes() =>
        Assert.AreEqual(HeroHitReaction.Flash, HeroHitReactionRules.For(attacking: true, trapped: false, reacting: false));

    [Test] public void Hit_while_trapped_only_flashes() =>
        Assert.AreEqual(HeroHitReaction.Flash, HeroHitReactionRules.For(attacking: false, trapped: true, reacting: false));
}
