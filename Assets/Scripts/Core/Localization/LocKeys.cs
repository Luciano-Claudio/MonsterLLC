// Tradução, Fase 1 (docs/superpowers/plans/2026-12-07-traducao.md) — chaves da tabela "Content" (textos que
// vêm de assets). Uma regra só, usada pela sincronização do Editor (L10nContentSync) e pelo jogo (Loc).
// O id do asset nunca muda depois de criado, então a chave também não.
public static class LocKeys
{
    public static string CardTitle(string id) => $"card.{id}.title";
    public static string CardDescription(string id) => $"card.{id}.desc";
    public static string SpecName(string id) => $"spec.{id}.name";
    public static string SpecDescription(string id) => $"spec.{id}.desc";
    // Tooltips das skills (slot do HUD: 0 primário, 1 Shift, 2 Ultimate).
    public static string SkillName(string specId, int slot) => $"skill.{specId}.{slot}.name";
    public static string SkillDescription(string specId, int slot) => $"skill.{specId}.{slot}.desc";
    public static string ShopTitle(string id) => $"shop.{id}.title";
    public static string ShopDescription(string id) => $"shop.{id}.desc";
    public static string HeroStory(string heroKey) => $"hero.{heroKey}.story";
    public static string MapStory(string worldKey) => $"map.{worldKey}.story";
    // Itens de loot não têm id: a chave sai do nome em inglês ("Monster Essence" -> loot.monster_essence).
    public static string LootName(string itemName) => LocText.KeyFor("loot", itemName) + ".name";
    public static string LootDescription(string itemName) => LocText.KeyFor("loot", itemName) + ".desc";
}
