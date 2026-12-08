// 2026-12-05 — bug crítico (pedido do usuário): monstro levando dano em sequência, principalmente DoT, ficava preso na
// animação de dano. O monstro só anda no estado Walk; a animação dura 0,33–0,5 s e cada acúmulo de DoT tem o seu
// próprio relógio de 1 tick/s, defasado — com 3-4 acúmulos o próximo tick chegava antes de ele voltar a andar, e ele
// reentrava no Damage pra sempre. Regra (opção 1, escolhida pelo usuário): tick de DoT só pisca branco; qualquer
// outro dano toca a animação de dano no máximo 1x a cada `cooldown` segundos (fora isso, só pisca).
// Correção (mesmo dia): "DoT" = tick do StatusEffectController (IsTicking). NÃO usar isDirectPlayerHit — esse flag
// quer dizer "com tremida de câmera", e o ataque principal do Mage passa false nele (sumiu toda animação de dano).
public static class HurtReactionRules
{
    // 2026-12-08: boss com ação própria em andamento (arremesso do Rat People Royalty, teia da Spider Queen, magia do
    // Lich) só pisca — DamageTrigger é Any State sem Exit Time e cortava a ação antes do evento que solta o golpe.
    public static bool ShouldPlayAnimation(bool isDotTick, bool inOwnAction, float now, float lastPlayedAt, float cooldown)
    {
        if (inOwnAction) return false;
        return ShouldPlayAnimation(isDotTick, now, lastPlayedAt, cooldown);
    }

    public static bool ShouldPlayAnimation(bool isDotTick, float now, float lastPlayedAt, float cooldown)
    {
        if (isDotTick) return false;
        return now - lastPlayedAt >= cooldown;
    }
}
