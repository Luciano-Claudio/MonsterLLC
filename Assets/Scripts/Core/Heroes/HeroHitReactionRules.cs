// Reação visual do herói a um dano. Histórico: feedback alpha 0.3 (2026-12-10) tirou a animação de dano do
// DoT porque cada tick travava o movimento; em 2026-12-11 o usuário pediu a animação de volta para o DoT e o
// herói passou a andar durante a animação de dano (AttackWalkSwap.CanMove) — então todo dano reage igual.
public enum HeroHitReaction { Flash, Start, Accelerate }

public static class HeroHitReactionRules
{
    public static HeroHitReaction For(bool attacking, bool trapped, bool reacting)
    {
        if (attacking || trapped) return HeroHitReaction.Flash;
        return reacting ? HeroHitReaction.Accelerate : HeroHitReaction.Start;
    }
}
