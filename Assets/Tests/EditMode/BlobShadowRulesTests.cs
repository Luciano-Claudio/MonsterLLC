using NUnit.Framework;
using UnityEngine;

// 2026-12-05 — etapa 1 do polimento visual: sombra em elipse nos pés de herói, pet e monstro.
public class BlobShadowRulesTests
{
    [Test]
    public void Size_comes_from_the_hurtbox_width_in_even_pixels()
    {
        Assert.AreEqual(new Vector2Int(8, 4), BlobShadowRules.SizeFromWidth(1f, false));
        Assert.AreEqual(new Vector2Int(16, 6), BlobShadowRules.SizeFromWidth(2f, false));
    }

    [Test]
    public void Flyers_get_a_smaller_shadow()
    {
        Assert.AreEqual(new Vector2Int(8, 4), BlobShadowRules.SizeFromWidth(1.2f, true));
    }

    [Test]
    public void Size_is_clamped()
    {
        Assert.AreEqual(new Vector2Int(6, 2), BlobShadowRules.SizeFromWidth(0.1f, false));
        Assert.AreEqual(new Vector2Int(64, 26), BlobShadowRules.SizeFromWidth(20f, false));
    }

    [Test]
    public void Ellipse_mask_leaves_the_corners_empty()
    {
        Assert.IsFalse(BlobShadowRules.IsInsideEllipse(0, 0, 8, 4));
        Assert.IsTrue(BlobShadowRules.IsInsideEllipse(0, 1, 8, 4));
        Assert.IsTrue(BlobShadowRules.IsInsideEllipse(4, 2, 8, 4));
        Assert.IsFalse(BlobShadowRules.IsInsideEllipse(7, 3, 8, 4));
    }

    [Test]
    public void Alpha_follows_the_owner_sprite()
    {
        Assert.AreEqual(0f, BlobShadowRules.FinalAlpha(false, 1f, 0.35f), 1e-4f);
        Assert.AreEqual(0.35f, BlobShadowRules.FinalAlpha(true, 1f, 0.35f), 1e-4f);
        Assert.AreEqual(0.175f, BlobShadowRules.FinalAlpha(true, 0.5f, 0.35f), 1e-4f);
        Assert.AreEqual(0.35f, BlobShadowRules.FinalAlpha(true, 3f, 0.35f), 1e-4f);
    }

    [Test]
    public void Width_prefers_the_drawn_sprite_then_the_hurtbox_then_one_unit()
    {
        Assert.AreEqual(2.25f, BlobShadowRules.ChooseWidth(visualWidth: 2.25f, hurtboxWidth: 0f), 1e-4f);
        Assert.AreEqual(1.5f, BlobShadowRules.ChooseWidth(visualWidth: 1.5f, hurtboxWidth: 2.6f), 1e-4f);
        Assert.AreEqual(1.2f, BlobShadowRules.ChooseWidth(visualWidth: 0f, hurtboxWidth: 1.2f), 1e-4f);
        Assert.AreEqual(1f, BlobShadowRules.ChooseWidth(visualWidth: 0f, hurtboxWidth: 0f), 1e-4f);
    }

    // Bug 2026-12-05: OnValidate roda também no prefab do DISCO; em Play ele "seguia o dono" (que num asset
    // nunca está ativo na cena) e a sombra ficava desligada/alpha 0 dentro dos 121 prefabs.
    [Test]
    public void Only_follows_the_owner_in_play_inside_a_loaded_scene()
    {
        Assert.IsTrue(BlobShadowRules.FollowsOwner(isPlaying: true, inLoadedScene: true));
        Assert.IsFalse(BlobShadowRules.FollowsOwner(isPlaying: true, inLoadedScene: false));
        Assert.IsFalse(BlobShadowRules.FollowsOwner(isPlaying: false, inLoadedScene: true));
        Assert.IsFalse(BlobShadowRules.FollowsOwner(isPlaying: false, inLoadedScene: false));
    }
}
