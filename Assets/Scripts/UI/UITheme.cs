using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 2026-12-04 — tema de UI escolhido pelo jogador (Classic, Crystal, Gold, Emerald, Silver...). Troca
// Image.sprite e as sprites de estado dos botões/toggles pela irmã no tema atual (UIThemeCatalog).
// Aplica sozinho em toda cena carregada; prefabs que nascem durante o jogo chamam Apply(gameObject)
// ao nascer (MonsterHealthBarUI); imagens animadas (Animator escreve a sprite todo frame, ex. os
// botões de atributo da loja) são re-tematizadas todo frame, depois do Animator.
public static class UITheme
{
    private const string PrefKey = "ui_theme";

    private static UIThemeCatalog catalog;
    private static string current;
    private static readonly List<Image> animated = new();
    private static readonly HashSet<Image> animatedSet = new();
    private static Runner runner;

    public static event System.Action<string> Changed;

    public static UIThemeCatalog Catalog
    {
        get { if (catalog == null) catalog = UIThemeCatalog.Load(); return catalog; }
    }

    public static string Current
    {
        get
        {
            if (current == null)
                current = Catalog != null ? Catalog.Resolve(KeyValueStore.GetPrefString(PrefKey, "")) : UIThemeCatalog.DefaultTheme;
            return current;
        }
    }

    // Domain reload OFF: nada sobra de um Play pro outro.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        catalog = null;
        current = null;
        animated.Clear();
        animatedSet.Clear();
        runner = null;
        Changed = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Boot()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        var go = new GameObject("[UITheme]") { hideFlags = HideFlags.HideInHierarchy };
        Object.DontDestroyOnLoad(go);
        runner = go.AddComponent<Runner>();
    }

    public static void Set(string theme)
    {
        if (Catalog == null) return;
        string resolved = Catalog.Resolve(theme);
        KeyValueStore.SetPrefString(PrefKey, resolved);
        KeyValueStore.SavePrefs();
        if (resolved == Current) return;
        current = resolved;
        ApplyAllLoaded();
        Changed?.Invoke(current);
    }

    public static void ApplyAllLoaded()
    {
        animated.Clear();
        animatedSet.Clear();
        for (int i = 0; i < SceneManager.sceneCount; i++) ApplyScene(SceneManager.GetSceneAt(i));
        if (runner != null) ApplyScene(runner.gameObject.scene); // DontDestroyOnLoad
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => ApplyScene(scene);

    private static void ApplyScene(Scene scene)
    {
        if (!scene.IsValid() || !scene.isLoaded) return;
        foreach (var root in scene.GetRootGameObjects()) Apply(root);
    }

    // Toda Image e todo Selectable abaixo de root (desativados também).
    public static void Apply(GameObject root)
    {
        if (root == null || Catalog == null) return;
        string theme = Current;
        foreach (var img in root.GetComponentsInChildren<Image>(true))
        {
            Swap(img, theme);
            if (IsUIAnimated(img) && animatedSet.Add(img)) animated.Add(img);
        }
        foreach (var sel in root.GetComponentsInChildren<Selectable>(true))
        {
            var st = sel.spriteState;
            st.highlightedSprite = Catalog.Swap(st.highlightedSprite, theme);
            st.pressedSprite = Catalog.Swap(st.pressedSprite, theme);
            st.selectedSprite = Catalog.Swap(st.selectedSprite, theme);
            st.disabledSprite = Catalog.Swap(st.disabledSprite, theme);
            sel.spriteState = st;
        }
    }

    // Só Animator DENTRO da UI (abaixo de um Canvas) troca sprite de Image — o Animator do monstro, acima
    // do Canvas da barra de vida dele, não conta (senão cada barra entraria na lista do frame).
    private static bool IsUIAnimated(Image img)
    {
        var anim = img.GetComponentInParent<Animator>(true);
        return anim != null && anim.GetComponentInParent<Canvas>(true) != null;
    }

    private static void Swap(Image img, string theme)
    {
        var target = Catalog.Swap(img.sprite, theme);
        if (target != img.sprite) img.sprite = target;
    }

    private class Runner : MonoBehaviour
    {
        private void LateUpdate()
        {
            if (animated.Count == 0 || Catalog == null) return;
            string theme = Current;
            for (int i = animated.Count - 1; i >= 0; i--)
            {
                var img = animated[i];
                if (img == null) { animated.RemoveAt(i); animatedSet.Remove(img); continue; }
                if (img.isActiveAndEnabled) Swap(img, theme);
            }
        }
    }
}
