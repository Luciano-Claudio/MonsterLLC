using UnityEngine;

// Loja permanente (docs/superpowers/specs/2026-11-26-loja-permanente-design.md) — o que cada melhoria
// muda na run (lido pelo PermanentBonuses).
public enum PermanentStat
{
    Damage, MaxHealth, Armor, Regen, MoveSpeed, Cooldown, UltimateCharge, UltimateCost, Magnet, Xp, Gold,
    Luck, Curse, Revival, Reroll, Size, Multishot, FlameArea,
    DruidNature, // Druid: Floresta +1 vinha/nível, Feral +5% de tamanho/nível (só a forma escolhida)
    RogueExplosives, // Rogue: Bombardeiro +1 bomba/nível, Dançarino de Lâminas +10% de tamanho do bumerangue/nível
    ClericFaith, // Cleric: +1 projétil/nível nas 2 specs (Fé, 2026-12-11)
    PaladinHammers, // Paladin: +1 martelo/nível nas 2 specs (Martelos, 2026-12-11)
    GunslingerBullets, // Gunslinger: +1 bala/nível (Hellfire: +1 leque) nas 2 specs (Balas, 2026-12-11)
    AssassinBlades, // Assassin: +1 lâmina/nível nas 2 specs, teto 5 (Lâminas, 2026-12-12)
    BloodMageProjectiles, // Blood Mage: +1 projétil de sangue/nível nas 2 specs, teto 5 (Sangue, 2026-12-12)
    Signature, // Arma Lendária (loja geral, 2026-12-18): o nível vira o stat de arma do herói em jogo (catálogo)
}

// 1 melhoria comprável no menu. buttonName = nome do botão no Stats_Painel (o código acha o botão por ele).
[CreateAssetMenu(menuName = "MonsterLLC/Permanent Upgrade", fileName = "perm_")]
public class PermanentUpgradeDefinition : ScriptableObject
{
    public string id;
    public string buttonName;
    public string title;
    [TextArea] public string description;
    public Sprite icon;
    public PermanentStat stat;
    [Tooltip("Pips no menu = nível máximo.")]
    public int maxLevel = 5;
    [Tooltip("Valor de cada nível (ex.: 0,10 = +10%).")]
    public float valuePerLevel = 0.1f;
    [Tooltip("Preço de cada nível, em ordem (precisa de pelo menos maxLevel valores).")]
    public int[] prices = { 50, 100, 300, 500, 1000 };
}
