using NUnit.Framework;

// 2026-12-05 — etapa 3 do polimento visual: raios de luz de dia (Heartlands/Dreadwood) = luz 2D tipo Sprite com
// uma faixa diagonal desenhada por código em pixel art (3 degraus, sem borrão).
public class LightRayRulesTests
{
    private const int W = 32, H = 96;

    [Test]
    public void Stripe_is_full_at_the_center()
    {
        Assert.AreEqual(1f, LightRayRules.StripeAlpha(W / 2, H / 2, W, H), 1e-4f);
    }

    [Test]
    public void Stripe_is_empty_at_the_corners_off_the_diagonal()
    {
        Assert.AreEqual(0f, LightRayRules.StripeAlpha(W - 1, 0, W, H));
        Assert.AreEqual(0f, LightRayRules.StripeAlpha(0, H - 1, W, H));
    }

    [Test]
    public void Stripe_only_uses_four_pixel_art_levels()
    {
        bool sawMiddle = false;
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float a = LightRayRules.StripeAlpha(x, y, W, H);
                float level = a * 3f;
                Assert.AreEqual(UnityEngine.Mathf.Round(level), level, 1e-4f, $"({x},{y}) = {a}");
                if (a > 0.1f && a < 0.9f) sawMiddle = true;
            }
        Assert.IsTrue(sawMiddle, "precisa de degraus intermediários, não só 0 e 1");
    }

    [Test]
    public void Strength_fades_in_and_out()
    {
        Assert.AreEqual(0f, LightRayRules.Strength(0f));
        Assert.AreEqual(1f, LightRayRules.Strength(0.5f), 1e-4f);
        Assert.AreEqual(0f, LightRayRules.Strength(1f));
    }
}
