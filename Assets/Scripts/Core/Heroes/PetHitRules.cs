// 2026-12-08 — efeitos das cartas de pet no golpe (docs/superpowers/specs/2026-12-08-pets-ia-cartas-design.md).
// Mordida Ardente: DoT do pet (Fênix = Fogo; Urso e Elemental de Sangue = Sangramento) por BiteDuration, com
// `searing` (valor da carta: 0,2/nível) do dano do golpe por segundo. Vínculo Vital: herói cura `vital` (0,02/nível)
// do dano causado pelo pet.
public static class PetHitRules
{
    public const float BiteDuration = 3f;

    public static float BiteDps(float hitDamage, float searing) => hitDamage * searing;

    public static float Heal(float totalDamage, float vital) => totalDamage * vital;

    // Bônus temporário de dano do pet (Fênix Vingativa, Fúria Compartilhada): o maior multiplicador ativo vence e fica a
    // maior duração restante — antes o mais novo sobrescrevia o outro.
    public static (float multiplier, float remaining) MergeBonus(float curMult, float curLeft, float newMult, float newLeft)
    {
        if (curLeft <= 0f) return (newMult, newLeft);
        return (curMult > newMult ? curMult : newMult, curLeft > newLeft ? curLeft : newLeft);
    }
}
