using UnityEngine;

// Rework do Ranger (2026-12-14) — Beastmaster: a flecha marca 1 monstro por vez (tom âmbar). O urso e os lobos vão
// nele antes de tudo (PetTargetCandidate.marked) e batem mais forte nele (DamageMultiplier, Presa Marcada).
// Estático: limpar no fim da run/troca de spec (Clear) — domain reload OFF.
public static class RangerMark
{
    public static readonly Color Amber = new Color(1f, 0.75f, 0.3f, 1f);

    public static EnemyController Current { get; private set; }
    public static float DamageMultiplier { get; private set; } = 1f;
    private static float until;

    public static void Set(EnemyController enemy, float seconds, float damageMultiplier)
    {
        if (Current != null && Current != enemy) Current.ExternalTint = null;
        Current = enemy;
        until = Time.time + seconds;
        DamageMultiplier = damageMultiplier;
        if (enemy != null) enemy.ExternalTint = Amber;
    }

    public static bool IsMarked(EnemyController enemy)
    {
        Validate();
        return enemy != null && enemy == Current;
    }

    // Marca vencida ou alvo morto: some (e a tinta volta).
    public static void Validate()
    {
        if (Current == null) { Current = null; return; }
        if (Current.IsDead || Time.time > until) Clear();
    }

    public static void Clear()
    {
        if (Current != null) Current.ExternalTint = null;
        Current = null;
        DamageMultiplier = 1f;
    }
}
