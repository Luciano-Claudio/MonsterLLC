// Reação visual do herói a um dano (feedback alpha 0.3, 2026-12-10: "com queimadura, a cada tick eu fico
// stunado uns milissegundos"). Dano indireto (DoT, aura de totem) só pisca vermelho: sem animação de dano,
// sem travar o movimento. Golpe direto segue como antes.
public enum HeroHitReaction { Flash, Start, Accelerate }

public static class HeroHitReactionRules
{
    public static HeroHitReaction For(bool direct, bool attacking, bool trapped, bool reacting)
    {
        if (!direct || attacking || trapped) return HeroHitReaction.Flash;
        return reacting ? HeroHitReaction.Accelerate : HeroHitReaction.Start;
    }
}
