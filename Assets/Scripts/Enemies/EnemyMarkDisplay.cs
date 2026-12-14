using System.Collections.Generic;
using UnityEngine;

// Marcas das cartas acima do monstro (docs/superpowers/specs/2026-11-27-efeitos-cartas-design.md): área
// própria ("Marks"), acima do filho Status — nunca disputa lugar com Fire/Bleeding/Poison. Criada em tempo de
// execução (nenhum prefab de monstro editado). Mostra 1 marca: Gold (Golden Momentum, Status_Gold em loop)
// vence Trophy (Trophy Hunter, 1º quadro parado do Word of Pain). O tempo só corre com o jogo rodando.
// Penance (rework do Cleric, 2026-12-14): marca do Julgamento — mesmo sprite da Trophy, estado separado (não liga a
// carta Trophy Hunter). Dura até explodir (Reza/Ultimate) ou o monstro morrer; registro estático para achar todas.
public enum EnemyMark { Gold, Trophy, Penance }

public class EnemyMarkDisplay : MonoBehaviour
{
    private float goldRemaining;
    private float trophyRemaining;
    private bool penance;
    private static readonly HashSet<EnemyMarkDisplay> penanceMarked = new HashSet<EnemyMarkDisplay>();
    private Transform marks;
    private SpriteRenderer markRenderer;
    private Animator markAnimator;

    // seconds <= 0: até o monstro morrer.
    public static void Set(EnemyController enemy, EnemyMark mark, float seconds)
    {
        if (enemy == null || enemy.IsDead) return;
        if (!enemy.TryGetComponent(out EnemyMarkDisplay display)) display = enemy.gameObject.AddComponent<EnemyMarkDisplay>();
        if (mark == EnemyMark.Penance)
        {
            if (display.penance) return;
            display.penance = true; penanceMarked.Add(display); display.Refresh();
            return;
        }
        float value = seconds > 0f ? seconds : float.PositiveInfinity;
        if (mark == EnemyMark.Gold) display.goldRemaining = Mathf.Max(display.goldRemaining, value);
        else display.trophyRemaining = Mathf.Max(display.trophyRemaining, value);
        display.Refresh();
    }

    public static bool Has(EnemyController enemy, EnemyMark mark)
    {
        if (enemy == null || !enemy.TryGetComponent(out EnemyMarkDisplay display)) return false;
        if (mark == EnemyMark.Penance) return display.penance;
        return (mark == EnemyMark.Gold ? display.goldRemaining : display.trophyRemaining) > 0f;
    }

    public static void Clear(EnemyController enemy, EnemyMark mark)
    {
        if (enemy == null || !enemy.TryGetComponent(out EnemyMarkDisplay display)) return;
        if (mark == EnemyMark.Gold) display.goldRemaining = 0f;
        else if (mark == EnemyMark.Trophy) display.trophyRemaining = 0f;
        else { display.penance = false; penanceMarked.Remove(display); }
        display.Refresh();
    }

    // Monstros vivos com a marca do Julgamento (sem ordem). Limpa do registro o que já sumiu.
    public static void CollectMarked(EnemyMark mark, List<EnemyController> results)
    {
        results.Clear();
        if (mark != EnemyMark.Penance) return;
        penanceMarked.RemoveWhere(d => d == null);
        foreach (var d in penanceMarked)
        {
            var e = d.GetComponent<EnemyController>();
            if (e != null && !e.IsDead) results.Add(e);
        }
    }

    // Troca de spec / fim de run: nenhuma marca do Julgamento sobra (estático sobrevive entre Plays sem domain reload).
    public static void ClearAllPenance()
    {
        var all = new List<EnemyMarkDisplay>(penanceMarked);
        penanceMarked.Clear();
        foreach (var d in all) if (d != null) { d.penance = false; d.Refresh(); }
    }

    private void OnDestroy() => penanceMarked.Remove(this);

    public static void ClearAll(EnemyController enemy)
    {
        if (enemy == null || !enemy.TryGetComponent(out EnemyMarkDisplay display)) return;
        display.goldRemaining = 0f;
        display.trophyRemaining = 0f;
        display.penance = false;
        penanceMarked.Remove(display);
        display.Refresh();
    }

    private void Update() => Tick(Time.deltaTime);

    public void Tick(float deltaTime)
    {
        if (!GameplayGate.IsActive || (goldRemaining <= 0f && trophyRemaining <= 0f)) return;
        bool hadGold = goldRemaining > 0f, hadTrophy = trophyRemaining > 0f;
        if (hadGold) goldRemaining -= deltaTime;
        if (hadTrophy) trophyRemaining -= deltaTime;
        if (hadGold != goldRemaining > 0f || hadTrophy != trophyRemaining > 0f) Refresh();
    }

    private void Refresh()
    {
        bool gold = goldRemaining > 0f, trophy = trophyRemaining > 0f || penance; // Penance usa o sprite da Trophy
        if (!gold && !trophy)
        {
            if (marks != null) marks.gameObject.SetActive(false);
            return;
        }
        EnsureMarks();
        marks.gameObject.SetActive(true);
        var settings = RunSettings.Current;
        if (gold)
        {
            markAnimator.runtimeAnimatorController = settings.markGoldController;
            markAnimator.enabled = true;
        }
        else
        {
            markAnimator.enabled = false;
            markRenderer.sprite = settings.markTrophySprite;
        }
    }

    // Filho "Marks" ao lado do Status (mesmo pai, mesma escala e camada), deslocado markOffsetY para cima.
    private void EnsureMarks()
    {
        if (marks != null) return;
        var status = GetComponent<StatusEffectController>();
        var anchor = status != null ? status.StatusAnchor : null;
        var go = new GameObject("Marks");
        marks = go.transform;
        markRenderer = go.AddComponent<SpriteRenderer>();
        markAnimator = go.AddComponent<Animator>();
        float offset = RunSettings.Current.markOffsetY;
        if (anchor != null)
        {
            marks.SetParent(anchor.parent, false);
            marks.localPosition = anchor.localPosition + Vector3.up * offset;
            marks.localRotation = anchor.localRotation;
            marks.localScale = anchor.localScale;
            var statusRenderer = anchor.GetComponent<SpriteRenderer>();
            if (statusRenderer != null)
            {
                markRenderer.sortingLayerID = statusRenderer.sortingLayerID;
                markRenderer.sortingOrder = statusRenderer.sortingOrder;
            }
        }
        else
        {
            marks.SetParent(transform, false);
            marks.localPosition = Vector3.up * (1f + offset);
        }
    }
}
