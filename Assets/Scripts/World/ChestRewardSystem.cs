using UnityEngine;

// Fonte única da recompensa de baú — chamado tanto por Chest.Interact() quanto pela morte do Chest
// Mimic (ChestMimicController.AnimationDieEndEvent), pra os 2 caminhos darem a mesma recompensa.
// Etapa 3 (docs/superpowers/specs/2026-11-24-etapa-3-bau-vendedor-itens-design.md, 5.4): 3 cartas de
// upgrade (às vezes um Stat) pela tela de cartas — não existe mais gold na run.
public static class ChestRewardSystem
{
    // `collectedObject`: o baú a destruir (null na morte do mímico, que cuida do próprio ciclo de vida).
    // Sem nenhuma carta possível (build completa), o baú vira ouro em `position` (2026-12-10, usuário).
    public static void GrantReward(Vector2 position, GameObject collectedObject = null)
    {
        var cards = HeroCards.Instance;
        if (cards != null && !cards.CanOffer(OfferSource.Chest)) DropEmptyOfferGold(position);
        else if (cards != null) cards.EnqueueOffer(OfferSource.Chest);
        if (collectedObject != null) Object.Destroy(collectedObject);
    }

    // Baú/vendedor vazio: 1 Gold Bag (passa pelos mesmos bônus de ouro do mapa/Greed ao ser coletado).
    public static void DropEmptyOfferGold(Vector2 position)
    {
        var pool = XpGemPool.Instance;
        if (pool != null) pool.SpawnLoot(position, LootKind.GoldBag, RunSettings.Current.emptyOfferGold);
    }
}
