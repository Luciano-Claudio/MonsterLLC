using NUnit.Framework;

// Rework do Rogue (2026-12-14): o grupo avisa UMA vez quando a última lâmina de um lançamento volta ou some.
public class RogueBladeGroupTests
{
    [Test]
    public void Fires_once_when_the_last_blade_is_done()
    {
        int calls = 0;
        var g = new RogueBladeGroup(() => calls++);
        g.Add(); g.Add();
        g.Done();
        Assert.AreEqual(0, calls);
        Assert.AreEqual(1, g.Alive);
        g.Done();
        Assert.AreEqual(1, calls);
        g.Done();
        Assert.AreEqual(1, calls);
    }

    [Test]
    public void Never_fires_without_blades()
    {
        int calls = 0;
        var g = new RogueBladeGroup(() => calls++);
        g.Done();
        Assert.AreEqual(0, calls);
    }
}
