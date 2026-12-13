using UnityEngine;

// Companheiros da 1ª leva de cartas impactantes (docs/superpowers/specs/2026-12-10-cartas-impactantes-leva1-design.md):
// Arma Desperta (Barbarian, 1 arma por nível até 4, 40% do golpe) e Clone (todos, reflexo do herói: dura 8→16 s, +2 s/nível; volta a cada 40→36 s, −1 s/nível — 2026-12-10).
// Os 2 usam o PetController (IA de pet), sem as cartas de pet.
public static class CompanionRules
{
    public const float WeaponShare = BarbarianSpecRules.BladeShare; // 60% desde o rework (2026-12-12)
    public const int MaxWeapons = 4;
    public const float CloneShare = 1f;
    public const float CloneAlpha = 0.6f;

    public static int WeaponCount(int level) => Mathf.Clamp(level, 0, MaxWeapons);

    public static float CloneCooldown(int level) => level <= 0 ? 0f : 41f - Mathf.Min(level, 5);

    // Clone ataca no ritmo do primário do herói (piso 0,1 s para nunca travar em 0).
    public static float CloneAttackInterval(float heroCooldownSeconds) => Mathf.Max(0.1f, heroCooldownSeconds);

    // Clone solta a ultimate do herói quando a barra própria enche e há um monstro para mirar.
    public static bool CloneReadyToUlt(float energy, float max, bool hasTarget) => max > 0f && energy >= max && hasTarget;

    // Clone só usa o Shift que dá dano: Fúria do Barbarian e Rugido do Druid Feral (teleporte, camuflagem e cura não).
    public static bool UsesShift(bool barbarian, bool feral) => barbarian || feral;

    // Shift do clone volta no mesmo tempo de recarga do Shift do herói (0 = sem Shift).
    public static bool CloneShiftReady(float sinceLast, float cooldown) => cooldown > 0f && sinceLast >= cooldown;

    // Tamanho do clone: o do herói sem o Avatar do herói, vezes o Avatar do próprio clone.
    public static float CloneScale(float heroScale, float heroAvatar, float cloneAvatar) =>
        heroScale / Mathf.Max(0.0001f, heroAvatar) * cloneAvatar;

    public static float CloneDuration(int level) => level <= 0 ? 0f : 6f + 2f * Mathf.Min(level, 5);

    // Alcance do clone de quem ataca de longe (para e dispara RangedAttack); 0 = golpe de contato.
    public static float CloneRange(string heroId) => heroId switch
    {
        "Ranger" => 5f,
        "Mage" => 2.5f,
        "DruidForest" => 6f,
        _ => 0f,
    };

    // Tempo de vida do companheiro: 0 = para sempre (pets normais e armas).
    public static bool Expired(float lifetime, float elapsed) => lifetime > 0f && elapsed >= lifetime;
}
