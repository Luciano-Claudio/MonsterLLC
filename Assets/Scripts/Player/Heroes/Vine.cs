using System.Collections.Generic;
using UnityEngine;

// lifetime/hitRadius NÃO são serializados aqui de propósito — são valores de upgrade,
// decididos pelo Druid (controlador) e recebidos em Launch(). Upgrades futuros só editam o
// Druid.cs, nunca este prefab.
public class Vine : MonoBehaviour
{
    // Gizmo de debug (só para testes) — mesmo padrão do showAttackRadiusGizmo do
    // EnemyController: booleano serializado pra ligar/desligar, e um Y pra mover o centro do
    // círculo pra cima sem depender do pivot exato do sprite.
    [SerializeField] private bool showHitRadiusGizmo = false;
    [SerializeField] private float hitRadiusGizmoOffsetY = 0f;

    private float damage;
    private float poisonDps; // rework 2026-12-14: veneno forte (dano do Druid/s), não mais % do golpe
    private float lifetime;
    private float hitRadius;
    private LayerMask enemyLayerMask;
    private HashSet<EnemyController> hitThisActivation;

    private Vector3 HitCenter => transform.position + Vector3.up * hitRadiusGizmoOffsetY;

    // Chamado pelo Druid (AnimationVineSummonEvent) logo depois do Instantiate — configura o
    // que essa vinha específica vai causar quando acertar, já que ela não tem acesso direto
    // ao stats do Druid. sharedHitSet é a MESMA referência em todas as vinhas nascidas na
    // mesma ativação — garante que um monstro não tome dano de 2 vinhas diferentes mesmo se
    // os raios delas se sobrepuserem (monstros agrupados), sem depender de timing/cooldown.
    private CloneSource cloneSource; // nulo = herói (clone: reflexo do herói)

    public void Launch(float damageAmount, LayerMask targetLayerMask, HashSet<EnemyController> sharedHitSet, float vineLifetime, float vineHitRadius, float poisonPerSecond)
    {
        cloneSource = CloneSource.Current; // Clone: acerto deste lançamento é de quem lançou
        damage = damageAmount;
        poisonDps = poisonPerSecond;
        enemyLayerMask = targetLayerMask;
        hitThisActivation = sharedHitSet;
        lifetime = vineLifetime;
        hitRadius = vineHitRadius;
        LodestoneMagnets.Add(transform); // Magnetita
    }

    private void Start()
    {
        FireLight.Attach(transform, 1.5f, 0.12f, Druid.NatureLight).On = true; // polimento: luz verde fraca
        Destroy(gameObject, lifetime);
    }

    // Animation Event, no frame exato em que a vinha aperta o alvo (GDD Seção 17.4/13,
    // Summoned Target Hit) — busca própria na hora, não um alvo fixo guardado: cobre o caso
    // de "acertar mais de 1 monstro se estiverem muito próximos" que a GDD descreve.
    public void AnimationVineHitEvent()
    {
        // Sem checagem de "já morreu" aqui de propósito — EnemyController.TakeDamage() já se
        // protege sozinho (if (isDead) return;), então chamar num alvo morto é inofensivo.
        var hits = Physics2D.OverlapCircleAll(HitCenter, hitRadius, enemyLayerMask);
        foreach (var hit in hits)
        {
            var enemy = hit.GetComponent<EnemyController>();
            if (enemy == null) continue;

            // Uma vinha pode acertar vários monstros próximos (GDD) — o que não pode é um
            // monstro ser acertado por 2 vinhas DIFERENTES na mesma ativação (ver Launch()).
            if (hitThisActivation != null && !hitThisActivation.Add(enemy)) continue;

            HeroDamage.Direct(enemy, damage, CardAbility.Primary, from: cloneSource); // ativação do Druid: cartas, crítico, hit stop
            // 2026-12-10 (usuário): a vinha envenena (tag Dot na Floresta) — cartas de DOT valem pra ele.
            if (!enemy.IsDead && poisonDps > 0f)
            {
                var status = enemy.GetComponent<StatusEffectController>();
                if (status != null) status.ApplyStatusEffect(StatusEffectType.Poison, DruidRules.PoisonSeconds, poisonDps);
            }
        }
    }

    // Animation Event, no último quadro do clipe — a vinha some no instante certo (fonte de
    // verdade é a animação, mesmo critério de attack/die em herói e monstro), não só quando o
    // timer de segurança do Start() estourar.
    public void AnimationVineEndEvent()
    {
        Destroy(gameObject);
    }

    private void OnDrawGizmosSelected()
    {
        if (!showHitRadiusGizmo) return;
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(HitCenter, hitRadius);
    }
}
