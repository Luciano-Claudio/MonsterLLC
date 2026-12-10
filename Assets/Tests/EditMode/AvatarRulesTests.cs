using NUnit.Framework;
using UnityEngine;

// Avatar (1ª leva de cartas impactantes): a cada 30 s o herói fica 4× maior, dourado, com +50% de dano.
public class AvatarRulesTests
{
    [Test]
    public void Duration_by_level()
    {
        Assert.AreEqual(0f, AvatarRules.Duration(0));
        Assert.AreEqual(6f, AvatarRules.Duration(1));
        Assert.AreEqual(10f, AvatarRules.Duration(5));
    }

    [Test]
    public void Grows_in_half_second()
    {
        Assert.AreEqual(1f, AvatarRules.ScaleAt(0f, 6f), 1e-4f);
        Assert.AreEqual(2.5f, AvatarRules.ScaleAt(0.25f, 6f), 1e-4f);
        Assert.AreEqual(4f, AvatarRules.ScaleAt(0.5f, 6f), 1e-4f);
    }

    [Test]
    public void Holds_then_shrinks_back_to_exactly_one()
    {
        Assert.AreEqual(4f, AvatarRules.ScaleAt(3f, 6f), 1e-4f);
        Assert.AreEqual(2.5f, AvatarRules.ScaleAt(5.75f, 6f), 1e-4f);
        Assert.AreEqual(1f, AvatarRules.ScaleAt(6f, 6f));
        Assert.AreEqual(1f, AvatarRules.ScaleAt(9f, 6f));
    }

    [Test]
    public void Avatar_adds_half_damage()
    {
        var t = ScriptableObject.CreateInstance<RunSettings>();
        try { Assert.AreEqual(1.5f, HeroDamageRules.SelfMultiplier(new SelfInfo { avatar = true }, t), 1e-4f); }
        finally { Object.DestroyImmediate(t); }
    }

    // 2026-12-10 (usuário): gigante toma metade do dano.
    [Test]
    public void Giant_takes_half_damage()
    {
        Assert.AreEqual(0.5f, AvatarRules.DamageTakenFactor(4f), 1e-4f);
        Assert.AreEqual(0.5f, AvatarRules.DamageTakenFactor(1.2f), 1e-4f);
        Assert.AreEqual(1f, AvatarRules.DamageTakenFactor(1f), 1e-4f);
    }

    // 2026-12-10 (usuário): morrer no Avatar encerra o efeito (tamanho normal) antes da animação de morte.
    [Test]
    public void EndAvatar_returns_to_normal_size_and_outside_the_avatar()
    {
        CardRunState.AvatarElapsed = 3f; CardRunState.AvatarScale = 4f;
        CardRunState.EndAvatar();
        Assert.AreEqual(-1f, CardRunState.AvatarElapsed);
        Assert.AreEqual(1f, CardRunState.AvatarScale);
    }
}
