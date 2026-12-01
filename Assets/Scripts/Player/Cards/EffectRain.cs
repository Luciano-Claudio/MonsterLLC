using UnityEngine;

// Chuva de raios (Spirit Link, 2026-11-27): o clipe Shock dos status já é um raio vindo de cima — toca em
// pontos sorteados num anel em volta do centro (receita das chamas: distâncias diferentes). Sem collider:
// quem precisa de efeito no monstro recebe o ponto em onLand e consulta por distância.
public static class EffectRain
{
    private static readonly int ShockState = Animator.StringToHash("Shock");
    private static float shockLength = -1f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ClearCache() => shockLength = -1f;

    public static void Strike(Vector3 center, int count, float minRadius, float maxRadius, System.Action<Vector3> onLand)
    {
        for (int i = 0; i < count; i++)
        {
            float a = Random.Range(0f, Mathf.PI * 2f);
            float r = Random.Range(minRadius, maxRadius);
            var point = new Vector3(center.x + Mathf.Cos(a) * r, center.y + Mathf.Sin(a) * r, center.z);
            StrikeAt(point);
            onLand?.Invoke(point);
        }
    }

    // Um raio (só o visual) num ponto — Spirit Link solta em cima de cada monstro escolhido.
    public static void StrikeAt(Vector3 point)
    {
        var prefab = RunSettings.Current.vfxStatusClip;
        if (prefab == null) return;
        var go = CardVfx.Play(prefab, point, null, ShockLength(prefab));
        var animator = go.GetComponent<Animator>();
        if (animator != null) animator.Play(ShockState, 0, 0f);
    }

    private static float ShockLength(GameObject prefab)
    {
        if (shockLength > 0f) return shockLength;
        shockLength = 0.5f;
        var animator = prefab.GetComponent<Animator>();
        var controller = animator != null ? animator.runtimeAnimatorController : null;
        if (controller != null)
            foreach (var clip in controller.animationClips)
                if (clip != null && clip.name == "Shock" && clip.length > 0f) { shockLength = clip.length; break; }
        return shockLength;
    }
}
