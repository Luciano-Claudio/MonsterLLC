using System.Collections.Generic;

// Tutorial: textos dos avisos (as falas curtas revisadas pelo usuário), dos passos do começo e do mapa.
public static class TutorLines
{
    public static LocString For(TutorialTip tip) => tip switch
    {
        TutorialTip.Cards => UiStrings.TutorCards,
        TutorialTip.Merchant => UiStrings.TutorMerchant,
        TutorialTip.Chest => UiStrings.TutorChest,
        TutorialTip.UltimateReady => UiStrings.TutorUltimate,
        TutorialTip.RerollDie => UiStrings.TutorReroll,
        TutorialTip.MiniBoss => UiStrings.TutorMiniBoss,
        TutorialTip.LowHealth => UiStrings.TutorLowHealth,
        TutorialTip.VoidEvent => UiStrings.TutorVoidEvent,
        TutorialTip.Night => UiStrings.TutorNight,
        TutorialTip.Boss => UiStrings.TutorBoss,
        TutorialTip.DivineGod => UiStrings.TutorDivineGod,
        _ => UiStrings.TutorBoss,
    };

    // No The Void é sempre noite: a noite não é explicada lá.
    public static bool EndlessNight(string map) => map == "TheVoid";

    public static LocString Map(string map) => map switch
    {
        "Badlands" => UiStrings.TutorMapBadlands,
        "Dreadwood" => UiStrings.TutorMapDreadwood,
        "Ashlands" => UiStrings.TutorMapAshlands,
        "TheVoid" => UiStrings.TutorMapVoid,
        _ => UiStrings.TutorMapHeartlands,
    };
}

public enum TutorialTarget { None, AutoToggles, SkillButtons, StatChips, BuildStrip }

// Os 5 passos do começo da run. O último (None) mostra a fala do mapa no centro.
public static class TutorialSteps
{
    public static readonly IReadOnlyList<(TutorialTarget target, LocString text)> Opening = new[]
    {
        (TutorialTarget.AutoToggles, UiStrings.TutorialStepAuto),
        (TutorialTarget.SkillButtons, UiStrings.TutorialStepSkills),
        (TutorialTarget.StatChips, UiStrings.TutorialStepChips),
        (TutorialTarget.BuildStrip, UiStrings.TutorialStepBuild),
        (TutorialTarget.None, default(LocString)),
    };
}
