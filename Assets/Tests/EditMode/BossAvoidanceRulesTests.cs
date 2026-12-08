using NUnit.Framework;
using UnityEngine;

// Pacote alpha 0.2 (Task 4): monstro comum contorna um raio de 4 em volta de boss/mini boss; a 3 do herói o desvio desliga.
public class BossAvoidanceRulesTests
{
    private static readonly Vector2 FarHero = new Vector2(100f, 100f);

    [Test]
    public void LongeDaZona_mantemDirecao()
    {
        var r = BossAvoidanceRules.Steer(new Vector2(-10f, 0f), Vector2.right, FarHero, Vector2.zero);
        Assert.AreEqual(1f, Vector2.Dot(r, Vector2.right), 1e-4f);
    }

    [Test]
    public void IndoRetoParaAZona_contornaSemEntrar()
    {
        var pos = new Vector2(-5f, 0f);
        var r = BossAvoidanceRules.Steer(pos, Vector2.right, FarHero, Vector2.zero);
        Assert.Greater(Vector2.Angle(r, Vector2.right), 30f);
        Assert.GreaterOrEqual(Vector2.Dot(r, (Vector2.zero - pos).normalized), -1e-4f - 1f); // sanidade
        Assert.LessOrEqual(Vector2.Dot(r, (Vector2.zero - pos).normalized), 0.866f); // não aponta reto pra dentro
        Assert.AreEqual(1f, r.magnitude, 1e-3f);
    }

    [Test]
    public void DentroDaZona_apontaParaFora()
    {
        var pos = new Vector2(-2f, 0.5f);
        var r = BossAvoidanceRules.Steer(pos, Vector2.right, FarHero, Vector2.zero);
        Assert.Greater(Vector2.Dot(r, pos - Vector2.zero), 0f);
    }

    [Test]
    public void PertoDoHeroi_desvioDesligado()
    {
        var pos = new Vector2(-2f, 0f);
        var r = BossAvoidanceRules.Steer(pos, Vector2.right, pos + new Vector2(2f, 0f), Vector2.zero);
        Assert.AreEqual(1f, Vector2.Dot(r, Vector2.right), 1e-4f);
    }
}
