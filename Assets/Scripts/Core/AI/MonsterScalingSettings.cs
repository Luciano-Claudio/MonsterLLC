using UnityEngine;

// D9.6a — tabela por tier editável (docs/superpowers/specs/2026-11-22-d9-6ab-monstros-xp-nivel-design.md, 3.1).
// Fica em Resources/MonsterScalingSettings.asset. O jogo carrega no boot (SystemsBootstrap) e o
// botão "Aplicar nos prefabs" (Editor) usa a mesma tabela. Sem o asset, valem os padrões do
// código (MonsterScaling), que são os testados.
[CreateAssetMenu(fileName = "MonsterScalingSettings", menuName = "MonsterLLC/Monster Scaling Settings")]
public class MonsterScalingSettings : ScriptableObject
{
    [Tooltip("Vida do melee típico por tier (índice 0 = T1).")]
    public float[] tierHealth = { 39f, 120f, 380f, 1600f, 3800f, 6900f, 8700f, 13000f, 19000f, 26000f };
    [Tooltip("Dano do melee típico por tier (índice 0 = T1).")]
    public float[] tierDamage = { 17f, 34f, 67f, 140f, 190f, 250f, 300f, 360f, 420f, 450f };
    [Tooltip("XP por kill de um monstro comum, por tier (índice 0 = T1).")]
    public int[] tierXp = { 1, 4, 15, 50, 160, 500, 1500, 4500, 13000, 38000 };

    [Tooltip("Gravado pelo botão Aplicar: a tabela de dano usada na última aplicação. Os campos \"por segundo\" (venenos, poças) escalam só pela diferença entre a tabela atual e esta — rodar de novo com a mesma tabela não muda nada. Vazio = nunca aplicado (base = T1).")]
    public float[] appliedTierDamage = new float[0];

    public static MonsterScalingSettings Load() => Resources.Load<MonsterScalingSettings>("MonsterScalingSettings");

    // Copia a tabela pro MonsterScaling (índice 0 do MonsterScaling é "sem uso").
    public void ApplyToRuntime()
    {
        MonsterScaling.SetTables(Prepend(tierHealth), Prepend(tierDamage), PrependInt(tierXp));
        // 2026-12-25: o que os prefabs guardam; o dano de quem nasce é corrigido pela diferença (SpawnDamageFactor).
        if (appliedTierDamage != null && appliedTierDamage.Length == 10) MonsterScaling.SetBakedDamage(Prepend(appliedTierDamage));
    }

    private static float[] Prepend(float[] src)
    {
        var dst = new float[src.Length + 1];
        System.Array.Copy(src, 0, dst, 1, src.Length);
        return dst;
    }

    private static int[] PrependInt(int[] src)
    {
        var dst = new int[src.Length + 1];
        System.Array.Copy(src, 0, dst, 1, src.Length);
        return dst;
    }
}
