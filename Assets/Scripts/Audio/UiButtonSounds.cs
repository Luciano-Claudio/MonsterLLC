using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Sistema de som — todo botão de UI (inclusive os inativos, como os do popup de cartas) ganha clique e "passar o
// mouse" sem editar cena nem prefab: AttachAll roda a cada cena carregada (SoundHooks). Uma vez por botão.
public class UiButtonSounds : MonoBehaviour, IPointerEnterHandler
{
    private Button button;

    public static void AttachAll()
    {
        foreach (var b in Object.FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (b == null || b.GetComponent<UiButtonSounds>() != null) continue;
            b.gameObject.AddComponent<UiButtonSounds>().Bind(b);
        }
    }

    private void Bind(Button b)
    {
        button = b;
        button.onClick.AddListener(PlayClick);
    }

    private void OnDestroy()
    {
        if (button != null) button.onClick.RemoveListener(PlayClick);
    }

    private static void PlayClick() => Sfx.Play(SoundId.UiClick);

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (button != null && button.interactable)
            Sfx.Play(button.GetComponent<CardSlotUI>() != null ? SoundId.CardHover : SoundId.UiHover); // carta: som próprio
    }
}
