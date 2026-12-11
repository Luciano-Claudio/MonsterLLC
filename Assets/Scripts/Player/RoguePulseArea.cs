using System.Collections.Generic;
using UnityEngine;

// Área de dano do primário redesenhado do Rogue (Self Area Pulse, GDD Seção 17.5) — filho FIXO
// do Rogue (nunca instanciado, sempre presente no prefab, mesma posição dele, sem offset),
// mesmo critério do "sempre presente no prefab" das espadas orbitais do Paladin
// (PaladinOrbitingBlade/Blades). Rogue.cs decide TUDO sobre balanceamento e repassa em
// Activate() — este componente só guarda o próprio Collider2D/Animator e a mecânica de tick.
//
// Ativa aqui (Activate()) quando o clipe "attack_start" do Rogue termina — fica tocando
// "Cycle" em loop (igual à Ultimate do Paladin) enquanto durar, aplicando dano por segundo a
// quem estiver dentro do próprio CircleCollider2D (trigger). Mesmo critério do rastro
// "Grounded" da bola de fogo do Mage: enemiesInRange (HashSet, mantido via Enter/Exit).
//
// D9.1 (2026-11-20, decisão do usuário) — tick POR MONSTRO (PerTargetTickTracker, mesma regra
// do fogo do Mage), não mais um timer único da área: o monstro leva dano NA HORA em que entra
// pela 1ª vez e de novo a cada tickInterval enquanto continuar dentro. Antes, quem entrava
// entre 2 ticks esperava o próximo ("entrou e não levou dano"). Sair e entrar de novo não zera
// o timer do monstro (o registro sobrevive entre pulsos seguidos).
public class RoguePulseArea : MonoBehaviour
{
    [SerializeField] private Animator animator;
    [SerializeField] private Collider2D triggerCollider;

    private float damagePerTick;
    private CardAbility ability = CardAbility.Primary; // Bloodletter: primário; Bombardier: Ultimate
    private bool poison; // Bloodletter: cada tick envenena (RogueRules.PoisonDps)
    private float poisonDamage;
    public CloneSource Source; // nulo = herói; cópia presa no clone = o clone (acerto/abate dele)
    private readonly PerTargetTickTracker tickTracker = new PerTargetTickTracker(1f);
    private float nextPruneTime;
    private const float PruneInterval = 1f;
    private readonly HashSet<EnemyController> enemiesInRange = new();
    private readonly List<EnemyController> tickTargets = new();
    // 128 (não 16) — monstro tem 2 Collider2D, 16 saturava com só 8 monstros aglomerados
    // perto do player, deixando o resto fora do hit sem erro nenhum (bug real, 2026-10-26).
    private static readonly Collider2D[] OverlapBuffer = new Collider2D[128];

    // poisonHitDamage: dano de referência do veneno do Bloodletter (o tick antigo, 1/s) — o veneno não mudou com
    // os ticks mais rápidos (2026-12-11).
    public void Activate(float damagePerSecond, float tickInterval, CardAbility pulseAbility, bool applyPoison, float poisonHitDamage)
    {
        damagePerTick = damagePerSecond * tickInterval;
        poisonDamage = poisonHitDamage;
        ability = pulseAbility;
        poison = applyPoison;
        tickTracker.SetInterval(tickInterval);
        enemiesInRange.Clear();

        gameObject.SetActive(true);
        if (triggerCollider != null) triggerCollider.enabled = true;
        Sfx.Play(SoundId.RoguePulse); // sistema de som (provisório)
        if (animator != null) animator.Play("Cycle");

        // Pega de graça quem já está em cima no instante exato da ativação — ligar o collider
        // não reemite OnTriggerEnter2D pra quem já estava sobreposto (mesmo fix já aplicado no
        // AnimationExplosionEndEvent do MageFireball).
        if (triggerCollider != null)
        {
            int count = triggerCollider.Overlap(ContactFilter2D.noFilter, OverlapBuffer);
            for (int i = 0; i < count; i++)
            {
                if (!OverlapBuffer[i].CompareTag("Enemy")) continue;
                var enemy = OverlapBuffer[i].GetComponent<EnemyController>();
                if (enemy != null) enemiesInRange.Add(enemy);
            }
        }
    }

    // Chamado pelo Rogue quando pulseDuration esgota — sem animação de desligar de propósito
    // (pedido do usuário: só 1 clipe, "Cycle"), some na hora.
    public void Deactivate()
    {
        if (triggerCollider != null) triggerCollider.enabled = false;
        gameObject.SetActive(false);
    }

    private void Update()
    {
        if (!GameplayGate.IsActive) return;

        enemiesInRange.RemoveWhere(e => e == null); // limpa quem morreu
        float now = Time.time;

        // Cópia pro foreach — TakeDamage() pode matar o monstro, o que desliga o Collider2D dele
        // e dispara OnTriggerExit2D NESTA MESMA RoguePulseArea de volta, que faz
        // enemiesInRange.Remove() enquanto o foreach original ainda estava rodando nele
        // (InvalidOperationException: "Collection was modified" — bug real, 2026-10-31, mesmo
        // já corrigido no rastro "Grounded" do MageFireball).
        tickTargets.Clear();
        tickTargets.AddRange(enemiesInRange);
        foreach (var enemy in tickTargets)
        {
            if (enemy == null || enemy.IsDead) continue;
            if (!tickTracker.TryHit(enemy.GetInstanceID(), now)) continue;
            // Área pulsante, sem Game Feel (juice false) — mesmo critério do rastro do MageFireball.
            HeroDamage.Direct(enemy, damagePerTick, ability, juice: false, from: Source);
            if (poison) Rogue.ApplyBloodletterPoison(enemy, poisonDamage);
        }

        if (now >= nextPruneTime)
        {
            nextPruneTime = now + PruneInterval;
            tickTracker.Prune(now);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Enemy")) return;
        var enemy = other.GetComponent<EnemyController>();
        if (enemy != null) enemiesInRange.Add(enemy);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Enemy")) return;
        var enemy = other.GetComponent<EnemyController>();
        if (enemy != null) enemiesInRange.Remove(enemy);
    }
}
