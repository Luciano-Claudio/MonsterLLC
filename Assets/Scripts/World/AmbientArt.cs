using UnityEngine;

// 2026-12-05 — etapa 6 do polimento visual: referências de arte do ambiente vivo que o código não desenha
// (morcego = BatFlyIdle do bestiário). Gerado por Tools/Ambiente/Configurar ambiente vivo em Resources/Ambient.
public class AmbientArt : ScriptableObject
{
    public const string ResourcePath = "Ambient/AmbientArt";
    public Sprite[] batFrames;

    private static AmbientArt cached;
    public static AmbientArt Load()
    {
        if (cached == null) cached = Resources.Load<AmbientArt>(ResourcePath);
        return cached;
    }
}
