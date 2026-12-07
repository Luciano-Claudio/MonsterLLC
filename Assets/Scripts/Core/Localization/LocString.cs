// Tradução, Fase 1 (docs/superpowers/plans/2026-12-07-traducao.md) — uma frase de UI montada no código: chave
// na tabela "UI Text" + o inglês. Regras do Core recebem um tradutor opcional (Func<LocString, string>); sem
// ele (testes, Editor), sai o inglês. A UI passa Loc.Ui.
public readonly struct LocString
{
    public readonly string Key;
    public readonly string English;

    public LocString(string key, string english)
    {
        Key = key;
        English = english;
    }

    public string In(System.Func<LocString, string> translate) => translate == null ? English : translate(this);
}
