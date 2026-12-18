using System.Collections.Generic;
using NUnit.Framework;

// UI fase 2: painel de detalhes do herói lista as 2 especializações (nome dourado + descrição).
public class MenuDetailTextTests
{
    [Test]
    public void Two_specs_in_given_order()
    {
        var specs = new List<(string, string)> { ("Terremoto", "Tanque."), ("Lâminas", "Espadas.") };
        Assert.AreEqual("<color=#FFD966>Terremoto</color>\nTanque.\n\n<color=#FFD966>Lâminas</color>\nEspadas.", MenuDetailText.Specs(specs));
    }

    [Test] public void Empty_specs_give_empty_text() => Assert.AreEqual("", MenuDetailText.Specs(new List<(string, string)>()));
    [Test] public void Null_specs_give_empty_text() => Assert.AreEqual("", MenuDetailText.Specs(null));
}
