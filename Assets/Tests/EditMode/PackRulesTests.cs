using NUnit.Framework;

// 2026-12-08 — Matilha (atributo): ao pegar, +1 pet na hora; depois +1 a cada 240 s; teto de 4 pets no total
// contando os outros (base + Segunda Fênix).
public class PackRulesTests
{
    [Test]
    public void Sem_carta_zero() => Assert.AreEqual(0, PackRules.ExtraPets(false, 999f, 1));

    [Test]
    public void Na_hora_ganha_um() => Assert.AreEqual(1, PackRules.ExtraPets(true, 0f, 1));

    [Test]
    public void A_cada_240s_mais_um()
    {
        Assert.AreEqual(1, PackRules.ExtraPets(true, 239f, 1));
        Assert.AreEqual(2, PackRules.ExtraPets(true, 240f, 1));
        Assert.AreEqual(3, PackRules.ExtraPets(true, 480f, 1));
    }

    // Semana da build (2026-12-18): a Matilha dá até +4 por conta própria, teto 8 no total (4 da carta + 4 da Matilha).
    [Test]
    public void Matilha_da_no_maximo_4()
    {
        Assert.AreEqual(4, PackRules.ExtraPets(true, 9999f, 1));
        Assert.AreEqual(4, PackRules.ExtraPets(true, 9999f, 4), "carta no máximo + Matilha cheia = 8");
    }

    [Test]
    public void Teto_8_contando_os_outros() => Assert.AreEqual(3, PackRules.ExtraPets(true, 9999f, 5));
}
