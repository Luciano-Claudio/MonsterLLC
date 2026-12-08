using System.Collections.Generic;
using UnityEngine;

// Etapas 1+2 (docs/superpowers/specs/2026-11-24-etapas-1-2-run-25min-cartas-design.md, 5.2/5.3/5.6) —
// Pacote alpha 0.2: 1 boss por tier (sorteado em DayTimer.StartRun) a cada 2:30, via DayTimer.Schedule.
// - Vários bosses podem estar vivos; só o Divine God (último espaço) segura o relógio em 0.
// - Alpha 0.2: boss +25% de velocidade (2× longe do herói). Enrage sem limite: velocidade desde 30 s,
//   dano e velocidade de ataque (até 2×) desde 60 s, +1 degrau a cada 15 s; tom vermelho crescente.
// - À noite, +velocidade (RunSettings.nightSpeedMultiplier), somado ao enrage.
// - Boss longe demais do herói é teleportado pra perto (fora da câmera), como antes.
// Saiu: Boss Timer por dia, escolha por peso de tier e a "bag sem repetição" (a ordem é fixa).
public class WorldBossSpawnManager : MonoBehaviour
{
    public static WorldBossSpawnManager Instance { get; private set; }

    public WorldGenerationSettings worldSettings;
    public BossSpawnSettings bossSettings; // distâncias de spawn/teleporte (o intervalo agora vem do RunSettings)

    private Transform player;
    private readonly List<EnemyController> aliveBosses = new();
    public int AliveCount => aliveBosses.Count;

    // Sistema de som (2026-12-02): a música de boss/Divine God segue os bosses VIVOS (o morto sai da lista só no Tick).
    public bool AnyBossAlive(bool divineGodOnly)
    {
        for (int i = 0; i < aliveBosses.Count; i++)
        {
            var b = aliveBosses[i];
            if (b == null || b.IsDead) continue;
            if (!divineGodOnly || b is DivineGodController) return true;
        }
        return false;
    }

    private int spawnedSlots;
    private EnemyController finalBoss;
    private bool finalBossKilledFired;
    public int BossesKilled { get; private set; }

    // Adendo alpha 0.2: tiers dos bosses vivos (sem mini boss), pra horda se dividir entre eles (HordeTierRules).
    public void CollectAliveBossTiers(List<int> into)
    {
        into.Clear();
        for (int i = 0; i < aliveBosses.Count; i++)
        {
            var b = aliveBosses[i];
            if (b != null && !b.IsDead && b.IsBoss && b.Tier >= 1) into.Add(b.Tier);
        }
    }

    // Maior tempo vivo entre os bosses vivos (telemetria do enrage). Lido 1x por segundo.
    public float MaxBossAliveSeconds
    {
        get
        {
            float max = 0f;
            for (int i = 0; i < aliveBosses.Count; i++)
                if (aliveBosses[i] != null && aliveBosses[i].AliveSeconds > max) max = aliveBosses[i].AliveSeconds;
            return max;
        }
    }

    private float replacementCooldownTimer; // proteção contra teleporte repetido na borda do bossDespawnDistance

    private void Awake() => Instance = this;

    // Mantidos só por compatibilidade com os botões de debug antigos (dia/tier não existem mais na run).
    public void SyncDayOverride(bool enabled, int day) { }
    public void SyncTierIsolation(bool enabled, int tier) { }

    private void OnEnable()
    {
        GameEvents.OnHeroSpawned += HandleHeroSpawned;
        GameEvents.OnDayStart += HandleRunStart;
        GameEvents.OnClearAllEnemies += HandleClearAllEnemies;
        GameEvents.OnEnemyKilled += HandleEnemyKilled;
    }

    private void OnDisable()
    {
        GameEvents.OnHeroSpawned -= HandleHeroSpawned;
        GameEvents.OnDayStart -= HandleRunStart;
        GameEvents.OnClearAllEnemies -= HandleClearAllEnemies;
        GameEvents.OnEnemyKilled -= HandleEnemyKilled;
    }

    private void HandleHeroSpawned(Transform hero) => player = hero;

    private void HandleRunStart()
    {
        spawnedSlots = 0;
        finalBoss = null;
        finalBossKilledFired = false;
        BossesKilled = 0;
    }

    private void HandleEnemyKilled(int energy, bool isBoss)
    {
        if (isBoss) BossesKilled++;
    }

    private void HandleClearAllEnemies()
    {
        foreach (var boss in aliveBosses)
        {
            if (boss != null) Destroy(boss.gameObject);
        }
        aliveBosses.Clear();
    }

    private void Update()
    {
        if (!GameplayGate.IsActive || HeroController.IsDying) return;
        Tick(Time.deltaTime);
    }

    private void Tick(float deltaTime)
    {
        var timer = DayTimer.Instance;
        if (timer == null || timer.Schedule == null || player == null || worldSettings == null || bossSettings == null) return;

        for (int i = aliveBosses.Count - 1; i >= 0; i--)
            if (aliveBosses[i] == null || aliveBosses[i].IsDead) aliveBosses.RemoveAt(i);

        UpdateFinalBoss(timer);
        SpawnDueBosses(timer);
        ApplyRunMultipliers(timer);
        TeleportFarBoss(deltaTime);
    }

    private void UpdateFinalBoss(DayTimer timer)
    {
        if (finalBoss == null && !finalBossKilledFired) { timer.FinalBossAlive = false; return; }
        if (finalBossKilledFired) return;
        if (finalBoss.IsDead)
        {
            finalBossKilledFired = true;
            timer.FinalBossAlive = false;
            GameEvents.FinalBossKilled();
        }
    }

    private void SpawnDueBosses(DayTimer timer)
    {
        var schedule = timer.Schedule;
        var order = timer.RunBosses; // pacote alpha 0.2: os 10 sorteados da partida
        int due = schedule.SlotsDueBy(timer.RunElapsed);
        while (spawnedSlots < due)
        {
            var definition = order != null && spawnedSlots < order.Count ? order[spawnedSlots] : null;
            if (definition == null || definition.prefab == null) { spawnedSlots++; continue; } // espaço vazio: minuto sem boss
            if (definition.prefab.GetComponent<EnemyController>() == null)
            {
                // Revisão final (achado 2): prefab sem EnemyController não é boss — pula o espaço em vez
                // de tentar de novo pra sempre (travaria todos os bosses seguintes, Divine God incluso).
                Debug.LogWarning($"[WorldBossSpawnManager] {definition.name}: prefab sem EnemyController — minuto {spawnedSlots + 1} fica sem boss.");
                spawnedSlots++;
                continue;
            }

            var spawned = SpawnBoss(definition);
            if (spawned == null) return; // nenhuma posição válida agora — tenta de novo no próximo frame
            spawnedSlots++;
            if (definition.tier == 10)
            {
                finalBoss = spawned;
                timer.FinalBossAlive = true;
            }
            GameEvents.BossGroupSpawned(new[] { spawned.transform });
        }
    }

    private void ApplyRunMultipliers(DayTimer timer)
    {
        var schedule = timer.Schedule;
        float night = timer.IsNight && timer.Settings != null ? timer.Settings.nightSpeedMultiplier : 1f;
        for (int i = 0; i < aliveBosses.Count; i++)
        {
            var boss = aliveBosses[i];
            float alive = boss.AliveSeconds;
            float distance = player != null ? Vector2.Distance(boss.transform.position, player.position) : 0f;
            boss.SetRunMultipliers(BossSpeedRules.Multiplier(distance) * schedule.EnrageSpeedMultiplier(alive) * night,
                schedule.EnrageDamageMultiplier(alive));
            boss.SetEnrage(schedule.EnrageAttackSpeedMultiplier(alive), schedule.EnrageTint01(alive));
        }
    }

    private void TeleportFarBoss(float deltaTime)
    {
        if (replacementCooldownTimer > 0f) { replacementCooldownTimer -= deltaTime; return; }
        for (int i = aliveBosses.Count - 1; i >= 0; i--)
        {
            float distance = Vector2.Distance(aliveBosses[i].transform.position, player.position);
            if (distance <= bossSettings.bossDespawnDistance) continue;
            if (TeleportBossNearPlayer(aliveBosses[i])) replacementCooldownTimer = bossSettings.bossReplacementCooldown;
            break; // só 1 por frame
        }
    }

    private bool TeleportBossNearPlayer(EnemyController boss)
    {
        float minDistanceFromOrigin = worldSettings.safeZoneRadius + bossSettings.spawnSafetyPadding;
        if (!WorldSpawnUtility.TryGetSpawnPosition(
                player.position, bossSettings.bossReplacementSpawnMinDistance, bossSettings.bossReplacementSpawnMaxDistance,
                minDistanceFromOrigin, bossSettings.maxSpawnPositionAttempts, out var newPosition,
                bossSettings.spawnObstacleClearanceRadius, bossSettings.obstacleLayerMask, preferOutsideCameraView: true))
        {
            return false;
        }

        boss.CancelAttackForTeleport(); // cancela golpe telegrafado ANTES do salto
        boss.transform.position = newPosition;
        return true;
    }

    // The Void (evento Boss duplo): boss fora do cronograma, com a mesma chegada (posição, fumaça, Boss Sign). null =
    // sem posição agora (quem chama tenta de novo).
    public EnemyController SpawnExtraBoss(BossDefinitionSO definition)
    {
        if (definition == null || definition.prefab == null || player == null) return null;
        if (definition.prefab.GetComponent<EnemyController>() == null) return null;
        var spawned = SpawnBoss(definition);
        if (spawned != null) GameEvents.BossGroupSpawned(new[] { spawned.transform });
        return spawned;
    }

    private EnemyController SpawnBoss(BossDefinitionSO definition)
    {
        float minDistanceFromOrigin = worldSettings.safeZoneRadius + bossSettings.spawnSafetyPadding;
        bool preferOutsideView = Random.value < bossSettings.outsideCameraViewChance;
        Vector3 spawnPosition;
#if UNITY_EDITOR
        if (debugFixedSpawn) spawnPosition = player.position + Vector3.right * 8f; else
#endif
        if (!WorldSpawnUtility.TryGetSpawnPosition(
                player.position, bossSettings.bossReplacementSpawnMinDistance, bossSettings.bossReplacementSpawnMaxDistance,
                minDistanceFromOrigin, bossSettings.maxSpawnPositionAttempts, out spawnPosition,
                bossSettings.spawnObstacleClearanceRadius, bossSettings.obstacleLayerMask, preferOutsideView))
        {
            return null;
        }

        var bossObj = Instantiate(definition.prefab, spawnPosition, Quaternion.identity, EnemyController.BossesContainer);
        WorldSpawnUtility.RestrictToOpenWorldGraph(bossObj);
        var controller = bossObj.GetComponent<EnemyController>();
        if (controller == null) { Destroy(bossObj); return null; }
        controller.SetIsBoss(true);
        controller.SetSpawnInfo(definition.tier, false);
        BossArrivalFx.Play(spawnPosition); // rachadura + fumaça (etapa 5 do polimento)
        controller.ForceImmediateAggro();
        aliveBosses.Add(controller);
        return controller;
    }

#if UNITY_EDITOR
    // Só para verificação no Editor (eval): roda 1 passo ignorando pausa/estado do jogo.
    // Fora do Play Mode não existe mundo pra achar posição de spawn: a eval usa uma posição fixa.
    private bool debugFixedSpawn;

    public void DebugTick(Transform hero)
    {
        player = hero;
        debugFixedSpawn = !Application.isPlaying;
        Tick(0f);
    }

    public IReadOnlyList<EnemyController> DebugAliveBosses => aliveBosses;
#endif
}
