using System.Collections.Generic;
using UnityEngine;

// Efeitos visuais das cartas (2026-11-27): prefabs curtos (sem collider) tocados pela mesma fila dos
// projéteis — nenhum objeto novo depois do aquecimento. Cada efeito volta sozinho para a fila no fim.
public static class CardVfx
{
    // Duração do 1º clipe de cada prefab (animationClips aloca array — lido uma vez por prefab).
    private static readonly Dictionary<GameObject, float> clipLength = new();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ClearCache() => clipLength.Clear();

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

    public static void Stop(GameObject effect) => HeroProjectilePool.Release(effect);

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
