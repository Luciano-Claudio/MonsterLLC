using NUnit.Framework;

// Pedido do usuário (2026-12-02): a barra de tempo começa vazia e enche; o contador mostra o tempo decorrido em mm:ss.
public class RunClockRulesTests
{
    [Test]
    public void Bar_starts_empty_and_fills_up()
    {
        Assert.AreEqual(0f, RunClockRules.Fill(1500f, 1500f), 1e-5f, "início");
        Assert.AreEqual(0.5f, RunClockRules.Fill(750f, 1500f), 1e-5f, "metade");
        Assert.AreEqual(1f, RunClockRules.Fill(0f, 1500f), 1e-5f, "fim");
        Assert.AreEqual(0f, RunClockRules.Fill(10f, 0f), 1e-5f, "sem duração");
    }

    [Test]
    public void Counter_shows_elapsed_mm_ss()
    {
        Assert.AreEqual("00:00", RunClockRules.ElapsedLabel(1500f, 1500f));
        Assert.AreEqual("00:59", RunClockRules.ElapsedLabel(1440.2f, 1500f)); // 59,8 s decorridos: não arredonda pra cima
        Assert.AreEqual("01:00", RunClockRules.ElapsedLabel(1440f, 1500f));
        Assert.AreEqual("12:34", RunClockRules.ElapsedLabel(1500f - 754f, 1500f));
        Assert.AreEqual("25:00", RunClockRules.ElapsedLabel(0f, 1500f));
        Assert.AreEqual("25:00", RunClockRules.ElapsedLabel(-3f, 1500f), "nunca passa do total");
    }
}
