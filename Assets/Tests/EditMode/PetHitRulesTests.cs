using NUnit.Framework;

// 2026-12-08 — Mordida Ardente (golpe do pet aplica Fogo/Sangramento por 3 s, 20%/nível do dano do golpe por segundo)
// e Vínculo Vital (herói cura 2%/nível do dano do pet).
public class PetHitRulesTests
{
    [Test]
    public void Mordida_nivel_1_e_5()
    {
        Assert.AreEqual(2f, PetHitRules.BiteDps(10f, 0.2f), 1e-4f);
        Assert.AreEqual(10f, PetHitRules.BiteDps(10f, 1f), 1e-4f);
        Assert.AreEqual(3f, PetHitRules.BiteDuration);
    }

    [Test]
    public void Sem_carta_sem_mordida_nem_cura()
    {
        Assert.AreEqual(0f, PetHitRules.BiteDps(10f, 0f));
        Assert.AreEqual(0f, PetHitRules.Heal(100f, 0f));
    }

    [Test]
    public void Cura_nivel_1_e_5()
    {
        Assert.AreEqual(2f, PetHitRules.Heal(100f, 0.02f), 1e-4f);
        Assert.AreEqual(10f, PetHitRules.Heal(100f, 0.1f), 1e-4f);
    }

    // Fúria Compartilhada (×1,5 por 5 s) e Fênix Vingativa usam o mesmo bônus temporário: antes o mais novo apagava o
    // outro. Agora fica o MAIOR multiplicador e a MAIOR duração restante.
    [Test]
    public void Bonus_maior_vence_e_duracao_maior_fica()
    {
        var (m, left) = PetHitRules.MergeBonus(1.3f, 8f, 1.5f, 5f);
        Assert.AreEqual(1.5f, m, 1e-4f);
        Assert.AreEqual(8f, left, 1e-4f);
        (m, left) = PetHitRules.MergeBonus(1f, 0f, 1.5f, 5f);
        Assert.AreEqual(1.5f, m, 1e-4f);
        Assert.AreEqual(5f, left, 1e-4f);
    }

    [Test]
    public void Bonus_vencido_nao_conta()
    {
        var (m, left) = PetHitRules.MergeBonus(2f, 0f, 1.5f, 5f);
        Assert.AreEqual(1.5f, m, 1e-4f, "o de 2x já acabou");
        Assert.AreEqual(5f, left, 1e-4f);
    }

    [Test]
    public void Mordida_nao_troca_dot_mais_forte_do_heroi()
    {
        Assert.IsFalse(PetHitRules.ShouldApplyBite(strongestActiveDps: 10f, biteDps: 0.4f), "Fogo do Mage (10/s) não vira 0,4/s");
        Assert.IsTrue(PetHitRules.ShouldApplyBite(0f, 0.4f), "sem DoT ativo, aplica");
        Assert.IsTrue(PetHitRules.ShouldApplyBite(0.4f, 0.4f), "mesma força renova a duração");
    }
}
