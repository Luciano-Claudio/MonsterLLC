using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

// 2026-12-05 — painel de créditos: clicar num <link="url"> do texto abre a página (itch.io dos artistas).
// Funciona no WebGL também (Application.OpenURL abre em outra aba).
[RequireComponent(typeof(TMP_Text))]
public class CreditsLinks : MonoBehaviour, IPointerClickHandler
{
    private TMP_Text text;

    private void Awake() => text = GetComponent<TMP_Text>();

    public void OnPointerClick(PointerEventData eventData)
    {
        if (text == null) text = GetComponent<TMP_Text>();
        int i = TMP_TextUtilities.FindIntersectingLink(text, eventData.position, eventData.pressEventCamera);
        if (i < 0) return;
        string url = text.textInfo.linkInfo[i].GetLinkID();
        if (!string.IsNullOrEmpty(url)) Application.OpenURL(url);
    }
}
