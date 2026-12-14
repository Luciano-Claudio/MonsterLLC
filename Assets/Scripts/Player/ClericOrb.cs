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
        speedMultiplier = Mathf.Max(0.1f, speedMul);
        seekTimer = 0f;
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
        if (looseHome == null && flight == null) return; // orbe do grupo: o ClericOrbs chama Tick
        if (GameplayGate.IsActive) TickLoose(Time.deltaTime);
    }

    internal void TickLoose(float dt)
    {
        if (looseHome == null) { Arrive(); return; } // clone sumiu: o orbe some junto
        if (Tick(dt, looseHome.position)) Arrive();
    }

    // Um passo do orbe. `home` = onde ele mora (lugar na órbita ou o clone). true = acabou de voltar.
    internal bool Tick(float dt, Vector2 home)
    {
        Vector2 pos = transform.position;
        switch (Current)
        {
            case State.Orbit:
                transform.position = home;
                return false;

            case State.Seek:
                seekTimer += dt;
                if (target == null || target.IsDead || seekTimer >= ClericRules.OrbSeekTimeout) { Current = State.Return; return false; }
                Vector2 to = (Vector2)target.transform.position - pos;
                float reach = ClericRules.OrbCatchRadius + TargetRadius(target);
                float step = ClericRules.OrbSeekSpeed * speedMultiplier * dt;
                if (to.magnitude <= reach + step)
                {
                    transform.position = pos + to.normalized * Mathf.Max(0f, to.magnitude - reach);
                    Hit(target);
                    Current = State.Return;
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

    private void Arrive()
    {
        var group = flight;
        flight = null;
        looseHome = null;
        if (Application.isPlaying) Destroy(gameObject); else DestroyImmediate(gameObject);
        group?.OrbBack();
    }

    private static float TargetRadius(EnemyController enemy)
    {
        var col = enemy.GetComponent<Collider2D>();
        return col != null ? Mathf.Min(col.bounds.extents.x, col.bounds.extents.y) : 0f;
    }
}
