using UnityEngine;

// The Void (entrega 3 dos mapas-desafio, docs/superpowers/specs/2026-12-08-mapas-desafios-design.md): eventos
// aleatórios entre os bosses (NextEventSecond). Bom 45% / ruim 45% / curinga 10%; nunca o mesmo duas vezes seguidas. Nos 5 s finais o texto
// The_Void_Timer_Event conta 5..1 (pedido do usuário) e depois mostra o nome do evento.
public enum VoidEvent // só acrescentar no fim
{
    Freeze, Clear, UltimateCharge, Magnet, SkyChest, Fury, FreeShift, DoubleGold, Feast, Shrink,
    DoubleBoss, Swift, Giants, NoHeal, Promotion, Regen, Meteors,
    Teleport, Roulette,
}

public enum VoidEventKind { Good, Bad, Wild }

public static class VoidEventRules
{
    // 2026-12-09 (pedido do usuário): o relógio do evento nunca coincide com o do boss (eventos com mais de um boss
    // complicavam). Eventos 50 s e 110 s depois de cada boss — com um boss a cada 160 s, o evento fica a 50 s de
    // qualquer boss. Antes do 1º boss, 1 só (aos 30 s); nada a partir do boss final.
    private static readonly float[] AfterBoss = { 50f, 110f }; // 🔢
    private const float BeforeFirstBoss = 30f; // 🔢 1 evento antes do 1º boss (pedido do usuário 2026-12-09)

    // Próximo segundo de run (> after) com evento; PositiveInfinity = não tem mais.
    public static float NextEventSecond(float after, float firstBoss, float bossInterval, float finalBossSecond)
    {
        if (bossInterval <= 0f) return float.PositiveInfinity;
        if (after < BeforeFirstBoss && BeforeFirstBoss < firstBoss) return BeforeFirstBoss;
        int slot = Mathf.Max(0, Mathf.FloorToInt((after - firstBoss) / bossInterval));
        for (; ; slot++)
        {
            float boss = firstBoss + slot * bossInterval;
            if (boss >= finalBossSecond) return float.PositiveInfinity;
            for (int i = 0; i < AfterBoss.Length; i++)
            {
                if (AfterBoss[i] >= bossInterval) continue; // bosses mais juntos que o evento: pula
                float t = boss + AfterBoss[i];
                if (t > after && t < finalBossSecond) return t;
            }
        }
    }
    public const float CountdownSeconds = 5f;
    public const float NameSeconds = 2f;

    private const float GoodChance = 0.45f, BadChance = 0.45f;

    private static readonly VoidEvent[] Good = { VoidEvent.Freeze, VoidEvent.Clear, VoidEvent.UltimateCharge, VoidEvent.Magnet,
        VoidEvent.SkyChest, VoidEvent.Fury, VoidEvent.FreeShift, VoidEvent.DoubleGold, VoidEvent.Feast, VoidEvent.Shrink };
    private static readonly VoidEvent[] Bad = { VoidEvent.DoubleBoss, VoidEvent.Swift, VoidEvent.Giants, VoidEvent.NoHeal,
        VoidEvent.Promotion, VoidEvent.Regen, VoidEvent.Meteors };
    private static readonly VoidEvent[] Wild = { VoidEvent.Teleport, VoidEvent.Roulette };

    public static VoidEventKind KindOf(VoidEvent e) =>
        System.Array.IndexOf(Good, e) >= 0 ? VoidEventKind.Good : System.Array.IndexOf(Bad, e) >= 0 ? VoidEventKind.Bad : VoidEventKind.Wild;

    // Todos entram no sorteio (a chuva de meteoros entrou em 2026-12-09, com a arte do usuário).
    public static bool Enabled(VoidEvent e) => true;

    public static float DurationOf(VoidEvent e) => e switch
    {
        VoidEvent.Freeze => 5f,
        VoidEvent.Fury => 15f,
        VoidEvent.FreeShift => 10f,
        VoidEvent.DoubleGold => 30f,
        VoidEvent.Shrink => 20f,
        VoidEvent.Swift => 20f,
        VoidEvent.Giants => 20f,
        VoidEvent.NoHeal => 15f,
        VoidEvent.Regen => 20f,
        VoidEvent.Clear => 10f,      // tempo para todos voltarem
        VoidEvent.DoubleBoss => 10f, // intervalo até o 2º boss
        _ => 0f,
    };

    // kind01/pick01 em [0,1) — quem chama passa Random.value.
    // bossAlive: com boss vivo o Boss duplo sai do sorteio (pedido do usuário 2026-12-09: 3 bosses complicava).
    public static VoidEvent Pick(VoidEvent? last, float kind01, float pick01, bool bossAlive = false)
    {
        var group = kind01 < GoodChance ? Good : kind01 < GoodChance + BadChance ? Bad : Wild;
        int count = 0;
        for (int i = 0; i < group.Length; i++) if (Allowed(group[i], last, bossAlive)) count++;
        int target = Mathf.Clamp(Mathf.FloorToInt(pick01 * count), 0, count - 1);
        for (int i = 0; i < group.Length; i++)
        {
            if (!Allowed(group[i], last, bossAlive)) continue;
            if (target-- == 0) return group[i];
        }
        return group[0];
    }

    private static bool Allowed(VoidEvent e, VoidEvent? last, bool bossAlive) =>
        Enabled(e) && (!last.HasValue || last.Value != e) && !(bossAlive && e == VoidEvent.DoubleBoss);

    // Boss duplo: índices (na lista de tiers dos bosses) do 1º e do 2º boss. Os dois do tier atual; se o tier só tiver 1,
    // o 2º é do tier anterior. -1 = nenhum.
    public static void PickDoubleBoss(System.Collections.Generic.IReadOnlyList<int> tiers, int tier, float r1, float r2, out int a, out int b)
    {
        a = PickOfTier(tiers, tier, r1, -1);
        b = a < 0 ? -1 : PickOfTier(tiers, tier, r2, a);
        if (a >= 0 && b < 0) b = PickOfTier(tiers, tier - 1, r2, -1);
    }

    private static int PickOfTier(System.Collections.Generic.IReadOnlyList<int> tiers, int tier, float r01, int exclude)
    {
        int count = 0;
        for (int i = 0; i < tiers.Count; i++) if (tiers[i] == tier && i != exclude) count++;
        if (count == 0) return -1;
        int target = Mathf.Clamp(Mathf.FloorToInt(r01 * count), 0, count - 1);
        for (int i = 0; i < tiers.Count; i++)
            if (tiers[i] == tier && i != exclude && target-- == 0) return i;
        return -1;
    }

    // 5..1 nos 5 s finais; 0 fora da contagem.
    // Texto The_Void_Timer_Event_Duration (criado pelo usuário): segundos que faltam do evento com duração; null = esconde.
    public static string DurationLabel(float remaining) =>
        remaining > 0f ? $"{Mathf.CeilToInt(remaining)}s" : null;

    public static int CountdownNumber(float secondsToEvent) =>
        secondsToEvent > 0f && secondsToEvent <= CountdownSeconds ? Mathf.CeilToInt(secondsToEvent) : 0;

    public static LocString NameOf(VoidEvent e) => e switch
    {
        VoidEvent.Freeze => UiStrings.VoidFreeze,
        VoidEvent.Clear => UiStrings.VoidClear,
        VoidEvent.UltimateCharge => UiStrings.VoidUltimateCharge,
        VoidEvent.Magnet => UiStrings.VoidMagnet,
        VoidEvent.SkyChest => UiStrings.VoidSkyChest,
        VoidEvent.Fury => UiStrings.VoidFury,
        VoidEvent.FreeShift => UiStrings.VoidFreeShift,
        VoidEvent.DoubleGold => UiStrings.VoidDoubleGold,
        VoidEvent.Feast => UiStrings.VoidFeast,
        VoidEvent.Shrink => UiStrings.VoidShrink,
        VoidEvent.DoubleBoss => UiStrings.VoidDoubleBoss,
        VoidEvent.Swift => UiStrings.VoidSwift,
        VoidEvent.Giants => UiStrings.VoidGiants,
        VoidEvent.NoHeal => UiStrings.VoidNoHeal,
        VoidEvent.Promotion => UiStrings.VoidPromotion,
        VoidEvent.Regen => UiStrings.VoidRegen,
        VoidEvent.Meteors => UiStrings.VoidMeteors,
        VoidEvent.Teleport => UiStrings.VoidTeleport,
        _ => UiStrings.VoidRoulette,
    };
}
