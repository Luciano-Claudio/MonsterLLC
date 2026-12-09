using NUnit.Framework;

// Tutor: texto digitado a 60 letras/s; 1º toque completa, 2º fecha (a intro só fecha por Yes/No).
public class TutorTypingTests
{
    [Test]
    public void Types_60_chars_per_second()
    {
        var t = new TutorTyping();
        t.Start(120);
        t.Tick(1f);
        Assert.AreEqual(60, t.Visible);
        Assert.IsFalse(t.Complete);
        t.Tick(5f);
        Assert.AreEqual(120, t.Visible);
        Assert.IsTrue(t.Complete);
    }

    [Test]
    public void First_press_completes_second_closes()
    {
        var t = new TutorTyping();
        t.Start(100);
        t.Tick(0.1f);
        Assert.AreEqual(TutorPress.Completed, t.Press(false));
        Assert.AreEqual(100, t.Visible);
        Assert.AreEqual(TutorPress.Close, t.Press(false));
    }

    [Test]
    public void Intro_never_closes_by_press()
    {
        var t = new TutorTyping();
        t.Start(10);
        t.Tick(1f);
        Assert.AreEqual(TutorPress.Ignored, t.Press(true));
    }

    [Test]
    public void Press_on_new_line_only_completes()
    {
        var t = new TutorTyping();
        t.Start(50);
        Assert.AreEqual(TutorPress.Completed, t.Press(false));
        Assert.IsTrue(t.Complete);
    }

    // Som de digitação (pedido do usuário 2026-12-09): toca só enquanto digita; o toque que completa corta na hora.
    [Test]
    public void Typing_sound_only_while_typing()
    {
        var t = new TutorTyping();
        Assert.IsFalse(t.Typing, "nada começou");
        t.Start(50);
        Assert.IsTrue(t.Typing);
        t.Press(false);
        Assert.IsFalse(t.Typing, "toque completou: corta");
        t.Start(10);
        t.Tick(1f);
        Assert.IsFalse(t.Typing, "terminou sozinho");
    }
}
