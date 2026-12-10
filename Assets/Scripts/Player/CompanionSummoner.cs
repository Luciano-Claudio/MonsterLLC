using System.Collections.Generic;
using UnityEngine;

// Companheiros das cartas (2026-12-10, docs/superpowers/specs/2026-12-10-cartas-impactantes-leva1-design.md).
// Arma Desperta (Barbarian): mantém CompanionRules.WeaponCount(nível) armas vivas, cada uma um PetController
// sem cartas de pet. Nascem com a fumaça do Assassin (estado Summon do controller), só depois do tutor e das
// cartas do começo (HeroCards.RunOpeningDone), e o golpe delas passa pelo herói (efeito da especialização).
public class CompanionSummoner : MonoBehaviour
{
    [SerializeField] private GameObject weaponPrefab; // Arma Desperta (só no Barbarian)
    [SerializeField] private float spawnDistance = 1.2f; // 🔢 distância do herói onde a arma aparece

    private readonly List<PetController> weapons = new();
    private HeroController hero;

    private void Awake() => hero = GetComponent<HeroController>();

    private void Update()
    {
        if (!GameplayGate.IsActive || hero == null || !HeroCards.RunOpeningDone || HealthSystem.IsDead(hero.stats.health)) return;
        weapons.RemoveAll(w => w == null);
        int want = CompanionRules.WeaponCount(HeroController.Cards.Level(CardAbility.None, CardStat.AwakenedWeapon));
        while (weaponPrefab != null && weapons.Count < want) weapons.Add(Spawn(weaponPrefab));
    }

    private PetController Spawn(GameObject prefab)
    {
        float angle = weapons.Count * Mathf.PI * 0.5f + Mathf.PI * 0.25f; // espalha as 4 em volta do herói
        Vector3 pos = transform.position + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle)) * spawnDistance;
        var obj = Instantiate(prefab, pos, Quaternion.identity, HeroController.HerosContainer);
        var pet = obj.GetComponent<PetController>();
        pet.Initialize(transform, transform, 1f, 1f);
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
