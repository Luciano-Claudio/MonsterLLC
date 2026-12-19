using System.Collections.Generic;
using UnityEngine;

// Quem disparou a habilidade: o jogador (tecla/botão, mira = mouse/analógico) ou o Auto Play (mira = IA).
public enum AbilitySource { Player, Auto }

// Auto Play (feedback da alpha, 2026-12-06: "tem que clicar em tudo"): a IA mira no monstro mais perto,
// ataca só com monstro no alcance, solta a Ultimate em grupo/chefe e usa o Shift de cada herói.
// O jogador só anda. Regras puras aqui; a varredura dos monstros fica no HeroController.
// Cabeçada automática do urso (Druid Primal Fury): pra onde ela vai.
public enum HeadbuttGoal { None, Escape, Boss, Crowd, MiniBoss }

public static class AutoPlayRules
{
    // 2026-12-12 (usuário: "manual eu ataco mais longe que o Auto Play"): a IA enxerga e ataca TUDO que está na
    // tela visível, não mais um círculo de 12 com teto de 10 (a tela tem ~20 de meia largura). O herói atualiza a
    // tela a cada varredura (SetView); sem câmera vale a de referência 640x360 a 16 px/unidade.
    public const float DefaultViewHalfWidth = 20f, DefaultViewHalfHeight = 11.25f;
    public static float ViewHalfWidth { get; private set; } = DefaultViewHalfWidth;
    public static float ViewHalfHeight { get; private set; } = DefaultViewHalfHeight;
    public static void SetView(float halfWidth, float halfHeight)
    {
        ViewHalfWidth = Mathf.Max(1f, halfWidth); ViewHalfHeight = Mathf.Max(1f, halfHeight);
    }
    // Círculo que cobre a tela inteira (varredura física); quem está fora da tela é descartado por OnScreen.
    public static float ScanRadius => Mathf.Sqrt(ViewHalfWidth * ViewHalfWidth + ViewHalfHeight * ViewHalfHeight);
    public static bool OnScreen(Vector2 offsetFromView) =>
        Mathf.Abs(offsetFromView.x) <= ViewHalfWidth && Mathf.Abs(offsetFromView.y) <= ViewHalfHeight;
    // Mais longe que se vê na tela (meia largura) — o maior alcance que faz sentido atacar.
    public static float MaxPrimaryRange => ViewHalfWidth;
    public const float UltCrowdRadius = 4f;       // 🔢
    public const int UltCrowdCount = 6;           // 🔢 monstros no raio pra valer a Ultimate
    public const float BossNearRadius = 8f;       // 🔢 chefe/mini-chefe nesse raio = solta a Ultimate
    public const float CloseRadius = 3f;          // 🔢 "colado" no herói (Fúria / Camuflagem)
    public const float SurroundRadius = 2f;       // 🔢 cercado (Teleporte do Mage)
    public const float ScanInterval = 0.1f;       // 🔢 varre 10x por segundo, não todo frame

    // Texto do toggle do painel de Skills.
    public static string ToggleLabel(bool on, System.Func<LocString, string> tr = null) => (on ? UiStrings.ToggleOn : UiStrings.ToggleOff).In(tr);

    public static bool WantsPrimary(bool held, bool autoPlay, bool enemyInRange) => held || (autoPlay && enemyInRange);

    public static bool InRange(float sqrDistance, float range) => sqrDistance <= range * range;

    public static float CapRange(float range) => Mathf.Min(range, MaxPrimaryRange);

    // Mage: a chama tem 4,5 de alcance no tamanho base e cresce com o tamanho da chama, a área do Primário e o corpo.
    public static float MagePrimaryRange(float hitboxSize, float primaryArea, float bodyScale) =>
        CapRange(4.5f * hitboxSize * primaryArea * bodyScale);

    // Ultimate que alcança a tela toda (Martelo do Céu do Paladin, bomba gigante do Bombardeiro; usuário, 2026-12-15):
    // chefe na tela, ou mais de 10 monstros na tela.
    public const int ScreenUltCount = 10; // 🔢
    public static bool WantsScreenUltimate(int onScreen, bool bossOnScreen) => bossOnScreen || onScreen > ScreenUltCount;

    public static bool ShouldUseUltimate(int nearCount, bool bossNear) => bossNear || nearCount >= UltCrowdCount;

    public static bool BarbarianWantsFury(int near, bool bossNear) => bossNear || near >= 2; // 🔢 "sempre no cooldown"
    // Lâminas Despertas ranged (2026-12-18): Fúria acelera as espadas arremessadas — chefe na tela ou 5+ na tela.
    public static bool BarbarianBladesWantsFury(int onScreen, bool bossOnScreen) => bossOnScreen || onScreen >= 5; // 🔢
    // Rework do Ranger (2026-12-14): Camuflagem saiu. Crimson estoura a Sangria com muitos sangrando ou ferido;
    // Beastmaster assobia (Rugido) com gente perto, ou para chamar o urso que ainda não veio.
    public static bool RangerWantsSangria(int bleeding, float healthFraction) =>
        bleeding >= RangerSangriaCrowd || (healthFraction < 0.5f && bleeding >= 1); // 🔢
    public const int RangerSangriaCrowd = 8; // 🔢
    public static bool RangerWantsRoar(int near, bool bearAlive) => !bearAlive || near >= 3; // 🔢

    // Druid (2026-12-09) — cada forma tem a própria regra.
    public const float DruidFeralBaseRange = 3f;    // 🔢 alcance da garra (~2,9) no tamanho 1
    public const int DruidLeavesScreenCount = 10;   // 🔢 Folhas pegam a tela inteira: precisa da tela cheia
    // Coruja = fuga (intocável), como a Camuflagem — mas sem o caso de vida crítica (o Druid não se cura).
    // Semana da build (2026-12-18, usuário): a Coruja cura e ataca — vida em 50% ou menos OU muitos colados (fugir).
    public const int DruidOwlCrowd = 4; // 🔢 mesmo "muitos" do teleporte do Mage
    public static bool DruidWantsOwl(float healthFraction, int near) => healthFraction <= 0.5f || near >= DruidOwlCrowd; // 🔢
    // Rugido = buff (redução de dano + veneno nos golpes), como a Fúria do Barbarian: quase sempre ligado.
    public static bool DruidWantsRoar(int near, bool bossNear) => BarbarianWantsFury(near, bossNear);
    public static bool DruidWantsLeaves(int onScreen, bool bossNear) => bossNear || onScreen >= DruidLeavesScreenCount;
    // Cleric (2026-12-11): Reza = cura de 10% em 4 ondas; usa quando a vida cai a 60% ou menos.
    public static bool ClericWantsHeal(float healthFraction) => healthFraction <= 0.6f; // 🔢
    // Julgamento (2026-12-14): a Reza explode as marcas — vale com 3+ marcados na tela ou para se curar.
    public static bool JudgmentWantsShift(int markedOnScreen, float healthFraction) =>
        markedOnScreen >= 3 || ClericWantsHeal(healthFraction); // 🔢
    // Floresta: vinhas em quem estiver a até vineRadius (15). Feral: garra, cresce com o tamanho do urso e a área do Primário.
    public static float DruidPrimaryRange(bool feral, float bodyScale, float clawArea, float vineRadius) =>
        CapRange(feral ? DruidFeralBaseRange * bodyScale * clawArea : vineRadius);
    public static bool MageWantsTeleport(int near) => near >= 4; // 🔢
    // Paladin (2026-12-11): golpe de escudo (Stun + empurrão em volta) com 3+ monstros dentro do alcance do golpe.
    public static bool PaladinWantsBash(int surround) => surround >= 3; // 🔢
    // Julgamento (2026-12-18): o Escudo do Vingador é teleguiado e nunca erra — sai com qualquer monstro no alcance.
    public static bool PaladinWantsAvenger(int inRange) => inRange >= 1;
    // Shift do Gunslinger (2026-12-19): 1º tiro a mais na próxima rajada. Sai quando há monstro no alcance da bala;
    // o boss (ou mini-chefe) no alcance leva o tiro, senão o monstro mais perto. -1 = ninguém no alcance.
    public static int GunslingerShiftTarget(Vector2 origin, IReadOnlyList<Vector2> positions, IReadOnlyList<bool> isBoss, float range)
    {
        int best = -1; bool bestBoss = false; float bestSqr = float.MaxValue, rangeSqr = range * range;
        for (int i = 0; i < positions.Count; i++)
        {
            float d = (positions[i] - origin).sqrMagnitude;
            if (d > rangeSqr) continue;
            bool boss = i < isBoss.Count && isBoss[i];
            if (best >= 0 && bestBoss && !boss) continue;
            if (best >= 0 && bestBoss == boss && d >= bestSqr) continue;
            best = i; bestBoss = boss; bestSqr = d;
        }
        return best;
    }
    public static bool AssassinShadowWantsShift(int near) => near >= 3; // 🔢 cercado → teleporta e deixa a sombra explosiva
    // Rogue (2026-12-19): cercado, rola para o lado mais vazio (a Cambalhota ataca no fim — bumerangues/bomba).
    public static bool RogueWantsRoll(int surround) => surround >= 3; // 🔢
    // Blood Mage (2026-12-12): Sacrifício suga com vida baixa e a horda sangrando; Invocador suga sempre que dá (cria Elemental).
    public static bool BloodSacrificeWantsShift(float healthFraction, int bleedingOnScreen) => healthFraction < 0.6f && bleedingOnScreen >= 3; // 🔢
    public static bool BloodSummonerWantsShift(bool enemyInRange) => enemyInRange;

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

    // Durante um Shift que usa mira, quem o disparou é dono da mira até o fim: Shift automático nunca lê o
    // mouse; Shift apertado à mão nunca é sobrescrito pela mira do Auto Play (bug: teleporte do Mage ia pro
    // monstro mais perto em vez do mouse). null = sem Shift com mira em andamento (mira normal).
    public static AbilitySource? ShiftAimOwner(bool usingShift, bool shiftUsesAim, AbilitySource source)
        => usingShift && shiftUsesAim ? source : (AbilitySource?)null;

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

    public const float MaxLeadSeconds = 2f;   // 🔢 encontro mais longe que isso = atira direto
    public const float AimErrorDegrees = 8f;  // 🔢 o tiro automático ainda erra (pedido do usuário: mira não perfeita)
    public const float MageTurnDegreesPerSecond = 240f; // 🔢 mira do Mage gira como um mouse, sem pular

    // Mira com antecipação: direção pra acertar um alvo em movimento (velocidade estimada) com um projétil reto.
    // false = sem solução útil (alvo mais rápido que o projétil, ou encontro longe demais) -> atirar direto.
    public static bool TryIntercept(Vector2 shooter, Vector2 target, Vector2 targetVelocity, float projectileSpeed, out Vector2 direction)
    {
        direction = Vector2.zero;
        if (!TryInterceptPoint(shooter, target, targetVelocity, projectileSpeed, out Vector2 point)) return false;
        direction = (point - shooter).normalized;
        return true;
    }

    // Ponto de encontro do projétil reto com o alvo (a bomba do Bombardier detona aqui).
    public static bool TryInterceptPoint(Vector2 shooter, Vector2 target, Vector2 targetVelocity, float projectileSpeed, out Vector2 point)
    {
        point = Vector2.zero;
        Vector2 d = target - shooter;
        if (projectileSpeed <= 0f || d.sqrMagnitude < 0.0001f) return false;
        float a = Vector2.Dot(targetVelocity, targetVelocity) - projectileSpeed * projectileSpeed;
        float b = 2f * Vector2.Dot(d, targetVelocity);
        float c = Vector2.Dot(d, d);
        float t;
        if (Mathf.Abs(a) < 0.0001f)
        {
            if (b >= 0f) return false;
            t = -c / b;
        }
        else
        {
            float disc = b * b - 4f * a * c;
            if (disc < 0f) return false;
            float sq = Mathf.Sqrt(disc);
            float t1 = (-b - sq) / (2f * a), t2 = (-b + sq) / (2f * a);
            t = Mathf.Min(t1, t2);
            if (t <= 0f) t = Mathf.Max(t1, t2);
        }
        if (t <= 0f || t > MaxLeadSeconds) return false;
        point = target + targetVelocity * t;
        return true;
    }

    // Mira em grupo (Bombardier, usuário 2026-12-10: "preferir onde tem mais monstros juntos"): entre os monstros
    // até maxRange, o que tem mais vizinhos dentro do raio da explosão; empate = o mais perto. -1 = nenhum no alcance.
    public static int BestClusterIndex(IReadOnlyList<Vector2> positions, Vector2 origin, float maxRange, float radius)
    {
        int best = -1, bestCount = 0;
        float bestSqr = float.MaxValue, rangeSqr = maxRange * maxRange, radiusSqr = radius * radius;
        for (int i = 0; i < positions.Count; i++)
        {
            float d = (positions[i] - origin).sqrMagnitude;
            if (d > rangeSqr) continue;
            int count = 0;
            for (int j = 0; j < positions.Count; j++)
                if ((positions[j] - positions[i]).sqrMagnitude <= radiusSqr) count++;
            if (count > bestCount || (count == bestCount && d < bestSqr)) { best = i; bestCount = count; bestSqr = d; }
        }
        return best;
    }

    // Gira 'current' até 'desired' no máximo maxDegrees (pelo lado mais curto).
    public static Vector2 RotateToward(Vector2 current, Vector2 desired, float maxDegrees)
    {
        if (desired.sqrMagnitude < 0.0001f) return current;
        if (current.sqrMagnitude < 0.0001f) return desired.normalized;
        float angle = Vector2.SignedAngle(current, desired);
        float step = Mathf.Clamp(angle, -maxDegrees, maxDegrees);
        float rad = step * Mathf.Deg2Rad;
        Vector2 c = current.normalized;
        return new Vector2(c.x * Mathf.Cos(rad) - c.y * Mathf.Sin(rad), c.x * Mathf.Sin(rad) + c.y * Mathf.Cos(rad));
    }

    // Desvio humano: roll 0..1 vira -AimErrorDegrees..+AimErrorDegrees (0,5 = exato).
    public static Vector2 ApplyAimError(Vector2 direction, float roll)
    {
        float deg = (roll * 2f - 1f) * AimErrorDegrees;
        float rad = deg * Mathf.Deg2Rad;
        Vector2 c = direction.normalized;
        return new Vector2(c.x * Mathf.Cos(rad) - c.y * Mathf.Sin(rad), c.x * Mathf.Sin(rad) + c.y * Mathf.Cos(rad));
    }
    // Cabeçada automática do urso (2026-12-14, usuário): se salvar (vida baixa com monstro colado → avança para o
    // lado vazio) > boss > multidão > mini boss. Nada disso = espera.
    public const float DruidHeadbuttEscapeHealth = 0.3f; // 🔢
    public static HeadbuttGoal DruidHeadbuttGoal(float healthFraction, int closeCount, bool boss, int crowdCount, bool miniBoss)
    {
        if (healthFraction < DruidHeadbuttEscapeHealth && closeCount > 0) return HeadbuttGoal.Escape;
        if (boss) return HeadbuttGoal.Boss;
        if (crowdCount >= UltCrowdCount) return HeadbuttGoal.Crowd;
        return miniBoss ? HeadbuttGoal.MiniBoss : HeadbuttGoal.None;
    }

    public static int CountWithin(IReadOnlyList<Vector2> enemies, Vector2 center, float radius)
    {
        int n = 0;
        float sqr = radius * radius;
        for (int i = 0; i < enemies.Count; i++) if ((enemies[i] - center).sqrMagnitude <= sqr) n++;
        return n;
    }
}
