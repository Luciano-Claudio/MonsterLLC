using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// 2026-12-04 — aba Controls. Todo PlayerControls do jogo nasce aqui (herói, interação, pausa, menu, bootstrap):
// cada cópia recebe as teclas que o jogador trocou (overrides em JSON no PlayerPrefs) e, quando ele troca uma
// tecla, TODAS as cópias vivas são atualizadas na hora — inclusive as já habilitadas. Quem liga/desliga cada
// cópia continua sendo o próprio script (pausa, herói...), igual antes.
public static class PlayerControlsFactory
{
    private const string PrefKey = "input.bindings";
    private static readonly List<System.WeakReference<PlayerControls>> live = new();

    public static event System.Action Changed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() { live.Clear(); Changed = null; }

    public static string SavedJson => KeyValueStore.GetPrefString(PrefKey, "");

    public static PlayerControls Create()
    {
        var controls = new PlayerControls();
        Apply(controls.asset);
        live.Add(new System.WeakReference<PlayerControls>(controls));
        return controls;
    }

    // A aba Controls troca as teclas numa cópia própria (desligada) e manda salvar a partir dela.
    public static void Save(InputActionAsset edited)
    {
        KeyValueStore.SetPrefString(PrefKey, edited.SaveBindingOverridesAsJson());
        KeyValueStore.SavePrefs();
        ApplyAll();
    }

    public static void ResetDefaults()
    {
        KeyValueStore.DeletePref(PrefKey);
        KeyValueStore.SavePrefs();
        ApplyAll();
    }

    public static void Apply(InputActionAsset asset)
    {
        asset.RemoveAllBindingOverrides();
        string json = SavedJson;
        if (!string.IsNullOrEmpty(json)) asset.LoadBindingOverridesFromJson(json);
        DropLockedOverrides(asset);
    }

    // Setinhas (2026-12-11): fixas no movimento. Save antigo que tenha posto uma setinha em outra ação (ou em
    // outra parte do movimento) volta para a tecla padrão daquela linha.
    private static void DropLockedOverrides(InputActionAsset asset)
    {
        foreach (var action in asset)
        {
            var bindings = action.bindings;
            for (int i = 0; i < bindings.Count; i++)
                if (!string.IsNullOrEmpty(bindings[i].overridePath) && ControlRules.IsLockedKey(bindings[i].overridePath))
                    action.RemoveBindingOverride(i);
        }
    }

    private static void ApplyAll()
    {
        for (int i = live.Count - 1; i >= 0; i--)
        {
            if (live[i].TryGetTarget(out var controls)) Apply(controls.asset);
            else live.RemoveAt(i);
        }
        Changed?.Invoke();
    }
}
