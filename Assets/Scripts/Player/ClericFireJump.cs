using System.Collections.Generic;
using UnityEngine;

// Rework do Cleric (2026-12-14, docs/superpowers/specs/2026-12-14-cleric-rework-especializacoes-design.md):
// Julgamento — o fogo que o raio acende no monstro PULA de monstro em monstro (o mais perto sem marca, raio 4, 1 pulo
// por segundo, até N pulos). Cada monstro em que ele pousa queima (Fogo de hoje, ClericProjectile.ApplyFire) e fica
// com a marca da Penitência (EnemyMarkDisplay, EnemyMark.Penance). Visual: o sprite do fogo do Cleric, deformado por
// código — pulsa enquanto queima no alvo e se estica na direção do pulo durante a viagem.
public class ClericFireJump : MonoBehaviour
{
    public static readonly List<ClericFireJump> Active = new List<ClericFireJump>();

    public static void ClearAll()
    {
        for (int i = Active.Count - 1; i >= 0; i--) if (Active[i] != null) Active[i].Extinguish();
        Active.Clear();
    }

    private const float TravelSpeed = 10f; // 🔢 velocidade do pulo (unidades/s)

    private EnemyController current;   // onde o fogo está queimando agora (ou para onde está pulando)
    private bool traveling;
    private float timer;
    private int jumpsLeft;
    private float hitDamage, fireSeconds;
    private LayerMask enemies;
    private CloneSource cloneSource;
    private string statSource;
    private Vector3 baseScale;
    private readonly HashSet<EnemyController> visited = new HashSet<EnemyController>();

    private static readonly Collider2D[] overlap = new Collider2D[128];
    private readonly List<EnemyController> found = new List<EnemyController>(64);
    private readonly List<float> distances = new List<float>(64);
    private readonly List<bool> marked = new List<bool>(64);
    private readonly List<bool> seen = new List<bool>(64);

    // Acende o fogo em `first` (Fogo + marca) e, se houver pulos, cria o fogo que pula a partir dele.
    // jumps <= 0 ou sem prefab: só queima e marca (filhas de Divisão/Ricochete).
    public static ClericFireJump Ignite(GameObject prefab, EnemyController first, float hitDamage, float fireSeconds,
        int jumps, LayerMask enemies)
    {
        if (first == null || first.IsDead) return null;
        Burn(first, hitDamage, fireSeconds);
        if (prefab == null || jumps <= 0) return null;
        var obj = Instantiate(prefab, first.transform.position, Quaternion.identity, HeroController.HerosContainer);
        var fire = obj.GetComponent<ClericFireJump>();
        if (fire == null) { Destroy(obj); return null; }
        fire.cloneSource = CloneSource.Current;
        fire.statSource = StatSource.Current ?? (fire.cloneSource != null ? StatSource.Clone : StatSource.Skill(0));
        fire.current = first;
        fire.visited.Add(first);
        fire.jumpsLeft = jumps;
        fire.hitDamage = hitDamage;
        fire.fireSeconds = fireSeconds;
        fire.enemies = enemies;
        fire.baseScale = obj.transform.localScale;
        Active.Add(fire);
        return fire;
    }

    private static void Burn(EnemyController enemy, float hitDamage, float fireSeconds)
    {
        ClericProjectile.ApplyFire(enemy, hitDamage, fireSeconds);
        EnemyMarkDisplay.Set(enemy, EnemyMark.Penance, 0f);
    }

    private void OnDestroy() => Active.Remove(this);

    // Apaga o fogo (o eval de Editor roda fora do Play, onde Destroy não vale).
    private void Extinguish()
    {
        Active.Remove(this);
        if (Application.isPlaying) Destroy(gameObject);
        else DestroyImmediate(gameObject);
    }

    private void Update()
    {
        if (GameplayGate.IsActive) Tick(Time.deltaTime);
    }

    // Um passo do fogo (Update em jogo; o eval de Editor chama direto com dt fixo).
    internal void Tick(float dt)
    {
        if (current == null || current.IsDead) { Extinguish(); return; } // alvo morreu (no alvo ou no meio do pulo)

        Vector2 target = current.transform.position;
        timer += dt;

        if (traveling)
        {
            Vector2 pos = transform.position;
            Vector2 to = target - pos;
            float step = TravelSpeed * dt;
            if (to.magnitude <= step)
            {
                transform.position = target;
                traveling = false;
                timer = 0f;
                transform.rotation = Quaternion.identity;
                using (StatSource.Push(statSource))
                using (CloneSource.Enter(cloneSource))
                    Burn(current, hitDamage, fireSeconds);
                return;
            }
            transform.position = pos + to.normalized * step;
            // Esticado na direção do pulo (o sprite aponta para cima).
            float angle = Mathf.Atan2(to.y, to.x) * Mathf.Rad2Deg - 90f;
            transform.rotation = Quaternion.Euler(0f, 0f, angle);
            float wobble = Mathf.Sin(timer * 30f) * 0.1f;
            transform.localScale = new Vector3(baseScale.x * (0.7f + wobble), baseScale.y * (1.6f - wobble), baseScale.z);
            return;
        }

        // Queimando no alvo: pulsa (respira) enquanto espera o próximo pulo.
        transform.position = target;
        float pulse = Mathf.Sin(timer * 12f) * 0.15f;
        transform.localScale = new Vector3(baseScale.x * (1f + pulse), baseScale.y * (1f - pulse), baseScale.z);
        if (timer < ClericRules.FireJumpInterval) return;

        if (jumpsLeft <= 0 || !PickNext()) { Extinguish(); return; }
        jumpsLeft--;
        traveling = true;
        timer = 0f;
    }

    // Próximo alvo: o mais perto sem marca e ainda não visitado por este fogo, no raio 4. false = apaga.
    private bool PickNext()
    {
        var filter = new ContactFilter2D { useTriggers = true };
        filter.SetLayerMask(enemies);
        int n = gameObject.scene.GetPhysicsScene2D().OverlapCircle(transform.position, ClericRules.FireJumpRadius, filter, overlap);
        EnemyController.CollectDistinct(overlap, n, found);
        distances.Clear(); marked.Clear(); seen.Clear();
        for (int i = found.Count - 1; i >= 0; i--) if (found[i] == null || found[i].IsDead) found.RemoveAt(i);
        foreach (var e in found)
        {
            distances.Add(Vector2.Distance(transform.position, e.transform.position));
            marked.Add(EnemyMarkDisplay.Has(e, EnemyMark.Penance));
            seen.Add(visited.Contains(e));
        }
        int best = ClericRules.PickJumpTarget(distances, marked, seen, ClericRules.FireJumpRadius);
        if (best < 0) return false;
        current = found[best];
        visited.Add(current);
        return true;
    }
}
