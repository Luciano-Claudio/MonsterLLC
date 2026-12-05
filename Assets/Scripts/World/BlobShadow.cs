using System;
using UnityEngine;

// 2026-12-05 — etapa 1 do polimento visual (docs/superpowers/specs/2026-12-05-etapa1-sombras-elipse-design.md):
// filho "Shadow" de cada herói/pet/monstro. Elipse preta semitransparente nos pés, sempre ABAIXO de qualquer
// criatura (Foreground, ordem -100), que some/esmaece junto com o sprite dono (morte, Worm enterrado, teleporte).
// Mudar largura/altura no Inspector troca o sprite pelo asset do novo tamanho (gerado por código se faltar,
// Assets/Sprites/Effects/BlobShadows). Aplicado em massa por Tools/Sombras/Aplicar em todas as criaturas.
[ExecuteAlways]
[RequireComponent(typeof(SpriteRenderer))]
public class BlobShadow : MonoBehaviour
{
    [Tooltip("Largura da elipse em pixels do jogo (PPU 8). Par fica centrado na grade.")]
    [Min(2)] public int widthPx = 8;
    [Tooltip("Altura da elipse em pixels do jogo.")]
    [Min(2)] public int heightPx = 4;
    [Tooltip("Opacidade da sombra com o dono totalmente visível.")]
    [Range(0f, 1f)] public float alpha = BlobShadowRules.GroundAlpha;
    [Tooltip("Sprite da criatura. A sombra some quando ele some e esmaece junto com a transparência dele.")]
    public SpriteRenderer owner;

    // Preenchido pelo Editor (BlobShadowSpriteAssets) — o runtime não referencia código de Editor.
    public static Func<int, int, Sprite> EditorSpriteProvider;

    private SpriteRenderer sr;

    private SpriteRenderer Renderer => sr != null ? sr : sr = GetComponent<SpriteRenderer>();

    private void OnEnable() => Apply();

    public void Apply()
    {
        var r = Renderer;
        if (owner != null && r.sortingLayerID != owner.sortingLayerID) r.sortingLayerID = owner.sortingLayerID;
        if (r.sortingOrder != BlobShadowRules.SortingOrder) r.sortingOrder = BlobShadowRules.SortingOrder;
        Refresh();
    }

    private void LateUpdate() => Refresh();

    private void Refresh()
    {
        var r = Renderer;
        // Fora do Play, ou no prefab guardado no disco: estado base (visível, opacidade base). Seguir o dono num
        // asset gravaria a sombra desligada dentro do prefab (bug 2026-12-05).
        bool follow = BlobShadowRules.FollowsOwner(Application.isPlaying, gameObject.scene.IsValid() && gameObject.scene.isLoaded);
        bool visible = !follow || (owner != null && owner.enabled && owner.gameObject.activeInHierarchy);
        float ownerAlpha = follow && owner != null ? owner.color.a : 1f;
        var color = new Color(0f, 0f, 0f, BlobShadowRules.FinalAlpha(visible, ownerAlpha, alpha));
        // Só grava quando muda: no Editor, gravar o mesmo valor em prefab/cena criaria alteração fantasma.
        if (r.enabled != visible) r.enabled = visible;
        if (r.color != color) r.color = color;
    }

    // Troca o sprite se o tamanho pedido mudou. Público pro Editor/eval chamarem direto.
    public void EnsureSprite()
    {
        var r = Renderer;
        var s = r.sprite;
        bool sizeOk = s != null
            && Mathf.RoundToInt(s.rect.width) == widthPx
            && Mathf.RoundToInt(s.rect.height) == heightPx;
        if (sizeOk || EditorSpriteProvider == null) return;
        r.sprite = EditorSpriteProvider(widthPx, heightPx);
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        UnityEditor.EditorApplication.delayCall += () =>
        {
            if (this == null) return;
            EnsureSprite();
            Apply();
        };
    }
#endif
}
