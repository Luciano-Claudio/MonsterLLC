using UnityEngine;

// Movimento forçado do monstro (2026-12-10, usuário): Abismo, Rugido, Magnetita, knockback e empurrão da horda
// mexem no transform direto (sem física) — sem esta trava o monstro atravessava parede e parava em água/lava,
// onde o herói não chega nem pega o loot.
// - Só vai pra ponto andável (`walkable`: nó do A* — água, lava e props já ficam de fora).
// - Nunca atravessa obstáculo no caminho (`blocked`: linha contra a layer de colisão).
// - Bloqueado: tenta deslizar só no X ou só no Y; se nada der, fica onde está.
public static class SafeMoveRules
{
    public static Vector2 Resolve(Vector2 from, Vector2 to, System.Func<Vector2, bool> walkable, System.Func<Vector2, Vector2, bool> blocked)
    {
        if (Ok(from, to, walkable, blocked)) return to;
        var alongX = new Vector2(to.x, from.y);
        if (alongX != from && Ok(from, alongX, walkable, blocked)) return alongX;
        var alongY = new Vector2(from.x, to.y);
        if (alongY != from && Ok(from, alongY, walkable, blocked)) return alongY;
        return from;
    }

    private static bool Ok(Vector2 from, Vector2 to, System.Func<Vector2, bool> walkable, System.Func<Vector2, Vector2, bool> blocked) =>
        walkable(to) && !blocked(from, to);
}
