// 2026-12-08 — timer de segurança das ações do Mage. Só a chama do PRIMÁRIO no nível infinito fica sem limite; a
// invocação do pet (e todo o resto) sempre expira, senão um evento de fim perdido trava o Mage pra sempre.
public static class MageActionRules
{
    public static bool FailsafeExpired(bool isPrimaryFlame, int extraCycles, float elapsed, float maxDuration, float cycleSeconds)
    {
        if (isPrimaryFlame && extraCycles == PrimaryDuration.Infinite) return false;
        float limit = maxDuration + (isPrimaryFlame ? extraCycles * cycleSeconds : 0f);
        return elapsed >= limit;
    }
}
