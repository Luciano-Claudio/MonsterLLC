using UnityEngine;

// UI fase 2 (2026-12-18, docs/superpowers/specs/2026-12-18-ui-fase2-selecao-loading-design.md): a tela de loading
// mostra 4 etapas em ordem: feitas, atual e próximas. A barra soma as 4 (cada uma vale 1/4).
// A fonte do jogo (ChakraPetch) não tem ✓ — feito = ● verde, atual = ● dourado, próximo = ○.
public enum LoadingStep { Scene, Hero, World, Enter }
public enum LoadingRowState { Done, Current, Next }

public static class LoadingSteps
{
    public const int Count = 4;

    // A lista nunca volta atrás (etapa repetida ou atrasada não desmarca nada).
    public static LoadingStep Advance(LoadingStep current, LoadingStep next) => next > current ? next : current;

    public static float Overall(LoadingStep step, float stepProgress01) => ((int)step + Mathf.Clamp01(stepProgress01)) / Count;

    public static LoadingRowState StateOf(LoadingStep row, LoadingStep current) =>
        row < current ? LoadingRowState.Done : row == current ? LoadingRowState.Current : LoadingRowState.Next;

    public static string Mark(LoadingStep row, LoadingStep current) => StateOf(row, current) switch
    {
        LoadingRowState.Done => "<color=#73E673>●</color>",
        LoadingRowState.Current => "<color=#FFD966>●</color>",
        _ => "○",
    };
}
