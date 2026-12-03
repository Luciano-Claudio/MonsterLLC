using NUnit.Framework;
using UnityEngine;

// Sistema de som (docs/superpowers/specs/2026-12-02-sistema-de-som-design.md): regras puras.
public class AudioRulesTests
{
    private static MusicContext Run(bool night = false, bool boss = false, bool god = false, bool? result = null)
        => new MusicContext { inRun = true, isNight = night, bossAlive = boss, divineGodAlive = god, runResult = result };

    [Test]
    public void Music_priority()
    {
        Assert.AreEqual(MusicTrack.Victory, MusicRules.Pick(Run(boss: true, result: true)), "vitória vence tudo");
        Assert.AreEqual(MusicTrack.Defeat, MusicRules.Pick(Run(god: true, result: false)));
        Assert.AreEqual(MusicTrack.DivineGod, MusicRules.Pick(Run(boss: true, god: true)));
        Assert.AreEqual(MusicTrack.Boss, MusicRules.Pick(Run(night: true, boss: true)), "boss de noite = Boss");
        Assert.AreEqual(MusicTrack.Night, MusicRules.Pick(Run(night: true)));
        Assert.AreEqual(MusicTrack.Run, MusicRules.Pick(Run()));
        Assert.AreEqual(MusicTrack.Menu, MusicRules.Pick(new MusicContext { inMenu = true }));
        Assert.AreEqual(MusicTrack.None, MusicRules.Pick(new MusicContext()));
    }

    // Pedido do usuário (2026-12-03): sem música durante a tela de loading (e o clarear logo depois dela).
    [Test]
    public void No_music_while_loading()
    {
        Assert.AreEqual(MusicTrack.None, MusicRules.Pick(new MusicContext { inMenu = true, loading = true }));
        Assert.AreEqual(MusicTrack.None, MusicRules.Pick(new MusicContext { inRun = true, isNight = true, loading = true }));
        Assert.AreEqual(1f, MusicRules.FadeSeconds(MusicTrack.None), "a música sai rápido quando o loading aparece");
    }

    // Revisão final: a tela de resultado (vitória) desliga o GameplayGate, mas não é pausa — a Victory toca limpa.
    [Test]
    public void Muffle_only_while_paused_in_a_running_run()
    {
        Assert.IsTrue(MusicRules.ShouldMuffle(inRun: true, gameplayActive: false, runResult: null), "pausa/cartas/baú");
        Assert.IsFalse(MusicRules.ShouldMuffle(true, true, null), "jogando");
        Assert.IsFalse(MusicRules.ShouldMuffle(true, false, true), "vitória: tela de resultado não abafa");
        Assert.IsFalse(MusicRules.ShouldMuffle(true, false, false), "derrota");
        Assert.IsFalse(MusicRules.ShouldMuffle(false, false, null), "menu");
    }

    // Pedido do usuário (2026-12-03): faltando 5 s pro boss nascer, o relógio fica tocando em loop.
    [Test]
    public void Boss_countdown_ticks_in_the_last_5_seconds()
    {
        Assert.IsFalse(BossCountdownRules.Ticking(5.01f), "antes dos 5 s");
        Assert.IsTrue(BossCountdownRules.Ticking(5f));
        Assert.IsTrue(BossCountdownRules.Ticking(0.1f));
        Assert.IsFalse(BossCountdownRules.Ticking(0f), "boss nasceu: para");
        Assert.IsFalse(BossCountdownRules.Ticking(-3f));
    }

    // 2026-12-04: o relógio sumia embaixo da música — a música abaixa enquanto ele toca.
    [Test]
    public void Music_ducks_while_the_boss_clock_ticks()
    {
        Assert.AreEqual(1f, BossCountdownRules.MusicVolume(0f), 1e-4f);
        Assert.AreEqual(0.4f, BossCountdownRules.MusicVolume(1f), 1e-4f);
        Assert.AreEqual(0.7f, BossCountdownRules.MusicVolume(0.5f), 1e-4f);
    }

    // 2026-12-04: morreu = só a música da derrota e o som da morte (o relógio do boss ficava até no game over).
    [Test]
    public void Hero_death_switches_to_defeat_music_at_once()
    {
        Assert.AreEqual(MusicTrack.Defeat, MusicRules.Pick(new MusicContext { inRun = true, bossAlive = true, heroDying = true }));
        Assert.AreEqual(MusicTrack.Defeat, MusicRules.Pick(new MusicContext { inRun = true, divineGodAlive = true, heroDying = true }));
        Assert.AreEqual(MusicTrack.Run, MusicRules.Pick(new MusicContext { inRun = true }));
    }

    [Test]
    public void Hero_death_silences_gameplay_sfx_but_not_ui_or_the_death_sound()
    {
        Assert.IsFalse(DeathAudioRules.Allows(SoundId.EnemyHit, SoundCategory.Sfx, heroDying: true));
        Assert.IsFalse(DeathAudioRules.Allows(SoundId.BossSpawn, SoundCategory.Sfx, true));
        Assert.IsTrue(DeathAudioRules.Allows(SoundId.HeroDeath, SoundCategory.Sfx, true), "o som da morte toca");
        Assert.IsTrue(DeathAudioRules.Allows(SoundId.UiClick, SoundCategory.Ui, true), "botões do game over");
        Assert.IsTrue(DeathAudioRules.Allows(SoundId.EnemyHit, SoundCategory.Sfx, false), "vivo: tudo toca");
    }

    [Test]
    public void Fade_seconds()
    {
        Assert.AreEqual(1.5f, MusicRules.FadeSeconds(MusicTrack.Boss));
        Assert.AreEqual(1.5f, MusicRules.FadeSeconds(MusicTrack.DivineGod));
        Assert.AreEqual(1f, MusicRules.FadeSeconds(MusicTrack.Victory));
        Assert.AreEqual(2.5f, MusicRules.FadeSeconds(MusicTrack.Night));
    }

    [Test]
    public void Run_playlist_alternates_and_switches_after_interruption()
    {
        var p = new RunPlaylist();
        Assert.AreEqual(0, p.Current);
        Assert.AreEqual(1, p.Next());
        Assert.AreEqual(0, p.Next());
        p.Interrupted(); // tocando 0
        Assert.AreEqual(1, p.Next(), "ao voltar, a outra");
    }

    [Test]
    public void Voice_limiter()
    {
        var v = new VoiceLimiter(4, 0.04f);
        Assert.IsTrue(v.TryStart(0f, 0));
        Assert.IsFalse(v.TryStart(0.01f, 1), "intervalo mínimo");
        Assert.IsFalse(v.TryStart(1f, 4), "4 vozes já tocando");
        Assert.IsTrue(v.TryStart(1.05f, 3));
    }

    [Test]
    public void Gem_pitch_rises_and_resets()
    {
        var c = new PitchChain(1f, 12f, 0.3f);
        Assert.AreEqual(1f, c.Next(0f), 1e-4f);
        Assert.AreEqual(Mathf.Pow(2f, 1f / 12f), c.Next(0.1f), 1e-4f);
        float p = 0f; for (int i = 0; i < 20; i++) p = c.Next(0.2f + i * 0.01f);
        Assert.AreEqual(2f, p, 1e-4f, "para em 1 oitava");
        Assert.AreEqual(1f, c.Next(1f), 1e-4f, "parado 0,5 s volta ao tom normal");
    }

    [Test]
    public void Volume_from_rms()
    {
        Assert.AreEqual(0.5623f, LoudnessRules.VolumeFor(-15f, -20f), 1e-3f);
        Assert.AreEqual(1f, LoudnessRules.VolumeFor(-30f, -20f), 1e-4f, "nunca passa de 1");
    }
}
