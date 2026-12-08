using NUnit.Framework;

// 2026-12-08 — bug real (feedback "o summon do pet com o Mage bugou tudo"): com a mira em (0,0) (cursor em cima do
// herói, que fica no centro da tela) os 4 clipes diagonais da blend tree ficam com peso 0,25 e o filtro antigo
// (peso >= 0,5) descartava o evento de TODOS — o pet nunca nascia e o Mage reinvocava pra sempre. Com 0,5/0,5 passavam 2.
// Regra: o evento vale só pro PRIMEIRO clipe de maior peso — sempre exatamente 1.
public class MainClipRulesTests
{
    [Test]
    public void Quatro_clipes_iguais_so_o_primeiro_vale()
    {
        var w = new[] { 0.25f, 0.25f, 0.25f, 0.25f };
        Assert.IsTrue(MainClipRules.IsMain(0, w));
        Assert.IsFalse(MainClipRules.IsMain(1, w));
        Assert.IsFalse(MainClipRules.IsMain(3, w));
    }

    [Test]
    public void Meio_a_meio_so_um_vale()
    {
        var w = new[] { 0.5f, 0.5f };
        Assert.IsTrue(MainClipRules.IsMain(0, w));
        Assert.IsFalse(MainClipRules.IsMain(1, w));
    }

    [Test]
    public void Maior_peso_vale()
    {
        var w = new[] { 0.3f, 0.7f };
        Assert.IsFalse(MainClipRules.IsMain(0, w));
        Assert.IsTrue(MainClipRules.IsMain(1, w));
    }

    [Test]
    public void Indice_invalido_nao_vale()
    {
        Assert.IsFalse(MainClipRules.IsMain(-1, new[] { 1f }));
        Assert.IsFalse(MainClipRules.IsMain(2, new[] { 1f }));
    }
}
