using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Tutorial novo (docs/superpowers/specs/2026-12-18-tutorial-design.md): a peça visual, montada NA CENA
// (UI_On_Game/Tutorial_Overlay) para o usuário mexer no visual. Escurece a tela com 4 painéis em volta de um
// buraco (moldura dourada pulsando), cartão de texto ao lado do buraco e aviso curto no topo. Quem decide o que
// aparece é o TutorialDirector. Tudo em tempo real (unscaled): o jogo fica pausado durante o cartão.
public class TutorialOverlayUI : MonoBehaviour
{
    [Header("Cartão + escurecido (pausa)")]
    [SerializeField] private CanvasGroup spotlight;
    [SerializeField] private RectTransform dimTop, dimBottom, dimLeft, dimRight;
    [SerializeField] private CanvasGroup frame;
    [SerializeField] private RectTransform card;
    [SerializeField] private TMP_Text cardText, counterText, nextLabel, skipLabel;
    [SerializeField] private RectTransform skipButton;
    [Tooltip("Espaço entre o buraco e a moldura/cartão.")]
    [SerializeField] private float holePadding = 14f, cardGap = 24f;

    [Header("Aviso curto (sem pausa)")]
    [SerializeField] private CanvasGroup toast;
    [SerializeField] private TMP_Text toastText;
    [SerializeField] private float toastSeconds = 5f;

    private RectTransform root;
    private Canvas canvas;
    private Rect? targetHole;
    private Rect shownHole;
    private bool hasShownHole;
    private float fadeIn, toastTime = -1f;
    private Vector2 toastHome;

    public bool CardOpen => spotlight != null && spotlight.gameObject.activeSelf;
    public bool ToastBusy => toastTime >= 0f;
    public RectTransform SkipButton => skipButton;

    private void Awake()
    {
        root = (RectTransform)transform;
        canvas = GetComponentInParent<Canvas>(true);
        if (toast != null) toastHome = ((RectTransform)toast.transform).anchoredPosition;
        foreach (var g in GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false; // nunca bloqueia o mouse do jogo
        HideCard();
        if (toast != null) toast.gameObject.SetActive(false);
    }

    private Vector2 Size => root.rect.size;
    private Rect ScreenRect => new Rect(0f, 0f, Size.x, Size.y);
    private Camera UiCamera => canvas == null || canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;

    // Retângulo de uma peça do HUD no espaço do overlay (origem no canto inferior esquerdo).
    public Rect RectOf(RectTransform rt)
    {
        var corners = new Vector3[4];
        rt.GetWorldCorners(corners);
        Vector2 a = ToLocal(RectTransformUtility.WorldToScreenPoint(UiCamera, corners[0]));
        Vector2 b = ToLocal(RectTransformUtility.WorldToScreenPoint(UiCamera, corners[2]));
        return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
    }

    // Quadrado em volta de um ponto do mundo (boss), no espaço do overlay.
    public Rect RectOfWorld(Vector3 world, Vector2 size)
    {
        var cam = Camera.main;
        if (cam == null) return new Rect(Size / 2f - size / 2f, size);
        Vector2 c = ToLocal(cam.WorldToScreenPoint(world));
        return new Rect(c - size / 2f, size);
    }

    private Vector2 ToLocal(Vector2 screen)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screen, UiCamera, out var local);
        return local + Size * root.pivot; // pivô → canto inferior esquerdo
    }

    // Área de clique maior que o texto (2026-12-19: "Pular" tem só 28 px de altura e o clique que errava por pouco
    // caía no cartão = "Próximo"; parecia que o botão não funcionava).
    // Em cima só 6 px: o botão "Próximo" fica logo acima (8 px de distância) e o "Pular" é checado primeiro.
    private const float SkipHitPadding = 16f, SkipHitPaddingTop = 6f;
    public bool PointerOverSkip(Vector2 screen)
    {
        if (skipButton == null || !skipButton.gameObject.activeInHierarchy) return false;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(skipButton, screen, UiCamera, out var local)) return false;
        var r = skipButton.rect;
        return local.x >= r.xMin - SkipHitPadding && local.x <= r.xMax + SkipHitPadding
            && local.y >= r.yMin - SkipHitPadding && local.y <= r.yMax + SkipHitPaddingTop;
    }

    // hole null = tela toda escura e cartão no centro.
    public void ShowCard(string text, string counter, string next, string skip, Rect? hole)
    {
        if (spotlight == null) return;
        bool wasOpen = CardOpen;
        spotlight.gameObject.SetActive(true);
        if (!wasOpen) { fadeIn = 0f; spotlight.alpha = 0f; hasShownHole = false; }
        if (cardText != null) cardText.text = text;
        if (counterText != null) { counterText.text = counter ?? ""; counterText.gameObject.SetActive(!string.IsNullOrEmpty(counter)); }
        if (nextLabel != null) nextLabel.text = next;
        if (skipLabel != null) skipLabel.text = skip ?? "";
        if (skipButton != null) skipButton.gameObject.SetActive(!string.IsNullOrEmpty(skip));
        SetHole(hole);
        Layout(true);
    }

    public void SetHole(Rect? hole) => targetHole = hole.HasValue ? SpotlightMath.Hole(new[] { hole.Value }, holePadding, ScreenRect) : (Rect?)null;

    public void HideCard()
    {
        if (spotlight != null) spotlight.gameObject.SetActive(false);
        targetHole = null;
        hasShownHole = false;
    }

    public void HideToast()
    {
        if (toast != null) toast.gameObject.SetActive(false);
        toastTime = -1f;
    }

    public void ShowToast(string text)
    {
        if (toast == null) return;
        if (toastText != null) toastText.text = text;
        toast.gameObject.SetActive(true);
        toastTime = 0f;
        Sfx.Play(SoundId.TutorOpen);
    }

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;
        if (CardOpen)
        {
            fadeIn = Mathf.Min(1f, fadeIn + dt / 0.2f);
            spotlight.alpha = fadeIn;
            if (frame != null) frame.alpha = 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 5f);
            Layout(false);
        }
        UpdateToast(dt);
    }

    // Buraco anda suave entre os passos (0,25 s); painéis escuros em volta; cartão ao lado.
    private void Layout(bool snapCard)
    {
        var screen = ScreenRect;
        Rect target = targetHole ?? new Rect(screen.center, Vector2.zero);
        if (!hasShownHole) { shownHole = target; hasShownHole = true; }
        else
        {
            float k = 1f - Mathf.Exp(-Time.unscaledDeltaTime * 14f);
            shownHole = Rect.MinMaxRect(Mathf.Lerp(shownHole.xMin, target.xMin, k), Mathf.Lerp(shownHole.yMin, target.yMin, k),
                Mathf.Lerp(shownHole.xMax, target.xMax, k), Mathf.Lerp(shownHole.yMax, target.yMax, k));
        }
        var h = shownHole;
        Place(dimTop, Rect.MinMaxRect(0f, h.yMax, screen.xMax, screen.yMax));
        Place(dimBottom, Rect.MinMaxRect(0f, 0f, screen.xMax, h.yMin));
        Place(dimLeft, Rect.MinMaxRect(0f, h.yMin, h.xMin, h.yMax));
        Place(dimRight, Rect.MinMaxRect(h.xMax, h.yMin, screen.xMax, h.yMax));
        if (frame != null)
        {
            frame.gameObject.SetActive(targetHole.HasValue);
            Place((RectTransform)frame.transform, h);
        }
        if (card != null)
        {
            Vector2 center = targetHole.HasValue ? SpotlightMath.CardCenter(target, card.rect.size, screen, cardGap) : screen.center;
            card.anchorMin = card.anchorMax = Vector2.zero;
            card.pivot = new Vector2(0.5f, 0.5f);
            card.anchoredPosition = center;
        }
    }

    private static void Place(RectTransform rt, Rect r)
    {
        if (rt == null) return;
        rt.anchorMin = rt.anchorMax = Vector2.zero;
        rt.pivot = Vector2.zero;
        rt.anchoredPosition = r.position;
        rt.sizeDelta = new Vector2(Mathf.Max(0f, r.width), Mathf.Max(0f, r.height));
    }

    // Aviso: desce do topo e aparece (0,25 s), fica, some (0,4 s).
    private void UpdateToast(float dt)
    {
        if (toastTime < 0f || toast == null) return;
        toastTime += dt;
        float inT = Mathf.Clamp01(toastTime / 0.25f);
        float outT = Mathf.Clamp01((toastTime - toastSeconds) / 0.4f);
        float ease = 1f - (1f - inT) * (1f - inT);
        toast.alpha = ease * (1f - outT);
        ((RectTransform)toast.transform).anchoredPosition = toastHome + new Vector2(0f, (1f - ease) * 40f);
        if (outT >= 1f) { toast.gameObject.SetActive(false); toastTime = -1f; }
    }
}
