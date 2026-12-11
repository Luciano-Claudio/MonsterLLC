using NUnit.Framework;

// Lag (2026-12-11): SoundLibrary.Get rodava Enum.GetValues em toda chamada (todo som tocado + todo frame) —
// era quase todo o lixo de memória do jogo (2,8 KB/frame). A contagem agora é calculada uma vez só.
public class SoundLibraryAllocTests
{
    [Test]
    public void Sound_id_count_matches_enum_and_does_not_allocate()
    {
        Assert.AreEqual(System.Enum.GetValues(typeof(SoundId)).Length, SoundIds.Count);
        long before = System.GC.GetAllocatedBytesForCurrentThread();
        int sum = 0;
        for (int i = 0; i < 100; i++) sum += SoundIds.Count;
        Assert.AreEqual(0, System.GC.GetAllocatedBytesForCurrentThread() - before);
        Assert.Greater(sum, 0);
    }
}
