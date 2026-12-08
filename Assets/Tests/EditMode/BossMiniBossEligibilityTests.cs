using NUnit.Framework;
using UnityEditor;

// Adendo alpha 0.2: o Dark Channeler depende de Acolyte/Hound/Zealot (T4); como mini boss nasceria sem eles.
public class BossMiniBossEligibilityTests
{
    private static BossDefinitionSO Load(string name) =>
        AssetDatabase.LoadAssetAtPath<BossDefinitionSO>("Assets/Settings/BossDefinitions/BossDefinition_" + name + ".asset");

    [Test]
    public void DarkChanneler_naoViraMiniBoss() => Assert.IsFalse(Load("Dark_Channeler").canBeMiniBoss);

    [Test]
    public void OutrosBosses_continuamPodendo() => Assert.IsTrue(Load("Giant").canBeMiniBoss);
}
