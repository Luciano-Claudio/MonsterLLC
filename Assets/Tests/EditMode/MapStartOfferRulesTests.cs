using NUnit.Framework;

// 2026-12-08 — mapas-desafio: Badlands/Dreadwood abrem 1 escolha de carta no começo da run, depois da
// especialização (ou de saber que o herói não tem), uma vez só por run.
public class MapStartOfferRulesTests
{
    [Test]
    public void Enqueues_once_after_specialization()
    {
        Assert.IsFalse(MapStartOfferRules.ShouldEnqueue(MapStartOffer.Stats, specSettled: false, alreadyGiven: false), "espera a especialização");
        Assert.IsTrue(MapStartOfferRules.ShouldEnqueue(MapStartOffer.Stats, true, false));
        Assert.IsFalse(MapStartOfferRules.ShouldEnqueue(MapStartOffer.Stats, true, true), "uma vez por run");
        Assert.IsFalse(MapStartOfferRules.ShouldEnqueue(MapStartOffer.None, true, false));
        Assert.IsTrue(MapStartOfferRules.ShouldEnqueue(MapStartOffer.MegaUpgrades, true, false));
    }
}
