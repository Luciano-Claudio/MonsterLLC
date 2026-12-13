using System;
using System.Collections.Generic;
using UnityEngine;

// As cartas do herói na run. Mora no "Systems" (SystemsBootstrap).
// - Etapas 1+2: cada nível ganho (GameEvents.HeroLeveledUp) enfileira 1 oferta de 3 cartas; várias de
//   uma vez abrem uma depois da outra. Oferta aberta pausa o jogo; escolher fecha e abre a próxima.
// - Etapa 3 (docs/superpowers/specs/2026-11-24-etapa-3-bau-vendedor-itens-design.md, 5.1): toda oferta
//   tem uma FONTE (level up, baú, vendedor). As cartas são sorteadas ao ABRIR (CardRules.RollOffer), e o
//   reroll (1 por oferta) sorteia de novo da mesma fonte. Oferta sem carta possível é pulada sem pausar.
// - Sem a tela de cartas na cena (CardScreenUI), escolhe a 1ª carta sozinho — nunca trava o jogo.
// - Os bônus ficam em HeroController.Cards (lidos na hora do uso pelos heróis).
public class HeroCards : MonoBehaviour
{
    public const int CardsPerOffer = 3;

    public static HeroCards Instance { get; private set; }

    private struct PendingOffer
    {
        public OfferSource source;
        public int level; // nível do herói usado no sorteio (o do level up, ou o atual)
    }

    private readonly Dictionary<string, int> owned = new();
    private readonly List<CardDefinition> ownedItems = new(); // ordem em que os itens foram pegos
    private readonly List<CardDefinition> ownedStats = new(); // etapa 4 — ordem em que os atributos foram pegos
    private readonly List<CardDefinition> ownedUpgrades = new(); // 2026-12-08 — painel BUILD (Row_Upgrades), ordem em que foram pegos
    private readonly Queue<PendingOffer> pending = new();
    private readonly List<CardDefinition> currentOffer = new();
    private readonly List<CardDefinition> probe = new();
    private readonly List<CardDefinition> previousOffer = new();
    private readonly System.Random rng = new();
    private PendingOffer current;
    // Loja permanente (2026-11-27): rerolls são um ESTOQUE da run (PermanentBonuses.StartRerolls no começo,
    // +1 por Reroll_Dice); o 1º reroll do baú (Treasure Sense) ou do vendedor (Merchant's Whisper) é grátis.
    private int rerollStock = 1;
    private bool freeReroll;
    private CardCatalog catalog;

    public bool OfferOpen { get; private set; }
    // Oferta aberta ou na fila (ex.: cartas do começo esperando o tutor).
    public bool Busy => OfferOpen || pending.Count > 0;

    // Abertura da run acabou (tutor + cartas do começo) — transformação/invocação só depois disso.
    public static bool RunOpeningDone => RunOpeningRules.Done(TutorGate.HoldsCards, Instance != null && Instance.Busy);
    public int PendingOffers => pending.Count;
    public IReadOnlyList<CardDefinition> CurrentOffer => currentOffer;
    public OfferSource CurrentSource => current.source;
    public bool RerollAvailable => OfferOpen && CardRules.AllowsReroll(current.source) && RerollRules.WorthRerolling(currentOffer.Count)
        && RerollRules.CanReroll(rerollStock, freeReroll);
    public int RerollStock => rerollStock;
    public bool FreeRerollAvailable => OfferOpen && freeReroll;

    public void AddRerolls(int amount)
    {
        if (amount <= 0) return;
        rerollStock += amount;
        GameEvents.RerollsChanged(rerollStock);
    }

    private void HandleRerollDice() => AddRerolls(1);

    // Nova tela de cartas: só decide se o 1º reroll dela é grátis (o estoque é da run).
    private void ResetRerolls()
    {
        var cards = HeroController.Cards;
        freeReroll = RerollRules.FreeFor(current.source, cards.Sum(CardAbility.None, CardStat.TreasureSense) > 0f,
            cards.Sum(CardAbility.None, CardStat.MerchantsWhisper) > 0f);
    }
    public IReadOnlyDictionary<string, int> Owned => owned;
    public IReadOnlyList<CardDefinition> OwnedItems => ownedItems;
    public IReadOnlyList<CardDefinition> OwnedStats => ownedStats;
    public IReadOnlyList<CardDefinition> OwnedUpgrades => ownedUpgrades;
    // Matilha (2026-12-08): RunElapsed de quando a carta foi pega; -1 = não tem.
    public float PackPickedAt { get; private set; } = -1f;
    private bool mapStartGiven; // mapas-desafio: escolha do começo do Badlands/Dreadwood já foi aberta nesta run

    public event Action<IReadOnlyList<CardDefinition>> OfferReady;
    public event Action OfferClosed;

    private void Awake() => Instance = this;

    private void OnEnable()
    {
        GameEvents.OnHeroLeveledUp += HandleLeveledUp;
        GameEvents.OnStatItemCollected += HandleStatItem;
        GameEvents.OnRerollDiceCollected += HandleRerollDice;
        GameEvents.OnDayStart += HandleRunStart;
        GameEvents.OnRunEnded += HandleRunEnded;
        TutorGate.Released += HandleTutorReleased;
    }

    private void OnDisable()
    {
        GameEvents.OnHeroLeveledUp -= HandleLeveledUp;
        GameEvents.OnStatItemCollected -= HandleStatItem;
        GameEvents.OnRerollDiceCollected -= HandleRerollDice;
        GameEvents.OnDayStart -= HandleRunStart;
        GameEvents.OnRunEnded -= HandleRunEnded;
        TutorGate.Released -= HandleTutorReleased;
    }

    private CardCatalog Catalog => catalog != null ? catalog : catalog = CardCatalog.Load();
    private IReadOnlyList<CardDefinition> Pool => Catalog != null ? Catalog.cards : null;
    private static string HeroId => HeroController.Instance != null ? HeroController.Instance.GetType().Name : "Barbarian";
    private static int HeroLevelNow => HeroLevel.Instance != null ? HeroLevel.Instance.Level : 1;
    private static OfferRules Rules
    {
        get
        {
            var r = OfferRules.From(RunSettings.Current);
            r.map = MainMenuUI.CurrentRun != null ? MainMenuUI.CurrentRun.map : null; // mapas-desafio: oferta do começo
            r.mapStartOffer = MapCatalog.StartOfferOf(r.map);
            return r;
        }
    }

    public int LevelOf(CardDefinition card) => CardRules.LevelOf(owned, card);

    // Run nova: zera cartas, itens, filas e bônus.
    public void HandleRunStart()
    {
        owned.Clear();
        ownedItems.Clear();
        ownedStats.Clear();
        ownedUpgrades.Clear();
        PackPickedAt = -1f;
        mapStartGiven = false;
        pending.Clear();
        CloseOffer(resume: false);
        if (TimeManager.Instance != null) TimeManager.Instance.ResumeBy(this); // nenhuma pausa de cartas da run anterior
        var hero = HeroController.Instance;
        float oldMaxHealth = hero != null ? hero.EffectiveMaxHealth : 0f;
        HeroController.Cards.Reset();
        // Bug (análise 2026-12-13): o herói nasce antes deste reset e o InitCooldowns lia as cartas da run
        // anterior — a recarga do primário começava a run já reduzida. Recalcula tudo com as cartas zeradas.
        if (hero != null) hero.OnCardBonusesChanged(oldMaxHealth);
        rerollStock = PermanentBonuses.StartRerolls; // 1 + melhoria Reroll
        freeReroll = false;
        GameEvents.RerollsChanged(rerollStock);
        GameEvents.ItemsChanged();
    }

    // Mapas-desafio: assim que a especialização se resolve, abre a escolha do começo do mapa (1× por run).
    private void Update()
    {
        if (mapStartGiven) return;
        var run = MainMenuUI.CurrentRun;
        if (run == null || HeroController.Instance == null) return;
        if (GameStateManager.Instance == null || GameStateManager.Instance.CurrentState != GameState.Gameplay) return;
        var offer = MapCatalog.StartOfferOf(run.map);
        if (offer == MapStartOffer.None) { mapStartGiven = true; return; }
        if (!MapStartOfferRules.ShouldEnqueue(offer, RunSpecialization.IsSettled, mapStartGiven)) return;
        mapStartGiven = true;
        EnqueueOffer(OfferSource.MapStart);
    }

    private void HandleRunEnded(bool victory)
    {
        // Fim da run: fecha sem despausar o jogo por baixo do resumo (o menu reseta a pausa).
        pending.Clear();
        CloseOffer(resume: false);
    }

    private void HandleLeveledUp(int level) => Enqueue(new PendingOffer { source = OfferSource.LevelUp, level = level });

    // Loja permanente — Stat Item (cai de boss): entra na fila como qualquer oferta.
    private void HandleStatItem() => EnqueueOffer(OfferSource.StatItem);

    // Baú/mímico/vendedor (etapa 3): as cartas são sorteadas quando a oferta abrir.
    public void EnqueueOffer(OfferSource source) => Enqueue(new PendingOffer { source = source, level = HeroLevelNow });

    // Há ao menos 1 carta possível AGORA para essa fonte (o vendedor só aparece/funciona se sim).
    public bool CanOffer(OfferSource source)
    {
        CardRules.RollOffer(source, HeroLevelNow, Pool, owned, HeroId, RunSpecialization.Tags, 1, rng, Rules, probe);
        return probe.Count > 0;
    }

    private void Enqueue(PendingOffer offer)
    {
        pending.Enqueue(offer);
        if (!OfferOpen && !TutorGate.HoldsCards) OpenNext(); // tutor: cartas esperam a introdução + fala do mapa
    }

    private void HandleTutorReleased()
    {
        if (!OfferOpen && pending.Count > 0) OpenNext();
    }

    private void RollCurrent()
        => CardRules.RollOffer(current.source, current.level, Pool, owned, HeroId, RunSpecialization.Tags, CardsPerOffer, rng, Rules, currentOffer);

    private void OpenNext()
    {
        while (pending.Count > 0)
        {
            current = pending.Dequeue();
            RollCurrent();
            if (currentOffer.Count == 0) // nada possível (tudo no máximo / 6 itens): pula sem pausar
            {
                // Build completa (2026-12-10, usuário): subir de nível vira ouro, sem tela de cartas.
                if (current.source == OfferSource.LevelUp) XpGemPool.GrantGoldNow(RunSettings.Current.levelUpMaxedGold);
                continue;
            }

            ResetRerolls();
            var screen = CardScreenUI.Find();
            if (screen == null)
            {
                Debug.Log($"[HeroCards] Sem tela de cartas na cena — escolhida automaticamente: {currentOffer[0].title}.");
                Grant(currentOffer[0]);
                continue;
            }

            OfferOpen = true;
            if (TimeManager.Instance != null) TimeManager.Instance.PauseBy(this, forced: true);
            screen.Show(this);
            OfferReady?.Invoke(currentOffer);
            return;
        }
        CloseOffer(resume: true);
    }

    public bool Reroll()
    {
        if (!RerollAvailable || !RerollRules.Spend(ref rerollStock, ref freeReroll)) return false;
        RunStats.AddReroll(); // resumo da run
        GameEvents.RerollsChanged(rerollStock);
        // Pedido do usuário: o reroll troca as 3 cartas por outras (até as garantidas do 1º level up).
        previousOffer.Clear();
        previousOffer.AddRange(currentOffer);
        CardRules.RollOfferExcluding(current.source, current.level, Pool, owned, HeroId, RunSpecialization.Tags, CardsPerOffer, rng, Rules, previousOffer, currentOffer);
        var screen = CardScreenUI.Find();
        if (screen != null) screen.Show(this);
        OfferReady?.Invoke(currentOffer);
        return true;
    }

    public void Choose(CardDefinition card)
    {
        if (!OfferOpen || card == null || !currentOffer.Contains(card)) return;
        Grant(card);
        OfferOpen = false;
        OpenNext();
    }

    // The Void (evento Roleta): 1 carta da mesma mistura do baú, aplicada direto, sem abrir a tela. null = nada possível.
    public CardDefinition GrantRandomCard()
    {
        var roll = new List<CardDefinition>(1);
        CardRules.RollOffer(OfferSource.Chest, HeroLevelNow, Pool, owned, HeroId, RunSpecialization.Tags, 1, rng, Rules, roll);
        if (roll.Count == 0) return null;
        Grant(roll[0]);
        return roll[0];
    }

    // Sobe o nível da carta e recalcula os bônus.
    public void Grant(CardDefinition card)
    {
        if (card == null || string.IsNullOrEmpty(card.id)) return;
        var hero = HeroController.Instance;
        float oldMaxHealth = hero != null ? hero.EffectiveMaxHealth : 0f;
        owned[card.id] = Mathf.Min(card.maxLevel, CardRules.LevelOf(owned, card) + 1);
        if (card.kind == CardKind.Item && !ownedItems.Contains(card)) ownedItems.Add(card);
        if (card.kind == CardKind.Stat && !ownedStats.Contains(card)) ownedStats.Add(card);
        if (card.kind == CardKind.Upgrade && !ownedUpgrades.Contains(card)) ownedUpgrades.Add(card);
        if (card.stat == CardStat.Pack && PackPickedAt < 0f) PackPickedAt = DayTimer.Instance != null ? DayTimer.Instance.RunElapsed : 0f;
        HeroController.Cards.Recompute(Pool, owned);
        if (hero != null) hero.OnCardBonusesChanged(oldMaxHealth);
        Debug.Log($"[HeroCards] {card.title} -> nível {owned[card.id]}.");
        GameEvents.CardGranted(card.id, owned[card.id]);
        GameEvents.ItemsChanged(); // upgrades também: o painel BUILD mostra a linha deles
    }

    private void CloseOffer(bool resume)
    {
        bool wasOpen = OfferOpen;
        OfferOpen = false;
        currentOffer.Clear();
        var screen = CardScreenUI.Find();
        if (screen != null) screen.Hide();
        if (resume && TimeManager.Instance != null) TimeManager.Instance.ResumeBy(this);
        if (wasOpen || resume) OfferClosed?.Invoke();
    }
}
