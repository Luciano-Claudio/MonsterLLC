using UnityEngine;

// Etapas 1+2 (docs/superpowers/specs/2026-11-24-etapas-1-2-run-25min-cartas-design.md, 6.2) — nível
// do herói numa run de 25 min. Subir de nível NÃO dá status: só abre a tela de 3 cartas.
// Tabela do usuário (2026-11-25), revista na alpha (2026-12-06: o amigo morria na 1ª/2ª noite com nível 2-3
// e o meio da run travava). Só múltiplos de 5, nunca fica mais barato.
// - 1→2 e 2→3 custam 5; 3→4 e 4→5 custam 10.
// - Do 5→6 ao 44→45: 5 × (nível − 2) (15, 20, 25 ... 210).
// - Do 45 ao 60: +8% por nível (2026-12-18, usuário: era +12%, "meio-termo" — 55→56 foi de 910 pra 530).
// - Total até o 40: 3.530 XP; até o 60: 11.115 (era 15.340).
// - 2026-12-10 (usuário): SEM nível máximo. Do 60 em diante cada nível custa +15% do anterior
//   (2026-12-18: era +30%), arredondado pra cima no múltiplo de 5 (60→61 = 840, 61→62 = 970, ...).
public static class HeroLevelRules
{
    public const int TableEndLevel = 60; // a partir daqui vale o +15% 🔢
    public const long GrowthPercentPastTable = 115; // 🔢 (+15%)
    private const long Cap = long.MaxValue / 1000; // nunca estoura (nível absurdo fica "impossível")

    // XP pra subir DO nível (índice + 1) pro seguinte. 59 valores (1→2 até 59→60). Editável. 🔢
    private static readonly long[] XpTable =
    {
        5, 5, 10, 10, 15, 20, 25, 30, 35, 40, // 1-10
        45, 50, 55, 60, 65, 70, 75, 80, 85, 90, // 11-20
        95, 100, 105, 110, 115, 120, 125, 130, 135, 140, // 21-30
        145, 150, 155, 160, 165, 170, 175, 180, 185, 190, // 31-40
        195, 200, 205, 210, 230, 250, 270, 295, 320, 350, // 41-50
        380, 415, 450, 490, 530, 575, 625, 675, 730, // 51-59
    };

    public static long XpToNext(int level)
    {
        if (level < 1) return long.MaxValue;
        if (level < TableEndLevel) return XpTable[level - 1];
        long xp = XpTable[XpTable.Length - 1];
        for (int l = TableEndLevel; l <= level && xp < Cap; l++)
        {
            long next = (xp * GrowthPercentPastTable + 499) / 500 * 5; // conta inteira: × 1,15 pra cima no múltiplo de 5
            xp = next >= Cap ? Cap : next;
        }
        return xp;
    }

    public struct XpResult
    {
        public int level;
        public long xpIntoLevel;
        public int levelsGained;
    }

    // Aplica um ganho de XP: sobe quantos níveis couberem (sem nível máximo).
    public static XpResult AddXp(int level, long xpIntoLevel, long xpGained)
    {
        var r = new XpResult { level = Mathf.Max(1, level), xpIntoLevel = System.Math.Max(0, xpIntoLevel) };
        long remaining = System.Math.Max(0, xpGained);
        while (remaining > 0)
        {
            long need = XpToNext(r.level) - r.xpIntoLevel;
            if (remaining < need) { r.xpIntoLevel += remaining; break; }
            remaining -= need;
            r.level++;
            r.xpIntoLevel = 0;
            r.levelsGained++;
        }
        return r;
    }
}
