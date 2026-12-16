using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

// 2026-12-08 — feedback da alpha: pet "some", "se perde", "não foca, anda mais do que ataca".
// Alvo: boss/mini boss > menos vida perto do pet (3) > mais perto; fora da tela volta, longe demais reaparece.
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
    public void Velocidade_nunca_abaixo_do_heroi_e_volta_mais_rapido()
    {
        Assert.AreEqual(5f, PetTargetRules.Speed(3.5f, 5f, PetLeash.Free), 1e-4f);
        Assert.AreEqual(3.5f, PetTargetRules.Speed(3.5f, 2f, PetLeash.Free), 1e-4f);
        Assert.AreEqual(7.5f, PetTargetRules.Speed(3.5f, 5f, PetLeash.Return), 1e-4f);
    }

    // 2026-12-09 — usuário: com 2+ pets (Matilha) eles faziam tudo igual e ficavam um dentro do outro.
    [Test]
    public void Prefere_alvo_que_outro_pet_nao_pegou()
    {
        var c = new List<PetTargetCandidate> { C(1, 0), C(2, 0) };
        var claimed = c[0]; claimed.claimed = true; c[0] = claimed;
        Assert.AreEqual(1, PetTargetRules.Pick(c, Pet, Owner, 6f, -1));
    }

    [Test]
    public void Todos_pegos_vai_no_mais_perto_mesmo_assim()
    {
        var c = new List<PetTargetCandidate> { C(1, 0), C(2, 0) };
        for (int i = 0; i < c.Count; i++) { var x = c[i]; x.claimed = true; c[i] = x; }
        Assert.AreEqual(0, PetTargetRules.Pick(c, Pet, Owner, 6f, -1));
    }

    [Test]
    public void Boss_pego_por_outro_pet_ainda_ganha()
    {
        var c = new List<PetTargetCandidate> { C(1, 0), C(3, 0, 999f, boss: true) };
        var b = c[1]; b.claimed = true; c[1] = b;
        Assert.AreEqual(1, PetTargetRules.Pick(c, Pet, Owner, 6f, -1));
    }

    [Test]
    public void Separacao_empurra_pra_longe_do_pet_perto()
    {
        var push = PetTargetRules.Separation(new Vector2(0.5f, 0f), new List<Vector2> { Vector2.zero }, 0);
        Assert.Greater(push.x, 0f);
        Assert.AreEqual(0f, push.y, 1e-4f);
    }

    [Test]
    public void Separacao_zero_quando_longe()
    {
        var push = PetTargetRules.Separation(new Vector2(PetTargetRules.SeparationRadius + 0.1f, 0f), new List<Vector2> { Vector2.zero }, 0);
        Assert.AreEqual(Vector2.zero, push);
    }

    [Test]
    public void Separacao_no_mesmo_ponto_manda_cada_um_pra_um_lado()
    {
        var others = new List<Vector2> { Vector2.zero };
        var a = PetTargetRules.Separation(Vector2.zero, others, 0);
        var b = PetTargetRules.Separation(Vector2.zero, others, 1);
        Assert.Greater(a.magnitude, 0f);
        Assert.Less(Vector2.Dot(a, b), 0f, "direções opostas");
    }

    // 2026-12-12 (usuário: "pets esperam os monstros chegarem perto", "vão todos juntos nos mesmos"): caçam na tela inteira.
    [Test]
    public void Screen_leash_free_on_screen_returns_off_screen_teleports_far()
    {
        AutoPlayRules.SetView(20f, 11.25f);
        Assert.AreEqual(PetLeash.Free, PetTargetRules.ScreenLeash(new Vector2(18f, 10f), 21f));
        Assert.AreEqual(PetLeash.Return, PetTargetRules.ScreenLeash(new Vector2(22f, 0f), 22f));
        Assert.AreEqual(PetLeash.Teleport, PetTargetRules.ScreenLeash(new Vector2(40f, 0f), 40f));
    }

    [Test]
    public void Pick_on_screen_ignores_owner_radius()
    {
        var c = new List<PetTargetCandidate> { C(15f, 0f) };
        Assert.AreEqual(0, PetTargetRules.Pick(c, Pet, Owner, PetTargetRules.ScreenChase, -1));
    }

    [Test]
    public void Farther_pet_yields_the_target_to_the_closer_one()
    {
        Assert.IsTrue(PetTargetRules.YieldsTo(myDistSq: 9f, otherDistSq: 4f, myId: 1, otherId: 2));
        Assert.IsFalse(PetTargetRules.YieldsTo(myDistSq: 4f, otherDistSq: 9f, myId: 1, otherId: 2));
        Assert.IsTrue(PetTargetRules.YieldsTo(4f, 4f, 2, 1)); // empate: o de id menor fica
        Assert.IsFalse(PetTargetRules.YieldsTo(4f, 4f, 1, 2));
    }

    // Rework do Ranger (2026-12-14): a flecha do Beastmaster marca; o pet vai no marcado antes de tudo.
    [Test]
    public void Marcado_no_raio_ganha_ate_do_boss()
    {
        var marked = C(5, 0); marked.marked = true;
        var c = new List<PetTargetCandidate> { C(1, 0, boss: true), marked };
        Assert.AreEqual(1, PetTargetRules.Pick(c, Pet, Owner, 6f, -1));
    }

    [Test]
    public void Marcado_fora_do_raio_nao_conta()
    {
        var marked = C(9, 0); marked.marked = true;
        var c = new List<PetTargetCandidate> { C(1, 0, boss: true), marked };
        Assert.AreEqual(0, PetTargetRules.Pick(c, Pet, Owner, 6f, -1));
    }

    // 2026-12-15 (usuário): o clone caça sozinho, indo onde os monstros estão juntos, em vez de seguir o herói.
    [Test]
    public void Clone_vai_na_horda_longe_em_vez_do_monstro_sozinho_perto()
    {
        var c = new List<PetTargetCandidate> { C(3, 0) };
        for (int i = 0; i < 12; i++) c.Add(C(-12 - i * 0.1f, 0));
        Assert.Greater(PetTargetRules.PickCrowd(c, Pet, -1), 0);
    }

    [Test]
    public void Clone_prefere_o_perto_quando_os_grupos_sao_iguais()
    {
        var c = new List<PetTargetCandidate> { C(10, 0), C(2, 0) };
        Assert.AreEqual(1, PetTargetRules.PickCrowd(c, Pet, -1));
    }

    [Test]
    public void Clone_mantem_o_alvo_vivo_mas_troca_por_chefe()
    {
        var c = new List<PetTargetCandidate> { C(10, 0), C(2, 0) };
        Assert.AreEqual(0, PetTargetRules.PickCrowd(c, Pet, 0));
        c.Add(C(15, 0, boss: true));
        Assert.AreEqual(2, PetTargetRules.PickCrowd(c, Pet, 0));
    }

    [Test]
    public void Clone_ignora_mortos_e_sem_ninguem_fica_sem_alvo()
    {
        var dead = C(1, 0); dead.alive = false;
        Assert.AreEqual(-1, PetTargetRules.PickCrowd(new List<PetTargetCandidate> { dead }, Pet, 0));
        Assert.AreEqual(-1, PetTargetRules.PickCrowd(new List<PetTargetCandidate>(), Pet, -1));
    }

    [Test]
    public void Clone_de_longe_chega_perto_e_o_de_perto_para_dentro_do_alcance()
    {
        Assert.AreEqual(PetTargetRules.CloneEngageDistance, PetTargetRules.EngageDistance(20f));
        Assert.Less(PetTargetRules.EngageDistance(3f), 3f);
        Assert.Greater(PetTargetRules.EngageDistance(3f), 0f);
    }

    // Trocava Idle/Move quase todo quadro na borda da distância: o Move nunca passava do 1º quadro.
    [Test]
    public void Parado_so_vira_idle_depois_de_um_instante()
    {
        Assert.IsTrue(PetTargetRules.ShowsMoving(0f));
        Assert.IsTrue(PetTargetRules.ShowsMoving(PetTargetRules.IdleDelay * 0.5f));
        Assert.IsFalse(PetTargetRules.ShowsMoving(PetTargetRules.IdleDelay + 0.01f));
    }
}
