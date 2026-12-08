using UnityEngine;

// Pacote alpha 0.2 (Task 8): projétil de monstro visível no meio da horda — desenhado por cima dos monstros
// (mesma camada, ordem alta), contorno magenta piscando (OutlineKind.Danger) e, se voa, rastro curto de pixels
// (PixelTrail, sem TrailRenderer — faixa lisa borra a pixel art). Área no chão: só ordem + contorno.
public static class DangerVisuals
{
    public const int SortingOrderAboveMonsters = 1000;

    public static void Apply(GameObject go, bool trail)
    {
        if (go == null) return;
        var renderers = go.GetComponentsInChildren<SpriteRenderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            renderers[i].sortingOrder = SortingOrderAboveMonsters;
            SpriteOutline.Apply(renderers[i], OutlineKind.Danger);
        }
        if (trail && go.GetComponent<DangerTrail>() == null) go.AddComponent<DangerTrail>();
    }
}

// Rastro magenta enquanto o projétil existe e o jogo está rodando.
public class DangerTrail : MonoBehaviour
{
    private readonly PixelTrail trail = PixelTrail.Danger();

    private void Update()
    {
        if (!GameplayGate.IsActive) return;
        trail.Tick(transform.position, Time.deltaTime);
    }
}
