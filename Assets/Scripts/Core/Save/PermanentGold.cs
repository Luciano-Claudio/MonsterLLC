using System.Collections.Generic;
using System.IO;
using UnityEngine;

// Gold permanente (2026-11-26) — moeda rara de qualquer monstro (RunSettings.goldDropChance), gasta
// fora da run (loja por herói, PermanentShop). Arquivo PRÓPRIO (profile.json): o save da run
// (save.json, SaveManager) é apagado quando o herói morre, o gold não pode ir junto.
// Salva a cada moeda — arquivo minúsculo, e um fechamento inesperado não perde o gold da run.
// Loja permanente (2026-11-27): o mesmo arquivo guarda os níveis comprados.
// Loja geral (2026-12-18): os níveis são da CONTA (lista única `upgrades`). Save antigo (shopVersion < 2, níveis
// por herói em `heroes`) devolve o ouro gasto pelos preços antigos (LegacyShopRefund) e zera, uma vez só.
public static class PermanentGold
{
    [System.Serializable]
    public class UpgradeLevel
    {
        public string id;
        public int level;
        public bool disabled;
    }

    [System.Serializable]
    public class HeroUpgradeLevels
    {
        public string heroKey;
        public List<UpgradeLevel> upgrades = new();
    }

    [System.Serializable]
    private class Profile
    {
        public long gold;
        public int shopVersion;
        public List<UpgradeLevel> upgrades = new();
        public List<HeroUpgradeLevels> heroes = new(); // só no save antigo (lido para devolver o ouro)
    }

    public const int ShopVersion = 2;

    private static string overridePath;
    private static Profile profile;

    private static string FilePath => overridePath ?? Path.Combine(Application.persistentDataPath, "profile.json");

    // Pacote alpha 0.2 (Task 10): no navegador o perfil mora no localStorage ("HeroShatter.profile"), que fica
    // entre builds novas no itch (o persistentDataPath muda a cada build). Testes (overridePath) e PC: arquivo.
    private const string StoreKey = "profile";
    private static bool BrowserStorage => KeyValueStore.UsesBrowserStorage && overridePath == null;

    private static string ReadRaw()
    {
        string fromFile = File.Exists(FilePath) ? File.ReadAllText(FilePath) : null;
        if (!BrowserStorage) return fromFile;
        string fromStore = KeyValueStore.GetString(StoreKey, null);
        string chosen = SaveMigrationRules.Choose(fromStore, fromFile);
        if (string.IsNullOrEmpty(fromStore) && !string.IsNullOrEmpty(chosen)) KeyValueStore.SetString(StoreKey, chosen); // migra o arquivo
        return chosen;
    }

    public static long Amount => Current.gold;

    private static Profile Current
    {
        get
        {
            if (profile != null) return profile;
            try
            {
                string json = ReadRaw();
                profile = string.IsNullOrEmpty(json) ? null : JsonUtility.FromJson<Profile>(json);
            }
            catch (System.Exception e)
            {
                // Revisão final: o arquivo estragado vira profile.json.corrupt ANTES de qualquer gravação
                // nova, senão a próxima moeda apagaria todo o gold e as melhorias de vez.
                Debug.LogWarning($"[PermanentGold] Não consegui ler {FilePath}: {e.Message}. Cópia em {FilePath}.corrupt");
                try
                {
                    if (BrowserStorage) KeyValueStore.SetString(StoreKey + ".corrupt", KeyValueStore.GetString(StoreKey, ""));
                    else File.Copy(FilePath, FilePath + ".corrupt", true);
                }
                catch (System.Exception) { }
                profile = null;
            }
            profile ??= new Profile();
            profile.heroes ??= new List<HeroUpgradeLevels>();
            profile.upgrades ??= new List<UpgradeLevel>();
            if (profile.shopVersion < ShopVersion) ConvertOldShop(profile);
            return profile;
        }
    }

    public static void Add(long amount)
    {
        if (amount <= 0) return;
        Current.gold += amount;
        Save();
        GameEvents.PermanentGoldChanged(Current.gold);
    }

    public static bool TrySpend(long amount)
    {
        if (amount < 0 || Current.gold < amount) return false;
        Current.gold -= amount;
        Save();
        GameEvents.PermanentGoldChanged(Current.gold);
        return true;
    }

    // Sorteio da moeda: roll em [0,1) abaixo da chance.
    public static bool RollsDrop(float chance, float roll) => roll < chance;

    // Save antigo -> loja geral: devolve o ouro de todos os heróis, zera e marca a versão (nunca devolve 2 vezes).
    private static void ConvertOldShop(Profile p)
    {
        bool hadOld = p.heroes.Count > 0;
        p.gold += LegacyShopRefund.Total(p.heroes);
        p.heroes.Clear();
        p.shopVersion = ShopVersion;
        if (hadOld) Save(p);
    }

    // ---- níveis da loja (PermanentShop), da conta ----
    public static UpgradeLevel FindLevel(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        foreach (var u in Current.upgrades)
            if (u != null && u.id == id) return u;
        return null;
    }

    public static UpgradeLevel GetOrAddLevel(string id)
    {
        var found = FindLevel(id);
        if (found != null) return found;
        var level = new UpgradeLevel { id = id };
        Current.upgrades.Add(level);
        return level;
    }

    public static void SaveProfile() => Save();

    private static void Save() => Save(Current);

    private static void Save(Profile data)
    {
        // Gravação atômica: escreve no .tmp e só então troca pelo arquivo real (queda no meio não estraga).
        if (BrowserStorage) { KeyValueStore.SetString(StoreKey, JsonUtility.ToJson(data, true)); return; }
        try
        {
            string tmp = FilePath + ".tmp";
            File.WriteAllText(tmp, JsonUtility.ToJson(data, true));
            if (File.Exists(FilePath)) File.Replace(tmp, FilePath, null);
            else File.Move(tmp, FilePath);
        }
        catch (System.Exception e) { Debug.LogWarning($"[PermanentGold] Não consegui salvar {FilePath}: {e.Message}"); }
    }

    // Testes: aponta para outro arquivo (null volta ao profile.json) e relê do disco.
    public static void UseFileForTests(string path)
    {
        overridePath = path;
        profile = null;
    }
}
