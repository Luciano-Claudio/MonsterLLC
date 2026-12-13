using NUnit.Framework;

// Teleporte (Mage e Assassin), regra do usuário (2026-11-27): atravessa obstáculos, mas nunca pousa dentro
// de um. Mirou num obstáculo: vai pro outro lado se o alcance der; senão fica na borda de cá.
public class TeleportRulesTests
{
    // "Lago" entre 2 e 4 (distâncias na direção da mira).
    private static bool Lake(float t) => t < 2f || t > 4f;

    [Test]
    public void Free_aim_point_lands_there_even_past_an_obstacle()
    {
        Assert.AreEqual(1f, TeleportRules.ResolveDistance(1f, 6f, Lake), 1e-3f);
        Assert.AreEqual(5f, TeleportRules.ResolveDistance(5f, 6f, Lake), 1e-3f);
    }

    [Test]
    public void Aim_inside_obstacle_goes_to_the_other_side_when_in_range()
    {
        float d = TeleportRules.ResolveDistance(3f, 6f, Lake);
        Assert.Greater(d, 4f);
        Assert.LessOrEqual(d, 4.2f);
    }

    [Test]
    public void Aim_inside_obstacle_without_range_stays_at_the_near_edge()
    {
        float d = TeleportRules.ResolveDistance(3f, 3.5f, Lake);
        Assert.Less(d, 2f);
        Assert.GreaterOrEqual(d, 1.8f);
    }

    [Test]
    public void Aim_is_clamped_to_max_range()
    {
        Assert.AreEqual(6f, TeleportRules.ResolveDistance(50f, 6f, Lake), 1e-3f);
    }

    [Test]
    public void Nothing_free_stays_in_place()
    {
        Assert.AreEqual(0f, TeleportRules.ResolveDistance(3f, 6f, t => t <= 0f), 1e-3f);
    }

    // Bolsões (2026-12-13): pousar exige chão livre E mundo aberto (caminho a pé). Sem grafo (null): só o chão livre.
    [Test]
    public void Landing_in_a_closed_pocket_is_blocked()
    {
        Assert.IsFalse(TeleportRules.LandingAllowed(solidFree: true, openWorld: false));
        Assert.IsTrue(TeleportRules.LandingAllowed(solidFree: true, openWorld: true));
        Assert.IsTrue(TeleportRules.LandingAllowed(solidFree: true, openWorld: null), "sem grafo: como antes");
        Assert.IsFalse(TeleportRules.LandingAllowed(solidFree: false, openWorld: true), "dentro de collider nunca");
    }

    [Test]
    public void Aim_into_a_pocket_lands_on_the_near_side()
    {
        // Mundo aberto até 2, lago de 2 a 3, bolsão de 3 a 7 (o alcance 6 não chega ao outro lado): pousa na borda de cá.
        System.Func<float, bool> free = t => TeleportRules.LandingAllowed(!(t > 2f && t < 3f), !(t >= 3f && t <= 7f));
        float d = TeleportRules.ResolveDistance(4f, 6f, free);
        Assert.LessOrEqual(d, 2f + 1e-3f);
        Assert.Greater(d, 1.8f);
    }
}
