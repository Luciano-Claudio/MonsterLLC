using System.Collections.Generic;
using UnityEngine;

// Rework do Cleric (2026-12-14, docs/superpowers/specs/2026-12-14-cleric-rework-especializacoes-design.md):
// o Santuário da Ultimate da Benediction — um círculo gigante (320×320 px) no pivô do clone/herói. O clipe chama
// AnimationSanctuaryHitEvent (quadro 14: dano em toda a tela + cura, feito pelo Cleric no onHit) e
// AnimationSanctuaryEndEvent (último quadro: some).
public class ClericSanctuary : MonoBehaviour
{
    public static readonly List<ClericSanctuary> Active = new List<ClericSanctuary>();

    private System.Action onHit;

    public static void ClearAll()
    {
        for (int i = Active.Count - 1; i >= 0; i--) if (Active[i] != null) Active[i].Remove();
        Active.Clear();
    }

    public void Begin(System.Action hit)
    {
        onHit = hit;
        if (!Active.Contains(this)) Active.Add(this);
    }

    // Animation Event (quadro 14) — 1x só.
    public void AnimationSanctuaryHitEvent()
    {
        var hit = onHit;
        onHit = null;
        hit?.Invoke();
    }

    // Animation Event (último quadro).
    public void AnimationSanctuaryEndEvent() => Remove();

    private void Remove()
    {
        Active.Remove(this);
        onHit = null;
        if (Application.isPlaying) Destroy(gameObject); else DestroyImmediate(gameObject);
    }

    private void OnDestroy() => Active.Remove(this);
}
