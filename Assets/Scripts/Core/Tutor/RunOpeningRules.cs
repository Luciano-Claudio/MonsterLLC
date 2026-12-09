// Pedido do usuário (2026-12-09): a "abertura" da run (especialização -> tutor -> cartas do começo no
// Badlands/Dreadwood) acaba antes de o herói tocar transformação/invocação. Sem isso, nos frames entre escolher
// a especialização e o tutor pausar, o Druid começava a virar urso e o Ranger assobiava chamando o urso.
public static class RunOpeningRules
{
    public static bool Done(bool tutorHoldsStart, bool cardsBusy) => !tutorHoldsStart && !cardsBusy;
}
