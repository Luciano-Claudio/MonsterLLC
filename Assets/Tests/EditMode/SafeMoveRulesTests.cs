using NUnit.Framework;
using UnityEngine;

// Puxão/empurrão do monstro (2026-12-10, usuário): Abismo, Rugido, Magnetita, knockback e empurrão da horda
// nunca podem deixar o monstro em água/lava/prop (onde o herói não chega nem pega o loot).
public class SafeMoveRulesTests
{
    // "Água" em x > 2 (andável só até x = 2).
    private static bool Land(Vector2 p) => p.x <= 2f;
    private static bool NoWall(Vector2 a, Vector2 b) => false;

    [Test]
    public void Free_step_goes_all_the_way()
    {
        Assert.AreEqual(new Vector2(1f, 0f), SafeMoveRules.Resolve(Vector2.zero, new Vector2(1f, 0f), Land, NoWall));
    }

    [Test]
    public void Step_into_water_is_refused()
    {
        Assert.AreEqual(new Vector2(2f, 0f), SafeMoveRules.Resolve(new Vector2(2f, 0f), new Vector2(3f, 0f), Land, NoWall));
    }

    [Test]
    public void Diagonal_into_water_slides_along_the_shore()
    {
        Vector2 r = SafeMoveRules.Resolve(new Vector2(2f, 0f), new Vector2(3f, 1f), Land, NoWall);
        Assert.AreEqual(new Vector2(2f, 1f), r);
    }

    [Test]
    public void A_wall_in_between_blocks_even_if_the_far_side_is_land()
    {
        bool Wall(Vector2 a, Vector2 b) => a.x < 0.5f && b.x > 0.5f; // parede fina em x = 0,5
        Assert.AreEqual(Vector2.zero, SafeMoveRules.Resolve(Vector2.zero, new Vector2(1f, 0f), p => true, Wall));
    }

    [Test]
    public void Already_stuck_in_a_bad_spot_can_step_back_to_land()
    {
        Assert.AreEqual(new Vector2(1.5f, 0f), SafeMoveRules.Resolve(new Vector2(2.5f, 0f), new Vector2(1.5f, 0f), Land, NoWall));
    }
}
