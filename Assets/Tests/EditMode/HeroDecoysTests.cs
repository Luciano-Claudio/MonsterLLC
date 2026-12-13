using NUnit.Framework;
using UnityEngine;

// D9.1 (Assassin) — durante o ataque, os monstros perseguem os projéteis (iscas) até eles
// voltarem; cada monstro pega a isca mais perto dele no momento em que ela nasce.
public class HeroDecoysTests
{
    private GameObject a, b;

    [SetUp]
    public void SetUp()
    {
        HeroDecoys.Clear();
        a = new GameObject("DecoyA"); a.transform.position = new Vector3(5f, 0f, 0f);
        b = new GameObject("DecoyB"); b.transform.position = new Vector3(1f, 1f, 0f);
    }

    [TearDown]
    public void TearDown()
    {
        HeroDecoys.Clear();
        Object.DestroyImmediate(a);
        Object.DestroyImmediate(b);
    }

    [Test]
    public void PickNearest_ReturnsClosestDecoy()
    {
        HeroDecoys.Register(a.transform);
        HeroDecoys.Register(b.transform);
        Assert.AreSame(b.transform, HeroDecoys.PickNearest(Vector2.zero));
    }

    [Test]
    public void PickNearest_Empty_ReturnsNull()
    {
        Assert.IsNull(HeroDecoys.PickNearest(Vector2.zero));
    }

    [Test]
    public void Register_IncrementsVersion()
    {
        int before = HeroDecoys.Version;
        HeroDecoys.Register(a.transform);
        Assert.AreEqual(before + 1, HeroDecoys.Version);
    }

    [Test]
    public void Unregister_StopsBeingTargetable()
    {
        HeroDecoys.Register(a.transform);
        HeroDecoys.Unregister(a.transform);
        Assert.IsFalse(HeroDecoys.IsActive(a.transform));
        Assert.IsNull(HeroDecoys.PickNearest(Vector2.zero));
    }

    [Test]
    public void DestroyedDecoy_IsIgnored()
    {
        HeroDecoys.Register(a.transform);
        HeroDecoys.Register(b.transform);
        Object.DestroyImmediate(b);
        Assert.AreSame(a.transform, HeroDecoys.PickNearest(Vector2.zero));
    }

    // Assassin Sombra (2026-12-12): sombras-isca só atraem monstro comum — boss e mini boss ignoram.
    [Test]
    public void Commons_only_decoy_ignored_by_boss()
    {
        HeroDecoys.Register(a.transform);                     // comum, mais longe
        HeroDecoys.Register(b.transform, commonsOnly: true);  // sombra, mais perto
        Assert.AreSame(a.transform, HeroDecoys.PickNearest(Vector2.zero, isBossOrMini: true));
        Assert.AreSame(b.transform, HeroDecoys.PickNearest(Vector2.zero, isBossOrMini: false));
    }

    [Test]
    public void Clear_empties()
    {
        HeroDecoys.Register(a.transform);
        HeroDecoys.Register(b.transform, commonsOnly: true);
        HeroDecoys.Clear();
        Assert.IsNull(HeroDecoys.PickNearest(Vector2.zero));
    }

    // Rework do Ranger (2026-12-14): o Rugido do urso só puxa quem está no raio.
    [Test]
    public void Decoy_with_radius_ignores_far_monsters()
    {
        HeroDecoys.Register(a.transform, commonsOnly: true, radius: 5f); // a está em (5,0)
        Assert.IsNull(HeroDecoys.PickNearest(new Vector2(11f, 0f)));      // a 6
        Assert.AreEqual(a.transform, HeroDecoys.PickNearest(new Vector2(9f, 0f))); // a 4
    }
}
