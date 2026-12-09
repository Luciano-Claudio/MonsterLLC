using NUnit.Framework;

// Tutor: as cartas do começo (Badlands/Dreadwood) esperam a introdução + fala do mapa.
public class TutorGateTests
{
    [TearDown]
    public void TearDown() => TutorGate.Reset();

    [Test]
    public void Release_fires_once_and_clears_hold()
    {
        int fired = 0;
        System.Action h = () => fired++;
        TutorGate.Released += h;
        try
        {
            TutorGate.Hold();
            Assert.IsTrue(TutorGate.HoldsCards);
            TutorGate.Release();
            TutorGate.Release();
            Assert.IsFalse(TutorGate.HoldsCards);
            Assert.AreEqual(1, fired);
        }
        finally { TutorGate.Released -= h; }
    }

    [Test]
    public void Reset_clears_without_firing()
    {
        int fired = 0;
        System.Action h = () => fired++;
        TutorGate.Released += h;
        try
        {
            TutorGate.Hold();
            TutorGate.Blocking = true;
            TutorGate.Reset();
            Assert.IsFalse(TutorGate.HoldsCards);
            Assert.IsFalse(TutorGate.Blocking);
            Assert.AreEqual(0, fired);
        }
        finally { TutorGate.Released -= h; }
    }
}
