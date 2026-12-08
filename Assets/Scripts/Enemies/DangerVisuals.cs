using UnityEngine;

// Pacote alpha 0.2 (Task 8): projétil de monstro visível no meio da horda — desenhado por cima dos monstros
// (mesma camada, ordem alta), contorno piscando (OutlineKind.Danger) e, se voa, rastro curto de pixels
// (PixelTrail, sem TrailRenderer — faixa lisa borra a pixel art). Área no chão: só ordem + contorno.
// Cor: a da paleta do próprio sprite (DangerTint, gravada no prefab); sem DangerTint, magenta.
public static class DangerVisuals
{
    public const int SortingOrderAboveMonsters = 1000;

    public static void Apply(GameObject go, bool trail)
    {
        if (go == null) return;
        var tint = go.GetComponent<DangerTint>();
        Color accent = tint != null ? tint.accent : OutlineRules.ColorFor(OutlineKind.Danger);
        Color outline = DangerPaletteRules.OutlineColor(accent);
        var renderers = go.GetComponentsInChildren<SpriteRenderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            renderers[i].sortingOrder = SortingOrderAboveMonsters;
            SpriteOutline.Apply(renderers[i], OutlineKind.Danger, outline);
        }
        if (!trail) return;
        var t = go.GetComponent<DangerTrail>();
        if (t == null) t = go.AddComponent<DangerTrail>();
        t.Init(DangerPaletteRules.TrailColor(accent));
    }
}

// Rastro na cor da paleta enquanto o projétil existe e o jogo está rodando.
public class DangerTrail : MonoBehaviour
{
    private PixelTrail trail;

    public void Init(Color color) => trail = PixelTrail.Danger(color);

    private void Update()
    {
        if (trail == null || !GameplayGate.IsActive) return;
        trail.Tick(transform.position, Time.deltaTime);
    }
}
