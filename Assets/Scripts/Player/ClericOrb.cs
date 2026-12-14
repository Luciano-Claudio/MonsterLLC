using UnityEngine;

// Rework do Cleric (2026-12-14, docs/superpowers/specs/2026-12-14-cleric-rework-especializacoes-design.md):
// 1 orbe da Benediction. Orbit = parado no seu lugar da órbita (o grupo ClericOrbs move e faz o dano de contato);
// Seek = persegue o alvo do ataque e acerta 1 vez; Return = volta para o seu lugar (ou para o clone, se for solto).
public class ClericOrb : MonoBehaviour
{
    public enum State { Orbit, Seek, Return }
    public State Current { get; private set; } = State.Orbit;

    private EnemyController target;
    private float damage, speedMultiplier, seekTimer;
    private CloneSource cloneSource;
    private string statSource;

    // Orbe solto (clone): volta para `looseHome` e some na chegada; `flight` conta os que faltam voltar.
    private Transform looseHome;
    private ClericOrbs.LooseFlight flight;

    // Teste de Editor: troca o acerto real (HeroDamage) por um contador.
    internal static System.Action<EnemyController, float> HitOverride;

    // Itens de projétil (2026-12-14, pedido do usuário): Gravity Core = orbe maior; Windpiercer = mais rápido;
    // Ricochet Fate = quica em mais 1 monstro antes de voltar; Shattered Prism = chance de soltar 2 mini-orbes no
    // acerto (somem depois de acertar); Magnetita = puxa os monstros enquanto persegue.
    private const float ShardScale = 0.6f;   // 🔢 tamanho do mini-orbe
    private const float ShardRangeFactor = 2f; // 🔢 mini-orbe procura alvo até 2× o alcance do ricochete
    private bool shard, ricocheted;
    private float scale0 = -1f;
    private static readonly System.Collections.Generic.List<EnemyController> nearby = new System.Collections.Generic.List<EnemyController>();

    public float HitRadius
    {
        get
        {
            var col = GetComponent<CircleCollider2D>();
            return col != null ? col.radius * Mathf.Abs(transform.lossyScale.x) : 0.4f;
        }
    }

    public void Seek(EnemyController enemy, float hitDamage, float speedMul)
    {
        target = enemy;
        damage = hitDamage;
        speedMultiplier = Mathf.Max(0.1f, speedMul) * ProjectileCards.SpeedFactor; // Windpiercer
        seekTimer = 0f;
        ricocheted = false;
        LodestoneMagnets.Add(transform); // Magnetita: ímã só enquanto persegue
        cloneSource = CloneSource.Current;
        statSource = StatSource.Current ?? (cloneSource != null ? StatSource.Clone : StatSource.Skill(0));
        Current = State.Seek;
    }

    public void SendHome() { if (Current == State.Seek) Current = State.Return; }

    internal void MakeLoose(Transform home, ClericOrbs.LooseFlight group)
    {
        looseHome = home;
        flight = group;
    }

    private void Update()
    {
        if (!GameplayGate.IsActive) return;
        if (shard) { Tick(Time.deltaTime, transform.position); return; } // mini-orbe: se vira sozinho
        if (looseHome == null && flight == null) return; // orbe do grupo: o ClericOrbs chama Tick
        TickLoose(Time.deltaTime);
    }

    // Gravity Core: escala = a do prefab × tamanho das cartas (mini-orbe menor). O raio de acerto acompanha.
    private void ApplySize()
    {
        if (scale0 < 0f) scale0 = Mathf.Abs(transform.localScale.x);
        float s = scale0 * ProjectileCards.SizeFactor * (shard ? ShardScale : 1f);
        transform.localScale = new Vector3(s, s, 1f);
    }

    private void GoHome()
    {
        LodestoneMagnets.Remove(transform);
        if (shard) { Kill(gameObject); return; }
        Current = State.Return;
    }

    internal void TickLoose(float dt)
    {
        if (looseHome == null) { Arrive(); return; } // clone sumiu: o orbe some junto
        if (Tick(dt, looseHome.position)) Arrive();
    }

    // Um passo do orbe. `home` = onde ele mora (lugar na órbita ou o clone). true = acabou de voltar.
    internal bool Tick(float dt, Vector2 home)
    {
        ApplySize();
        Vector2 pos = transform.position;
        switch (Current)
        {
            case State.Orbit:
                transform.position = home;
                return false;

            case State.Seek:
                seekTimer += dt;
                if (target == null || target.IsDead || seekTimer >= ClericRules.OrbSeekTimeout) { GoHome(); return false; }
                Vector2 to = (Vector2)target.transform.position - pos;
                float reach = ClericRules.OrbCatchRadius + TargetRadius(target);
                float step = ClericRules.OrbSeekSpeed * speedMultiplier * dt;
                if (to.magnitude <= reach + step)
                {
                    transform.position = pos + to.normalized * Mathf.Max(0f, to.magnitude - reach);
                    var hit = target;
                    Hit(hit);
                    if (!shard) Split(hit);
                    if (!shard && !ricocheted && ProjectileCards.Ricochet)
                    {
                        var next = ProjectileCards.RicochetTarget(transform.position, hit);
                        if (next != null)
                        {
                            ricocheted = true;
                            target = next;
                            damage *= RunSettings.Current.ricochetDamagePercent;
                            seekTimer = 0f;
                            return false;
                        }
                    }
                    GoHome();
                    return false;
                }
                transform.position = pos + to.normalized * step;
                return false;

            default: // Return
                Vector2 back = home - pos;
                float stepBack = ClericRules.OrbReturnSpeed * dt;
                if (back.magnitude <= stepBack)
                {
                    transform.position = home;
                    Current = State.Orbit;
                    return true;
                }
                transform.position = pos + back.normalized * stepBack;
                return false;
        }
    }

    private void Hit(EnemyController enemy)
    {
        if (HitOverride != null) { HitOverride(enemy, damage); return; }
        using (StatSource.Push(statSource))
            HeroDamage.Direct(enemy, damage, CardAbility.Primary, from: cloneSource);
    }

    // Shattered Prism: chance de soltar 2 mini-orbes nos 2 monstros mais perto (fora o atingido).
    private void Split(EnemyController hit)
    {
        float chance = ProjectileCards.SplitChance;
        if (chance <= 0f || Random.value >= chance) return;
        var t = RunSettings.Current;
        CardEffectsUtil.Nearby(transform.position, t.ricochetRange * ShardRangeFactor, hit, nearby);
        for (int i = 0; i < nearby.Count && i < 2; i++)
        {
            var obj = Instantiate(gameObject, transform.position, Quaternion.identity, transform.parent);
            var mini = obj.GetComponent<ClericOrb>();
            mini.shard = true;
            mini.scale0 = scale0;
            mini.looseHome = null;
            mini.flight = null;
            mini.target = nearby[i];
            mini.damage = damage * t.shardDamagePercent;
            mini.speedMultiplier = speedMultiplier;
            mini.seekTimer = 0f;
            mini.cloneSource = cloneSource;
            mini.statSource = statSource;
            mini.Current = State.Seek;
        }
    }

    private void Arrive()
    {
        var group = flight;
        flight = null;
        looseHome = null;
        LodestoneMagnets.Remove(transform);
        Kill(gameObject);
        group?.OrbBack();
    }

    private static void Kill(GameObject obj)
    {
        if (Application.isPlaying) Destroy(obj); else DestroyImmediate(obj);
    }

    private static float TargetRadius(EnemyController enemy)
    {
        var col = enemy.GetComponent<Collider2D>();
        return col != null ? Mathf.Min(col.bounds.extents.x, col.bounds.extents.y) : 0f;
    }
}
