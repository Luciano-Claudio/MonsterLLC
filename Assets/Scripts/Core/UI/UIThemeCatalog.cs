using System.Collections.Generic;
using UnityEngine;

// 2026-12-04 — tema de UI escolhido pelo jogador. Cada subpasta de Assets/Sprites/UI/UI_On_Game é um
// tema (Classic, Crystal, Gold, Emerald, Silver...) com os MESMOS arquivos e fatias, só com outras cores.
// Este asset é GERADO pelo editor (UIThemeCatalogBuilder) sempre que essas pastas mudam — não editar à
// mão. A troca é pela chave "arquivo/fatia": qualquer sprite de qualquer tema acha a irmã em outro tema.
public class UIThemeCatalog : ScriptableObject
{
    public const string DefaultTheme = "Classic";
    public const string ResourcePath = "UIThemeCatalog";

    [System.Serializable]
    public class Theme
    {
        public string name;
        public List<Sprite> sprites = new();
    }

    public List<Theme> themes = new();

    private Dictionary<Sprite, string> keyOf;
    private Dictionary<string, Dictionary<string, Sprite>> byTheme;
    private List<string> names;

    public static UIThemeCatalog Load() => Resources.Load<UIThemeCatalog>(ResourcePath);

    public static string KeyFor(Sprite s) => s == null ? null : (s.texture != null ? s.texture.name : "") + "/" + s.name;

    public IReadOnlyList<string> ThemeNames { get { Index(); return names; } }

    public bool Has(string theme) { Index(); return theme != null && byTheme.ContainsKey(theme); }

    // Tema salvo que não existe mais (pasta apagada/renomeada) volta pro Classic.
    public string Resolve(string saved) => Has(saved) ? saved : DefaultTheme;

    public bool IsThemed(Sprite s) { Index(); return s != null && keyOf.ContainsKey(s); }

    // A sprite equivalente no tema pedido. Sprite fora dos temas, ou fatia que falta no tema: devolve a própria.
    public Sprite Swap(Sprite current, string theme)
    {
        Index();
        if (current == null || !keyOf.TryGetValue(current, out var key)) return current;
        if (theme == null || !byTheme.TryGetValue(theme, out var map)) return current;
        return map.TryGetValue(key, out var target) && target != null ? target : current;
    }

    // Invalida os índices (o gerador chama depois de reescrever a lista).
    public void Rebuild() { keyOf = null; byTheme = null; names = null; }

    private void OnEnable() => Rebuild();

    private void Index()
    {
        if (byTheme != null) return;
        keyOf = new Dictionary<Sprite, string>();
        byTheme = new Dictionary<string, Dictionary<string, Sprite>>();
        names = new List<string>();
        foreach (var t in themes)
        {
            if (t == null || string.IsNullOrEmpty(t.name) || byTheme.ContainsKey(t.name)) continue;
            var map = new Dictionary<string, Sprite>();
            byTheme[t.name] = map;
            names.Add(t.name);
            if (t.sprites == null) continue;
            foreach (var s in t.sprites)
            {
                if (s == null) continue;
                string key = KeyFor(s);
                map[key] = s;
                keyOf[s] = key;
            }
        }
    }
}
