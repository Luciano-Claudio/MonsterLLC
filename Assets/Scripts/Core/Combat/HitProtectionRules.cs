// Balanceamento ×10 (docs/superpowers/specs/2026-12-10-balanceamento-x10-design.md, seção 8) — proteção VISÍVEL
// contra insta-kill, no lugar da trava invisível (rejeitada: "preferia nem saber que isso acontece").
// Piscada: golpe direto que tirou vida deixa o herói piscando BlinkSeconds; nesse tempo outro golpe direto não
// acerta. DoT/poça (indireto) atravessa a piscada e nunca a inicia.
// Golpe único (como o Risk of Rain 2): com a vida CHEIA, um golpe sozinho tira no máximo OneShotCap da vida
// máxima. Projéteis do MESMO disparo ignoram a piscada que o próprio disparo iniciou — senão a proteção nunca
// seria vencida por ataques de vários projéteis (pedido do usuário).
public static class HitProtectionRules
{
    public const float BlinkSeconds = 0.4f; // 🔢
    public const float OneShotCap = 0.9f;   // 🔢

    public static bool Blocks(bool isDirect, float blinkRemaining, int volleyId, int blinkVolleyId)
    {
        if (!isDirect || blinkRemaining <= 0f) return false;
        return volleyId == 0 || volleyId != blinkVolleyId;
    }

    public static bool StartsBlink(bool isDirect, float healthLost) => isDirect && healthLost > 0f;

    public static float CapOneShot(float amount, float health, float maxHealth)
    {
        if (maxHealth <= 0f || health < maxHealth - 0.001f) return amount;
        return amount < maxHealth * OneShotCap ? amount : maxHealth * OneShotCap;
    }
}
