using NUnit.Framework;

// Pedido do usuário (2026-12-09): transformação do Druid / assobio do pet só depois do tutor e das cartas do começo.
public class RunOpeningRulesTests
{
    [Test]
    public void Waits_while_tutor_holds_the_start()
    {
        Assert.IsFalse(RunOpeningRules.Done(tutorHoldsStart: true, cardsBusy: false));
    }

    [Test]
    public void Waits_while_start_cards_are_pending_or_open()
    {
        Assert.IsFalse(RunOpeningRules.Done(tutorHoldsStart: false, cardsBusy: true));
    }

    [Test]
    public void Done_after_tutor_and_cards()
    {
        Assert.IsTrue(RunOpeningRules.Done(tutorHoldsStart: false, cardsBusy: false));
    }
}
