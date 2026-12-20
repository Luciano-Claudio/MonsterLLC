using System.Linq;
using NUnit.Framework;
using UnityEditor;

// 2026-12-20 (revisão de textos): cartas que apareciam para especializações onde não faziam nada. Testa o catálogo real.
public class CardAvailabilityTests
{
    private static SpecializationDefinition[] Specs => AssetDatabase.FindAssets("t:SpecializationDefinition")
        .Select(g => AssetDatabase.LoadAssetAtPath<SpecializationDefinition>(AssetDatabase.GUIDToAssetPath(g))).ToArray();

    private static bool Offered(string card, string spec)
    {
        var s = Specs.First(x => x.id == spec);
        var c = CardCatalog.Load().cards.FirstOrDefault(x => x != null && x.id == card);
        return c != null && (string.IsNullOrEmpty(c.heroId) || c.heroId == s.heroId) && CardRules.TagsAllow(c.requiredTags, c.excludedTags, s.tags);
    }

    [TestCase("item_searing_bite", "barbarian_bloodlust", false)]
    [TestCase("item_searing_bite", "mage_phoenix_pact", true)]
    [TestCase("item_searing_bite", "ranger_beastmaster", true)]
    [TestCase("item_searing_bite", "bloodmage_summoner", true)]
    [TestCase("item_ultimate_shatter", "barbarian_bloodlust", false)]
    [TestCase("item_ultimate_shatter", "barbarian_earthquake", true)]
    [TestCase("item_ultimate_shatter", "mage_immolation", true)]
    [TestCase("item_ultimate_shatter", "ranger_crimson_arrow", true)]
    [TestCase("item_ultimate_shatter", "rogue_bloodletter", true)]
    [TestCase("item_ultimate_fan", "barbarian_bloodlust", true)]
    [TestCase("item_primal_bond", "barbarian_bloodlust", true)]
    [TestCase("item_vital_bond", "barbarian_bloodlust", true)]
    [TestCase("cleric_shift_anim_speed", "cleric_penance", false)]
    [TestCase("cleric_shift_anim_speed", "cleric_benediction", true)]
    [TestCase("ranger_shift_anim_speed", "ranger_beastmaster", false)]
    [TestCase("badlands_ranger_ultimate", "ranger_crimson_arrow", true)]
    [TestCase("badlands_ranger_ultimate", "ranger_beastmaster", false)]
    [TestCase("badlands_ranger_pack", "ranger_beastmaster", true)]
    [TestCase("badlands_ranger_pack", "ranger_crimson_arrow", false)]
    [TestCase("badlands_mage_ultimate", "mage_immolation", true)]
    [TestCase("badlands_mage_ultimate", "mage_phoenix_pact", false)]
    [TestCase("badlands_mage_flock", "mage_phoenix_pact", true)]
    [TestCase("badlands_mage_flock", "mage_immolation", false)]
    public void Card_is_offered_only_where_it_works(string card, string spec, bool offered) => Assert.AreEqual(offered, Offered(card, spec));

    // A escolha do começo das Badlands precisa de 3 cartas em toda especialização.
    [Test]
    public void Every_spec_has_three_badlands_cards()
    {
        foreach (var s in Specs)
        {
            int n = CardCatalog.Load().cards.Count(c => c != null && c.exclusiveMap == "Badlands" && c.heroId == s.heroId
                && CardRules.TagsAllow(c.requiredTags, c.excludedTags, s.tags));
            Assert.GreaterOrEqual(n, 3, s.id);
        }
    }
}
