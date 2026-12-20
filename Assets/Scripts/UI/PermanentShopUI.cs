using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Loja permanente — o Stats_Painel do menu. Desde 2026-12-18 é UMA loja da conta
// (docs/superpowers/specs/2026-12-18-loja-geral-design.md), aberta pelo botão Upgrades do menu principal.
// Acha tudo pelo nome dentro do painel (mesmo padrão do MainMenuNavigationUI): o usuário monta e estiliza
// a cena, o código só preenche. Adicionado em tempo de execução pelo MainMenuNavigationUI.
//   Background/Text (TMP) (topo), Background/Sell_Everything,
//   Background/General/<buttonName>/{Name_Permanent_Stat, Background_icon/Image, Pips/Pip...},
//   Background/Background_Description/{Background_icon/Image, Name_Permanent_Stat, Level_Permanent_Stat,
//     Description_Permanent_Stat, Now_Next_Permanent_Stat, Value, Buy, Active}
public class PermanentShopUI : MonoBehaviour
{
    public const string GroupName = "General";
    private const float RefundConfirmSeconds = 3f;

    private IReadOnlyList<PermanentUpgradeDefinition> upgrades = new List<PermanentUpgradeDefinition>();
    private readonly Dictionary<PermanentUpgradeDefinition, Button> buttons = new();
    private readonly Dictionary<Image, Sprite> pipOffSprite = new();
    private bool wired;

    private Transform group;
    private Transform description;
    private Image descIcon;
    private TMP_Text descName, descText, descValue, descLevel, descNowNext;
    private TMP_Text refundLabel;
    private float refundArmedUntil = -1f;
    private Button buyButton;
    private Toggle activeToggle;
    private Sprite pipOnSprite;

    public PermanentUpgradeDefinition Selected { get; private set; }

    private void Wire()
    {
        if (wired) return;
        wired = true;
        group = FindDeep(transform, GroupName);
        description = FindDeep(transform, "Background_Description");
        if (description != null)
        {
            descIcon = description.Find("Background_icon/Image")?.GetComponent<Image>();
            descName = description.Find("Name_Permanent_Stat")?.GetComponent<TMP_Text>();
            descText = description.Find("Description_Permanent_Stat")?.GetComponent<TMP_Text>();
            descLevel = description.Find("Level_Permanent_Stat")?.GetComponent<TMP_Text>();
            descNowNext = description.Find("Now_Next_Permanent_Stat")?.GetComponent<TMP_Text>();
            descValue = description.Find("Value")?.GetComponent<TMP_Text>();
            buyButton = description.Find("Buy")?.GetComponent<Button>();
            activeToggle = description.Find("Active")?.GetComponent<Toggle>();
        }
        if (activeToggle != null && activeToggle.graphic is Image on) pipOnSprite = on.sprite;
        if (buyButton != null) buyButton.onClick.AddListener(Buy);
        if (activeToggle != null) activeToggle.onValueChanged.AddListener(OnActiveChanged);
        var sell = FindDeep(transform, "Sell_Everything");
        if (sell != null)
        {
            sell.GetComponent<Button>()?.onClick.AddListener(OnRefundClicked);
            refundLabel = sell.GetComponentInChildren<TMP_Text>(true);
            DisarmRefund();
        }
    }

    private void OnEnable() => GameEvents.OnPermanentGoldChanged += HandleGoldChanged;
    private void OnDisable() => GameEvents.OnPermanentGoldChanged -= HandleGoldChanged;
    private void HandleGoldChanged(long gold) => RefreshDescription();

    // Abre a loja da conta: os 16 upgrades do catálogo no grupo General, Dano selecionado.
    public void Open()
    {
        Wire();
        DisarmRefund();
        var header = transform.Find("Background/Text (TMP)")?.GetComponent<TMP_Text>();
        if (header != null) header.text = Loc.Ui(UiStrings.ShopHeader); // a cada abertura: o idioma pode ter mudado
        var catalog = PermanentUpgradeCatalog.Load();
        upgrades = catalog != null ? new List<PermanentUpgradeDefinition>(catalog.Shop) : new List<PermanentUpgradeDefinition>();

        buttons.Clear();
        if (group != null)
            foreach (var d in upgrades)
            {
                if (d == null) continue;
                var t = group.Find(d.buttonName);
                var button = t != null ? t.GetComponent<Button>() : null;
                if (button == null) { Debug.LogWarning($"[PermanentShopUI] Botão '{d.buttonName}' não achado em {GroupName}."); continue; }
                buttons[d] = button;
                var label = t.Find("Name_Permanent_Stat")?.GetComponent<TMP_Text>();
                if (label != null) label.text = Loc.ShopTitle(d);
                var captured = d;
                button.onClick.RemoveAllListeners();
                button.onClick.AddListener(() => Select(captured));
            }

        RefreshAllPips();
        PermanentUpgradeDefinition first = null;
        foreach (var d in upgrades) if (d != null && d.stat == PermanentStat.Damage) { first = d; break; }
        Select(first ?? (upgrades.Count > 0 ? upgrades[0] : null));
    }

    public void Select(PermanentUpgradeDefinition d)
    {
        Selected = d;
        KeepSelectedVisual();
        RefreshDescription();
    }

    public void Buy()
    {
        if (Selected == null) return;
        if (PermanentShop.Buy(Selected)) { RefreshPips(Selected); Sfx.Play(SoundId.UiPurchase); Sfx.Play(SoundId.UiPurchaseCoins); }
        else Sfx.Play(SoundId.UiError); // sistema de som: sem ouro / no máximo
        RefreshDescription();
        KeepSelectedVisual();
    }

    // Reembolsar pede um 2º clique em até 3 s (o rótulo vira "Clique de novo para reembolsar").
    private void OnRefundClicked()
    {
        if (Time.unscaledTime <= refundArmedUntil) { DisarmRefund(); RefundAll(); return; }
        refundArmedUntil = Time.unscaledTime + RefundConfirmSeconds;
        if (refundLabel != null) refundLabel.text = Loc.Ui(UiStrings.ShopRefundConfirm);
    }

    private void DisarmRefund()
    {
        refundArmedUntil = -1f;
        if (refundLabel != null) refundLabel.text = Loc.Ui(UiStrings.ShopRefund);
    }

    public void RefundAll()
    {
        PermanentShop.RefundAll(upgrades);
        RefreshAllPips();
        RefreshDescription();
        KeepSelectedVisual();
    }

    private void OnActiveChanged(bool on)
    {
        if (Selected == null) return;
        if (PermanentShop.IsActive(Selected.id) != on) PermanentShop.SetActive(Selected.id, on);
        KeepSelectedVisual();
    }

    private void RefreshDescription()
    {
        if (Selected == null || description == null) return;
        if (descIcon != null) descIcon.sprite = Selected.icon;
        if (descName != null) descName.text = Loc.ShopTitle(Selected);
        if (descText != null) descText.text = Loc.ShopDescription(Selected);
        int level = PermanentShop.Level(Selected.id);
        int price = PermanentShop.NextPrice(Selected, level);
        bool maxed = price < 0;
        if (descLevel != null) descLevel.text = string.Format(Loc.Ui(UiStrings.ShopLevel), level, Selected.maxLevel);
        if (descNowNext != null) descNowNext.text = PermanentShopText.NowNext(Selected, level, Loc.Ui);
        if (descValue != null)
        {
            descValue.gameObject.SetActive(!maxed);
            if (!maxed) descValue.text = price.ToString();
        }
        if (buyButton != null)
        {
            buyButton.gameObject.SetActive(!maxed);
            buyButton.interactable = !maxed && PermanentShop.CanBuy(Selected);
        }
        if (activeToggle != null)
        {
            activeToggle.gameObject.SetActive(maxed);
            if (maxed) activeToggle.SetIsOnWithoutNotify(PermanentShop.IsActive(Selected.id));
        }
    }

    private void RefreshAllPips()
    {
        foreach (var kv in buttons) RefreshPips(kv.Key);
    }

    // Pips: exatamente maxLevel visíveis; os comprados com o sprite "ligado" do Toggle Active.
    private void RefreshPips(PermanentUpgradeDefinition d)
    {
        if (!buttons.TryGetValue(d, out var button)) return;
        var pips = button.transform.Find("Pips");
        if (pips == null) return;
        int level = PermanentShop.Level(d.id);
        for (int i = 0; i < pips.childCount; i++)
        {
            var pip = pips.GetChild(i);
            pip.gameObject.SetActive(i < d.maxLevel);
            var image = pip.GetComponent<Image>();
            if (image == null) continue;
            if (!pipOffSprite.ContainsKey(image)) pipOffSprite[image] = image.sprite;
            image.sprite = i < level && pipOnSprite != null ? pipOnSprite : pipOffSprite[image];
        }
    }

    // O botão escolhido fica no estado Selected até o jogador escolher outro (Buy e Toggle não tiram).
    private void KeepSelectedVisual()
    {
        if (Selected == null || !buttons.TryGetValue(Selected, out var button)) return;
        var es = EventSystem.current;
        if (es != null && es.currentSelectedGameObject != button.gameObject) es.SetSelectedGameObject(button.gameObject);
    }

    private void LateUpdate()
    {
        if (refundArmedUntil > 0f && Time.unscaledTime > refundArmedUntil) DisarmRefund();
        if (Selected != null) KeepSelectedVisual();
    }

    private static Transform FindDeep(Transform t, string name)
    {
        if (t.name == name) return t;
        foreach (Transform c in t)
        {
            var r = FindDeep(c, name);
            if (r != null) return r;
        }
        return null;
    }
}
