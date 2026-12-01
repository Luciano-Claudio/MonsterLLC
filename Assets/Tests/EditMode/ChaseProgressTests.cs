using NUnit.Framework;

// Pedido do usuário (2026-11-30): monstro preso num bolsão (indo e voltando sem chegar no herói) força a rota
// completa do A* depois de 4 s e, se continuar preso 10 s, pede pra ser reposicionado (só fora da tela).
public class ChaseProgressTests
{
    private const float Speed = 2f;

    // Monstro parado/sacolejando no lugar, longe do herói.
    private static void Stuck(ChaseProgress p, float seconds, float distance = 10f)
    {
        for (float t = 0f; t < seconds - 0.001f; t += 1f) p.Check(1f, distance, 0.1f, Speed, 3f);
    }

    [Test]
    public void Stuck_far_away_forces_the_route_after_4s()
    {
        var p = new ChaseProgress();
        Stuck(p, 3f);
        Assert.IsFalse(p.ForceRoute, "3 s: ainda não");
        Stuck(p, 1f);
        Assert.IsTrue(p.ForceRoute, "4 s: rota completa");
        Assert.IsFalse(p.WantsReposition);
    }

    [Test]
    public void Stuck_for_10s_wants_reposition()
    {
        var p = new ChaseProgress();
        Stuck(p, 10f);
        Assert.IsTrue(p.WantsReposition);
    }

    [Test]
    public void Getting_closer_resets()
    {
        var p = new ChaseProgress();
        Stuck(p, 5f, 10f);
        p.Check(1f, 9f, 2f, Speed, 3f); // chegou 1 unidade mais perto
        Assert.IsFalse(p.ForceRoute);
    }

    [Test]
    public void Walking_after_a_fleeing_hero_is_not_stuck()
    {
        var p = new ChaseProgress();
        for (int i = 0; i < 12; i++) p.Check(1f, 10f, Speed, Speed, 3f); // anda a toda velocidade, distância igual
        Assert.IsFalse(p.ForceRoute);
    }

    [Test]
    public void Next_to_the_hero_is_never_stuck()
    {
        var p = new ChaseProgress();
        for (int i = 0; i < 12; i++) p.Check(1f, 2f, 0f, Speed, 3f); // parado atacando, dentro do alcance
        Assert.IsFalse(p.ForceRoute);
    }

    [Test]
    public void Reset_clears()
    {
        var p = new ChaseProgress();
        Stuck(p, 10f);
        p.Reset();
        Assert.IsFalse(p.ForceRoute);
        Assert.IsFalse(p.WantsReposition);
    }
}
