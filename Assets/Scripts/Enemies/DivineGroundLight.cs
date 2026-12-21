using UnityEngine;

// Aviso dos golpes do Divine God (2026-12-21): luz dourada que cresce no chão + círculo do tamanho REAL da área, que
// termina de encher no instante do golpe. Some sozinho depois. Conta só com o jogo ativo (GameplayGate).
public class DivineGroundLight : MonoBehaviour
{
    private const float FadeSeconds = 0.3f;
    private static readonly Color AreaColor = new(1f, 0.8f, 0.25f, 0.22f), FillColor = new(1f, 0.85f, 0.4f, 0.35f);

    private Sprite[] frames;
    private SpriteRenderer glow;
    private ExplosionWarningArea area;
    private float hitAt, elapsed;

    // frames: a 1ª metade da folha cresce, a 2ª encolhe. hitAt: segundos até o golpe.
    public static DivineGroundLight Create(Vector3 position, Transform parent, Sprite[] frames, Sprite circle, int sortingLayerId, float radius, float hitAt)
    {
        var go = new GameObject("DivineGroundLight");
        go.transform.SetParent(parent, false);
        go.transform.position = position;
        var light = go.AddComponent<DivineGroundLight>();
        light.frames = frames;
        light.hitAt = hitAt;
        light.area = ExplosionWarningArea.Create(go.transform, circle, sortingLayerId, 1, AreaColor, FillColor);
        light.area.Show(radius);
        light.area.SetProgress(0f);

        var glowGo = new GameObject("Glow");
        glowGo.transform.SetParent(go.transform, false);
        light.glow = glowGo.AddComponent<SpriteRenderer>();
        light.glow.sortingLayerID = sortingLayerId;
        light.glow.sortingOrder = 3;
        if (frames != null && frames.Length > 0)
        {
            float width = frames[frames.Length / 2].bounds.size.x;
            if (width > 0f) glowGo.transform.localScale = Vector3.one * (radius * 1.6f / width);
        }
        light.Refresh();
        return light;
    }

    private void Update()
    {
        if (!GameplayGate.IsActive) return;
        elapsed += Time.deltaTime;
        if (elapsed >= hitAt + FadeSeconds) { Destroy(gameObject); return; }
        Refresh();
    }

    private void Refresh()
    {
        if (elapsed < hitAt) area.SetProgress(TelegraphRules.Progress(elapsed, hitAt));
        else area.Hide();
        if (frames == null || frames.Length < 2) return;
        int half = frames.Length / 2;
        float t = elapsed < hitAt ? Mathf.Clamp01(elapsed / (hitAt * 0.5f)) : 0f;
        int i = elapsed < hitAt
            ? Mathf.Min(half - 1, Mathf.FloorToInt(t * half))
            : Mathf.Min(frames.Length - 1, half + Mathf.FloorToInt((elapsed - hitAt) / FadeSeconds * half));
        glow.sprite = frames[i];
    }
}
