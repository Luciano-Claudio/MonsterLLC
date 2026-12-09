using NUnit.Framework;

// Lista B do som (2026-12-09): qual som toca no golpe dos monstros e quando o herói fica preso/atordoado.
public class CombatSoundRulesTests
{
    [Test]
    public void Common_melee_swings_and_common_ranged_shoots()
    {
        Assert.AreEqual(SoundId.EnemySwing, CombatSoundRules.EnemyAttack(isBoss: false, ranged: false));
        Assert.AreEqual(SoundId.EnemyShoot, CombatSoundRules.EnemyAttack(isBoss: false, ranged: true));
    }

    [Test]
    public void Boss_always_slams()
    {
        Assert.AreEqual(SoundId.BossSlam, CombatSoundRules.EnemyAttack(isBoss: true, ranged: false));
        Assert.AreEqual(SoundId.BossSlam, CombatSoundRules.EnemyAttack(isBoss: true, ranged: true));
    }

    [Test]
    public void Web_or_ice_starting_is_trapped()
    {
        Assert.AreEqual(SoundId.HeroTrapped, CombatSoundRules.HeroLock(iceNow: true, iceBefore: false, lockedNow: true, lockedBefore: false));
        // Stun já ativo e a teia chega por cima: ainda é "preso".
        Assert.AreEqual(SoundId.HeroTrapped, CombatSoundRules.HeroLock(iceNow: true, iceBefore: false, lockedNow: true, lockedBefore: true));
    }

    [Test]
    public void Stun_starting_without_ice_is_stun()
    {
        Assert.AreEqual(SoundId.HeroStun, CombatSoundRules.HeroLock(iceNow: false, iceBefore: false, lockedNow: true, lockedBefore: false));
    }

    [Test]
    public void No_sound_while_state_holds_or_ends()
    {
        Assert.IsNull(CombatSoundRules.HeroLock(iceNow: true, iceBefore: true, lockedNow: true, lockedBefore: true));
        Assert.IsNull(CombatSoundRules.HeroLock(iceNow: false, iceBefore: false, lockedNow: true, lockedBefore: true));
        Assert.IsNull(CombatSoundRules.HeroLock(iceNow: false, iceBefore: true, lockedNow: false, lockedBefore: true));
        Assert.IsNull(CombatSoundRules.HeroLock(iceNow: false, iceBefore: false, lockedNow: false, lockedBefore: false));
    }
}
