// Clone (carta, 2026-12-10 — docs/superpowers/specs/2026-12-10-clone-reflexo-design.md): o clone é um pet com a cara do
// herói; o golpe, a ultimate e o Shift dele são os do herói, saindo do corpo do clone. O PetController chama estes métodos
// já dentro de CloneSource.Enter(s), então todo acerto sabe que veio do clone.
public interface ICloneHero
{
    void CloneAttack(CloneSource s, PetController clone, EnemyController target);
    void CloneUltimate(CloneSource s, PetController clone, EnemyController target);
    bool CloneShift(CloneSource s, PetController clone); // devolve se usou (só Shifts ofensivos)
}
