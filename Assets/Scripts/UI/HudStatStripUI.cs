using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// UI fase 4 (2026-12-18 — docs/superpowers/specs/2026-12-18-ui-fase4-hud-valores-design.md): chips (ícone + número) dos
// valores que o jogador não vê em outro lugar, logo acima da vida. Número ao vivo (armadura sobe e desce com
// Multidão etc.), pisca quando melhora; hover = popup com cada fonte (HudStatSources).
// Posto na cena em UI_On_Game/Hud_Stats com os 13 chips JÁ na cena (Stat_Damage, Stat_Armor...): para trocar um ícone,
// selecione Hud_Stats/Stat_<valor>/Icon e mude o Source Image. Tamanho/espaço dos chips: GridLayoutGroup do Hud_Stats.
// Chip que faltar na cena é criado em Play (sem ícone). Chip escondido não deixa buraco (o Grid ignora inativos).
public class HudStatStripUI : MonoBehaviour
{
    [SerializeField] private Sprite chipBackground;
    [SerializeField] private float chipBackgroundPixelsPerUnit = 2.9f;
    [SerializeField] private TMP_FontAsset font;
    [SerializeField] private Material fontMaterial;
    [SerializeField] private float iconSize = 36f;
    [SerializeField] private float fontSize = 26f;

    private const float Refresh = 0.25f, PulseTime = 0.35f;
    private static readonly Color Normal = Color.white, Better = new(1f, 0.85f, 0.4f);

    private class Chip
    {
        public HudStat stat;
        public GameObject root;
        public TMP_Text value;
        public float last = float.NaN, pulse;
    }

    private Chip[] chips;
    private CanvasGroup group;
    private float nextRefresh;

    private void Awake()
    {
        group = GetComponent<CanvasGroup>();
        if (group == null) group = gameObject.AddComponent<CanvasGroup>();
        chips = new Chip[HudStats.Order.Length];
        for (int i = 0; i < chips.Length; i++)
        {
            var stat = HudStats.Order[i];
            var found = transform.Find(ChipName(stat));
            var root = found != null ? found.gameObject : BuildChip(transform, stat, null, font, fontMaterial, iconSize, fontSize, chipBackground, chipBackgroundPixelsPerUnit);
            var hover = root.GetComponent<HudStatHoverUI>();
            if (hover == null) hover = root.AddComponent<HudStatHoverUI>();
            hover.Setup(stat);
            var value = root.transform.Find("Value");
            chips[i] = new Chip { stat = stat, root = root, value = value != null ? value.GetComponent<TMP_Text>() : root.GetComponentInChildren<TMP_Text>(true) };
            root.SetActive(false);
        }
    }

    public static string ChipName(HudStat stat) => "Stat_" + stat;

    // Monta um chip (fundo + Icon + Value). Usado em Play para chip que faltar e pela eval que põe os chips na cena.
    public static GameObject BuildChip(Transform parent, HudStat stat, Sprite iconSprite, TMP_FontAsset font, Material fontMaterial,
        float iconSize, float fontSize, Sprite chipBackground, float chipBackgroundPixelsPerUnit)
    {
        var root = new GameObject(ChipName(stat), typeof(RectTransform), typeof(Image));
        root.transform.SetParent(parent, false);
        var bg = root.GetComponent<Image>();
        if (chipBackground != null) { bg.sprite = chipBackground; bg.type = Image.Type.Sliced; bg.pixelsPerUnitMultiplier = chipBackgroundPixelsPerUnit; }
        else bg.color = new Color(0.08f, 0.05f, 0.04f, 0.72f);
        bg.raycastTarget = true; // recebe o hover

        var icon = new GameObject("Icon", typeof(RectTransform), typeof(Image));
        var irt = (RectTransform)icon.transform;
        irt.SetParent(root.transform, false);
        irt.anchorMin = irt.anchorMax = irt.pivot = new Vector2(0f, 0.5f);
        irt.anchoredPosition = new Vector2(6f, 0f);
        irt.sizeDelta = new Vector2(iconSize, iconSize);
        var img = icon.GetComponent<Image>();
        img.sprite = iconSprite;
        img.preserveAspect = true;
        img.raycastTarget = false;
        if (img.sprite == null) img.color = new Color(1f, 1f, 1f, 0f);

        var text = new GameObject("Value", typeof(RectTransform));
        var trt = (RectTransform)text.transform;
        trt.SetParent(root.transform, false);
        trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
        trt.offsetMin = new Vector2(iconSize + 10f, 0f); trt.offsetMax = new Vector2(-6f, 0f);
        var tmp = text.AddComponent<TextMeshProUGUI>();
        if (font != null) tmp.font = font;
        if (fontMaterial != null) tmp.fontSharedMaterial = fontMaterial;
        tmp.fontSize = fontSize;
        tmp.enableAutoSizing = true; tmp.fontSizeMin = 14f; tmp.fontSizeMax = fontSize;
        tmp.alignment = TextAlignmentOptions.MidlineLeft;
        tmp.color = Normal;
        tmp.raycastTarget = false;
        tmp.text = "+0%"; // exemplo no Editor; em Play vira o valor de verdade
        root.AddComponent<HudStatHoverUI>().Setup(stat);
        return root;
    }

    private void Update()
    {
        float now = Time.unscaledTime;
        foreach (var c in chips) if (c.pulse > 0f) Animate(c, now);
        if (now < nextRefresh) return;
        nextRefresh = now + Refresh;

        var hero = HeroController.Instance;
        var values = HeroStatSnapshot.Of(hero);
        group.alpha = values == null ? 0f : 1f;
        if (values == null) return;
        var v = values.Value;
        float shield = hero.ShieldAmount;
        foreach (var c in chips)
        {
            bool show = HudStats.Visible(c.stat, v, shield);
            if (c.root.activeSelf != show) c.root.SetActive(show);
            if (!show) { c.last = float.NaN; continue; }
            c.value.text = HudStats.Value(c.stat, v, shield);
            float raw = Raw(c.stat, v, shield);
            if (!float.IsNaN(c.last) && raw > c.last + 0.0005f) c.pulse = now + PulseTime; // melhorou: pisca
            c.last = raw;
        }
    }

    private static void Animate(Chip c, float now)
    {
        float left = c.pulse - now;
        if (left <= 0f) { c.pulse = 0f; c.root.transform.localScale = Vector3.one; c.value.color = Normal; return; }
        float k = left / PulseTime; // 1 → 0
        c.root.transform.localScale = Vector3.one * (1f + 0.15f * k);
        c.value.color = Color.Lerp(Normal, Better, k);
    }

    // "Quanto maior, melhor" — só para decidir quando piscar.
    private static float Raw(HudStat s, HeroStatValues v, float shield) => s switch
    {
        HudStat.Damage => v.damage,
        HudStat.CritChance => v.critChance,
        HudStat.CritDamage => v.critMultiplier,
        HudStat.Armor => 1f - v.damageTaken,
        HudStat.Shield => shield,
        HudStat.Cooldown => -v.cooldown,
        HudStat.MoveSpeed => v.speed,
        HudStat.Area => v.area,
        HudStat.Regen => v.regenPerSecond,
        HudStat.Lifesteal => v.lifesteal,
        HudStat.Magnet => v.magnet,
        HudStat.Xp => v.xp,
        _ => v.gold,
    };
}
