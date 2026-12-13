using System.Collections.Generic;

// Bolsões fechados (2026-12-13, usuário: "quero q nem exista esses bolsões"): região pequena de chão cercada de
// terreno que bloqueia (água/lava/void) vira esse terreno — some do mapa em vez de virar um lugar onde o jogador
// não consegue entrar. Puro e determinístico: recebe só a grade de "bloqueia?" de uma JANELA (chunk + margem) e
// decide as células do NÚCLEO (o chunk).
//
// Dois tipos de bolsão, os dois só se couberem num quadrado de maxExtent × maxExtent:
// 1. Ilha: chão (4 vizinhos) que não encosta na borda da janela.
// 2. Fresta: o A* tira 1 célula de folga em volta de tudo que bloqueia (erosão 1 do GridGraph), então uma passagem
//    de 1–2 células de largura não serve pra ninguém. "Andável" = chão sem nada bloqueando nos 8 vizinhos; uma
//    região andável fechada vira terreno, junto com a borda dela que não encosta em outra região andável (a fresta
//    em si fica, só não leva mais a lugar nenhum).
//
// Por que é igual em qualquer janela: um bolsão aceito cabe em maxExtent; a janela tem margem >= maxExtent + 3
// (bolsão + erosão + borda) em volta do núcleo, então ele e tudo que o decide estão inteiros dentro dela. Região
// maior que maxExtent nunca vira bolsão, em janela nenhuma. Cada célula preenchida copia a célula bloqueante mais
// perto (busca em largura a partir das bordas do bolsão, em ordem de linha), também igual em qualquer janela.
public static class PocketFill
{
    public const int MaxExtent = 12; // 🔢 maior bolsão apagado (células). Maior que isso fica e o teleporte bloqueia (ruído)
    public const int Margin = MaxExtent + 3; // margem mínima da janela em volta do núcleo

    private static int[] comp = new int[0];
    private static bool[] passable = new bool[0];
    private static bool[] fill = new bool[0];
    private static int[] source = new int[0];
    private static readonly Queue<int> queue = new();
    private static readonly List<int> members = new();
    private static readonly HashSet<int> pocketIds = new();
    private static readonly int[] dx4 = { 1, -1, 0, 0 }, dy4 = { 0, 0, 1, -1 };

    // hazard: janela w×h (x mais rápido). sourceOut: coreSize² (x mais rápido) — índice NA JANELA da célula
    // bloqueante a copiar, ou -1 (fica como está). Devolve quantas células do núcleo foram preenchidas.
    public static int Compute(bool[] hazard, int w, int h, int coreX0, int coreY0, int coreSize, int maxExtent, int[] sourceOut)
    {
        int n = w * h;
        if (comp.Length < n) { comp = new int[n]; passable = new bool[n]; fill = new bool[n]; source = new int[n]; }
        for (int i = 0; i < n; i++) { fill[i] = false; source[i] = -1; }
        for (int i = 0; i < coreSize * coreSize; i++) sourceOut[i] = -1;

        // 1. Ilhas de chão.
        for (int i = 0; i < n; i++) comp[i] = -1;
        int id = 0;
        for (int s = 0; s < n; s++)
        {
            if (hazard[s] || comp[s] >= 0) continue;
            if (Flood(s, w, h, id++, c => !hazard[c], 0, maxExtent)) foreach (int c in members) fill[c] = true;
        }

        // 2. Frestas: regiões andáveis fechadas (+ a borda delas que não encosta em outra região andável).
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int i = y * w + x;
                bool ok = !hazard[i] && x > 0 && y > 0 && x < w - 1 && y < h - 1;
                for (int ddy = -1; ok && ddy <= 1; ddy++)
                    for (int ddx = -1; ok && ddx <= 1; ddx++)
                        if (hazard[i + ddy * w + ddx]) ok = false;
                passable[i] = ok;
            }
        for (int i = 0; i < n; i++) comp[i] = -1;
        id = 0;
        pocketIds.Clear();
        for (int s = 0; s < n; s++)
        {
            if (!passable[s] || comp[s] >= 0) continue;
            int cid = id++;
            if (Flood(s, w, h, cid, c => passable[c], 1, maxExtent)) { pocketIds.Add(cid); foreach (int c in members) fill[c] = true; }
        }
        if (pocketIds.Count > 0)
            for (int y = 1; y < h - 1; y++)
                for (int x = 1; x < w - 1; x++)
                {
                    int i = y * w + x;
                    if (hazard[i] || passable[i] || fill[i]) continue;
                    bool nearPocket = false, nearOpen = false;
                    for (int ddy = -1; ddy <= 1; ddy++)
                        for (int ddx = -1; ddx <= 1; ddx++)
                        {
                            int j = i + ddy * w + ddx;
                            if (!passable[j]) continue;
                            if (pocketIds.Contains(comp[j])) nearPocket = true; else nearOpen = true;
                        }
                    if (nearPocket && !nearOpen) fill[i] = true;
                }

        // 3. Cada célula preenchida copia a bloqueante mais perto (8 vizinhos, em ordem de linha).
        queue.Clear();
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int i = y * w + x;
                if (!hazard[i]) continue;
                bool touches = false;
                for (int ddy = -1; !touches && ddy <= 1; ddy++)
                    for (int ddx = -1; !touches && ddx <= 1; ddx++)
                    {
                        int nx = x + ddx, ny = y + ddy;
                        if (nx >= 0 && ny >= 0 && nx < w && ny < h && fill[ny * w + nx]) touches = true;
                    }
                if (touches) { source[i] = i; queue.Enqueue(i); }
            }
        while (queue.Count > 0)
        {
            int c = queue.Dequeue(); int cx = c % w, cy = c / w;
            for (int ddy = -1; ddy <= 1; ddy++)
                for (int ddx = -1; ddx <= 1; ddx++)
                {
                    int nx = cx + ddx, ny = cy + ddy;
                    if (nx < 0 || ny < 0 || nx >= w || ny >= h) continue;
                    int j = ny * w + nx;
                    if (!fill[j] || source[j] >= 0) continue;
                    source[j] = source[c];
                    queue.Enqueue(j);
                }
        }

        int filled = 0;
        for (int y = 0; y < coreSize; y++)
            for (int x = 0; x < coreSize; x++)
            {
                int i = (coreY0 + y) * w + coreX0 + x;
                if (!fill[i] || source[i] < 0) continue;
                sourceOut[y * coreSize + x] = source[i];
                filled++;
            }
        return filled;
    }

    // Região (4 vizinhos) a partir de s; members = as células dela. Bolsão = não chega a `edge` células da borda da
    // janela e cabe em maxExtent × maxExtent.
    private static bool Flood(int s, int w, int h, int cid, System.Func<int, bool> inside, int edge, int maxExtent)
    {
        members.Clear();
        queue.Clear();
        comp[s] = cid; queue.Enqueue(s);
        bool border = false; int minX = int.MaxValue, maxX = int.MinValue, minY = int.MaxValue, maxY = int.MinValue;
        while (queue.Count > 0)
        {
            int c = queue.Dequeue(); members.Add(c);
            int x = c % w, y = c / w;
            if (x < minX) minX = x; if (x > maxX) maxX = x; if (y < minY) minY = y; if (y > maxY) maxY = y;
            if (x <= edge || y <= edge || x >= w - 1 - edge || y >= h - 1 - edge) border = true;
            for (int k = 0; k < 4; k++)
            {
                int nx = x + dx4[k], ny = y + dy4[k];
                if (nx < 0 || ny < 0 || nx >= w || ny >= h) continue;
                int j = ny * w + nx;
                if (comp[j] >= 0 || !inside(j)) continue;
                comp[j] = cid; queue.Enqueue(j);
            }
        }
        return !border && maxX - minX + 1 <= maxExtent && maxY - minY + 1 <= maxExtent;
    }
}
