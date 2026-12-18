using System.Collections.Generic;
using UnityEngine;

// Invocação de pets de herói (D9.1, 2026-11-19, decisão do usuário) — genérico (Mage agora,
// Blood Mage quando chegar a vez dele). "Tem pet?" (hasPet) -> "tem a quantidade petCount em
// jogo?" -> se não, o herói toca a animação de invocar 1x POR PET que falta, esperando ficar
// livre (nunca corta ataque/habilidade). Pet que já está em jogo nunca é destruído/reinvocado.
//
// Quando confere: (1) quando alguém pede (RequestCheck — início do dia), e (2) SOZINHO assim
// que hasPet ou a quantidade desejada mudam, a qualquer momento do dia — cartas/upgrades que
// dão pet (futuro) acontecem com o dia rolando; também cobre ligar pelo Inspector em Play Mode.
//
// Cada pet nasce num dos petSpawnPoints sorteado entre os que nenhum pet vivo está usando
// (PetSummonRules.PickSpawnIndex); esse mesmo ponto vira o "teleportPoint" do pet.
//
// Este componente não toca animação: o herói pergunta ShouldStartSummon(busy) todo frame,
// dispara o próprio SummonPetTrigger quando for true e chama SpawnOne() no Animation Event
// da invocação (o herói é quem sabe os multiplicadores de tamanho/velocidade/dano do pet).
public class PetSummoner : MonoBehaviour
{
    [SerializeField] private bool hasPet = false; // false até o sistema de variantes existir (decisão do usuário)
    [SerializeField, Min(0)] private int petCount = 1; // 🔢 quantos pets em jogo ao mesmo tempo
    [SerializeField] private GameObject petPrefab; // precisa ter PetController
    [SerializeField] private Transform[] petSpawnPoints = new Transform[0];

    private readonly List<PetController> pets = new List<PetController>();
    private readonly List<Transform> petPoints = new List<Transform>(); // ponto de cada pet (mesmo índice de pets)
    private readonly List<bool> occupiedBuffer = new List<bool>();
    private bool checkPending;
    private bool lastHasPet;
    private int lastWantedCount;

    // Pets extras além de petCount: Segunda Fênix (perk do Mage, metade do dano) + Matilha (carta, dano cheio, 2026-12-08).
    public int HalfDamageExtras { get; set; }
    public int PackExtras { get; private set; }
    // Semana da build (2026-12-18): carta "Mais Pets" leva os fixos de petCount até PetRules.MaxCardPets.
    public int CardExtras { get; private set; }
    public int ExtraPets => CardExtras + HalfDamageExtras + PackExtras;
    public int WantedCount => petCount + ExtraPets;

    // Pet de índice `index` é da Segunda Fênix? Desde 2026-12-12 todo pet fixo bate 100% (Mage não usa mais para dano).
    public bool IsHalfDamage(int index) => index >= petCount && index < petCount + HalfDamageExtras;

    // Matilha: recalculada todo frame (barato) — a conferência de pets nota a mudança de WantedCount sozinha.
    private void Update()
    {
        CardExtras = hasPet ? PetRules.FixedPets(petCount, HeroController.Cards.Level(CardAbility.None, CardStat.PetCount)) - petCount : 0;
        PackExtras = hasPet ? PackExtrasFor(petCount + CardExtras + HalfDamageExtras) : 0;
    }

    // Matilha (2026-12-08) para quem tem pets fora do PetSummoner (espadas do Barbarian Lâminas, 2026-12-18).
    public static int PackExtrasFor(int otherPets)
    {
        var cards = HeroCards.Instance;
        bool hasPack = cards != null && cards.PackPickedAt >= 0f;
        float since = hasPack && DayTimer.Instance != null ? DayTimer.Instance.RunElapsed - cards.PackPickedAt : 0f;
        return PackRules.ExtraPets(hasPack, since, otherPets);
    }
    public int BasePetCount => petCount;
    public GameObject PetPrefab => petPrefab; // Revoada do Mage (2026-12-14): Fênix temporárias do mesmo prefab

    public bool HasPet
    {
        get => hasPet;
        set => hasPet = value; // a mudança é notada sozinha no próximo frame (ver ShouldStartSummon)
    }

    public int PetCount
    {
        get => petCount;
        set => petCount = Mathf.Max(0, value);
    }

    public IReadOnlyList<PetController> Pets
    {
        get { PruneDestroyed(); return pets; }
    }

    public void RequestCheck() => checkPending = true;

    // Chamado pelo herói todo frame. true = começar UMA animação de invocar agora. A conferência
    // continua pendente até não faltar nenhum pet (a próxima invocação sai no fim desta, quando
    // o herói ficar livre de novo).
    public bool ShouldStartSummon(bool heroBusy)
    {
        if (hasPet != lastHasPet || WantedCount != lastWantedCount)
        {
            lastHasPet = hasPet;
            lastWantedCount = WantedCount;
            checkPending = true;
        }
        if (!checkPending) return false;

        PruneDestroyed();
        int missing = PetSummonRules.Missing(hasPet && petPrefab != null, WantedCount, pets.Count);
        var step = PetSummonRules.Next(checkPending, heroBusy || !HeroCards.RunOpeningDone, missing); // espera tutor + cartas do começo
        if (step == PetSummonStep.Done) checkPending = false;
        return step == PetSummonStep.StartSummon;
    }

    // 1 pet por chamada (Animation Event da invocação). damageMultiplier já decidido pelo herói.
    public PetController SpawnOne(Transform owner, float sizeMultiplier, float actionSpeedMultiplier,
        float damageMultiplier, float cooldownReductionMultiplier, float chaseRadiusMultiplier)
    {
        if (petPrefab == null) return null;
        PruneDestroyed();
        Transform point = PickFreeSpawnPoint();
        Vector3 spawnPos = point != null ? point.position : owner.position;
        var obj = Instantiate(petPrefab, spawnPos, Quaternion.identity, HeroController.HerosContainer);
        var pet = obj.GetComponent<PetController>();
        if (pet == null) return null;
        pet.Initialize(owner, point, sizeMultiplier, actionSpeedMultiplier, damageMultiplier, cooldownReductionMultiplier, chaseRadiusMultiplier);
        pets.Add(pet);
        petPoints.Add(point);
        return pet;
    }

    // ===================== Elementais temporários (Blood Mage Invocador, 2026-12-12) =====================
    // Lista própria, fora de `pets`: não contam como pet fixo (a conferência de invocação nem vê) e nascem sem a animação
    // de invocar no herói. Somem sozinhos pela Lifetime do PetController; no máximo BloodMageRules.MaxTemps vivos.
    private readonly List<PetController> temporaries = new List<PetController>();
    public IReadOnlyList<PetController> Temporaries { get { PruneTemporaries(); return temporaries; } }
    public System.Action<PetController> TemporaryVanished; // mega SummonBurst

    public PetController SpawnTemporary(Transform owner, Vector2 at, float sizeMultiplier, float actionSpeedMultiplier,
        float damageMultiplier, float cooldownReductionMultiplier, float chaseRadiusMultiplier, float lifetime) =>
        SpawnTemporary(petPrefab, owner, at, sizeMultiplier, actionSpeedMultiplier, damageMultiplier, cooldownReductionMultiplier,
            chaseRadiusMultiplier, lifetime, BloodMageRules.MaxTemps);

    // Rework do Ranger (2026-12-14): temporário de outro prefab (lobos da Matilha) com teto próprio de vivos.
    public PetController SpawnTemporary(GameObject prefab, Transform owner, Vector2 at, float sizeMultiplier, float actionSpeedMultiplier,
        float damageMultiplier, float cooldownReductionMultiplier, float chaseRadiusMultiplier, float lifetime, int maxAlive)
    {
        if (prefab == null) return null;
        PruneTemporaries();
        int remove = BloodMageRules.TemporariesToRemove(temporaries.Count, 1, maxAlive);
        for (int i = 0; i < remove && temporaries.Count > 0; i++) { Vanish(temporaries[0]); temporaries.RemoveAt(0); }
        var obj = Instantiate(prefab, at, Quaternion.identity, HeroController.HerosContainer);
        var pet = obj.GetComponent<PetController>();
        if (pet == null) { Destroy(obj); return null; }
        pet.Initialize(owner, null, sizeMultiplier, actionSpeedMultiplier, damageMultiplier, cooldownReductionMultiplier, chaseRadiusMultiplier);
        pet.Lifetime = lifetime;
        pet.Vanishing += p => TemporaryVanished?.Invoke(p);
        temporaries.Add(pet);
        return pet;
    }

    public void ClearTemporaries()
    {
        foreach (var t in temporaries) if (t != null) Destroy(t.gameObject);
        temporaries.Clear();
    }

    private void Vanish(PetController pet) { if (pet != null) pet.Disappear(); }

    private void PruneTemporaries()
    {
        for (int i = temporaries.Count - 1; i >= 0; i--)
            if (temporaries[i] == null || temporaries[i].IsGone) temporaries.RemoveAt(i);
    }

    private Transform PickFreeSpawnPoint()
    {
        occupiedBuffer.Clear();
        // Ponto vazio no array (slot sem Transform) conta como ocupado — nunca é sorteado.
        foreach (var candidate in petSpawnPoints) occupiedBuffer.Add(candidate == null || petPoints.Contains(candidate));
        int index = PetSummonRules.PickSpawnIndex(occupiedBuffer, Random.value);
        return index >= 0 ? petSpawnPoints[index] : null;
    }

    private void PruneDestroyed()
    {
        for (int i = pets.Count - 1; i >= 0; i--)
        {
            if (pets[i] != null) continue;
            pets.RemoveAt(i);
            petPoints.RemoveAt(i);
        }
    }
}
