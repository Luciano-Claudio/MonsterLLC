using NUnit.Framework;
using UnityEngine;

// Tutorial: o buraco escuro em volta das peças acesas e o lugar do cartão de texto.
public class SpotlightMathTests
{
    private static readonly Rect Screen = new Rect(0, 0, 1920, 1080);

    [Test]
    public void Hole_is_union_plus_padding()
    {
        var h = SpotlightMath.Hole(new[] { new Rect(100, 100, 50, 50), new Rect(300, 120, 20, 80) }, 10f, Screen);
        Assert.AreEqual(new Rect(90, 90, 240, 120), h);
    }

    [Test]
    public void Hole_is_clamped_to_screen()
    {
        var h = SpotlightMath.Hole(new[] { new Rect(1900, -5, 100, 50) }, 10f, Screen);
        Assert.AreEqual(new Rect(1890, 0, 30, 55), h);
    }

    [Test]
    public void Card_goes_above_the_hole()
    {
        var c = SpotlightMath.CardCenter(new Rect(800, 100, 200, 100), new Vector2(1000, 180), Screen, 20f);
        Assert.AreEqual(new Vector2(900, 100 + 100 + 20 + 90), c);
    }

    [Test]
    public void Card_goes_below_when_no_room_above()
    {
        var c = SpotlightMath.CardCenter(new Rect(800, 900, 200, 100), new Vector2(1000, 180), Screen, 20f);
        Assert.AreEqual(new Vector2(900, 900 - 20 - 90), c);
    }

    [Test]
    public void Card_x_stays_on_screen()
    {
        var c = SpotlightMath.CardCenter(new Rect(1800, 100, 100, 100), new Vector2(1000, 180), Screen, 20f);
        Assert.AreEqual(1920 - 500, c.x);
    }
}
