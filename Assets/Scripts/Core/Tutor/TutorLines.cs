// Tutor: qual fala vai para cada assunto. A do mapa depende do mapa sorteado (o Random fala o mapa que saiu).
public static class TutorLines
{
    public static LocString For(TutorTopic topic, string map) => topic switch
    {
        TutorTopic.Intro => UiStrings.TutorIntro,
        TutorTopic.Map => MapLine(map),
        TutorTopic.Cards => UiStrings.TutorCards,
        TutorTopic.Merchant => UiStrings.TutorMerchant,
        TutorTopic.Chest => UiStrings.TutorChest,
        TutorTopic.Boss => UiStrings.TutorBoss,
        TutorTopic.Night => UiStrings.TutorNight,
        TutorTopic.UltimateReady => UiStrings.TutorUltimate,
        TutorTopic.RerollDie => UiStrings.TutorReroll,
        TutorTopic.MiniBoss => UiStrings.TutorMiniBoss,
        TutorTopic.LowHealth => UiStrings.TutorLowHealth,
        TutorTopic.VoidEvent => UiStrings.TutorVoidEvent,
        TutorTopic.DivineGod => UiStrings.TutorDivineGod,
        _ => UiStrings.TutorIntro,
    };

    // No The Void é sempre noite: a fala da noite não faz sentido lá.
    public static bool SkipNight(string map) => map == "TheVoid";

    private static LocString MapLine(string map) => map switch
    {
        "Badlands" => UiStrings.TutorMapBadlands,
        "Dreadwood" => UiStrings.TutorMapDreadwood,
        "Ashlands" => UiStrings.TutorMapAshlands,
        "TheVoid" => UiStrings.TutorMapVoid,
        _ => UiStrings.TutorMapHeartlands,
    };
}
