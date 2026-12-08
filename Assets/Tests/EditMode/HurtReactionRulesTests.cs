using NUnit.Framework;

// 2026-12-05 — bug crítico: monstro levando dano em sequência (principalmente DoT) ficava preso na animação de dano
// (o movimento só acontece no estado Walk). Regra nova: DoT só pisca; hit direto toca a animação no máximo 1x por
// intervalo.
// 2026-12-05 (correção): "DoT" = tick do StatusEffectController, NÃO isDirectPlayerHit=false — esse flag significa
// "sem tremida de câmera" e o ataque principal do Mage (pedaços da chama) passa false nele.
public class HurtReactionRulesTests
{
    [Test]
    public void Dot_never_plays_the_hurt_animation()
    {
        Assert.IsFalse(HurtReactionRules.ShouldPlayAnimation(isDotTick: true, now: 100f, lastPlayedAt: float.NegativeInfinity, cooldown: 1f));
        Assert.IsFalse(HurtReactionRules.ShouldPlayAnimation(true, 100f, 0f, 1f));
    }

    [Test]
    public void First_non_dot_hit_plays()
    {
        Assert.IsTrue(HurtReactionRules.ShouldPlayAnimation(false, 0f, float.NegativeInfinity, 1f));
    }

    [Test]
    public void Hits_inside_the_cooldown_only_flash()
    {
        Assert.IsFalse(HurtReactionRules.ShouldPlayAnimation(false, 10.5f, 10f, 1f));
        Assert.IsFalse(HurtReactionRules.ShouldPlayAnimation(false, 10.99f, 10f, 1f));
    }

    [Test]
    public void Hit_after_the_cooldown_plays_again()
    {
        Assert.IsTrue(HurtReactionRules.ShouldPlayAnimation(false, 11f, 10f, 1f));
        Assert.IsTrue(HurtReactionRules.ShouldPlayAnimation(false, 30f, 10f, 1f));
    }

    [Test]
    public void Zero_cooldown_keeps_old_behaviour_for_non_dot_hits()
    {
        Assert.IsTrue(HurtReactionRules.ShouldPlayAnimation(false, 10f, 10f, 0f));
    }

    // 2026-12-08 — Rat People Royalty parou de jogar ratos: cada golpe do herói cortava o Throw (DamageTrigger é Any
    // State sem Exit Time) antes do evento do arremesso, e ele ainda ficava 5 s parado até o failsafe. Boss com ação
    // própria (arremesso, teia, magia) só pisca, igual o ataque normal.
    [Test]
    public void Acao_propria_do_boss_nunca_e_cortada_pela_animacao_de_dano()
    {
        Assert.IsFalse(HurtReactionRules.ShouldPlayAnimation(isDotTick: false, inOwnAction: true, now: 100f, lastPlayedAt: float.NegativeInfinity, cooldown: 1f));
        Assert.IsTrue(HurtReactionRules.ShouldPlayAnimation(isDotTick: false, inOwnAction: false, now: 100f, lastPlayedAt: float.NegativeInfinity, cooldown: 1f));
    }
}
