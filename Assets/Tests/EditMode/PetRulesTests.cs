using NUnit.Framework;

// Semana da build (2026-12-18, usuário): todo herói de pet tem a carta "Mais Pets" (1 → 4 fixos); a Matilha dá até
// +4 a mais (teto 8 fixos); mini pets (lobos, Revoada, elementais temporários) no máximo 8 vivos.
public class PetRulesTests
{
    [Test] public void Fixed_pets_card_goes_one_to_four()
    {
        Assert.AreEqual(1, PetRules.FixedPets(1, 0));
        Assert.AreEqual(2, PetRules.FixedPets(1, 1));
        Assert.AreEqual(4, PetRules.FixedPets(1, 3));
        Assert.AreEqual(4, PetRules.FixedPets(1, 9));
    }

    [Test] public void Fixed_pets_never_below_base() => Assert.AreEqual(0, PetRules.FixedPets(0, 0));

    [Test] public void Mini_pets_cap_eight()
    {
        Assert.AreEqual(5, PetRules.MiniPets(5));
        Assert.AreEqual(8, PetRules.MiniPets(8));
        Assert.AreEqual(8, PetRules.MiniPets(11));
    }
}
