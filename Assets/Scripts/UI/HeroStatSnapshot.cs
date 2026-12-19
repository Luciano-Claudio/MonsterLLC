using UnityEngine;

// UI fase 3 (2026-12-18): os números da aba Status, lidos das MESMAS contas que o combate usa — cada linha aponta
// para o ponto onde o jogo aplica o valor (comentário ao lado). Sem herói = null (a aba mostra "—").
public static class HeroStatSnapshot
{
    public static HeroStatValues? Of(HeroController hero)
    {
        var cards = HeroController.Cards;
        if (hero == null || cards == null) return null;
        var t = RunSettings.Current;
        float bargain = cards.Sum(CardAbility.None, CardStat.DangerousBargain) > 0f && t != null ? 1f + t.dangerousXpBonus : 1f;
        return new HeroStatValues
        {
            maxHealth = hero.EffectiveMaxHealth,                                                    // todo clamp/UI de vida
            damage = cards.Get(CardAbility.Primary, CardStat.Damage),                               // dano do ataque básico
            critChance = HeroDamageRules.CritChance(cards.Sum(CardAbility.None, CardStat.CritChance), t, hero.CritChanceBonus), // HeroDamage.Direct
            critMultiplier = HeroDamageRules.CritMultiplier(cards.Sum(CardAbility.None, CardStat.CritDamage)),                  // HeroDamage.Direct
            damageTaken = hero.CardReductionFactor,                                                 // HeroController.TakeDamage
            regenPerSecond = hero.RegenPercentPerSecond,                                            // tick de regeneração
            speed = hero.BaseMoveSpeed > 0f ? hero.CurrentMoveSpeed / hero.BaseMoveSpeed : 1f,      // EffectiveMoveSpeed (inclui Shift/alce/buffs)
            area = cards.Get(CardAbility.Primary, CardStat.Area),
            cooldown = hero.PrimaryCooldownMultiplier,                                              // SetPrimaryCooldownMultiplier
            projectiles = Mathf.RoundToInt(cards.Sum(CardAbility.Primary, CardStat.ProjectileCount)),
            magnet = HeroController.PickupRadiusMultiplier * cards.Get(CardAbility.None, CardStat.Magnet), // XpGemPool
            xp = cards.Get(CardAbility.None, CardStat.XpGain) * bargain,                            // HeroLevel.HandleXp
            gold = PermanentBonuses.GoldFactor,                                                     // PermanentBonuses.ScaleGold
            lifesteal = HealRules.RegenPercent(cards.Level(CardAbility.None, CardStat.Lifesteal)) * MapRun.Modifiers.healMultiplier, // WindowRegen
        };
    }
}
