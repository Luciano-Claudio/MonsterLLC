using UnityEngine;

// 2026-12-05 — etapa 5 do polimento visual (docs/superpowers/specs/2026-12-05-etapa5-suco-combate-design.md):
// regras do "suco do combate" — hit stop, manchas no chão, gelo azulado, vinheta de vida baixa.
public static class JuiceRules
{
    public const float HitStopGap = 0.4f;
    public const float LowHealthThreshold = 0.3f;
    public static readonly Color IceTint = new(0.6f, 0.8f, 1f);

    // Tranco só nos golpes que importam; monstro comum nunca (na horda seria constante).
    public static float HitStopSeconds(bool killed, bool bossLike, bool ultimateFirstHit, bool crit)
    {
        if (killed && bossLike) return 0.1f;
        if (ultimateFirstHit) return 0.05f;
        if (crit && bossLike) return 0.033f;
        return 0f;
    }

    public static bool CanHitStop(float nowUnscaled, float lastUnscaled) => nowUnscaled - lastUnscaled >= HitStopGap - 1e-4f;

    // Cor da mancha pela família do monstro (nome do prefab). Ler a cor dos sprites em runtime não dá (textura
    // não legível), então vai por palavra-chave; o resto é sangue.
    public static Color SplatColorFor(string monsterName)
    {
        string n = monsterName ?? "";
        if (Has(n, "Slime")) return Has(n, "Blue") ? new Color(0.3f, 0.55f, 0.9f) : new Color(0.35f, 0.75f, 0.3f);
        if (Has(n, "Skeleton") || Has(n, "Skull") || Has(n, "Bone") || Has(n, "Lich") || Has(n, "Spectre") || Has(n, "Ghost")
            || Has(n, "Wraith") || Has(n, "Undead")) return new Color(0.62f, 0.6f, 0.56f); // pó
        if (Has(n, "Golem") || Has(n, "Rock") || Has(n, "Stone") || Has(n, "Gargoyle")) return new Color(0.45f, 0.36f, 0.27f); // cascalho
        if (Has(n, "Fire") || Has(n, "Imp") || Has(n, "Diablo") || Has(n, "Balrog") || Has(n, "Burning") || Has(n, "Phoenix")
            || Has(n, "Draco")) return new Color(0.16f, 0.13f, 0.12f); // cinza preta
        if (Has(n, "Void") || Has(n, "Shadow") || Has(n, "Nightmare")) return new Color(0.4f, 0.22f, 0.55f);
        return new Color(0.45f, 0.06f, 0.08f); // sangue
    }

    private static bool Has(string s, string key) => s.IndexOf(key, System.StringComparison.OrdinalIgnoreCase) >= 0;

    // Mancha irregular: raio por setor (8 setores, sorteados por hash do formato) interpolado; centro sempre cheio.
    public static bool SplatPixel(int shape, int x, int y, int size)
    {
        float c = size * 0.5f;
        float dx = x + 0.5f - c, dy = y + 0.5f - c;
        float dist = Mathf.Sqrt(dx * dx + dy * dy);
        float angle = (Mathf.Atan2(dy, dx) / (2f * Mathf.PI) + 1f) % 1f * 8f;
        int s0 = Mathf.FloorToInt(angle) % 8, s1 = (s0 + 1) % 8;
        float f = angle - Mathf.Floor(angle);
        float r01 = Mathf.Lerp(SectorRadius(shape, s0), SectorRadius(shape, s1), f);
        return dist <= c * r01;
    }

    private static float SectorRadius(int shape, int sector) =>
        0.55f + 0.4f * WorldHash.Hash2DFloat(shape, sector, channel: 970, seed: 12345);

    // 0 acima de 30% de vida; abaixo, 0,35–0,55 pulsando 1x por segundo, mais forte quanto menor a vida.
    public static float VignetteLowHealth(float health01, float time)
    {
        if (health01 >= LowHealthThreshold) return 0f;
        float severity = 1f - Mathf.Clamp01(health01 / LowHealthThreshold);
        float pulse = 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * time);
        return 0.35f + 0.1f * severity + 0.1f * pulse;
    }

    public static Color BaseColor(Color original, bool frozen) => frozen ? original * IceTint : original;

    // Pacote alpha 0.2: boss em enrage vai ficando avermelhado (0 = cor normal, 1 = tom máximo).
    public static readonly Color EnrageTintMax = new Color(1f, 0.45f, 0.45f, 1f);
    public static Color BaseColor(Color original, bool frozen, float enrage01)
    {
        var c = BaseColor(original, frozen);
        return enrage01 <= 0f ? c : c * Color.Lerp(Color.white, EnrageTintMax, Mathf.Clamp01(enrage01));
    }

    // Rework do Ranger (2026-12-14): tinta de fora (marca âmbar do Beastmaster, pulso vermelho do Crimson) por cima.
    public static Color BaseColor(Color original, bool frozen, float enrage01, Color? extra)
    {
        var c = BaseColor(original, frozen, enrage01);
        return extra.HasValue ? c * extra.Value : c;
    }
}
