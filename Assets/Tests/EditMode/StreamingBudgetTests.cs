using NUnit.Framework;

// 2026-12-06 — feedback da alpha ("loading demorado" ao entrar na partida): com a tela de loading na frente, o
// anel inicial de chunks era gerado a 2 ms por frame (orçamento do streaming em jogo). Na tela de loading não há
// jogo pra travar: o orçamento sobe pra 40 ms (a barra ainda anima a ~25 fps).
public class StreamingBudgetTests
{
    [Test] public void Normal_streaming_keeps_its_budget() => Assert.AreEqual(2f, StreamingBudget.MsPerFrame(loadingVisible: false, normalMs: 2f));
    [Test] public void Loading_screen_raises_the_budget() => Assert.AreEqual(40f, StreamingBudget.MsPerFrame(loadingVisible: true, normalMs: 2f));
    [Test] public void Loading_never_lowers_a_bigger_budget() => Assert.AreEqual(60f, StreamingBudget.MsPerFrame(loadingVisible: true, normalMs: 60f));
}
