using UnityEngine;

// Regra do usuário (2026-11-30): toda cura é um número INTEIRO, arredondado pra cima, e nunca menos que 1 —
// cura de % da vida máxima dava valores quebrados e o texto flutuante mostrava "+0". O jogo já é difícil,
// então arredondar pra cima não desequilibra. A tolerância evita que ruído de float (2,00001) vire 3.
public static class HealRules
{
    public static float Whole(float amount) => amount > 0f ? Mathf.Max(1f, Mathf.Ceil(amount - 0.001f)) : 0f;
}
