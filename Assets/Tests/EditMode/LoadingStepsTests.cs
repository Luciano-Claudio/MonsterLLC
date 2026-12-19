using NUnit.Framework;

public class LoadingStepsTests
{
    [Test] public void Overall_starts_at_zero() => Assert.AreEqual(0f, LoadingSteps.Overall(LoadingStep.Scene, 0f), 1e-4f);
    [Test] public void Overall_mid_world() => Assert.AreEqual(0.625f, LoadingSteps.Overall(LoadingStep.World, 0.5f), 1e-4f);
    [Test] public void Overall_ends_at_one() => Assert.AreEqual(1f, LoadingSteps.Overall(LoadingStep.Enter, 1f), 1e-4f);
    [Test] public void Overall_clamps_progress_above_one() => Assert.AreEqual(0.5f, LoadingSteps.Overall(LoadingStep.Hero, 2f), 1e-4f);
    [Test] public void Overall_clamps_progress_below_zero() => Assert.AreEqual(0.25f, LoadingSteps.Overall(LoadingStep.Hero, -1f), 1e-4f);
    [Test] public void Advance_never_goes_back() => Assert.AreEqual(LoadingStep.World, LoadingSteps.Advance(LoadingStep.World, LoadingStep.Hero));
    [Test] public void Advance_can_skip_forward() => Assert.AreEqual(LoadingStep.World, LoadingSteps.Advance(LoadingStep.Scene, LoadingStep.World));
    [Test] public void State_done_current_next()
    {
        Assert.AreEqual(LoadingRowState.Done, LoadingSteps.StateOf(LoadingStep.Scene, LoadingStep.World));
        Assert.AreEqual(LoadingRowState.Current, LoadingSteps.StateOf(LoadingStep.World, LoadingStep.World));
        Assert.AreEqual(LoadingRowState.Next, LoadingSteps.StateOf(LoadingStep.Enter, LoadingStep.World));
    }

    // A fonte do jogo (ChakraPetch) não tem ✓: feito = ● verde, atual = ● dourado, próximo = ○.
    [Test] public void Marks_use_glyphs_the_font_has()
    {
        Assert.AreEqual("<color=#73E673>●</color>", LoadingSteps.Mark(LoadingStep.Scene, LoadingStep.World));
        Assert.AreEqual("<color=#FFD966>●</color>", LoadingSteps.Mark(LoadingStep.World, LoadingStep.World));
        Assert.AreEqual("○", LoadingSteps.Mark(LoadingStep.Enter, LoadingStep.World));
    }
}
