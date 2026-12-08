// 2026-12-08 — mapas-desafio (docs/superpowers/specs/2026-12-08-mapas-desafios-design.md): Badlands e Dreadwood
// abrem 1 escolha de carta no começo da run, logo depois da especialização (ou de saber que o herói não tem
// especialização), uma vez só por run.
public static class MapStartOfferRules
{
    public static bool ShouldEnqueue(MapStartOffer offer, bool specSettled, bool alreadyGiven) =>
        offer != MapStartOffer.None && specSettled && !alreadyGiven;
}
