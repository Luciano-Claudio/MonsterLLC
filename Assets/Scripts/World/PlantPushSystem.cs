using UnityEngine;

// 2026-12-05 — etapa 6 do polimento visual: relógio do vento (_AmbientTime global, para com a pausa e com o hit stop)
// e empurrão das plantas perto da câmera. Herói ou monstro a menos de 1 unidade do pé da planta dobra ela até 2 px
// pro lado oposto (AmbientRules.PushToward). Criado sob demanda pela primeira SwayingPlant.
public class PlantPushSystem : MonoBehaviour
{
    public const float PushRadius = 1f;
    private static readonly int AmbientTimeId = Shader.PropertyToID("_AmbientTime");
    private static PlantPushSystem instance;
    private static float ambientTime;
    private int moverMask;

    public static void Ensure()
    {
        if (instance != null) return;
        var go = new GameObject("Plant_Push");
        instance = go.AddComponent<PlantPushSystem>();
    }

    private void Awake() => moverMask = LayerMask.GetMask("Player", "Enemy");

    private void OnDestroy() { if (instance == this) instance = null; }

    private void LateUpdate()
    {
        if (!GameplayGate.IsActive) return; // pausa congela vento e empurrão
        float dt = Time.deltaTime;
        ambientTime += dt;
        Shader.SetGlobalFloat(AmbientTimeId, ambientTime);
        var cam = Camera.main;
        if (cam == null) return;
        Vector2 c = cam.transform.position;
        float hh = cam.orthographicSize + 1f, hw = cam.orthographicSize * cam.aspect + 1f;
        Tick(dt, new Rect(c.x - hw, c.y - hh, hw * 2f, hh * 2f), Physics2D.defaultPhysicsScene);
    }

    // Público pro eval (que passa a física da preview scene).
    public void Tick(float dt, Rect view, PhysicsScene2D physics)
    {
        if (moverMask == 0) moverMask = LayerMask.GetMask("Player", "Enemy");
        var all = SwayingPlant.All;
        for (int i = all.Count - 1; i >= 0; i--)
        {
            var p = all[i];
            if (p == null) { all.RemoveAt(i); continue; }
            var b = p.Bounds;
            if (!view.Overlaps(new Rect(b.min.x, b.min.y, b.size.x, b.size.y))) continue;
            Vector2 foot = new(b.center.x, b.min.y + 0.3f);
            var hit = physics.OverlapCircle(foot, PushRadius, moverMask);
            float target = 0f;
            if (hit != null) target = (foot.x >= hit.bounds.center.x ? 1f : -1f) * AmbientRules.MaxPushPx;
            float next = AmbientRules.PushToward(p.Push, target, dt);
            if (Mathf.Approximately(next, p.Push)) continue;
            p.Push = next;
            p.Send();
        }
    }
}
