using System.Collections.Generic;
using UnityEngine;

// Tutorial: buraco escuro em volta das peças acesas (união + margem, preso na tela) e onde fica o cartão
// de texto (acima do buraco; sem espaço, abaixo; x centrado no buraco e preso na tela). Coordenadas com
// origem no canto inferior esquerdo.
public static class SpotlightMath
{
    public static Rect Hole(IReadOnlyList<Rect> rects, float pad, Rect screen)
    {
        float xMin = float.MaxValue, yMin = float.MaxValue, xMax = float.MinValue, yMax = float.MinValue;
        foreach (var r in rects)
        {
            xMin = Mathf.Min(xMin, r.xMin); yMin = Mathf.Min(yMin, r.yMin);
            xMax = Mathf.Max(xMax, r.xMax); yMax = Mathf.Max(yMax, r.yMax);
        }
        if (xMin > xMax) return Rect.zero;
        xMin = Mathf.Max(screen.xMin, xMin - pad); yMin = Mathf.Max(screen.yMin, yMin - pad);
        xMax = Mathf.Min(screen.xMax, xMax + pad); yMax = Mathf.Min(screen.yMax, yMax + pad);
        return Rect.MinMaxRect(xMin, yMin, xMax, yMax);
    }

    public static Vector2 CardCenter(Rect hole, Vector2 card, Rect screen, float gap)
    {
        float half = card.y / 2f;
        float y = hole.yMax + gap + half;
        if (y + half > screen.yMax) y = hole.yMin - gap - half;
        float x = Mathf.Clamp(hole.center.x, screen.xMin + card.x / 2f, screen.xMax - card.x / 2f);
        return new Vector2(x, y);
    }
}
