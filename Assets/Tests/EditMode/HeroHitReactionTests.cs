using NUnit.Framework;

// Feedback alpha 0.3 (2026-12-10): DoT/aura no herói não pode tocar a animação de dano nem travar o movimento.
public class HeroHitReactionTests
{
    [Test] public void Dot_tick_only_flashes() =>
        Assert.AreEqual(HeroHitReaction.Flash, HeroHitReactionRules.For(direct: false, attacking: false, trapped: false, reacting: false));

    [Test] public void Dot_tick_never_speeds_up_a_running_reaction() =>
        Assert.AreEqual(HeroHitReaction.Flash, HeroHitReactionRules.For(direct: false, attacking: false, trapped: false, reacting: true));

    [Test] public void Direct_hit_plays_the_reaction() =>
        Assert.AreEqual(HeroHitReaction.Start, HeroHitReactionRules.For(direct: true, attacking: false, trapped: false, reacting: false));

    [Test] public void Direct_hit_during_reaction_accelerates_it() =>
        Assert.AreEqual(HeroHitReaction.Accelerate, HeroHitReactionRules.For(direct: true, attacking: false, trapped: false, reacting: true));

    [Test] public void Direct_hit_while_attacking_only_flashes() =>
        Assert.AreEqual(HeroHitReaction.Flash, HeroHitReactionRules.For(direct: true, attacking: true, trapped: false, reacting: false));
}
