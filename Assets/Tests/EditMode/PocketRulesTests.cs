using NUnit.Framework;

// 2026-12-09 (usuário): monstros presos em bolsão fechado. pathPossible: true/false = o A* sabe; null = não deu pra saber.
public class PocketRulesTests
{
    [Test]
    public void Spawn_without_path_to_hero_is_rejected()
    {
        Assert.IsFalse(PocketRules.SpawnAllowed(pathPossible: false));
        Assert.IsTrue(PocketRules.SpawnAllowed(pathPossible: true));
    }

    [Test]
    public void Spawn_is_allowed_when_reachability_is_unknown()
    {
        Assert.IsTrue(PocketRules.SpawnAllowed(pathPossible: null), "sem grafo/nó: comportamento de antes");
    }

    [Test]
    public void Stuck_off_screen_repositions_as_before()
    {
        Assert.IsTrue(PocketRules.Reposition(wantsReposition: true, onScreen: false, pathPossible: null));
        Assert.IsFalse(PocketRules.Reposition(wantsReposition: false, onScreen: false, pathPossible: false));
    }

    [Test]
    public void Stuck_on_screen_repositions_only_without_path()
    {
        Assert.IsTrue(PocketRules.Reposition(wantsReposition: true, onScreen: true, pathPossible: false));
        Assert.IsFalse(PocketRules.Reposition(wantsReposition: true, onScreen: true, pathPossible: true), "tem saída: a rota resolve");
        Assert.IsFalse(PocketRules.Reposition(wantsReposition: true, onScreen: true, pathPossible: null));
        Assert.IsFalse(PocketRules.Reposition(wantsReposition: false, onScreen: true, pathPossible: false));
    }
}
