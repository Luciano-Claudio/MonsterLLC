using UnityEngine;

// Ashlands (entrega 2 dos mapas-desafio): relógio das cartas do céu. Criado por código no começo da run, só quando o
// mapa tem `skyCards` (MapCatalog.ModifiersOf). A cada SkyCardRules.Interval s de jogo ativo, cria um SkyCard num
// ponto caminhável a 3–6 unidades do herói. Vive na cena do jogo (some junto com ela).
public class SkyCardDropper : MonoBehaviour
{
    private float timer;

    // Domain reload OFF: tira antes de pôr, senão a assinatura dobra a cada Play (mesmo padrão do MapRevealUI).
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Init()
    {
        GameEvents.OnDayStart -= HandleRunStart;
        GameEvents.OnDayStart += HandleRunStart;
    }

    private static void HandleRunStart()
    {
        var existing = FindAnyObjectByType<SkyCardDropper>();
        if (!MapRun.Modifiers.skyCards) { if (existing != null) Destroy(existing.gameObject); return; }
        if (existing != null) { existing.timer = 0f; return; }
        new GameObject("SkyCardDropper").AddComponent<SkyCardDropper>();
    }

    private void Update()
    {
        if (!GameplayGate.IsActive) return;
        var hero = HeroController.Instance;
        if (hero == null) return;
        if (timer < SkyCardRules.Interval) timer += Time.deltaTime;
        if (timer < SkyCardRules.Interval) return;
        // Sem ponto válido agora: o timer fica cheio e tenta de novo no próximo frame.
        if (!WorldSpawnUtility.TryGetSpawnPosition(hero.transform.position, SkyCardRules.MinDropDistance,
                SkyCardRules.MaxDropDistance, 0f, 20, out Vector3 pos)) return;
        SkyCardRules.DueToDrop(ref timer, 0f);
        SkyCard.Spawn(pos);
    }
}
