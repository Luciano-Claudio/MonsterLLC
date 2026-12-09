using System.Collections;
using TMPro;
using UnityEngine;

// 2026-12-08 — card Random: no começo da run mostra "Aleatório: <mapa>" no topo da tela por 3 s (some em 0,5 s).
// Criado por código (sem mexer em cena); copia fonte/material/cor de um texto do HUD (ChakraPetch com contorno claro).
public class MapRevealUI : MonoBehaviour
{
    private const float Visible = 3f, Fade = 0.5f;

    // Domain reload OFF: tira antes de pôr, senão a assinatura dobra a cada Play.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Init()
    {
        GameEvents.OnDayStart -= HandleRunStart;
        GameEvents.OnDayStart += HandleRunStart;
    }

    private static void HandleRunStart()
    {
        var run = MainMenuUI.CurrentRun;
        if (run == null || !run.randomMap) return;
        var go = new GameObject("MapReveal");
        go.AddComponent<MapRevealUI>().Show(string.Format(UiStrings.MapRandomReveal.In(Loc.Ui), MapCatalog.DisplayName(run.map)));
    }

    private void Show(string message)
    {
        Sfx.Play(SoundId.MapReveal);
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;
        var scaler = gameObject.AddComponent<UnityEngine.UI.CanvasScaler>();
        scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);

        var textGo = new GameObject("Text", typeof(RectTransform));
        textGo.transform.SetParent(transform, false);
        var rect = (RectTransform)textGo.transform;
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(0f, -90f);
        rect.sizeDelta = new Vector2(900f, 80f);

        var text = textGo.AddComponent<TextMeshProUGUI>();
        var style = FindStyle();
        if (style != null) { text.font = style.font; text.fontSharedMaterial = style.fontSharedMaterial; text.color = style.color; }
        text.fontSize = 40;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        text.text = message;
        StartCoroutine(Run(text));
    }

    private static TMP_Text FindStyle()
    {
        TMP_Text fallback = null;
        foreach (var t in Object.FindObjectsByType<TMP_Text>(FindObjectsSortMode.None))
        {
            if (t.fontSharedMaterial != null && t.fontSharedMaterial.name.Contains("Light Outline")) return t;
            if (fallback == null && t.font != null && t.font.name.Contains("ChakraPetch")) fallback = t;
        }
        return fallback;
    }

    // Tempo sem escala: a tela de escolha de carta pausa o jogo logo no começo da run.
    // Só conta depois que a tela de carregamento some (a run começa por baixo dela).
    private IEnumerator Run(TMP_Text text)
    {
        text.alpha = 0f;
        while (LoadingScreenUI.Instance != null && LoadingScreenUI.Instance.IsShowing) yield return null;
        text.alpha = 1f;
        yield return new WaitForSecondsRealtime(Visible);
        for (float t = 0f; t < Fade; t += Time.unscaledDeltaTime)
        {
            text.alpha = 1f - t / Fade;
            yield return null;
        }
        Destroy(gameObject);
    }
}
