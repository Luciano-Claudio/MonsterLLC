using NUnit.Framework;

// 2026-12-08 — Mordida Ardente (golpe do pet aplica Fogo/Sangramento por 3 s, 20%/nível do dano do golpe por segundo)
// e Vínculo Vital (a cada 10 golpes de pet, somando TODOS os pets, cura = nível da carta, igual ao Crimson Pact).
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
        float c = 0f;
        Assert.AreEqual(0, PetHitRules.VitalBondHeal(0, ref c, 50));
        Assert.AreEqual(0f, c, "sem carta não conta golpe");
    }

    [Test]
    public void Cura_a_cada_10_golpes_vale_o_nivel()
    {
        float c = 0f;
        Assert.AreEqual(0, PetHitRules.VitalBondHeal(3, ref c, 9));
        Assert.AreEqual(3, PetHitRules.VitalBondHeal(3, ref c, 1), "10º golpe cura o nível (3)");
        Assert.AreEqual(0f, c, 1e-4f);
        Assert.AreEqual(10, PetHitRules.VitalBondHeal(5, ref c, 20), "20 golpes de uma vez = 2 curas");
    }

    [Test]
    public void Varios_pets_somam_no_mesmo_contador()
    {
        float c = 0f;
        PetHitRules.VitalBondHeal(1, ref c, 5); // Fênix 1
        Assert.AreEqual(1, PetHitRules.VitalBondHeal(1, ref c, 5), "Fênix 2 completa os 10");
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
    // 2026-12-09 (usuário): o dano do pet é metade do dano do herói — acompanha a run em vez de ficar em 2 fixo.
    [Test]
    public void Pet_hits_for_half_the_hero_damage()
    {
        Assert.AreEqual(50f, PetHitRules.HitDamage(heroDamage: 100f, multiplier: 1f, temporaryBonus: 1f), 0.001f);
    }

    [Test]
    public void Pet_cards_and_bonus_multiply_on_top_of_half()
    {
        // Primal Bond +50% e Fúria Compartilhada x1,5 em cima dos 50%.
        Assert.AreEqual(112.5f, PetHitRules.HitDamage(100f, 1.5f, 1.5f), 0.001f);
        // Segunda Fênix (multiplicador 0,5): um quarto do herói.
        Assert.AreEqual(25f, PetHitRules.HitDamage(100f, 0.5f, 1f), 0.001f);
    }
}
