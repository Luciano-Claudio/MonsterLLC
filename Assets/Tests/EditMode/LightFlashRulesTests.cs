using NUnit.Framework;

// 2026-12-05 — etapa 2 do polimento visual: clarão curto nas explosões (acende rápido, apaga devagar) num pool
// com teto (horda + cartas de explosão nunca passam de N luzes; o clarão mais antigo é reciclado).
public class LightFlashRulesTests
{
    [Test]
    public void Envelope_rises_fast_and_fades()
    {
        Assert.AreEqual(0f, LightFlashRules.Envelope(0f), 1e-4f);
        Assert.AreEqual(1f, LightFlashRules.Envelope(0.15f), 1e-4f);
        Assert.AreEqual(0f, LightFlashRules.Envelope(1f), 1e-4f);
        Assert.AreEqual(0f, LightFlashRules.Envelope(-0.1f), 1e-4f);
        Assert.AreEqual(0f, LightFlashRules.Envelope(1.2f), 1e-4f);
        Assert.Greater(LightFlashRules.Envelope(0.5f), 0f);
        Assert.Less(LightFlashRules.Envelope(0.5f), 1f);
    }

    [Test]
    public void Picks_a_free_slot_first()
    {
        // duração 0,3: slot 1 acabou (começou em 9,0), os outros ainda acesos
        float[] starts = { 9.9f, 9.0f, 9.95f };
        Assert.AreEqual(1, LightFlashRules.PickSlot(starts, 10f, 0.3f));
    }

    [Test]
    public void Never_used_slot_counts_as_free()
    {
        float[] starts = { 9.9f, float.NegativeInfinity, 9.95f };
        Assert.AreEqual(1, LightFlashRules.PickSlot(starts, 10f, 0.3f));
    }

    [Test]
    public void All_busy_recycles_the_oldest()
    {
        float[] starts = { 9.9f, 9.8f, 9.95f };
        Assert.AreEqual(1, LightFlashRules.PickSlot(starts, 10f, 0.3f));
    }

    [Test]
    public void Fire_flicker_stays_within_ten_percent()
    {
        for (float t = 0f; t < 10f; t += 0.37f)
        {
            float f = LightFlashRules.Flicker(t, 3f);
            Assert.GreaterOrEqual(f, 0.9f);
            Assert.LessOrEqual(f, 1.1f);
        }
        Assert.AreNotEqual(LightFlashRules.Flicker(1f, 3f), LightFlashRules.Flicker(1.5f, 3f)); // varia no tempo
    }
}
