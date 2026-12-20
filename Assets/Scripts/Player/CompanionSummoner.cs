using System.Collections.Generic;
using UnityEngine;

// Companheiros das cartas (2026-12-10, docs/superpowers/specs/2026-12-10-cartas-impactantes-leva1-design.md).
// Arma Desperta (Barbarian): mantém CompanionRules.WeaponCount(nível) armas vivas, cada uma um PetController
// sem cartas de pet. Nascem com a fumaça do Assassin (estado Summon do controller), só depois do tutor e das
// cartas do começo (HeroCards.RunOpeningDone), e o golpe delas passa pelo herói (efeito da especialização).
public class CompanionSummoner : MonoBehaviour
{
    [SerializeField] private GameObject weaponPrefab; // Arma Desperta (só no Barbarian)
    [Tooltip("Clone (carta, todos): cópia translúcida do herói. No Druid, esta é a forma humana (Floresta).")]
    [SerializeField] private GameObject clonePrefab;
    [Tooltip("Druid: clone da forma de urso (Feral). Rogue: clone do Bombardier. Barbarian: clone das Lâminas (arremesso).")]
    [SerializeField] private GameObject clonePrefabFeral;
    [SerializeField] private float spawnDistance = 1.2f; // 🔢 distância do herói onde a arma aparece

    private readonly List<PetController> weapons = new();
    private readonly List<PetController> clones = new();
    private HeroController hero;
    private float cloneTimer;

    private void Awake() => hero = GetComponent<HeroController>();

    // Tempestade de Espadas (Barbarian Lâminas, 2026-12-18): cada espada flutuante some e vira uma espada arremessada que
    // ricocheteia e volta para ela; reaparece quando a arremessada acaba (ou some por morte/troca de spec).
    private readonly Dictionary<PetController, RicochetProjectile> launched = new();
    public void LaunchBlades(GameObject prefab, int hits, float damage, float speed, float scale)
    {
        foreach (var w in weapons)
        {
            if (w == null || launched.ContainsKey(w)) continue;
            Vector2 from = w.transform.position;
            var obj = Instantiate(prefab, from, Quaternion.identity, HeroController.HerosContainer);
            obj.transform.localScale *= scale;
            if (!obj.TryGetComponent<RicochetProjectile>(out var sword)) { Destroy(obj); continue; }
            sword.Launch(w.transform, RicochetProjectile.PickFirst(from, w.Facing), from + w.Facing * BarbarianSpecRules.SwordFallbackDistance,
                hits, damage, 0f, speed, CardAbility.Ultimate, null);
            SetVisible(w, false);
            launched[w] = sword;
        }
    }

    private readonly List<PetController> landed = new();
    private void UpdateLaunched()
    {
        if (launched.Count == 0) return;
        landed.Clear();
        foreach (var kv in launched) if (kv.Value == null) landed.Add(kv.Key);
        foreach (var w in landed) { launched.Remove(w); if (w != null) SetVisible(w, true); }
    }

    private static void SetVisible(PetController w, bool on)
    {
        foreach (var sr in w.GetComponentsInChildren<SpriteRenderer>(true)) sr.enabled = on;
    }

    private void Update()
    {
        if (!GameplayGate.IsActive || hero == null || !HeroCards.RunOpeningDone || HealthSystem.IsDead(hero.stats.health)) return;
        weapons.RemoveAll(w => w == null);
        int level = HeroController.Cards.Level(CardAbility.None, CardStat.AwakenedWeapon);
        // Lâminas Despertas: as espadas são pets (2026-12-18) — 1 + carta "Mais Pets" (até 4) + Matilha (até 8); no Terremoto, nenhuma.
        int want = hero is Barbarian barb ? BladesWanted(barb.IsBlades) : CompanionRules.WeaponCount(level);
        while (weaponPrefab != null && weapons.Count < want) weapons.Add(Spawn(weaponPrefab));
        while (weapons.Count > want)
        {
            var extra = weapons[weapons.Count - 1];
            weapons.RemoveAt(weapons.Count - 1);
            if (extra != null) { extra.HitLanded -= OnCompanionHit; extra.Disappear(); }
        }
        TuneBlades();
        UpdateLaunched();
        UpdateClone();
    }

    private static int BladesWanted(bool blades)
    {
        if (!blades) return 0;
        int fixedPets = PetRules.FixedPets(1, HeroController.Cards.Level(CardAbility.None, CardStat.PetCount));
        return fixedPets + PetSummoner.PackExtrasFor(fixedPets);
    }

    // Dano (Lâminas Afiadas, Elo Primal), tamanho (Elo Primal) e velocidade (Fúria, Elo Primal) das espadas: reaplica só quando muda ou nasce espada nova.
    private float lastBladeSpeed = -1f, lastBladeDamage = -1f, lastBladeSize = -1f;
    private int lastBladeCount = -1;
    private void TuneBlades()
    {
        if (!(hero is Barbarian barb)) return;
        float speed = barb.BladeActionSpeed, damage = barb.BladeDamageMultiplier, size = barb.BladeSizeMultiplier;
        if (speed == lastBladeSpeed && damage == lastBladeDamage && size == lastBladeSize && weapons.Count == lastBladeCount) return;
        lastBladeSpeed = speed; lastBladeDamage = damage; lastBladeSize = size; lastBladeCount = weapons.Count;
        foreach (var w in weapons) if (w != null) w.ApplyMultipliers(size, speed, 1f, damage);
    }

    // Clone: a cada CloneCooldown(nível) s de jogo, 1 clone por CloneDuration(nível) s. Nasce com a forma atual do herói
    // (Druid: urso ou humano) e fica com ela até sumir.
    private void UpdateClone()
    {
        float cooldown = CompanionRules.CloneCooldown(HeroController.Cards.Level(CardAbility.None, CardStat.CloneCall));
        if (cooldown <= 0f) { cloneTimer = 0f; return; }
        cloneTimer += Time.deltaTime;
        if (cloneTimer < cooldown) return;
        // Segunda variante: Druid urso (Feral) ou Rogue Bombardier — CloneSource.Feral guarda qual nasceu.
        bool feral = ((hero is Druid druid && druid.IsFeral) || (hero is Rogue rogue && rogue.IsBombardier) || (hero is Ranger ranger && ranger.IsBeastmaster) || (hero is Mage mage && mage.IsPhoenixPact) || (hero is Barbarian bb && bb.IsBlades)) && clonePrefabFeral != null;
        var prefab = feral ? clonePrefabFeral : clonePrefab;
        if (prefab == null) return;
        cloneTimer = 0f;
        var clone = Spawn(prefab, Mathf.Abs(transform.localScale.x));
        clone.Lifetime = CompanionRules.CloneDuration(HeroController.Cards.Level(CardAbility.None, CardStat.CloneCall));
        clones.RemoveAll(c => c == null);
        clones.Add(clone);
        // Reflexo do herói: golpe/ritmo/tamanho do herói; energia própria começando em 0.
        clone.InitClone(new CloneSource { Feral = feral, EnergyMax = hero.UltimateEnergyNeeded });
    }

    // Ultimate por clone (2026-12-11): clone parado que faz a Ultimate do herói e some. Mesmo prefab do clone da carta
    // (Druid urso = clonePrefabFeral). false = sem prefab (o herói faz a Ultimate do jeito antigo).
    public bool SpawnUltimateClone(Vector2 position, Vector2 aim, EnemyController target, Vector2? aimPoint = null)
    {
        if (hero == null) return false;
        bool feral = ((hero is Druid druid && druid.IsFeral) || (hero is Rogue rogue && rogue.IsBombardier) || (hero is Ranger ranger && ranger.IsBeastmaster) || (hero is Mage mage && mage.IsPhoenixPact) || (hero is Barbarian bb && bb.IsBlades)) && clonePrefabFeral != null;
        var prefab = feral ? clonePrefabFeral : clonePrefab;
        if (prefab == null) return false;
        var obj = Instantiate(prefab, position, Quaternion.identity, HeroController.HerosContainer);
        var pet = obj.GetComponent<PetController>();
        if (pet == null) { Destroy(obj); return false; }
        pet.StatSourceId = StatSource.Skill(2); // resumo da run: é a Ultimate do herói
        pet.Initialize(transform, transform, Mathf.Abs(transform.localScale.x), 1f);
        pet.InitUltimateClone(new CloneSource { Feral = feral, EnergyMax = hero.UltimateEnergyNeeded, AimPoint = aimPoint }, aim, target, hero.UltimateAnimSpeed, hero.UltimateCloneCasts);
        Sfx.Play(SoundId.PetVanish); // "puf" da fumaça (provisório)
        clones.RemoveAll(c => c == null);
        clones.Add(pet);
        return true;
    }

    public bool HasUltimateClonePrefab => clonePrefab != null;

    // Morte do herói (2026-12-10, usuário): o clone some na hora (animação de sumir), não fica lutando sozinho.
    public void DespawnClones()
    {
        foreach (var c in clones) if (c != null) c.Disappear();
        clones.Clear();
        cloneTimer = 0f;
    }

    private PetController Spawn(GameObject prefab, float size = 1f)
    {
        float angle = weapons.Count * Mathf.PI * 0.5f + Mathf.PI * 0.25f; // espalha as 4 em volta do herói
        Vector3 pos = transform.position + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle)) * spawnDistance;
        var obj = Instantiate(prefab, pos, Quaternion.identity, HeroController.HerosContainer);
        var pet = obj.GetComponent<PetController>();
        pet.StatSourceId = CardSources.For(CardStat.AwakenedWeapon); // resumo da run
        pet.Initialize(transform, transform, size, 1f);
        pet.HitLanded += OnCompanionHit;
        Sfx.Play(SoundId.PetVanish); // "puf" da fumaça (provisório)
        return pet;
    }

    private void OnCompanionHit(PetController pet, List<EnemyController> hits, float damage)
    {
        if (hero is Barbarian barbarian) barbarian.ApplyCompanionHit(pet, hits, damage);
    }

    private void OnDestroy()
    {
        foreach (var w in weapons) if (w != null) w.HitLanded -= OnCompanionHit;
    }
}
