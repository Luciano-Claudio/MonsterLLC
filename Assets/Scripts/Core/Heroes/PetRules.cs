using UnityEngine;

// Semana da build (2026-12-18, usuário): regras comuns de pets de todos os heróis de pet (Ranger Mestre das Feras,
// Mage Pacto da Fênix, Blood Mage Invocador, Barbarian Lâminas Despertas). Fixos: carta "Mais Pets" leva de 1 a 4;
// a Matilha (PackRules) soma até mais 4 = 8. Mini pets (lobos, Revoada, elementais temporários): até 8 vivos.
public static class PetRules
{
    public const int MaxCardPets = 4; // 🔢 só com a carta
    public const int MaxMiniPets = 8; // 🔢 vivos ao mesmo tempo

    public static int FixedPets(int baseCount, int cardLevel) =>
        Mathf.Max(baseCount, Mathf.Min(baseCount + Mathf.Max(0, cardLevel), MaxCardPets));

    public static int MiniPets(int wanted) => Mathf.Clamp(wanted, 0, MaxMiniPets);
}
