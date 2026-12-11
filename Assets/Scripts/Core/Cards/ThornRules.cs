// Espinhos (carta Thorn Spikes): o tamanho do espinho acompanha o tamanho do corpo do herói (pedido do
// usuário 2026-12-11) — escala do RunSettings × (escala base do herói × cartas/loja/Avatar de tamanho).
public static class ThornRules
{
    public static float Scale(float settingScale, float heroBodyScale) => settingScale * UnityEngine.Mathf.Max(0f, heroBodyScale);
}
