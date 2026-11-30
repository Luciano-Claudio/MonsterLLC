using System.Collections.Generic;
using UnityEngine;

// Efeitos visuais das cartas (2026-11-27): prefabs curtos (sem collider) tocados pela mesma fila dos
// projéteis — nenhum objeto novo depois do aquecimento. Cada efeito volta sozinho para a fila no fim.
public static class CardVfx
{
    // Duração do 1º clipe de cada prefab (animationClips aloca array — lido uma vez por prefab).
    private static readonly Dictionary<GameObject, float> clipLength = new();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ClearCache() { clipLength.Clear(); statusHash.Clear(); statusLength.Clear(); healGlow = null; healSpark = null; }

    // lifetime <= 0: dura o 1º clipe do Animator. float.PositiveInfinity: fica até Stop (efeitos em loop).
    // follow != null: vira filho dele, na posição local zero (acompanha o herói/monstro).
    public static GameObject Play(GameObject prefab, Vector3 position, Transform follow = null, float lifetime = 0f)
    {
        if (prefab == null) return null;
        var obj = HeroProjectilePool.Spawn(prefab, position, follow);
        if (follow != null) obj.transform.localPosition = Vector3.zero;
        var release = obj.GetComponent<TimedRelease>();
        if (release == null) release = obj.AddComponent<TimedRelease>();
        release.Arm(lifetime > 0f ? lifetime : ClipLength(prefab));
        return obj;
    }

    // Devolve para a fila e solta do pai: um efeito guardado como filho de um monstro seria destruído junto
    // com ele (revisão final) e a fila voltaria a criar objetos.
    public static void Stop(GameObject effect)
    {
        if (effect == null) return;
        if (effect.transform.parent != null) effect.transform.SetParent(null, false);
        HeroProjectilePool.Release(effect);
    }

    // Um estado do Status.controller (Fire, Poison, Shock...) solto num ponto, pelo prefab vfxStatusClip.
    private static readonly Dictionary<StatusEffectType, int> statusHash = new();
    public static GameObject PlayStatus(StatusEffectType type, Vector3 position, Transform follow, float lifetime)
    {
        var go = Play(RunSettings.Current.vfxStatusClip, position, follow, lifetime);
        if (go == null) return null;
        if (!statusHash.TryGetValue(type, out int hash)) statusHash[type] = hash = Animator.StringToHash(type.ToString());
        var animator = go.GetComponent<Animator>();
        if (animator != null) animator.Play(hash, 0, 0f);
        return go;
    }

    // Brilho de cura (oração do Cleric) no herói — só quando a cura foi de verdade (> 0); no máximo 1 a cada
    // healGlowMinInterval e nunca 2 ao mesmo tempo (o clipe é mais longo que o intervalo).
    private static GameObject healGlow;
    public static void HealGlow(HeroController hero, float healed)
    {
        if (hero == null || healed <= 0f) return;
        var t = RunSettings.Current;
        if (CardRunState.RunSeconds < CardRunState.HealGlowReadyAt) return;
        if (healGlow != null && healGlow.activeSelf && healGlow.transform.parent == hero.transform) return;
        CardRunState.HealGlowReadyAt = CardRunState.RunSeconds + t.healGlowMinInterval;
        healGlow = Play(t.vfxHealGlow, hero.transform.position, hero.transform);
    }

    // Heal dos status tocado 1 vez (0,67 s) no herói — cura pequena e frequente (Crimson Pact). Nunca 2 ao mesmo tempo:
    // golpe novo durante o brilho não reinicia o clipe.
    private static GameObject healSpark;
    public static void HealSpark(HeroController hero, float healed)
    {
        if (hero == null || healed <= 0f) return;
        if (healSpark != null && healSpark.activeSelf && healSpark.transform.parent == hero.transform) return;
        healSpark = PlayStatus(StatusEffectType.Heal, hero.transform.position, hero.transform, StatusClipLength(StatusEffectType.Heal));
    }

    // Duração do clipe do estado (nome do clipe = nome do status) no Status.controller, para tocar 1 vez só.
    private static readonly Dictionary<StatusEffectType, float> statusLength = new();
    private static float StatusClipLength(StatusEffectType type)
    {
        if (statusLength.TryGetValue(type, out float len)) return len;
        len = 0.5f;
        var prefab = RunSettings.Current.vfxStatusClip;
        var animator = prefab != null ? prefab.GetComponent<Animator>() : null;
        var controller = animator != null ? animator.runtimeAnimatorController : null;
        if (controller != null)
            foreach (var clip in controller.animationClips)
                if (clip != null && clip.name == type.ToString() && clip.length > 0f) { len = clip.length; break; }
        statusLength[type] = len;
        return len;
    }

    // Gotinha (Soul Furnace) que voa do ponto até o herói e some ao chegar.
    public static void SoulDrop(Vector3 from, Transform hero)
    {
        var t = RunSettings.Current;
        var go = Play(t.vfxSoulDrop, from, null, t.soulDropFlightSeconds + 0.05f);
        if (go == null || hero == null) return;
        if (!go.TryGetComponent(out FlyToTarget fly)) fly = go.AddComponent<FlyToTarget>();
        fly.Fly(from, hero, t.soulDropFlightSeconds);
    }

    private static float ClipLength(GameObject prefab)
    {
        if (clipLength.TryGetValue(prefab, out float len)) return len;
        len = 1f;
        var animator = prefab.GetComponent<Animator>();
        var controller = animator != null ? animator.runtimeAnimatorController : null;
        if (controller != null)
        {
            var clips = controller.animationClips;
            if (clips.Length > 0 && clips[0] != null && clips[0].length > 0f) len = clips[0].length;
        }
        clipLength[prefab] = len;
        return len;
    }
}
