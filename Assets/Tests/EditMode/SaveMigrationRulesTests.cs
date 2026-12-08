using NUnit.Framework;

// Pacote alpha 0.2 (Task 10): no navegador o perfil passa a morar no localStorage; na 1ª leitura, se o
// localStorage ainda está vazio, vale o arquivo antigo (e ele é copiado pra lá).
public class SaveMigrationRulesTests
{
    [Test] public void LocalStorageTemPrioridade() => Assert.AreEqual("a", SaveMigrationRules.Choose("a", "b"));
    [Test] public void SemLocalStorage_usaOArquivo() => Assert.AreEqual("b", SaveMigrationRules.Choose("", "b"));
    [Test] public void SemNada_devolveNull() => Assert.IsNull(SaveMigrationRules.Choose(null, null));
}
