using System.Collections.Generic;
using UnityEngine;

// Ativação do Assassin (2026-12-12, docs/superpowers/specs/2026-12-12-assassin-ativacao-design.md).
// Executor = estocada reta que atravessa, lâminas extras caçam o mais ferido, execução, golpe pelas costas.
// Sombra = círculo de lâminas que deixa sombras-isca (só monstro comum), teleporte com sombra explosiva.
public static class AssassinRules
{
    public const string ExecutorId = "assassin_executor";
    public const string ShadowId = "assassin_shadow";

    public const int ExecutorBasePierce = 3;           // 🔢 monstros atravessados pela estocada
    public const int BladesPerRing = 5;                // 5 lâminas de 75° em 75° fecham o círculo (Sombra); sem teto de lâminas
    public const int MaxShadows = 20;                  // 🔢 sombras vivas ao mesmo tempo (era 12; usuário subiu, 2026-12-12)
    public const float ExecutorRangeFactor = 2f;       // 🔢 estocada = o dobro do alcance
    public const float ShadowRangeFactor = 0.75f;      // 🔢 círculo da Sombra mais curto
    public const float ExecuteThreshold = 0.15f;       // 🔢 vida abaixo disso → executa
    public const float UltExecuteThreshold = 0.30f;    // 🔢 na forma sombria
    // 🔢 boss e mini boss: dano extra em vez de execução. Era 2× — usuário viu 800 num boss sem cartas
    // (2026-12-12): na Ultimate empilhava Thousand Blades ×2 · elite ×2 · crítico forçado ×2 = ×8.
    public const float EliteDamageMultiplier = 1.5f;
    // Crítico forçado da Ultimate do Executor vale só em monstro comum; boss e mini boss usam a chance normal.
    public static bool ForceCrit(bool ultAlwaysCrit, bool bossOrMini) => ultAlwaysCrit && !bossOrMini;
    public const float BackstabRadius = 1.5f;          // 🔢 monstro perto do ponto mirado
    public const float BackstabBehind = 0.8f;          // 🔢 distância atrás dele
    public const float ShadowSeconds = 2f;             // 🔢
    public const float ExplosionDelay = 2f;            // 🔢
    public const float ExplosionMultiplier = 2f;       // 🔢 × dano do ataque
    public const float ExplosionRadius = 2f;           // 🔢
    public const float UltStrikeFraction = 0.5f;       // 🔢 golpe das sombras na Ultimate
    public const float UltStrikeInterval = 1f;         // 🔢
    public const float MaxUltExtension = 10f; // 🔢 mega da Ultimate do Executor: no máximo +10 s por Ultimate
    // Quanto a forma sombria ganha por uma execução, sem passar do teto somado da Ultimate atual.
    public static float UltExtension(float alreadyExtended, float perExecution) =>
        Mathf.Clamp(Mathf.Min(perExecution, MaxUltExtension - alreadyExtended), 0f, perExecution);

    public static bool? ExecutorFor(string specId) =>
        specId == ExecutorId ? true : specId == ShadowId ? false : (bool?)null;

    // Base 1 + cartas + loja. Sem teto (2026-12-12, usuário): Executor caça mais uma vítima por lâmina;
    // Sombra abre outro anel a cada 5 (ShadowBladeLayout).
    public static int Blades(float cardBlades, int shopLevel) =>
        Mathf.Max(1, 1 + Mathf.RoundToInt(cardBlades) + Mathf.Max(0, shopLevel));

    // Sombra: anel k (a cada 5 lâminas) fica 2 raios de acerto mais longe que o anterior, para as áreas não se
    // sobreporem; dentro do anel, o mesmo leque simétrico de 75° centrado na mira. angles/reaches são preenchidas.
    public static void ShadowBladeLayout(int count, float angleStep, float baseReach, float hitRadius,
        List<float> angles, List<float> reaches)
    {
        angles.Clear(); reaches.Clear();
        for (int ring = 0; ring * BladesPerRing < count; ring++)
        {
            int inRing = Mathf.Min(BladesPerRing, count - ring * BladesPerRing);
            float center = (inRing - 1) / 2f;
            for (int i = 0; i < inRing; i++)
            {
                angles.Add((i - center) * angleStep);
                reaches.Add(baseReach + ring * 2f * hitRadius);
            }
        }
    }

    public static float Threshold(bool ultimate, float cardBonus) => (ultimate ? UltExecuteThreshold : ExecuteThreshold) + cardBonus;

    // Só monstro comum vivo abaixo do limite; boss e mini boss nunca (tomam dano dobrado).
    public static bool ShouldExecute(float healthFractionAfterHit, bool bossOrMini, float threshold) =>
        !bossOrMini && healthFractionAfterHit > 0f && healthFractionAfterHit < threshold;

    // Índices dentro do alcance, do mais ferido (menor fração de vida) ao menos ferido; empate = mais perto.
    public static List<int> VictimOrder(Vector2 origin, IReadOnlyList<Vector2> positions, IReadOnlyList<float> healthFractions, float range)
    {
        var result = new List<int>();
        float rangeSqr = range * range;
        for (int i = 0; i < positions.Count; i++)
            if ((positions[i] - origin).sqrMagnitude <= rangeSqr) result.Add(i);
        result.Sort((a, b) =>
        {
            int byHealth = healthFractions[a].CompareTo(healthFractions[b]);
            return byHealth != 0 ? byHealth : (positions[a] - origin).sqrMagnitude.CompareTo((positions[b] - origin).sqrMagnitude);
        });
        return result;
    }

    public static Vector2 BackstabPoint(Vector2 hero, Vector2 enemy, float behind)
    {
        Vector2 away = enemy - hero;
        return enemy + (away.sqrMagnitude > 0f ? away.normalized : Vector2.up) * behind;
    }

    // Monstro perde o herói invisível? Boss sempre enxerga; mini boss enxerga quando o herói liga o flag (só o Assassin).
    public static bool HiddenFrom(bool untargetable, bool isBoss, bool isMiniBoss, bool miniBossSees) =>
        untargetable && !isBoss && !(isMiniBoss && miniBossSees);

    // Visual da sombra (2026-12-12, pedido do usuário: "nada mostra a sombra/explosão/golpe"):
    // sombra explosiva pisca em vermelho cada vez mais rápido (0,4 s → 0,08 s por piscada) até explodir.
    public const float FuseSlowPeriod = 0.4f, FuseFastPeriod = 0.08f;
    public static float FusePeriod(float timeLeft, float total) =>
        Mathf.Lerp(FuseFastPeriod, FuseSlowPeriod, total > 0f ? Mathf.Clamp01(timeLeft / total) : 0f);

    // Sombra surge em 0,15 s e some em 0,3 s (0 = invisível, 1 = cheia).
    public const float ShadowFadeIn = 0.15f, ShadowFadeOut = 0.3f;
    public static float ShadowFade(float age, float timeLeft) =>
        Mathf.Clamp01(Mathf.Min(age / ShadowFadeIn, timeLeft / ShadowFadeOut));

    // Iscas (2026-12-12, usuário): a lâmina deixou de ser isca — ela sai e volta em menos de 1 s e a horda
    // ficava "perdida" no vaivém (ou tremendo parada quando a lâmina passava por cima). Só as sombras
    // da Sombra, paradas no chão, atraem monstro comum. O herói continua imune enquanto as lâminas voam.
    public const bool BladeIsDecoy = false;
    public const bool ShadowIsDecoy = true;

    // Sombra do ataque estoura pequeno quando some (2026-12-12, usuário escolheu "estoura quando some"):
    // a horda que ela atraiu leva o estouro. Sem isso ela só distraía e não fazia nada visível.
    public const float ShadowPopMultiplier = 0.5f; // 🔢 × dano do ataque
    public const float ShadowPopRadius = 1f;       // 🔢
    public static float ShadowPopDamage(float bladeDamage) => bladeDamage * ShadowPopMultiplier;

    // Até onde o ataque acerta (Auto Play e clone, 2026-12-12): voo + raio de acerto. Sombra: o anel de fora
    // (ShadowBladeLayout) — cada 5 lâminas a mais empurram +2 raios. Executor: estocada reta, raio no caminho.
    public static float AttackReach(bool executor, int blades, float bladeReach, float hitRadius)
    {
        int outerRing = executor ? 0 : (Mathf.Max(1, blades) - 1) / BladesPerRing;
        return bladeReach + outerRing * 2f * hitRadius + hitRadius;
    }

    // Nerf do Executor (2026-12-12, usuário): a 1ª lâmina da leva dá dano cheio; da 2ª em diante, 50% (em qualquer
    // monstro). As filhas (estilhaço/ricochete) herdam o dano da lâmina de onde saíram. A Sombra não muda.
    public const float ExecutorExtraBladeFactor = 0.5f; // 🔢
    public static float BladeDamageFactor(bool executor, int bladeIndex) =>
        executor && bladeIndex > 0 ? ExecutorExtraBladeFactor : 1f;

    public static int ShadowsToRemove(int alive, int adding, int max) => Mathf.Max(0, alive + adding - max);

    // Clone Ninja (2026-12-18, usuário): o primário sai de um clone (o Assassin nunca para nem some). Depois de atacar,
    // o clone fica NinjaLingerSeconds no lugar como isca de monstro comum e golpeia quem encosta.
    public const float NinjaLingerSeconds = 2f;   // 🔢
    public const float NinjaStrikeInterval = 0.5f; // 🔢
    public const float NinjaStrikeShare = 0.2f;    // 🔢 × dano do ataque
    public const float NinjaTouchRadius = 0.8f;    // 🔢 mesmo encosto da sombra
    public const int MaxNinjas = 6;                // 🔢 vivos ao mesmo tempo (o mais velho some)
    public static float NinjaStrike(float attackDamage) => attackDamage * NinjaStrikeShare;
    public static int NinjasToRemove(int alive, int adding) => Mathf.Max(0, alive + adding - MaxNinjas);
}
