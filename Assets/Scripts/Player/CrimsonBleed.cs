using UnityEngine;

// Rework do Ranger (2026-12-14) — Crimson Arrow: sangramento com pilha própria (5 + Hemorragia). Flecha e faca (do
// herói ou do clone) passam por aqui. Ao chegar na pilha máxima, o monstro pisca vermelho a cada novo acerto: o sinal
// de "pronto pra Sangria".
public static class CrimsonBleed
{
    public static readonly Color Crimson = new Color(0.85f, 0.08f, 0.15f, 1f);
    private const float FullPulseSeconds = 0.3f; // 🔢

    public static void Apply(EnemyController enemy, float duration, float damagePerSecond, int stacks)
    {
        if (enemy == null) return;
        var status = enemy.GetComponent<StatusEffectController>();
        if (status == null) return;
        status.ApplyStatusEffect(StatusEffectType.Bleeding, duration, damagePerSecond, Mathf.Max(1, stacks));
        if (stacks > 1 && status.StackCount(StatusEffectType.Bleeding) >= stacks)
            status.FlashStatus(StatusEffectType.Bleeding, FullPulseSeconds, Crimson);
    }
}
