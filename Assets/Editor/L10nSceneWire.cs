using System.Collections.Generic;
using System.Linq;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.Localization;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Localization.Tables;
using UnityEngine.SceneManagement;

// Tradução, Fase 1 (docs/superpowers/plans/2026-12-07-traducao.md) — liga os textos FIXOS das cenas à tabela
// "UI Text" com LocalizedStaticText (que nunca sobrescreve texto escrito pelo código).
// - Pula: a logo (objeto "Logo"), texto com menos de 2 letras (números, "4.1k", tecla solta), texto que já tem o
//   componente.
// - Chave: reaproveita a chave existente com o MESMO inglês (ex.: menu.new_game); senão txt.<texto>.
// - Só grava a cena se algo mudou. Backup antes (Temp/bak/l10n/).
public static class L10nSceneWire
{
    public static readonly string[] Scenes = { "Assets/Scenes/Main_Menu.unity", "Assets/Scenes/_TestScene.unity" };

    [MenuItem("Tools/Localization/Wire Scene Texts (dry run)")]
    public static void DryRunMenu() => Debug.Log(Run(false));

    [MenuItem("Tools/Localization/Wire Scene Texts (apply)")]
    public static void ApplyMenu() => Debug.Log(Run(true));

    private static bool IsLogo(Transform t)
    {
        for (var p = t; p != null; p = p.parent) if (p.name == "Logo") return true;
        return false;
    }

    public static string Run(bool apply)
    {
        var collection = LocalizationEditorSettings.GetStringTableCollection("UI Text");
        var english = (StringTable)collection.GetTable("en");
        var keyByEnglish = new Dictionary<string, string>();
        foreach (var shared in collection.SharedData.Entries)
        {
            var value = english.GetEntry(shared.Id)?.Value;
            if (!string.IsNullOrEmpty(value) && !keyByEnglish.ContainsKey(value)) keyByEnglish[value] = shared.Key;
        }

        var log = new StringBuilder();
        int wired = 0, newKeys = 0, skipped = 0;
        if (apply) System.IO.Directory.CreateDirectory("Temp/bak/l10n");

        foreach (var path in Scenes)
        {
            var scene = SceneManager.GetSceneByPath(path);
            bool opened = false;
            if (!scene.isLoaded) { scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive); opened = true; }
            if (apply) System.IO.File.Copy(path, "Temp/bak/l10n/" + System.IO.Path.GetFileName(path), true);
            int sceneWired = 0;

            foreach (var root in scene.GetRootGameObjects())
            foreach (var t in root.GetComponentsInChildren<TMP_Text>(true))
            {
                if (t.GetComponent<LocalizedStaticText>() != null) continue;
                string text = t.text;
                // Créditos com link (nome de artista) nunca se traduzem.
                if (IsLogo(t.transform) || !LocText.HasLetters(text) || text.Contains("<link")) { skipped++; continue; }

                if (!keyByEnglish.TryGetValue(text, out string key))
                {
                    key = LocText.KeyFor("txt", text);
                    string baseKey = key; int n = 2;
                    while (collection.SharedData.Contains(key) && english.GetEntry(key)?.Value != text) key = baseKey + "_" + n++;
                    keyByEnglish[text] = key;
                    newKeys++;
                    if (apply && !collection.SharedData.Contains(key)) english.AddEntry(key, text);
                    log.AppendLine($"  nova chave {key} = \"{text.Replace("\n", "\\n")}\"");
                }

                if (apply) t.gameObject.AddComponent<LocalizedStaticText>().Setup(key, text);
                wired++; sceneWired++;
            }

            if (apply && sceneWired > 0) { EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); }
            if (opened) EditorSceneManager.CloseScene(scene, true);
            log.Insert(0, $"{path}: {sceneWired} textos\n");
        }

        if (apply)
        {
            EditorUtility.SetDirty(english);
            EditorUtility.SetDirty(collection.SharedData);
            AssetDatabase.SaveAssets();
        }
        log.Insert(0, $"[L10nSceneWire] {(apply ? "APLICADO" : "simulação")}: ligados={wired} chaves novas={newKeys} pulados={skipped}\n");
        return log.ToString();
    }
}
