#if UNITY_EDITOR
using UnityEditor;

// Trailer: se uma gravação for cortada no meio (Play parado antes do fim), devolve Auto Play, tutorial e o save real
// assim que o Editor volta do Play.
[InitializeOnLoad]
static class TrailerRestore
{
    static TrailerRestore()
    {
        EditorApplication.playModeStateChanged += s => { if (s == PlayModeStateChange.EnteredEditMode) TrailerDirector.RestoreIfPending(); };
    }
}
#endif
