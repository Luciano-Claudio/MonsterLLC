using UnityEngine;
using UnityEngine.Rendering.Universal;

// Visual do ciclo dia/noite no Light2D Global. Só cuida do visual — a troca de verdade na composição de
// monstro/boss é feita direto em DayTimer.IsNight (WorldPopulationManager/WorldBossSpawnManager).
// 2026-12-05 — etapa 2 do polimento visual (docs/superpowers/specs/2026-12-05-etapa2-luz-pos-design.md): em vez
// de crossfade entre 2 estados no evento de fase, a cor é uma rampa CONTÍNUA pela posição no ciclo
// (DayCycleRules): amanhecer dourado → dia → entardecer alaranjado → noite azulada, com paleta por mapa.
// O dia fica em 0,85 (não 1,0) pra as luzes pontuais/manchas aparecerem; o pós (MapPostProcess) compensa.
// Boss final / The Void: noite travada (DayTimer.IsNight vence a fase calculada).
public class DayNightLightController : MonoBehaviour
{
    public Light2D globalLight;

    private static readonly Color Golden = new(1f, 0.8f, 0.55f);
    private static readonly Color Sunset = new(1f, 0.62f, 0.5f);

    [Header("Paletas por mapa (amanhecer / dia / entardecer / noite)")]
    public DayPalette heartlands = Palette(Color.white, new Color(0.35f, 0.4f, 0.65f));
    public DayPalette arid = Palette(new Color(1f, 0.87f, 0.68f), new Color(0.55f, 0.38f, 0.52f));
    public DayPalette rain = Palette(new Color(0.78f, 0.84f, 0.9f), new Color(0.32f, 0.37f, 0.6f));
    public DayPalette volcanic = Palette(new Color(1f, 0.74f, 0.62f), new Color(0.55f, 0.27f, 0.28f));
    [Tooltip("The Void é sempre noite: só a cor/intensidade de noite importa.")]
    public DayPalette voidFog = Palette(Color.white, new Color(0.35f, 0.4f, 0.65f));

    // Amanhecer/entardecer = o dia do mapa puxado meio caminho pro dourado/alaranjado.
    private static DayPalette Palette(Color day, Color night) => new()
    {
        dawn = Color.Lerp(day, Golden, 0.5f), dawnIntensity = 0.75f,
        day = day, dayIntensity = 0.85f,
        dusk = Color.Lerp(day, Sunset, 0.5f), duskIntensity = 0.75f,
        night = night, nightIntensity = 0.45f,
    };

    // Etapa 3: 0 de dia, 1 de noite. Fogos, vagalumes e raios de luz leem daqui. Sem controlador (menu) = 0.
    public static float Darkness01 { get; private set; }

    private void OnEnable() => GameEvents.OnHeroSpawned += HandleHeroSpawned;
    private void OnDisable()
    {
        GameEvents.OnHeroSpawned -= HandleHeroSpawned;
        Darkness01 = 0f; // domain reload OFF: não vaza para o próximo Play
    }

    private WeatherKind Weather => MapCatalog.WeatherOf(MainMenuUI.CurrentRun?.map);

    private DayPalette Current => Weather switch
    {
        WeatherKind.Arid => arid,
        WeatherKind.Rain => rain,
        WeatherKind.Volcanic => volcanic,
        WeatherKind.VoidFog => voidFog,
        _ => heartlands,
    };

    // A cena do jogo é a mesma do menu: o mapa só é conhecido quando a run começa.
    private void HandleHeroSpawned(Transform hero)
    {
        MapPostProcess.Ensure(Weather); // pós por mapa (Resources/PostProcess)
        LightPatches.Ensure(Weather, MainMenuUI.CurrentRun != null ? MainMenuUI.CurrentRun.worldSeed : 0); // manchas de luz
        LavaGlow.Ensure(Weather); // lava pulsando (só Ashlands)
        LightRays.Ensure(Weather, MainMenuUI.CurrentRun != null ? MainMenuUI.CurrentRun.worldSeed : 0); // raios de luz de dia (Heartlands/Dreadwood)
        Apply();
    }

    private void Start() => Apply();

    private void Update()
    {
        // Pausa é só uma flag (Time.timeScale continua 1): com o jogo parado a luz também para.
        if (!GameplayGate.IsActive) return;
        Apply();
    }

    private void Apply()
    {
        if (globalLight == null) return;
        var timer = DayTimer.Instance;
        var settings = timer != null ? timer.Settings : null;
        if (timer == null || settings == null)
        {
            var p = Current;
            globalLight.color = p.day;
            globalLight.intensity = p.dayIntensity;
            Darkness01 = 0f;
            return;
        }
        float elapsed = timer.RunElapsed;
        // Fase "pura" do ciclo (sem a trava do boss): se o DayTimer diz noite e o ciclo não, é noite forçada.
        float cycle = settings.daySeconds + settings.nightSeconds;
        bool cycleSaysNight = cycle > 0f && Mathf.Repeat(elapsed, cycle) >= settings.daySeconds;
        bool forceNight = timer.IsNight && !cycleSaysNight; // boss final / The Void
        var (color, intensity) = DayCycleRules.Evaluate(Current, elapsed, settings.daySeconds, settings.nightSeconds, forceNight);
        globalLight.color = color;
        globalLight.intensity = intensity;
        var cur = Current;
        Darkness01 = NightLightRules.Darkness01(intensity, cur.dayIntensity, cur.nightIntensity);
    }
}
