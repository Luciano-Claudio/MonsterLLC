// Catálogo de cartas — estado das cartas que muda DURANTE a run (contadores, pilhas, buffs, recargas).
// Estático (só existe 1 herói); zerado em todo começo de run (CardRunStateReset, OnDayStart), porque o
// domain reload está desligado e o valor de uma run vazaria para a próxima.
public static class CardRunState
{
    public static int Kills;              // Endless Hunger, Titan's Tribute
    public static int KillsSinceDamage;   // Unbroken
    public static int BossesKilled;       // Trophy Hunter, Survivor's Legacy
    public static int MiniBossesKilled;   // idem (contam junto com os bosses desde 2026-11-27)
    public static int FeverStacks;        // Critical Fever
    public static float FeverRemaining;
    public static float NextPrimaryBonus; // Relentless Momentum + Crowd Breaker pendentes
    public static float NextPrimaryArea;  // Relentless Momentum (área)
    public static float PendingPrimaryBonus; // bônus guardado para o PRÓXIMO ataque primário
    public static float PendingPrimaryArea;
    public static int AttackTargets;      // inimigos atingidos no ataque primário atual (Crowd Breaker)
    public static object FocusTarget;     // Predator's Focus (EnemyController, guardado como object no Core)
    public static int FocusStacks;
    public static int DotTicks;           // Affliction Heart / Affliction Harvest
    public static int PrimaryHits;        // Echo Fang
    public static float LastEmberTime = float.NegativeInfinity; // Last Ember (tempo da run em que disparou)
    public static bool RevivalUsed; // loja permanente — Ressurreição (1 por run)
    public static float MovingSeconds;    // Relentless Momentum / Moving Fortress
    public static int ScarStacks;         // Scars of Battle
    public static float ScarRemaining;
    public static float BloodFrenzyRemaining;
    public static float SpeedBuffRemaining;   // Golden Momentum
    public static float AdrenalineRemaining;
    public static float AdrenalineCooldown;
    public static float WellspringCooldown;
    public static float MeteorTimer; // Chamado de Meteoros: segundos desde a última chuva do item
    public static float AvatarTimer;   // Avatar: segundos desde o último (conta só fora do Avatar)
    public static float AvatarElapsed = -1f; // Avatar: segundos dentro do Avatar atual; -1 = fora
    public static float AvatarScale = 1f;    // Avatar: multiplicador de tamanho agora (1 fora)

    // Morte do herói (2026-12-10, usuário): o Avatar acaba na hora (tamanho normal) e a animação de morte toca.
    public static void EndAvatar() { AvatarElapsed = -1f; AvatarScale = 1f; }
    public static float AbyssTimer;          // Abismo: segundos desde o último puxão
    public static float AutoUltimateElapsed; // Ultimate Automática: segundos desde a última Ultimate grátis
    public static float TrailDistance;       // Rastro de Chamas: distância andada desde a última poça
    public static UnityEngine.Vector2? TrailLastPosition; // Rastro de Chamas: posição do herói no frame anterior
    public static float ThornCooldown;
    // Balanceamento ×10 (spec 9): janelas de regeneração (s restantes) — matar/acertar renova pra 3 s, não acumula.
    public static float ReaperCooldown;  // Reaper's Feast: cura na hora ao matar, 1x por segundo (2026-12-11)
    public static float CrimsonWindow;   // Crimson Pact: acertar
    public static float VitalWindow;     // Vital Bond: pet acertar
    public static float RelentlessCastingWindowStart;
    public static float RelentlessCastingInWindow;
    public static bool InEcho;            // guarda de reentrada (Echo Fang, Shattered Fortune, Overkill)
    public static float RunSeconds;       // tempo de jogo da run (Last Ember)
    public static float EmberInvulnerableRemaining;
    public static float ExtraReduction;   // Gravebound + Final Stand + Scars + Moving Fortress (recalculado a cada frame)
    public static bool RelentlessArmed;   // Relentless Momentum já guardou o bônus nesta caminhada
    public static int GoldenPickups;      // Golden Momentum: coletas (1 por coleta) desde o começo da run

    public static void Reset()
    {
        Kills = 0; KillsSinceDamage = 0; BossesKilled = 0; MiniBossesKilled = 0;
        FeverStacks = 0; FeverRemaining = 0f;
        NextPrimaryBonus = 0f; NextPrimaryArea = 0f; PendingPrimaryBonus = 0f; PendingPrimaryArea = 0f; AttackTargets = 0;
        FocusTarget = null; FocusStacks = 0;
        DotTicks = 0; PrimaryHits = 0;
        LastEmberTime = float.NegativeInfinity;
        RevivalUsed = false;
        MovingSeconds = 0f;
        ScarStacks = 0; ScarRemaining = 0f;
        BloodFrenzyRemaining = 0f; SpeedBuffRemaining = 0f;
        AdrenalineRemaining = 0f; AdrenalineCooldown = 0f;
        WellspringCooldown = 0f; ThornCooldown = 0f; MeteorTimer = 0f;
        AvatarTimer = 0f; AvatarElapsed = -1f; AvatarScale = 1f; AbyssTimer = 0f; AutoUltimateElapsed = 0f; TrailDistance = 0f; TrailLastPosition = null;
        ReaperCooldown = 0f; CrimsonWindow = 0f; VitalWindow = 0f;
        RelentlessCastingWindowStart = 0f; RelentlessCastingInWindow = 0f;
        InEcho = false;
        RunSeconds = 0f; EmberInvulnerableRemaining = 0f; ExtraReduction = 0f; RelentlessArmed = false;
        GoldenPickups = 0;
    }
}
