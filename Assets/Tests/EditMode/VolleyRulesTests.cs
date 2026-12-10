using System.Collections.Generic;
using NUnit.Framework;

// Rajada do Ranger (2026-12-10, usuário): o Ranger derretia boss porque todas as flechas da rajada
// (com o teleguiado) acertavam o mesmo boss. Agora, no mesmo boss/mini boss, só a 1ª flecha da rajada dá
// dano cheio; as outras dão 25%. E o teleguiado espalha: cada flecha prefere um alvo ainda não escolhido.
public class VolleyRulesTests
{
    [Test]
    public void First_arrow_of_a_volley_on_a_boss_is_full_and_the_rest_deal_25_percent()
    {
        var v = new Volley();
        Assert.AreEqual(1f, VolleyRules.HitFactor(v.RegisterHit(7), bossOrMiniBoss: true));
        Assert.AreEqual(0.25f, VolleyRules.HitFactor(v.RegisterHit(7), bossOrMiniBoss: true));
        Assert.AreEqual(0.25f, VolleyRules.HitFactor(v.RegisterHit(7), bossOrMiniBoss: true));
        Assert.AreEqual(1f, VolleyRules.HitFactor(v.RegisterHit(8), bossOrMiniBoss: true)); // outro boss: começa do zero
    }

    [Test]
    public void Common_monsters_always_take_full_damage()
    {
        var v = new Volley();
        v.RegisterHit(3);
        Assert.AreEqual(1f, VolleyRules.HitFactor(v.RegisterHit(3), bossOrMiniBoss: false));
    }

    [Test]
    public void A_new_volley_starts_fresh()
    {
        var a = new Volley(); a.RegisterHit(7);
        var b = new Volley();
        Assert.AreEqual(1f, VolleyRules.HitFactor(b.RegisterHit(7), bossOrMiniBoss: true));
    }

    [Test]
    public void Homing_prefers_the_closest_target_nobody_claimed_yet()
    {
        var v = new Volley();
        var byDistance = new List<int> { 10, 20, 30 }; // 10 é o mais perto
        Assert.AreEqual(0, VolleyRules.PickSpreadTarget(byDistance, v));
        v.Claim(10);
        Assert.AreEqual(1, VolleyRules.PickSpreadTarget(byDistance, v));
        v.Claim(20); v.Claim(30);
        Assert.AreEqual(0, VolleyRules.PickSpreadTarget(byDistance, v)); // todos com 1: volta ao mais perto
        v.Unclaim(20);
        Assert.AreEqual(1, VolleyRules.PickSpreadTarget(byDistance, v));
    }

    [Test]
    public void Homing_with_no_targets_or_no_volley()
    {
        Assert.AreEqual(-1, VolleyRules.PickSpreadTarget(new List<int>(), new Volley()));
        Assert.AreEqual(0, VolleyRules.PickSpreadTarget(new List<int> { 5, 6 }, null)); // sem rajada: o mais perto
    }
}
