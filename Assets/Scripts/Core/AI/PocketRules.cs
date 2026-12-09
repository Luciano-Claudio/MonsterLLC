// 2026-12-09 (usuário): monstros presos em bolsão FECHADO (sem nenhuma saída até o herói) — a rota completa
// do A* não tem o que achar. pathPossible vem do A* (mesma região conectada do grafo): true/false = sabe;
// null = não deu pra saber (sem grafo, sem nó) — aí vale o comportamento de antes.
public static class PocketRules
{
    // Spawn/reposição: nunca num ponto de onde não dá pra chegar ao herói a pé.
    public static bool SpawnAllowed(bool? pathPossible) => pathPossible != false;

    // Preso há ChaseProgress.RepositionAfter s: fora da tela reposiciona como antes; NA tela só se não existe
    // caminho nenhum (com saída, a rota completa resolve — ninguém some do nada na frente do jogador).
    public static bool Reposition(bool wantsReposition, bool onScreen, bool? pathPossible) =>
        wantsReposition && (!onScreen || pathPossible == false);
}
