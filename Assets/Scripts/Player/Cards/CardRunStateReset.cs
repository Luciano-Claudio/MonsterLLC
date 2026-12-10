using UnityEngine;

// Catálogo de cartas — zera o CardRunState em todo começo de run (OnDayStart). Fica no Systems
// (adicionado pelo SystemsBootstrap), como os outros efeitos de carta.
public class CardRunStateReset : MonoBehaviour
{
    private void OnEnable()
    {
        GameEvents.OnDayStart += HandleRunStart; GameEvents.OnRunEnded += HandleRunEnded;
        GameEvents.OnEnemyKilledDetailed += HandleKill; GameEvents.OnMiniBossKilled += RunStats.AddMiniBossKill;
        GameEvents.OnHeroLeveledUp += RunStats.SetLevel; GameEvents.OnCardGranted += HandleCardGranted;
    }
    private void OnDisable()
    {
        GameEvents.OnDayStart -= HandleRunStart; GameEvents.OnRunEnded -= HandleRunEnded;
        GameEvents.OnEnemyKilledDetailed -= HandleKill; GameEvents.OnMiniBossKilled -= RunStats.AddMiniBossKill;
        GameEvents.OnHeroLeveledUp -= RunStats.SetLevel; GameEvents.OnCardGranted -= HandleCardGranted;
    }
    // Resumo da run: abates (boss = isBoss do abate; mini boss vem do evento próprio).
    private static void HandleKill(string name, bool isBoss, int directHits, int dotTicks, float maxHealth, int energy, Vector3 position) =>
        RunStats.AddKill(miniBoss: false, boss: isBoss);
    // Loja permanente: fora da run, os bônus comprados não valem (montados de novo no próximo SpawnHero).
    private static void HandleRunEnded(bool victory)
    {
        RunSummaryHero.Capture(HeroController.Instance); // resumo da run: antes do Reset (a vida da loja entra na conta)
        PermanentBonuses.Reset();
    }
    private static void HandleCardGranted(string cardId, int levelAfter) =>
        RunStats.AddCardPick(cardId, levelAfter, DayTimer.Instance != null ? DayTimer.Instance.RunElapsed : 0f);

    private static void HandleRunStart() { CardRunState.Reset(); CloneSource.ResetCurrent(); RunStats.Reset(); StatSource.ResetCurrent(); RunSummaryHero.Clear(); } // clone: nenhuma fonte sobra de uma run para a outra
}
