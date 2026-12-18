using System.Collections.Generic;
using UnityEngine;

// Loja geral (2026-12-18, docs/superpowers/specs/2026-12-18-loja-geral-design.md): `general` = os 16 upgrades da
// conta, na ordem da grade (o último é a Arma Lendária). Cada herói guarda imagens e o `signatureEffect`: o asset
// antigo de arma dele (stat + valor por nível) que a Arma Lendária usa na run.
[CreateAssetMenu(menuName = "MonsterLLC/Permanent Upgrade Catalog", fileName = "PermanentUpgradeCatalog")]
public class PermanentUpgradeCatalog : ScriptableObject
{
    [System.Serializable]
    public class HeroUpgrades
    {
        public string heroKey;
        [Tooltip("Imagem do herói no Stats_Painel (Hero_Image) — 1º quadro do idle.")]
        public Sprite heroImage;
        [Tooltip("Ícone do herói no Select_Confirm (Icon_Hero). Vazio = usa o heroImage.")]
        public Sprite confirmIcon;
        [Tooltip("Efeito da Arma Lendária neste herói (stat + valor por nível).")]
        public PermanentUpgradeDefinition signatureEffect;
    }

    public const string SignatureId = "perm_signature";

    public List<PermanentUpgradeDefinition> general = new();
    public List<HeroUpgrades> heroes = new();

    public IReadOnlyList<PermanentUpgradeDefinition> Shop => general;

    private static PermanentUpgradeCatalog cached;
    public static PermanentUpgradeCatalog Load() => cached != null ? cached : cached = Resources.Load<PermanentUpgradeCatalog>("PermanentUpgradeCatalog");

    public HeroUpgrades Find(string heroKey)
    {
        foreach (var h in heroes) if (h != null && h.heroKey == heroKey) return h;
        return null;
    }

    public PermanentUpgradeDefinition SignatureFor(string heroKey) => Find(heroKey)?.signatureEffect;
}
