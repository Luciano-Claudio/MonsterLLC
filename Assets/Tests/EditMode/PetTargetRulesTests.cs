using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

// 2026-12-08 — feedback da alpha: pet "some", "se perde", "não foca, anda mais do que ataca".
// Alvo: boss/mini boss > menos vida perto do pet (3) > mais perto; coleira 7 (volta) / 14 (reaparece).
public class PetTargetRulesTests
{
    private static PetTargetCandidate C(float x, float y, float health = 10f, bool boss = false, bool alive = true) =>
        new PetTargetCandidate { position = new Vector2(x, y), health = health, isBossOrMini = boss, alive = alive };

    private static readonly Vector2 Pet = Vector2.zero, Owner = Vector2.zero;

    [Test]
    public void Boss_no_raio_ganha_de_tudo()
    {
        var c = new List<PetTargetCandidate> { C(1, 0, 1f), C(5, 0, 999f, boss: true) };
        Assert.AreEqual(1, PetTargetRules.Pick(c, Pet, Owner, 6f, -1));
    }

    [Test]
    public void Menos_vida_perto_do_pet_ganha_do_mais_perto()
    {
        var c = new List<PetTargetCandidate> { C(1, 0, 50f), C(2.5f, 0, 5f), C(4, 0, 1f) }; // o de 1 de vida está a 4 (> 3)
        Assert.AreEqual(1, PetTargetRules.Pick(c, Pet, Owner, 6f, -1));
    }

    [Test]
    public void Sem_ninguem_perto_do_pet_vai_no_mais_perto()
    {
        var c = new List<PetTargetCandidate> { C(5, 0, 1f), C(4, 0, 50f) };
        Assert.AreEqual(1, PetTargetRules.Pick(c, Pet, Owner, 6f, -1));
    }

    [Test]
    public void Fora_do_raio_do_dono_ou_morto_nao_conta()
    {
        var c = new List<PetTargetCandidate> { C(1, 0, alive: false), C(9, 0, boss: true), C(2, 0) };
        Assert.AreEqual(2, PetTargetRules.Pick(c, Pet, Owner, 6f, -1));
    }

    [Test]
    public void Alvo_atual_valido_fica_ate_aparecer_boss()
    {
        var c = new List<PetTargetCandidate> { C(2, 0, 50f), C(1, 0, 1f) };
        Assert.AreEqual(0, PetTargetRules.Pick(c, Pet, Owner, 6f, 0), "comum com menos vida não rouba o alvo");
        c.Add(C(5, 0, 999f, boss: true));
        Assert.AreEqual(2, PetTargetRules.Pick(c, Pet, Owner, 6f, 0), "boss rouba");
    }

    [Test]
    public void Alvo_atual_morto_troca()
    {
        var c = new List<PetTargetCandidate> { C(1, 0, alive: false), C(2, 0) };
        Assert.AreEqual(1, PetTargetRules.Pick(c, Pet, Owner, 6f, 0));
    }

    [Test]
    public void Lista_vazia_devolve_menos_um()
    {
        Assert.AreEqual(-1, PetTargetRules.Pick(new List<PetTargetCandidate>(), Pet, Owner, 6f, -1));
        Assert.AreEqual(-1, PetTargetRules.Pick(new List<PetTargetCandidate>(), Pet, Owner, 6f, 3), "índice atual inválido não estoura");
    }

    [Test]
    public void Coleira_7_volta_14_teleporta()
    {
        Assert.AreEqual(PetLeash.Free, PetTargetRules.Leash(7f));
        Assert.AreEqual(PetLeash.Return, PetTargetRules.Leash(7.1f));
        Assert.AreEqual(PetLeash.Return, PetTargetRules.Leash(14f));
        Assert.AreEqual(PetLeash.Teleport, PetTargetRules.Leash(14.1f));
    }

    [Test]
    public void Velocidade_nunca_abaixo_do_heroi_e_volta_mais_rapido()
    {
        Assert.AreEqual(5f, PetTargetRules.Speed(3.5f, 5f, PetLeash.Free), 1e-4f);
        Assert.AreEqual(3.5f, PetTargetRules.Speed(3.5f, 2f, PetLeash.Free), 1e-4f);
        Assert.AreEqual(7.5f, PetTargetRules.Speed(3.5f, 5f, PetLeash.Return), 1e-4f);
    }
}
