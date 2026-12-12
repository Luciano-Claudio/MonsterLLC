// 2026-12-08 — efeitos das cartas de pet no golpe (docs/superpowers/specs/2026-12-08-pets-ia-cartas-design.md).
// Mordida Ardente: DoT do pet (Fênix = Fogo; Urso e Elemental de Sangue = Sangramento) por BiteDuration, com
// `searing` (valor da carta: 0,2/nível) do dano do golpe por segundo. Vínculo Vital: herói cura `vital` (0,02/nível)
// do dano causado pelo pet.
public static class PetHitRules
{
    public const float BiteDuration = 3f;

    // 2026-12-09 (usuário): o pet bate METADE do dano do herói (o de um acerto do primário com as cartas, sem
    // crítico — o mesmo dos efeitos de item). Antes era 2 fixo e sumia no meio da run. As cartas de pet (Primal
    // Bond, Segunda Fênix = 0,5) e os bônus temporários (Fúria Compartilhada, Fênix Vingativa) multiplicam em cima.
    // 2026-12-12 (usuário, ativação do Blood Mage): pets fracos, ninguém escolhia as specs de pet → todo pet fixo bate
    // 100%. Só os Elementais temporários do Invocador ficam com metade (BloodMageRules.TempDamageShare).
    public const float HeroDamageShare = 1f; // 🔢

    public static float HitDamage(float heroDamage, float multiplier, float temporaryBonus) =>
        HitDamage(heroDamage, HeroDamageShare, multiplier, temporaryBonus);

    // Companheiros (2026-12-10): fatia própria do dano do herói (Arma Desperta 0,4; Clone 1).
    public static float HitDamage(float heroDamage, float share, float multiplier, float temporaryBonus) =>
        heroDamage * share * multiplier * temporaryBonus;

    public static float BiteDps(float hitDamage, float searing) => hitDamage * searing;

    // Vínculo Vital — balanceamento ×10 (spec 9): golpe de pet ativa a regeneração do herói por 3 s
    // (HealRules.Window, taxa HealRules.RegenPercent(nível)); mais golpes só renovam a janela.
    public static bool TriggersVitalBond(int level, int hits) => level > 0 && hits > 0;

    // Com 1 acúmulo só, aplicar troca o DoT ativo: a mordida (fraca) nunca pode apagar o Fogo/
    // Sangramento mais forte que o próprio herói já pôs no monstro. Mesma força só renova.
    public static bool ShouldApplyBite(float strongestActiveDps, float biteDps) => biteDps >= strongestActiveDps;

    // Bônus temporário de dano do pet (Fênix Vingativa, Fúria Compartilhada): o maior multiplicador ativo vence e fica a
    // maior duração restante — antes o mais novo sobrescrevia o outro.
    public static (float multiplier, float remaining) MergeBonus(float curMult, float curLeft, float newMult, float newLeft)
    {
        if (curLeft <= 0f) return (newMult, newLeft);
        return (curMult > newMult ? curMult : newMult, curLeft > newLeft ? curLeft : newLeft);
    }
}
