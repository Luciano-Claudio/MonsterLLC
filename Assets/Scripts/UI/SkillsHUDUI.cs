using System;
using UnityEngine;
using UnityEngine.UI;

// Coordena a HUD de Skills inteira: troca os 3 Hability_Icon pros do herói certo e liga os 3
// botões (Right_Button_Mouse de Primary_Attack/Ultimate, Shift_Button) no HeroController na
// hora que o herói spawna — não dá pra arrastar isso no Inspector porque o HeroController só
// existe em runtime (instanciado por MainMenuUI.SpawnHero()).
public class SkillsHUDUI : MonoBehaviour
{
    [Serializable]
    private class HeroIconSet
    {
        public string heroName; // bate com RunState.hero / MainMenuUI.heroToSpawn (ex.: "Druid")
        public Sprite primary;
        public Sprite shift;
        public Sprite ultimate;
    }

    [Tooltip("1 entrada por herói — arraste os 3 ícones de Assets/Sprites/UI/UI_On_Game/Heros_Skills/<Herói>/ aqui.")]
    [SerializeField] private HeroIconSet[] heroIcons;

    [Header("Hability_Icon de cada skill")]
    [SerializeField] private Image primaryIcon;
    [SerializeField] private Image shiftIcon;
    [SerializeField] private Image ultimateIcon;
    // 2026-12-12 (usuário: "na Ultimate do Assassin aparece a bomba do Rogue"): o "Ussage" da Ultimate (aparece
    // enquanto ela está ativa) tem o PRÓPRIO Hability_Icon, que ninguém trocava — ficava no padrão da cena (bomba
    // do Rogue). Vazio = procura Ussage/Hability_Icon ao lado do ultimateIcon.
    [SerializeField] private Image ultimateInUseIcon;

    [Header("Botões (ligados ao herói na hora que ele spawna)")]
    [SerializeField] private Button primaryButton;
    [SerializeField] private Button shiftButton;
    [SerializeField] private Button ultimateButton;

    // Ícone "de fábrica" de cada slot (Attack.png/Shift.png do herói atual) — guardado assim
    // que o herói spawna, pra GameEvents.ActionIconOverrideChanged(slot, null) saber pra onde
    // voltar (ex.: Alce do Druid saindo da forma).
    private Sprite defaultPrimaryIcon;
    private Sprite defaultShiftIcon;
    private Sprite defaultUltimateIcon;

    private void Awake()
    {
        // Tooltips das skills (feedback alpha 0.3): hover nos 3 botões.
        AddHover(primaryButton, 0);
        AddHover(shiftButton, 1);
        AddHover(ultimateButton, 2);
    }

    private static void AddHover(Button button, int slot)
    {
        if (button == null) return;
        var hover = button.GetComponent<SkillHoverUI>();
        if (hover == null) hover = button.gameObject.AddComponent<SkillHoverUI>();
        hover.Setup(slot);
    }

    private void OnEnable()
    {
        GameEvents.OnHeroSpawned += HandleHeroSpawned;
        GameEvents.OnActionIconOverrideChanged += HandleActionIconOverrideChanged;
    }

    private void OnDisable()
    {
        GameEvents.OnHeroSpawned -= HandleHeroSpawned;
        GameEvents.OnActionIconOverrideChanged -= HandleActionIconOverrideChanged;
    }

    // Blood Mage Sacrifício (2026-12-12): sem vida para pagar o disparo, o botão do ataque fica escuro.
    private static readonly Color BlockedTint = new Color(0.35f, 0.35f, 0.35f, 1f);
    private HeroController spawnedHero;
    private bool shownBlocked;

    private void Update()
    {
        if (primaryIcon == null) return;
        bool blocked = spawnedHero != null && spawnedHero.IsPrimaryBlocked;
        if (blocked == shownBlocked) return;
        shownBlocked = blocked;
        primaryIcon.color = blocked ? BlockedTint : Color.white;
    }

    private void HandleHeroSpawned(Transform heroTransform)
    {
        ApplyIcons();

        var hero = heroTransform.GetComponent<HeroController>();
        if (hero == null) return;
        spawnedHero = hero;

        primaryButton.onClick.RemoveAllListeners();
        primaryButton.onClick.AddListener(() => hero.TryPrimaryAttack());

        shiftButton.onClick.RemoveAllListeners();
        shiftButton.onClick.AddListener(hero.TryUseSecondaryAbility);

        ultimateButton.onClick.RemoveAllListeners();
        ultimateButton.onClick.AddListener(hero.TryUseUltimateFromHud);
    }

    private void ApplyIcons()
    {
        string heroName = MainMenuUI.CurrentRun != null ? MainMenuUI.CurrentRun.hero : null;
        if (string.IsNullOrEmpty(heroName)) return;

        foreach (var set in heroIcons)
        {
            if (set.heroName != heroName) continue;

            if (primaryIcon != null) primaryIcon.sprite = set.primary;
            if (shiftIcon != null) shiftIcon.sprite = set.shift;
            SetUltimateSprite(set.ultimate);
            defaultPrimaryIcon = set.primary;
            defaultShiftIcon = set.shift;
            defaultUltimateIcon = set.ultimate;
            return;
        }
    }

    private void SetUltimateSprite(Sprite sprite)
    {
        if (ultimateIcon != null) ultimateIcon.sprite = sprite;
        if (ultimateInUseIcon == null && ultimateIcon != null && ultimateIcon.transform.parent != null)
            ultimateInUseIcon = ultimateIcon.transform.parent.Find("Ussage/Hability_Icon")?.GetComponent<Image>();
        if (ultimateInUseIcon != null) ultimateInUseIcon.sprite = sprite;
    }

    // slot: 0 = Primary_Attack, 1 = Shift, 2 = Ultimate (ver GameEvents.ActionIconOverrideChanged). icon
    // null = volta pro ícone de fábrica guardado em ApplyIcons().
    private void HandleActionIconOverrideChanged(int slot, Sprite icon)
    {
        switch (slot)
        {
            case 0:
                if (primaryIcon != null) primaryIcon.sprite = icon != null ? icon : defaultPrimaryIcon;
                break;
            case 1:
                if (shiftIcon != null) shiftIcon.sprite = icon != null ? icon : defaultShiftIcon;
                break;
            case 2:
                SetUltimateSprite(icon != null ? icon : defaultUltimateIcon);
                break;
        }
    }
}
