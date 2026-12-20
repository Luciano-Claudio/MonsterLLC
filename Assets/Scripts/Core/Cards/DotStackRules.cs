using System.Collections.Generic;

// Catálogo de cartas (docs/superpowers/specs/2026-11-25-catalogo-cartas-design.md) — pilhas de efeito de
// status. Cada aplicação é uma pilha com duração e dps próprios. Com o limite cheio, a nova substitui a
// MAIS ANTIGA do mesmo tipo (com limite 1, isso é exatamente o "renova duração/dano" de antes).
public class StatusStack
{
    public StatusEffectType type;
    public float remaining;
    public float baseDuration;    // duração antes dos bônus (Plague Herald repassa a duração cheia)
    public float damagePerSecond;
    public long order;            // ordem de aplicação (menor = mais antiga)
    public bool extra;            // pilha extra da Blight Crucible (50% do dano)
    public float FullDps => extra ? damagePerSecond / DotStackRules.BlightStackDamage : damagePerSecond; // Plague Herald repassa isto
    public AttackCooldown tick;
}

public static class DotStackRules
{
    // Blight Crucible (nerf 2026-11-30, pedido do usuário): +1 pilha por nível — nível 1 = 2 pilhas ... nível 5 = 6.
    public static int MaxStacks(int blightLevel) => blightLevel <= 0 ? 1 : blightLevel + 1;

    // Passada de DoT (2026-12-14): especialização de DoT (Immolation, Floresta, Sacrifício) começa com 3 pilhas; a
    // Blight Crucible soma +1 por nível em cima da base. Sem spec de DoT a base é 1 (= MaxStacks(blight)).
    public const int DotSpecBaseStacks = 3; // 🔢
    public static int MaxStacks(int blightLevel, int baseStacks) => System.Math.Max(1, baseStacks) + System.Math.Max(0, blightLevel);

    // ... mas só as pilhas EXTRAS da carta dão 50% (2026-12-20; antes todas davam, e a carta cortava o dano de quem já
    // tinha 3 ou 5 pilhas). Cada pilha ocupa uma vaga inteira (as `baseStacks` primeiras) ou extra; a substituta herda a vaga.
    public const float BlightStackDamage = 0.5f; // 🔢

    public static StatusStack Apply(List<StatusStack> stacks, StatusEffectType type, float duration, float baseDuration,
        float damagePerSecond, int maxStacks, ref long order, float tickInterval, int baseStacks = int.MaxValue)
    {
        int count = 0, full = 0;
        StatusStack oldest = null;
        for (int i = 0; i < stacks.Count; i++)
        {
            var s = stacks[i];
            if (s.type != type) continue;
            count++;
            if (!s.extra) full++;
            if (oldest == null || s.order < oldest.order) oldest = s;
        }

        order++;
        if (count >= System.Math.Max(1, maxStacks) && oldest != null)
        {
            oldest.remaining = duration;
            oldest.baseDuration = baseDuration;
            oldest.damagePerSecond = oldest.extra ? damagePerSecond * BlightStackDamage : damagePerSecond;
            oldest.order = order;
            return oldest;
        }

        bool extra = full >= System.Math.Max(1, baseStacks);
        var stack = new StatusStack
        {
            type = type, remaining = duration, baseDuration = baseDuration, 
            damagePerSecond = extra ? damagePerSecond * BlightStackDamage : damagePerSecond, extra = extra,
            order = order, tick = new AttackCooldown(tickInterval),
        };
        stacks.Add(stack);
        return stack;
    }

    // Rework do Ranger (2026-12-14) — Sangria: o dano que as pilhas do tipo ainda iam causar (dps × tempo restante).
    public static float RemainingDamage(List<StatusStack> stacks, StatusEffectType type)
    {
        float sum = 0f;
        for (int i = 0; i < stacks.Count; i++)
            if (stacks[i].type == type && stacks[i].remaining > 0f) sum += stacks[i].damagePerSecond * stacks[i].remaining;
        return sum;
    }

    public static void RemoveType(List<StatusStack> stacks, StatusEffectType type)
    {
        for (int i = stacks.Count - 1; i >= 0; i--) if (stacks[i].type == type) stacks.RemoveAt(i);
    }

    // Passa o tempo e remove as pilhas que acabaram (cada uma no seu tempo).
    public static void Advance(List<StatusStack> stacks, float deltaTime)
    {
        for (int i = stacks.Count - 1; i >= 0; i--)
        {
            stacks[i].remaining -= deltaTime;
            if (stacks[i].remaining <= 0f) stacks.RemoveAt(i);
        }
    }
}

// Modificadores de DOT das cartas do herói (preenchidos pelo DotCardEffects a cada frame). Só valem
// para quem marcou UseHeroDotModifiers (inimigos) — DOT que o herói recebe não muda.
public static class DotModifiers
{
    public static int BaseStacks = 1;  // da especialização
    public static int ExtraStacks;     // da Blight Crucible (50% do dano)
    public static float DurationMultiplier = 1f;
    public static float CritChance;
    public static float CritMultiplier = 2f;

    public static void Reset()
    {
        BaseStacks = 1; ExtraStacks = 0; DurationMultiplier = 1f; CritChance = 0f; CritMultiplier = 2f;
    }
}
