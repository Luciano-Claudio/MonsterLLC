using UnityEngine;

// Blood Mage — Sacrifício (2026-12-12): sangramento aplicado pelo acerto (projétil e anel) e consulta "está sangrando?"
// (o Shift cura muito mais de quem sangra).
public static class BloodMageBleed
{
    public static void Apply(EnemyController enemy, float hitDamage, float fractionPerSecond, float seconds)
    {
        if (enemy == null || fractionPerSecond <= 0f || seconds <= 0f || hitDamage <= 0f) return;
        if (HealthSystem.IsDead(enemy.stats.health)) return;
        var status = enemy.GetComponent<StatusEffectController>();
        if (status != null) status.ApplyStatusEffect(StatusEffectType.Bleeding, seconds, hitDamage * fractionPerSecond);
    }

    public static bool IsBleeding(EnemyController enemy)
    {
        if (enemy == null) return false;
        var status = enemy.GetComponent<StatusEffectController>();
        return status != null && status.IsEffectActive(StatusEffectType.Bleeding);
    }
}
