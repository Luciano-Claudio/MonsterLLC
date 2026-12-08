// Pacote alpha 0.2 (Task 10): qual cópia do perfil vale — a do localStorage (sobrevive a builds novas no itch)
// tem prioridade; vazia, vale o arquivo antigo do persistentDataPath; nenhuma, perfil novo (null).
public static class SaveMigrationRules
{
    public static string Choose(string fromStore, string fromLegacyFile)
    {
        if (!string.IsNullOrEmpty(fromStore)) return fromStore;
        if (!string.IsNullOrEmpty(fromLegacyFile)) return fromLegacyFile;
        return null;
    }
}
