using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.Localization;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Localization.Pseudo;
using UnityEngine.Localization.Tables;
using UnityEngine.SceneManagement;

// Tradução, Fase 2 (docs/superpowers/plans/2026-12-07-traducao.md) — procura textos de cena (LocalizedStaticText,
// uma linha só) que cabem em inglês mas ESTOURAM a caixa em algum idioma, e liga o auto-ajuste da fonte só neles
// (máximo = tamanho atual, mínimo = o que o pior idioma precisa, nunca abaixo de 50%). Em inglês nada muda: o
// auto-ajuste só diminui quando o texto não cabe. Rodar de novo a cada idioma novo.
// Não mexe em cena com alteração não salva (pra não gravar edição do usuário). Backup em Temp/bak/l10n-fit/.
public static class L10nFitTexts
{
    private const float MinRatio = 0.5f;

    [MenuItem("Tools/Localization/Fit Overflowing Texts (dry run)")]
    public static void DryRunMenu() => Debug.Log(Run(false));

    [MenuItem("Tools/Localization/Fit Overflowing Texts (apply)")]
    public static void ApplyMenu() => Debug.Log(Run(true));

    public static string Run(bool apply)
    {
        var collection = LocalizationEditorSettings.GetStringTableCollection(Loc.UiTable);
        var tables = new List<StringTable>();
        foreach (var t in collection.StringTables)
        {
            var code = t.LocaleIdentifier.Code;
            if (code != "en" && !(LocalizationEditorSettings.GetLocale(code) is PseudoLocale)) tables.Add(t);
        }

        var log = new StringBuilder();
        int fixedCount = 0, stillTight = 0;
        if (apply) System.IO.Directory.CreateDirectory("Temp/bak/l10n-fit");

        foreach (var path in L10nSceneWire.Scenes)
        {
            var scene = SceneManager.GetSceneByPath(path);
            bool opened = false;
            if (!scene.isLoaded) { scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive); opened = true; }
            else if (apply && scene.isDirty) { log.AppendLine($"{path}: PULADA — cena com alteração não salva"); continue; }
            if (apply) System.IO.File.Copy(path, "Temp/bak/l10n-fit/" + System.IO.Path.GetFileName(path), true);
            int sceneFixed = 0;

            foreach (var root in scene.GetRootGameObjects())
            foreach (var loc in root.GetComponentsInChildren<LocalizedStaticText>(true))
            {
                var tmp = loc.GetComponent<TMP_Text>();
                if (tmp == null || tmp.enableAutoSizing || tmp.textWrappingMode != TextWrappingModes.NoWrap) continue;
                var rt = (RectTransform)tmp.transform;
                float width = rt.rect.width - tmp.margin.x - tmp.margin.z;
                if (width <= 1f) continue;
                float englishWidth = tmp.GetPreferredValues(loc.English, 100000f, 100000f).x;
                if (englishWidth > width * 1.02f) continue; // já estoura em inglês: é de propósito, não mexer

                float worst = 0f; string worstCode = null, worstText = null;
                foreach (var table in tables)
                {
                    var value = table.GetEntry(loc.Key)?.Value;
                    if (string.IsNullOrEmpty(value)) continue;
                    float w = tmp.GetPreferredValues(value, 100000f, 100000f).x;
                    if (w > worst) { worst = w; worstCode = table.LocaleIdentifier.Code; worstText = value; }
                }
                if (worst <= width * 1.02f) continue;

                float ratio = width / worst * 0.98f;
                bool tight = ratio < MinRatio;
                float min = Mathf.Max(1f, Mathf.Floor(tmp.fontSize * Mathf.Max(MinRatio, ratio)));
                string where = tmp.name;
                for (var p = tmp.transform.parent; p != null && where.Length < 80; p = p.parent) where = p.name + "/" + where;
                log.AppendLine($"  {where}: {tmp.fontSize}→mín {min} (pior: {worstCode} \"{worstText}\"){(tight ? " — AINDA APERTADO, encurtar a tradução" : "")}");
                if (tight) stillTight++;
                fixedCount++; sceneFixed++;
                if (apply)
                {
                    Undo.RecordObject(tmp, "Fit localized text");
                    tmp.fontSizeMax = tmp.fontSize;
                    tmp.fontSizeMin = min;
                    tmp.enableAutoSizing = true;
                    EditorUtility.SetDirty(tmp);
                }
            }

            if (apply && sceneFixed > 0) { EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); }
            if (opened) EditorSceneManager.CloseScene(scene, true);
            log.Insert(0, $"{path}: {sceneFixed} textos\n");
        }
        log.Insert(0, $"[L10nFitTexts] {(apply ? "APLICADO" : "simulação")}: ajustados={fixedCount} ainda apertados={stillTight}\n");
        return log.ToString();
    }
}
