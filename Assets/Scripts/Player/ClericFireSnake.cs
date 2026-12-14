using System.Collections.Generic;
using UnityEngine;

// Rework do Cleric (2026-12-14, pedido do usuário): o ataque do Julgamento é uma COBRA DE FOGO que sai do cajado e
// serpenteia como um chicote de monstro em monstro — "como se ele controlasse o fogo". Cada monstro em que a cabeça
// encosta leva o acerto (1º cheio, os seguintes metade — ClericRules.SnakeHitFactor), pega Fogo e fica com a marca
// da Penitência. Depois do 1º, vai para o mais perto sem marca e não visitado (raio FireJumpRadius), até 1 + N
// monstros; sem alvo, a cobra se recolhe e some.
// Visual 100% por código: a cabeça é o sprite do fogo do Cleric (+ Luz) e o corpo são cópias do mesmo sprite, cada
// vez menores, seguindo o rastro da cabeça; a cabeça ondula para os lados (senoide) e aterrissa reta no alvo.
// Itens de projétil (2026-12-14, como nos orbes da Benediction): Gravity Core = cobra maior; Windpiercer (e a carta de
// velocidade do Cleric) = mais rápida; Ricochet Fate = +1 pulo; Predator's Eye = procura o próximo mais longe;
// Shattered Prism = chance de soltar 2 mini-cobras no acerto; Magnetita = a cabeça puxa os monstros.
public class ClericFireSnake : MonoBehaviour
{
    public static readonly List<ClericFireSnake> Active = new List<ClericFireSnake>();

    // Teste de Editor: troca o acerto real (HeroDamage) por um contador.
    internal static System.Action<EnemyController, float> HitOverride;

    public static void ClearAll()
    {
        for (int i = Active.Count - 1; i >= 0; i--) if (Active[i] != null) Active[i].Extinguish();
        Active.Clear();
    }

    private const float FadeSeconds = 0.3f; // 🔢 a cobra se recolhe
    private const float TailScale = 0.35f;  // 🔢 o último pedaço do corpo tem 35% do tamanho da cabeça
    private const float ShardScale = 0.6f;  // 🔢 tamanho da mini-cobra (Shattered Prism)
    private const float ShardRangeFactor = 2f; // 🔢 mini-cobra procura alvo até 2× o alcance do ricochete

    private EnemyController current;
    private Vector2 basePos;           // ponto "reto" da cabeça (sem a onda)
    private float traveled, clock, fadeTimer = -1f;
    private int touchIndex, jumpsLeft;
    private float hitDamage, fireSeconds, speedMul = 1f, size = 1f;
    private bool shard;
    private GameObject prefabSource;
    private LayerMask enemies;
    private CloneSource cloneSource;
    private string statSource;
    private Vector3 baseScale;
    private readonly HashSet<EnemyController> visited = new HashSet<EnemyController>();
    private readonly List<Vector2> trail = new List<Vector2>(128);
    private readonly List<Transform> body = new List<Transform>(16);

    private static readonly Collider2D[] overlap = new Collider2D[128];
    private readonly List<EnemyController> found = new List<EnemyController>(64);
    private readonly List<float> distances = new List<float>(64);
    private readonly List<bool> marked = new List<bool>(64);
    private readonly List<bool> seen = new List<bool>(64);

    public int Touched => touchIndex;
    public bool Fading => fadeTimer >= 0f;

    // Solta uma cobra de `origin` (cajado do herói ou do clone) até `first`; depois mais `jumps` monstros.
    public static ClericFireSnake Launch(GameObject prefab, Vector2 origin, EnemyController first, float hitDamage,
        float fireSeconds, int jumps, LayerMask enemies, Transform parent = null, float speedMultiplier = 1f)
    {
        if (prefab == null || first == null || first.IsDead) return null;
        var obj = Instantiate(prefab, origin, Quaternion.identity, parent != null ? parent : HeroController.HerosContainer);
        var snake = obj.GetComponent<ClericFireSnake>();
        if (snake == null) { Kill(obj); return null; }
        snake.prefabSource = prefab;
        snake.cloneSource = CloneSource.Current;
        snake.statSource = StatSource.Current ?? (snake.cloneSource != null ? StatSource.Clone : StatSource.Skill(0));
        snake.current = first;
        snake.visited.Add(first);
        snake.jumpsLeft = Mathf.Max(0, jumps) + (ProjectileCards.Ricochet ? 1 : 0); // Ricochet Fate
        snake.hitDamage = hitDamage;
        snake.fireSeconds = fireSeconds;
        snake.enemies = enemies;
        snake.basePos = origin;
        snake.speedMul = Mathf.Max(0.1f, speedMultiplier) * ProjectileCards.SpeedFactor; // Windpiercer
        snake.size = ProjectileCards.SizeFactor; // Gravity Core
        snake.baseScale = obj.transform.localScale * snake.size;
        LodestoneMagnets.Add(obj.transform); // Magnetita: a cabeça é ímã enquanto anda
        snake.trail.Add(origin);
        snake.BuildBody();
        Active.Add(snake);
        return snake;
    }

    // Corpo: cópias só do sprite (sem Luz), cada vez menores e um pouco mais transparentes, atrás da cabeça.
    private void BuildBody()
    {
        var head = GetComponent<SpriteRenderer>();
        if (head == null) return;
        for (int i = 1; i <= ClericRules.SnakeSegments; i++)
        {
            var seg = new GameObject("FireSnakeBody" + i);
            seg.transform.SetParent(transform.parent, false);
            seg.transform.position = transform.position;
            var sr = seg.AddComponent<SpriteRenderer>();
            sr.sprite = head.sprite;
            sr.sortingLayerID = head.sortingLayerID;
            sr.sortingOrder = head.sortingOrder - 1;
            float t = (float)i / ClericRules.SnakeSegments;
            var c = head.color; c.a *= Mathf.Lerp(1f, 0.5f, t);
            sr.color = c;
            body.Add(seg.transform);
        }
    }

    private void Update()
    {
        if (GameplayGate.IsActive) Tick(Time.deltaTime);
    }

    // Um passo da cobra (Update em jogo; o eval de Editor chama direto com dt fixo).
    internal void Tick(float dt)
    {
        clock += dt;
        if (Fading)
        {
            fadeTimer += dt;
            if (fadeTimer >= FadeSeconds) { Extinguish(); return; }
            PlaceBody(1f - fadeTimer / FadeSeconds);
            return;
        }

        if (current == null || current.IsDead)
        {
            if (!PickNext()) { StartFade(); return; } // alvo morreu no caminho: procura outro, senão se recolhe
        }

        Vector2 target = current.transform.position;
        Vector2 to = target - basePos;
        float remaining = to.magnitude;
        float reach = ClericRules.SnakeCatchRadius * size + TargetRadius(current);
        float step = ClericRules.SnakeSpeed * speedMul * dt;
        Vector2 dir = remaining > 1e-4f ? to / remaining : Vector2.up;

        if (remaining <= reach + step)
        {
            basePos = target - dir * Mathf.Min(reach, remaining);
            MoveHead(basePos, dir);
            Hit(current);
            if (jumpsLeft > 0 && PickNext()) { jumpsLeft--; traveled = 0f; }
            else StartFade();
            PlaceBody(1f);
            return;
        }

        basePos += dir * step;
        traveled += step;
        Vector2 perp = new Vector2(-dir.y, dir.x);
        MoveHead(basePos + perp * ClericRules.SnakeWaveOffset(traveled, remaining - step), dir);
        PlaceBody(1f);
    }

    private void MoveHead(Vector2 pos, Vector2 fallbackDir)
    {
        Vector2 prev = transform.position;
        Vector2 moved = pos - prev;
        transform.position = pos;
        Vector2 look = moved.sqrMagnitude > 1e-6f ? moved.normalized : fallbackDir;
        transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(look.y, look.x) * Mathf.Rad2Deg - 90f); // o fogo aponta para cima
        float flicker = 1f + Mathf.Sin(clock * 22f) * 0.12f;
        transform.localScale = new Vector3(baseScale.x * (2f - flicker), baseScale.y * flicker, baseScale.z);
        if (trail.Count == 0 || (trail[0] - pos).sqrMagnitude > 1e-4f) trail.Insert(0, pos);
        float keep = (ClericRules.SnakeSegments + 1) * ClericRules.SnakeSegmentSpacing + 1f;
        TrimTrail(keep);
    }

    private void TrimTrail(float keepLength)
    {
        float acc = 0f;
        for (int i = 1; i < trail.Count; i++)
        {
            acc += Vector2.Distance(trail[i - 1], trail[i]);
            if (acc <= keepLength) continue;
            int from = i + 1;
            if (from < trail.Count) trail.RemoveRange(from, trail.Count - from);
            return;
        }
    }

    // Cada pedaço do corpo fica a k × espaçamento de distância ao longo do rastro. `grow` < 1 = recolhendo.
    private void PlaceBody(float grow)
    {
        for (int i = 0; i < body.Count; i++)
        {
            var seg = body[i];
            if (seg == null) continue;
            float d = (i + 1) * ClericRules.SnakeSegmentSpacing * grow;
            Vector2 p = PointOnTrail(d, out Vector2 along);
            seg.position = p;
            seg.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(along.y, along.x) * Mathf.Rad2Deg - 90f);
            float t = (float)(i + 1) / ClericRules.SnakeSegments;
            float size = Mathf.Lerp(1f, TailScale, t) * Mathf.Clamp01(grow * 1.5f);
            float flicker = 1f + Mathf.Sin(clock * 20f + i * 1.3f) * 0.15f;
            seg.localScale = new Vector3(baseScale.x * size * (2f - flicker), baseScale.y * size * flicker, baseScale.z);
        }
        if (grow < 1f) transform.localScale = baseScale * Mathf.Max(0.01f, grow);
    }

    // Ponto a `distance` atrás da cabeça ao longo do rastro; `along` = direção de movimento naquele ponto.
    private Vector2 PointOnTrail(float distance, out Vector2 along)
    {
        along = Vector2.up;
        if (trail.Count == 0) return transform.position;
        float acc = 0f;
        for (int i = 1; i < trail.Count; i++)
        {
            Vector2 a = trail[i - 1], b = trail[i];
            float len = Vector2.Distance(a, b);
            if (len <= 1e-5f) continue;
            along = (a - b) / len;
            if (acc + len >= distance) return Vector2.Lerp(a, b, (distance - acc) / len);
            acc += len;
        }
        return trail[trail.Count - 1];
    }

    private void Hit(EnemyController enemy)
    {
        float damage = hitDamage * ClericRules.SnakeHitFactor(touchIndex);
        touchIndex++;
        if (HitOverride != null) HitOverride(enemy, damage);
        else
            using (StatSource.Push(statSource))
            using (CloneSource.Enter(cloneSource))
                HeroDamage.Direct(enemy, damage, CardAbility.Primary, pierce: true, from: cloneSource);
        ClericProjectile.ApplyFire(enemy, damage, fireSeconds);
        EnemyMarkDisplay.Set(enemy, EnemyMark.Penance, 0f);
        if (!shard) Split(damage);
    }

    // Shattered Prism: chance de soltar 2 mini-cobras (sem pulos) nos 2 monstros mais perto ainda não visitados.
    private void Split(float damage)
    {
        float chance = ProjectileCards.SplitChance;
        if (chance <= 0f || Random.value >= chance) return;
        var t = RunSettings.Current;
        Collect(t.ricochetRange * ShardRangeFactor);
        int spawned = 0;
        while (spawned < 2)
        {
            int best = -1;
            for (int i = 0; i < found.Count; i++)
                if (!visited.Contains(found[i]) && (best < 0 || distances[i] < distances[best])) best = i;
            if (best < 0) return;
            var e = found[best];
            visited.Add(e);
            var mini = Launch(prefabSource, basePos, e, damage * t.shardDamagePercent, fireSeconds, 0, enemies, transform.parent);
            if (mini != null)
            {
                mini.shard = true;
                mini.jumpsLeft = 0;
                mini.cloneSource = cloneSource;
                mini.statSource = statSource;
                mini.speedMul = speedMul;
                mini.baseScale *= ShardScale;
                foreach (var seg in mini.body) seg.localScale = mini.baseScale;
            }
            spawned++;
        }
    }

    private void Collect(float radius)
    {
        var filter = new ContactFilter2D { useTriggers = true };
        filter.SetLayerMask(enemies);
        int n = gameObject.scene.GetPhysicsScene2D().OverlapCircle(basePos, radius, filter, overlap);
        EnemyController.CollectDistinct(overlap, n, found);
        for (int i = found.Count - 1; i >= 0; i--) if (found[i] == null || found[i].IsDead) found.RemoveAt(i);
        distances.Clear();
        foreach (var e in found) distances.Add(Vector2.Distance(basePos, e.transform.position));
    }

    // Próximo alvo: o mais perto sem marca e não visitado, no raio, a partir da cabeça. false = acabou.
    private bool PickNext()
    {
        float radius = ClericRules.FireJumpRadius + ProjectileCards.HomingRadius; // Predator's Eye
        Collect(radius);
        marked.Clear(); seen.Clear();
        foreach (var e in found)
        {
            marked.Add(EnemyMarkDisplay.Has(e, EnemyMark.Penance));
            seen.Add(visited.Contains(e));
        }
        int best = ClericRules.PickJumpTarget(distances, marked, seen, radius);
        if (best < 0) { current = null; return false; }
        current = found[best];
        visited.Add(current);
        return true;
    }

    private void StartFade()
    {
        current = null;
        LodestoneMagnets.Remove(transform);
        if (!Fading) fadeTimer = 0f;
    }

    private static float TargetRadius(EnemyController enemy)
    {
        var col = enemy.GetComponent<Collider2D>();
        return col != null ? Mathf.Min(col.bounds.extents.x, col.bounds.extents.y) : 0f;
    }

    private void Extinguish()
    {
        Active.Remove(this);
        LodestoneMagnets.Remove(transform);
        foreach (var seg in body) if (seg != null) Kill(seg.gameObject);
        body.Clear();
        Kill(gameObject);
    }

    private static void Kill(GameObject obj)
    {
        if (Application.isPlaying) Destroy(obj); else DestroyImmediate(obj);
    }

    private void OnDestroy()
    {
        Active.Remove(this);
        LodestoneMagnets.Remove(transform);
        foreach (var seg in body) if (seg != null) Destroy(seg.gameObject);
    }
}
