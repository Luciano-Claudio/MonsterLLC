using System.Collections.Generic;

// Resumo final da run: o que a tela precisa do herói (especialização, nomes das skills, vida máxima por fonte),
// fotografado no fim da run (GameEvents.OnRunEnded, via CardRunStateReset) — na morte o herói já foi
// destruído quando a tela abre, e sem isto a aba Vida sumia e as skills viravam "Ataque Primário".
public static class RunSummaryHero
{
    public class Data
    {
        public SpecializationDefinition spec;
        public readonly string[] skills = new string[3];
        public float baseHealth, finalHealth;
        public readonly List<(string src, float amount)> healthParts = new();
    }

    private static Data captured;

    // Chamado no fim da run, ANTES do PermanentBonuses.Reset (a vida da loja entra na conta).
    public static void Capture(HeroController hero) => captured = hero != null ? From(hero) : null;

    public static void Clear() => captured = null;

    // O fotografado no fim da run; sem foto (tela aberta à mão), o herói vivo.
    public static Data Get(HeroController live) => captured ?? (live != null ? From(live) : null);

    private static Data From(HeroController hero)
    {
        var d = new Data { spec = hero.AppliedSpecialization, baseHealth = hero.stats.maxHealth, finalHealth = hero.EffectiveMaxHealth };
        for (int i = 0; i < d.skills.Length; i++) d.skills[i] = hero.SkillTitle(i);
        hero.DescribeMaxHealth(d.healthParts);
        return d;
    }
}
