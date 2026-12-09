using UnityEngine;

// Ashlands (entrega 2): sprites da carta do céu, num asset em Resources (o WebGL não tem AssetDatabase).
[CreateAssetMenu(menuName = "Monster LLC/Sky Card Settings", fileName = "SkyCardSettings")]
public class SkyCardSettings : ScriptableObject
{
    public Sprite[] cardFrames;  // Card_Ashlands_0..11 (Assets/Sprites/Item, desenho do usuário — a carta girando)
    public Sprite shadowSprite;  // BlobShadow_32x12
    public float cardScale = 1f;  // 24x32 px no PPU 8 do mundo (mesmo grid de pixels)
    public Sprite[] meteorFrames; // Meteor_0..3 (Assets/Sprites/Item, desenho do usuário — cai da direita para a esquerda)
    public float meteorScale = 1f;

    private static SkyCardSettings cached;
    public static SkyCardSettings Load() => cached != null ? cached : cached = Resources.Load<SkyCardSettings>("SkyCardSettings");
}
