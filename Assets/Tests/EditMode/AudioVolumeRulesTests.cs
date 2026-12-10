using NUnit.Framework;

// Pedido do usuário (2026-12-03): aba Sound das configurações (Master/Music/SFX, 0..1, valor em %).
public class AudioVolumeRulesTests
{
    [Test]
    public void Label_is_whole_percent()
    {
        Assert.AreEqual("100", AudioVolumeRules.Label(1f));
        Assert.AreEqual("50", AudioVolumeRules.Label(0.5f));
        Assert.AreEqual("33", AudioVolumeRules.Label(0.334f));
        Assert.AreEqual("0", AudioVolumeRules.Label(0f));
    }

    [Test]
    public void Volume_is_clamped()
    {
        Assert.AreEqual(1f, AudioVolumeRules.Clamp(1.4f));
        Assert.AreEqual(0f, AudioVolumeRules.Clamp(-0.2f));
        Assert.AreEqual(AudioVolumeRules.Default, AudioVolumeRules.Clamp(float.NaN), "valor inválido salvo volta ao padrão");
    }

    [Test]
    public void Default_volume_is_half()
    {
        // Feedback da alpha (2026-12-10): todo mundo baixava o som ao abrir o jogo — já começa em 50.
        Assert.AreEqual(0.5f, AudioVolumeRules.Default);
        Assert.AreEqual("50", AudioVolumeRules.Label(AudioVolumeRules.Default));
    }
}
