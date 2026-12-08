using UnityEngine;

// Ashlands (entrega 2): sprites da carta do céu, num asset em Resources (o WebGL não tem AssetDatabase).
[CreateAssetMenu(menuName = "Monster LLC/Sky Card Settings", fileName = "SkyCardSettings")]
public class SkyCardSettings : ScriptableObject
{
    public Sprite cardSprite;    // Cards_In_Game_0 (carta verde)
    public Sprite shadowSprite;  // BlobShadow_32x12
    public float cardScale = 0.3f;

    private static SkyCardSettings cached;
    public static SkyCardSettings Load() => cached != null ? cached : cached = Resources.Load<SkyCardSettings>("SkyCardSettings");
}
