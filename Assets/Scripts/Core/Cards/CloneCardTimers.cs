// Clone (carta, 2026-12-10 — docs/superpowers/specs/2026-12-10-clone-reflexo-design.md): relógios próprios das cartas que
// acontecem em volta do clone. Começam em 0 quando o clone nasce; pausado (dt = 0) nada dispara.
public sealed class CloneCardTimers
{
    public float Meteor, Avatar, AvatarElapsed = -1f, Abyss, Thorns, Adrenaline, TrailDistance;

    // Soma dt; ao chegar no intervalo (> 0), zera e devolve true.
    public static bool Due(ref float timer, float dt, float interval)
    {
        if (interval <= 0f || dt <= 0f) return false;
        timer += dt;
        if (timer < interval) return false;
        timer = 0f;
        return true;
    }
}
