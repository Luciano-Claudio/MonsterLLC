using System.Globalization;

public static class LargeNumberFormatter
{
    private static readonly string[] Suffixes = { "", "k", "m", "b", "t" };

    // Vida atual: arredonda pra CIMA (vivo com 0,4 mostra "1"; "0" só quando morreu de verdade —
    // HealthSystem.IsDead é <= 0). Bug real 2026-11-26: "0" de vida e o herói ainda usava o Shift.
    public static string FormatHealth(double value)
    {
        if (value <= 0) return "0";
        return value < 1000 ? System.Math.Ceiling(value).ToString("0", CultureInfo.InvariantCulture) : Format(value);
    }

    // Texto "atual/máxima" da barra do herói (2026-12-11, usuário): a atual nunca aparece acima da máxima.
    // FormatHealth arredonda pra cima (vivo nunca mostra 0) e Format arredonda pro mais próximo — com vida
    // quebrada isso dava "36/35". Cheia mostra exatamente a máxima; abaixo de 1000 a atual é limitada pela máxima.
    public static string FormatHealthBar(double current, double max)
    {
        string maxText = Format(max);
        if (current >= max) return maxText + "/" + maxText;
        string currentText = FormatHealth(current);
        if (current > 0 && current < 1000 && max < 1000)
        {
            double shownMax = double.Parse(maxText, CultureInfo.InvariantCulture);
            double shownCurrent = System.Math.Max(1, System.Math.Min(System.Math.Ceiling(current), shownMax));
            currentText = shownCurrent.ToString("0", CultureInfo.InvariantCulture);
        }
        return currentText + "/" + maxText;
    }

    // Cura no texto flutuante: aceita meio ponto ("+0.5", "+2.5") — cura das cartas/Meat pela metade nos mapas
    // Dreadwood em diante (2026-12-05). Sem casa decimal quando é inteiro.
    public static string FormatHeal(double value) =>
        value < 1000 ? value.ToString("0.#", CultureInfo.InvariantCulture) : Format(value);

    // Dano que o herói levou (feedback alpha 0.3): "-" na frente, pra não confundir com o dano que ele causa.
    public static string FormatHeroDamage(float amount) => "-" + Format(amount);

    // Acerto crítico (feedback alpha 0.3): "!" no fim — junto com cor laranja e tamanho maior no texto flutuante.
    public static string FormatCrit(float amount) => Format(amount) + "!";

    public static string Format(double value)
    {
        if (value < 1000) return value.ToString("0", CultureInfo.InvariantCulture);

        int suffixIndex = 0;
        double reduced = value;

        while (reduced >= 1000 && suffixIndex < Suffixes.Length - 1)
        {
            reduced /= 1000;
            suffixIndex++;
        }

        return reduced.ToString("0.#", CultureInfo.InvariantCulture) + Suffixes[suffixIndex];
    }
}
