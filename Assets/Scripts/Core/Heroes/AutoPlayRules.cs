using System.Collections.Generic;
using UnityEngine;

// Quem disparou a habilidade: o jogador (tecla/botão, mira = mouse/analógico) ou o Auto Play (mira = IA).
public enum AbilitySource { Player, Auto }

// Auto Play (feedback da alpha, 2026-12-06: "tem que clicar em tudo"): a IA mira no monstro mais perto,
// ataca só com monstro no alcance, solta a Ultimate em grupo/chefe e usa o Shift de cada herói.
// O jogador só anda. Regras puras aqui; a varredura dos monstros fica no HeroController.
public static class AutoPlayRules
{
    public const float ScanRadius = 12f;          // 🔢 até onde a IA "enxerga" (meia tela de altura ~11)
    public const float MaxPrimaryRange = 10f;     // 🔢 herói de longe (Ranger) não atira fora da tela
    public const float UltCrowdRadius = 4f;       // 🔢
    public const int UltCrowdCount = 6;           // 🔢 monstros no raio pra valer a Ultimate
    public const float BossNearRadius = 8f;       // 🔢 chefe/mini-chefe nesse raio = solta a Ultimate
    public const float CloseRadius = 3f;          // 🔢 "colado" no herói (Fúria / Camuflagem)
    public const float SurroundRadius = 2f;       // 🔢 cercado (Teleporte do Mage)
    public const float ScanInterval = 0.1f;       // 🔢 varre 10x por segundo, não todo frame

    // Texto do toggle do painel de Skills.
    public static string ToggleLabel(bool on) => on ? "On" : "Off";

    public static bool WantsPrimary(bool held, bool autoPlay, bool enemyInRange) => held || (autoPlay && enemyInRange);

    public static bool InRange(float sqrDistance, float range) => sqrDistance <= range * range;

    public static float CapRange(float range) => Mathf.Min(range, MaxPrimaryRange);

    public static bool ShouldUseUltimate(int nearCount, bool bossNear) => bossNear || nearCount >= UltCrowdCount;

    public static bool BarbarianWantsFury(int near, bool bossNear) => bossNear || near >= 2; // 🔢 "sempre no cooldown"
    public static bool RangerWantsCamouflage(float healthFraction, int near) => healthFraction < 0.4f && near >= 3; // 🔢
    public static bool MageWantsTeleport(int near) => near >= 4; // 🔢

    // Direção pra longe do centro do grupo; grupo em cima do herói = usa a direção reserva (ex.: andar).
    public static Vector2 EscapeDirection(Vector2 heroPosition, Vector2 crowdCenter, Vector2 fallback)
    {
        Vector2 away = heroPosition - crowdCenter;
        return away.sqrMagnitude < 0.0001f ? fallback : away.normalized;
    }

    public const int TeleportSamples = 16;         // 🔢 direções testadas pro teleporte automático
    public const float TeleportClearRadius = 3f;   // 🔢 raio em volta do destino que conta como "cheio"

    // Trava de segurança (Shift e Ultimate): habilidade automática nunca lê o mouse; a apertada pelo jogador
    // sempre lê (mesmo com Auto Play ligado).
    public static bool ReadsPlayerAim(AbilitySource source) => source == AbilitySource.Player;

    // Teleporte automático do Mage: testa TeleportSamples pontos no alcance e escolhe o com MENOS monstros
    // em volta; empate = o mais LONGE do monstro mais próximo; ainda empatado = o mais alinhado com a
    // direção preferida (fuga do grupo).
    public static Vector2 SafestDirection(Vector2 hero, IReadOnlyList<Vector2> enemies, float distance, Vector2 preferred)
    {
        Vector2 pref = preferred.sqrMagnitude > 0.0001f ? preferred.normalized : Vector2.up;
        float clearSqr = TeleportClearRadius * TeleportClearRadius;
        Vector2 best = pref;
        int bestCount = int.MaxValue;
        float bestNearest = float.MinValue;
        float bestDot = float.MinValue;
        for (int i = 0; i < TeleportSamples; i++)
        {
            // Começa na direção preferida, então empate exato devolve ela mesma.
            float a = Mathf.Atan2(pref.y, pref.x) + i * (2f * Mathf.PI / TeleportSamples);
            var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            Vector2 landing = hero + dir * distance;
            int count = 0;
            float nearest = float.MaxValue;
            for (int e = 0; e < enemies.Count; e++)
            {
                float d = (enemies[e] - landing).sqrMagnitude;
                if (d <= clearSqr) count++;
                if (d < nearest) nearest = d;
            }
            float dot = Vector2.Dot(dir, pref);
            bool better = count < bestCount
                || (count == bestCount && nearest > bestNearest + 1e-3f)
                || (count == bestCount && Mathf.Abs(nearest - bestNearest) <= 1e-3f && dot > bestDot + 1e-5f);
            if (better)
            {
                best = dir; bestCount = count; bestNearest = nearest; bestDot = dot;
            }
        }
        return best;
    }
}
