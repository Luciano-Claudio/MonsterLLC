using System.Collections.Generic;
using NUnit.Framework;

// Tooltips das skills (feedback alpha 0.3, spec docs/superpowers/specs/2026-12-10-tooltips-skills-design.md).
public class SkillTooltipRulesTests
{
    [Test] public void Seconds_one_decimal_with_comma() => Assert.AreEqual("1,3 s", SkillTooltipRules.Seconds(1.25f, true));
    [Test] public void Seconds_one_decimal_with_dot() => Assert.AreEqual("1.2 s", SkillTooltipRules.Seconds(1.2f, false));
    [Test] public void Percent_of_base() { Assert.AreEqual("130%", SkillTooltipRules.Percent(1.3f)); Assert.AreEqual("100%", SkillTooltipRules.Percent(1f)); }

    [Test] public void Compose_description_then_lines() =>
        Assert.AreEqual("Faz X.\n\nDano: 20\nRecarga: 1,2 s",
            SkillTooltipRules.Compose("Faz X.", new List<(string, string)> { ("Dano", "20"), ("Recarga", "1,2 s") }));

    [Test] public void Compose_without_lines_is_the_description() =>
        Assert.AreEqual("Faz X.", SkillTooltipRules.Compose("Faz X.", new List<(string, string)>()));

    [Test] public void Compose_without_description_is_the_lines() =>
        Assert.AreEqual("Dano: 20", SkillTooltipRules.Compose("", new List<(string, string)> { ("Dano", "20") }));
}
