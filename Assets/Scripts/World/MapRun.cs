// 2026-12-05 — debuffs do mapa da run atual (MapCatalog.ModifiersOf sobre RunState.map). Sem run (ex.: Play
// direto na _TestScene sem passar pelo menu) = Heartlands, sem debuff nenhum.
public static class MapRun
{
    public static bool IsRandom => MainMenuUI.CurrentRun != null && MainMenuUI.CurrentRun.randomMap; // gold +50%
    public static MapModifiers Modifiers => MapCatalog.ModifiersOf(MainMenuUI.CurrentRun != null ? MainMenuUI.CurrentRun.map : null);
}
