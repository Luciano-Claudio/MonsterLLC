# Sistema de som — plano de implementação

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** música com transições suaves, ambiente e ~60 efeitos sonoros nos momentos do jogo, tudo trocável num asset.

**Architecture:** regras puras em `Assets/Scripts/Core/Audio` (testadas em EditMode). Um `SoundLibrary` (ScriptableObject em `Resources`) com cada som. Um `AudioManager` persistente (fila fixa de fontes de SFX, 2 fontes de música com passa-baixa, 1 de ambiente) e um `MusicDirector` que escolhe a faixa a cada quadro. Os sons são disparados por um `SoundHooks` que assina os eventos já existentes, mais chamadas pontuais onde não há evento.

**Tech Stack:** Unity 6000.3.8f1, C#, `AudioSource` + `AudioLowPassFilter` (sem AudioMixer: o asset de mixer não tem API pública para ser criado por código), NUnit EditMode, evals via `.superpowers/tools/eval.sh` / `evalcards.sh`.

**Spec:** `docs/superpowers/specs/2026-12-02-sistema-de-som-design.md`

## Global Constraints

- Prosa e comentários em pt-BR; nomes de API em inglês, seguindo o código existente.
- Assets/prefabs/import settings só pela API do Unity (eval), com `git diff` antes e depois; sem linhas em branco em YAML; fileIDs nunca max+1.
- Evals limpam tudo (domain reload desligado): estáticos zerados, objetos temporários destruídos.
- Sem criar objetos durante o jogo depois do aquecimento (fila fixa de fontes).
- Só os 3 heróis da alpha (Barbarian, Ranger, Mage); os outros não recebem sons.
- Música em `Streaming`; SFX `DecompressOnLoad`.
- Prioridade da música: Victory/Defeat > Divine_God > Boss > Night > Run. Mini-boss não troca a música.
- Crossfade: 2,5 s normal; 1,5 s para Boss/Divine_God; 1 s para Victory/Defeat; Run1↔Run2 começa 3 s antes do fim. Passa-baixa da faixa que sai: 22000 → 700 Hz. Pausa: 1200 Hz e volume ×0,6.
- Ambiente: `ambience_forest` de dia, `ambience_wind` de noite, crossfade de 4 s, só na run.
- Push só com confirmação do usuário (AskUserQuestion) antes.

## Review Focus

- Troca de cena menu → run → menu: o `AudioManager` não duplica e a música do menu volta.
- Muitas mortes no mesmo quadro (300 monstros): nenhum som passa do limite de vozes; nada é criado em tempo de jogo.
- Boss e noite ao mesmo tempo, boss morrendo de noite, Divine God junto com outro boss: a prioridade decide sem "piscar".
- Pausa durante um crossfade: a faixa nova não fica presa abafada nem com volume errado ao despausar.
- Vitória/derrota e voltar ao menu antes de a faixa acabar: a música do menu entra normal.

---

### Task 1: Regras puras do áudio

**Files:**
- Create: `Assets/Scripts/Core/Audio/MusicRules.cs`, `Assets/Scripts/Core/Audio/VoiceLimiter.cs`, `Assets/Scripts/Core/Audio/PitchChain.cs`, `Assets/Scripts/Core/Audio/LoudnessRules.cs`
- Test: `Assets/Tests/EditMode/AudioRulesTests.cs`

**Interfaces:**
- Produces:
  - `enum MusicTrack { None, Menu, Run, Night, Boss, DivineGod, Victory, Defeat }`
  - `struct MusicContext { bool inMenu, inRun, isNight, bossAlive, divineGodAlive; bool? runResult /* true vitória, false derrota, null em andamento */ }`
  - `static MusicTrack MusicRules.Pick(MusicContext c)`
  - `static float MusicRules.FadeSeconds(MusicTrack to)` → 1,5 Boss/DivineGod; 1 Victory/Defeat; 2,5 resto
  - `class RunPlaylist { int Current; int Next(); void Interrupted(); }` (2 faixas: 0 = Run1, 1 = Run2; `Next()` alterna; depois de `Interrupted()`, o próximo `Next()` devolve a faixa diferente da última tocada)
  - `class VoiceLimiter { VoiceLimiter(int maxVoices, float minInterval); bool TryStart(float now, int playingNow); }`
  - `class PitchChain { PitchChain(float stepSemitones, float maxSemitones, float resetAfter); float Next(float now); }` → multiplicador de tom
  - `static float LoudnessRules.VolumeFor(float rmsDb, float targetDb)` → `Mathf.Clamp(10^((target-rms)/20), 0.05, 1)`

- [ ] **Step 1: Testes** em `AudioRulesTests`:
  - `Pick`: `runResult=true` → Victory mesmo com boss vivo; `divineGodAlive && bossAlive` → DivineGod; `bossAlive && isNight` → Boss; só `isNight` → Night; `inRun` → Run; `inMenu` → Menu; nada → None.
  - `FadeSeconds(Boss)==1.5f`, `(Victory)==1f`, `(Night)==2.5f`.
  - `RunPlaylist`: Current=0; `Next()`→1, `Next()`→0; tocando 0, `Interrupted()` e `Next()`→1.
  - `VoiceLimiter(4, 0.04f)`: 4 vozes tocando → false; 3 tocando e 0,05 s depois → true; 0,01 s depois do último início → false.
  - `PitchChain(1, 12, 0.3f)`: 1ª = 1; 2ª em 0,1 s = 2^(1/12); 20 seguidas param em 2 (12 semitons); depois de 0,5 s parado volta a 1.
  - `VolumeFor(-15, -20)` ≈ 0,562; `VolumeFor(-30, -20)` = 1 (nunca passa de 1).
- [ ] **Step 2:** rodar `.superpowers/tools/edittests.sh` → falha (tipos não existem).
- [ ] **Step 3:** implementar os 4 arquivos (puros, sem MonoBehaviour).
- [ ] **Step 4:** rodar a suíte → passa.
- [ ] **Step 5:** commit `feat(som): regras puras (prioridade da música, playlist da run, limite de vozes, tom da gema, volume)`.

### Task 2: SoundLibrary, ids e import dos clipes

**Files:**
- Create: `Assets/Scripts/Core/Audio/SoundId.cs`, `Assets/Scripts/Audio/SoundLibrary.cs`
- Create (eval): `Assets/Resources/SoundLibrary.asset`
- Modify (eval): import settings dos clipes usados em `Assets/Sound/**`

**Interfaces:**
- Produces:
  - `enum SoundId` (só acrescentar no fim, serializado como número) com um valor por linha das tabelas de SFX do spec: `BarbarianSwing, BarbarianSlam, BarbarianShift, BarbarianUltimate, RangerShot, RangerShift, RangerUltimate, MageFlame, MageTeleport, MageFireballCast, MageFireballExplode, ProjectileHit, HeroHurt, ShieldAbsorb, LowHealth, HeroDeath, UltimateReady, EnemyHit, CriticalHit, EnemyDeath, MiniBossSpawn, MiniBossDeath, MimicReveal, BossWarning, BossSpawn, BossDeath, BossDeathBoom, ExplosionSmall, ExplosionBig, XpGem, Coin, GoldBag, RerollDice, StatItem, LevelUp, CardsOpen, CardHover, CardPick, CardPickRare, CardReroll, ChestOpen, ChestReward, Vendor, Heal, ShieldGain, ShieldBreak, ExtraLife, Frost, SpiritLink, ExecuteRay, DotExplosion, Thorns, SoulDrop, UiClick, UiHover, UiConfirm, UiCancel, UiPurchase, UiPurchaseCoins, UiError, UiTab, Pause, RunStart, HordeTier`
  - `enum SoundCategory { Sfx, Ui }`
  - `[Serializable] class SoundEntry { SoundId id; SoundCategory category; AudioClip[] clips; float volume = 1; float pitchJitter = 0.05f; int maxVoices = 3; float minInterval = 0.03f; }`
  - `class SoundLibrary : ScriptableObject { List<SoundEntry> entries; AudioClip menu, run1, run2, night, boss, divineGod, victory, defeat; AudioClip ambienceDay, ambienceNight; float musicVolume = 0.7f, sfxVolume = 1, uiVolume = 0.8f, ambienceVolume = 0.25f; static SoundLibrary Load(); SoundEntry Get(SoundId id); }` (`Load` = `Resources.Load<SoundLibrary>("SoundLibrary")`, cacheado; `Get` por array indexado por id, montado na 1ª chamada)

- [ ] **Step 1:** criar `SoundId.cs` e `SoundLibrary.cs`; recompilar (`unity.exe recompile`), sem erros.
- [ ] **Step 2:** eval `.superpowers/evals-tmp/make_sound_library.cs`:
  - Import: `Assets/Sound/Music/*` → `Streaming`, Vorbis qualidade 0,7; ambientes → `CompressedInMemory` + `loopable`; o resto continua `DecompressOnLoad`.
  - Cria o asset com cada entrada da tabela do spec (clipes exatos e variações do spec; `16bit` = arquivo base + `-variant2`/`-variant3`).
  - Volume de cada entrada = `LoudnessRules.VolumeFor(rms médio das variações, alvo)` com alvos −20 dB (Sfx) e −24 dB (Ui), usando as medidas de `.superpowers/evals-tmp/audio.csv` (regerar com `audio_analyze.cs` se faltar).
  - Limites: `EnemyHit` e `EnemyDeath` maxVoices 4, minInterval 0,04; `XpGem` 3 / 0,03; `Coin` 3 / 0,05; `HeroHurt` 1 / 0,25; `UiHover` 1 / 0,05; resto 3 / 0,03. `pitchJitter` 0 para `LevelUp`, `BossSpawn`, `BossDeath`, `UiClick`, `UiHover`.
  - Sai com `PASS` e o número de entradas (= número de valores do enum); qualquer clipe não achado → `FAIL <nome>`.
- [ ] **Step 3:** conferir com `git diff --stat`: só os `.meta` dos clipes usados e o asset novo.
- [ ] **Step 4:** commit `feat(som): SoundLibrary com as escolhas do spec e import dos clipes`.

### Task 3: AudioManager e MusicDirector

**Files:**
- Create: `Assets/Scripts/Audio/AudioManager.cs`, `Assets/Scripts/Audio/MusicDirector.cs`, `Assets/Scripts/Audio/Sfx.cs`

**Interfaces:**
- Consumes: Task 1 (`MusicRules`, `RunPlaylist`, `VoiceLimiter`, `PitchChain`), Task 2 (`SoundLibrary`, `SoundId`).
- Produces:
  - `static class Sfx { static void Play(SoundId id); static void Play(SoundId id, float pitch); }` — não faz nada sem `AudioManager`.
  - `AudioManager : MonoBehaviour` — criado por `[RuntimeInitializeOnLoadMethod(AfterSceneLoad)]` com `DontDestroyOnLoad`, 1 instância só; fila de 24 `AudioSource` de SFX; um `VoiceLimiter` por `SoundId`; `public static AudioManager Instance`; `public int PlayingCount(SoundId id)`.
  - `MusicDirector : MonoBehaviour` (no mesmo objeto) — monta `MusicContext` a cada quadro:
    - `inMenu`: `GameStateManager.Instance == null || CurrentState != Gameplay/Results` (Main_Menu inteiro);
    - `inRun`: estado `Gameplay`;
    - `isNight`: `DayTimer.Instance.IsNight`;
    - `bossAlive` / `divineGodAlive`: bosses vivos do `WorldBossSpawnManager` (Divine God = tem `DivineGodController`);
    - `runResult`: guardado ao receber `GameEvents.OnRunEnded(victory)`, zerado ao voltar ao menu.
  - Troca de faixa: crossfade A/B com `AudioLowPassFilter` (saída 22000→700 Hz, entrada 700→22000 Hz), duração `MusicRules.FadeSeconds`. Run: `RunPlaylist` escolhe Run1/Run2; crossfade 3 s antes do fim; ao sair de Run chama `Interrupted()`. Victory/Defeat sem loop, depois silêncio. Pausa (`!GameplayGate.IsActive` com estado `Gameplay`): alvo do filtro 1200 Hz e volume ×0,6, aplicado por cima do crossfade (os dois em `Update` com `Time.unscaledDeltaTime`).
  - Ambiente: 3ª fonte em loop, só com `inRun`; dia/noite com crossfade de 4 s.
- [ ] **Step 1:** implementar os 3 arquivos.
- [ ] **Step 2:** eval `audio_manager_check.cs` (no Editor, sem Play): cria o `AudioManager` à mão, chama o `Update` com contextos simulados e confere a faixa-alvo de cada caso dos testes da Task 1, que o volume da faixa antiga chega a 0 depois do fade, que pausar baixa o filtro para 1200 Hz e que despausar volta a 22000. Confere também que tocar `EnemyDeath` 50 vezes no mesmo quadro deixa no máximo 4 tocando e não cria `AudioSource` novo. Destrói tudo no fim.
- [ ] **Step 3:** suíte + eval passam; commit `feat(som): AudioManager (fila de SFX) e MusicDirector (crossfade com passa-baixa, pausa abafada, ambiente)`.

### Task 4: Ganchos de som no jogo

**Files:**
- Create: `Assets/Scripts/Audio/SoundHooks.cs` (assina eventos; criado pelo `AudioManager`), `Assets/Scripts/Audio/UiButtonSounds.cs`
- Modify (uma linha `Sfx.Play(...)` em cada ponto sem evento): ataques/Shift/Ultimate de `Barbarian.cs`, `Ranger.cs`, `Mage.cs` (no mesmo método que já dispara o efeito/projétil); `BossSignUI.CheckAlert` (BossWarning); abertura/escolha/reroll do popup de cartas; baú abrindo; vendedor; mímico se revelando; explosões de `BurningSkullExplosionArea`/`GoblinSapperBomb`; `CardVfx` (Frost, SpiritLink, ExecuteRay, DotExplosion, Thorns, SoulDrop, ExtraLife); `HeroController.AddShield`/quebra do escudo.

**Interfaces:**
- Consumes: Task 3 (`Sfx.Play`).
- Produces: `SoundHooks` assina:
  - `HeroDamage.OnDirectHit` → `CriticalHit` se `crit`, senão `EnemyHit`; `ProjectileHit` para hits de projétil do Ranger;
  - `GameEvents.OnEnemyKilledDetailed` → `BossDeath` + `BossDeathBoom` se boss, `EnemyDeath` senão; `OnMiniBossKilled` → `MiniBossDeath`;
  - `OnXpCollected` → `XpGem` com tom de `PitchChain(1, 12, 0.3)`; `OnGoldCoinCollected` → `Coin`; `OnRerollDiceCollected` → `RerollDice`; `OnStatItemCollected` → `StatItem`;
  - `OnHeroLeveledUp` → `LevelUp`; `OnDamageTaken(isPlayer)` → `HeroHurt`; `OnDamageBlocked` → `ShieldAbsorb`; `OnHealReceived` → `Heal`;
  - `OnBossGroupSpawned` → `BossSpawn`; `OnHealthChanged` abaixo de 25% → `LowHealth` a cada 1,2 s; `OnEnergyChanged` chegando ao máximo → `UltimateReady` (1 vez por carga);
  - `OnGameStateChanged(Gameplay)` vindo do loading → `RunStart`; `OnRunEnded` nada (a música cuida).
  - A cada 1 s na run: tier atual da horda (`DayTimer.Instance.Schedule.CurrentTier(RunSeconds)`) mudou → `HordeTier`.
  - Pontuais: abrir o menu de pausa → `Pause`; passar o mouse numa carta do popup → `CardHover`; mini-boss nascendo (`WorldPopulationManager.UpdateMiniBosses`, logo depois do spawn) → `MiniBossSpawn`.
  - `UiButtonSounds`: a cada cena carregada, todo `Button` (inclusive inativos) ganha `UiClick` no clique e `UiHover` ao passar o mouse; os botões da loja tocam `UiPurchase` + `UiPurchaseCoins` na compra e `UiError` sem ouro (no ponto onde a loja já decide isso).
- [ ] **Step 1:** implementar `SoundHooks` e `UiButtonSounds`, mais as chamadas pontuais.
- [ ] **Step 2:** eval `sound_hooks_check.cs` com `evalcards.sh`: com um herói de teste, dispara cada evento acima e confere (via um contador de teste no `Sfx`: `static Action<SoundId> OnPlayedForTests`) que o `SoundId` certo foi pedido; 20 `XpCollected` seguidos sobem o tom até 2; herói a 20% da vida pede `LowHealth`.
- [ ] **Step 3:** suíte + evals das cartas (`family_a`, `family_b`) + `sound_hooks_check` passam; commit `feat(som): sons nos momentos do jogo (combate, loot, cartas, bosses, interface)`.

### Task 5: Verificação no jogo com o usuário

- [ ] **Step 1:** reler o spec e conferir cada linha das tabelas contra o `SoundLibrary` (todas as entradas com clipe).
- [ ] **Step 2:** pedir ao usuário um Play pelo Main_Menu: menu → loja → run → noite → boss → morte/vitória → menu, ouvindo transições, horda e interface.
- [ ] **Step 3:** ajustes pedidos pelo usuário (troca de clipe/volume no asset, via eval).
- [ ] **Step 4:** commit; merge/push só depois de perguntar.
