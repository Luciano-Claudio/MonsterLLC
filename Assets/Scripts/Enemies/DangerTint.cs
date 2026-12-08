using UnityEngine;

// Cor de destaque da paleta do projétil/área de perigo, gravada no prefab por Tools/Visual/Bake Danger Colors
// (DangerPaletteRules.Accent sobre os pixels do sprite). DangerVisuals usa no contorno e no rastro.
public class DangerTint : MonoBehaviour
{
    public Color accent = new(1f, 0.2f, 1f, 1f);
}
