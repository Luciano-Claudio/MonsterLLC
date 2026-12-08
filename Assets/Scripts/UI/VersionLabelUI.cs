using TMPro;
using UnityEngine;

// Pacote alpha 0.2 (Task 11): versão no canto inferior direito do menu ("Alpha 0.2"), lida do bundleVersion
// (Project Settings > Player > Version). A cada build nova, subir o bundleVersion.
[RequireComponent(typeof(TMP_Text))]
public class VersionLabelUI : MonoBehaviour
{
    public const string Prefix = "Alpha ";

    public static string Label(string version) => Prefix + version;

    private void Awake() => GetComponent<TMP_Text>().text = Label(Application.version);
}
