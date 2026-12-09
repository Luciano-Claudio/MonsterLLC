// Lista B do som (2026-12-09). Boss = golpe pesado (um par genérico para todos os bosses, por enquanto);
// monstro comum = "swish" corpo a corpo ou "pew" de projétil.
public static class CombatSoundRules
{
    public static SoundId EnemyAttack(bool isBoss, bool ranged) =>
        isBoss ? SoundId.BossSlam : ranged ? SoundId.EnemyShoot : SoundId.EnemySwing;

    // Só na borda de começo: teia/gelo começou = preso; travou sem gelo (Stun do meteoro) = atordoado.
    public static SoundId? HeroLock(bool iceNow, bool iceBefore, bool lockedNow, bool lockedBefore)
    {
        if (iceNow && !iceBefore) return SoundId.HeroTrapped;
        if (lockedNow && !lockedBefore && !iceNow) return SoundId.HeroStun;
        return null;
    }
}
