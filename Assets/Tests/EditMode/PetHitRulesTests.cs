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
    public void Sem_carta_sem_mordida() => Assert.AreEqual(0f, PetHitRules.BiteDps(10f, 0f));

    // Balanceamento ×10 (spec 9): Vital Bond virou "golpe de pet ativa a regeneração por 3 s" (HealRules.Window).
    [Test]
    public void Golpe_de_pet_ativa_a_janela_so_com_carta()
    {
        Assert.IsFalse(PetHitRules.TriggersVitalBond(0, 5));
        Assert.IsFalse(PetHitRules.TriggersVitalBond(3, 0));
        Assert.IsTrue(PetHitRules.TriggersVitalBond(3, 1));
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
    // 2026-12-12 (usuário, ativação do Blood Mage): pets estavam fracos — todo pet fixo bate 100% do dano do herói.
    [Test]
    public void Pet_hits_for_the_full_hero_damage()
    {
        Assert.AreEqual(100f, PetHitRules.HitDamage(heroDamage: 100f, multiplier: 1f, temporaryBonus: 1f), 0.001f);
    }

    [Test]
    public void Pet_cards_and_bonus_multiply_on_top()
    {
        // Primal Bond +50% e Fúria Compartilhada x1,5 em cima dos 100%.
        Assert.AreEqual(225f, PetHitRules.HitDamage(100f, 1.5f, 1.5f), 0.001f);
    }

    [Test]
    public void Pet_share_full_clone_and_weapon_unchanged()
    {
        Assert.AreEqual(100f, PetHitRules.HitDamage(100f, 1f, 1f), 0.001f);
        Assert.AreEqual(100f, PetHitRules.HitDamage(100f, CompanionRules.CloneShare, 1f, 1f), 0.001f);
        Assert.AreEqual(60f, PetHitRules.HitDamage(100f, CompanionRules.WeaponShare, 1f, 1f), 0.001f); // Lâminas Despertas (2026-12-12): 60%
    }
}
