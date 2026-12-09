using NUnit.Framework;

// Tutor (docs/superpowers/specs/2026-12-09-tutor-design.md): cada assunto uma vez por run; No silencia a run.
public class TutorSessionTests
{
    [Test]
    public void Same_topic_is_said_once_per_run()
    {
        var s = new TutorSession();
        Assert.IsTrue(s.Request(TutorTopic.Boss));
        Assert.IsFalse(s.Request(TutorTopic.Boss));
        Assert.AreEqual(TutorTopic.Boss, s.Next());
        s.Finish();
        Assert.IsFalse(s.Request(TutorTopic.Boss));
        Assert.AreEqual(0, s.Pending);
    }

    [Test]
    public void Intro_jumps_the_queue()
    {
        var s = new TutorSession();
        s.Request(TutorTopic.Cards);
        s.Request(TutorTopic.Intro);
        Assert.AreEqual(TutorTopic.Intro, s.Next());
    }

    [Test]
    public void No_clears_queue_and_silences_the_run()
    {
        var s = new TutorSession();
        s.Request(TutorTopic.Intro);
        s.Request(TutorTopic.Cards);
        s.Next();
        s.Answer(false);
        Assert.IsTrue(s.Declined);
        Assert.IsTrue(s.Answered);
        Assert.AreEqual(0, s.Pending);
        Assert.IsNull(s.Current);
        Assert.IsFalse(s.Request(TutorTopic.Boss));
        Assert.AreEqual(0, s.Pending);
    }

    [Test]
    public void Yes_queues_the_map_next()
    {
        var s = new TutorSession();
        s.Request(TutorTopic.Intro);
        s.Request(TutorTopic.Cards);
        s.Next();
        s.Answer(true);
        Assert.IsFalse(s.Declined);
        Assert.IsTrue(s.Answered);
        s.Finish();
        Assert.AreEqual(TutorTopic.Map, s.Next());
        s.Finish();
        Assert.AreEqual(TutorTopic.Cards, s.Next());
    }

    [Test]
    public void Topics_queue_in_order()
    {
        var s = new TutorSession();
        s.Request(TutorTopic.Boss);
        s.Request(TutorTopic.Night);
        Assert.AreEqual(TutorTopic.Boss, s.Next());
        s.Finish();
        Assert.AreEqual(TutorTopic.Night, s.Next());
        s.Finish();
        Assert.IsNull(s.Next());
    }

    [Test]
    public void Reset_allows_everything_again()
    {
        var s = new TutorSession();
        s.Request(TutorTopic.Intro);
        s.Next();
        s.Answer(false);
        s.Reset();
        Assert.IsFalse(s.Declined);
        Assert.IsFalse(s.Answered);
        Assert.IsTrue(s.Request(TutorTopic.Intro));
        Assert.IsTrue(s.Request(TutorTopic.Boss));
        Assert.AreEqual(2, s.Pending);
    }

    [Test]
    public void Peek_shows_the_head_without_taking_it()
    {
        var s = new TutorSession();
        Assert.IsNull(s.Peek());
        s.Request(TutorTopic.Boss);
        s.Request(TutorTopic.Night);
        Assert.AreEqual(TutorTopic.Boss, s.Peek());
        Assert.AreEqual(2, s.Pending);
        Assert.AreEqual(TutorTopic.Boss, s.Next());
    }
}
