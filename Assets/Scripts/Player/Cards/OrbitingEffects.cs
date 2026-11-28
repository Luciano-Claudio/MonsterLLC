using System.Collections.Generic;
using UnityEngine;

// Chamas orbitando o herói (receita do teste de densidade, 2026-11-20 — o usuário amou): cada chama toca o
// clipe Fire dos status em loop; raio sorteado 2..9, velocidade sorteada -3..3 rad/s (gira para os dois
// lados), ângulo inicial sorteado. Sem collider — quem precisa de acerto consulta por distância (Flames).
// As chamas não são filhas do herói (o flip do herói espelharia a órbita); a posição segue o herói.
public class OrbitingEffects : MonoBehaviour
{
    public const float MinRadius = 2f;
    public const float MaxRadius = 9f;
    public const float MaxAngularSpeed = 3f;
    private static readonly int FireState = Animator.StringToHash("Fire");

    private readonly List<Transform> flames = new();
    private readonly List<float> radius = new();
    private readonly List<float> speed = new();
    private readonly List<float> angle = new();

    public IReadOnlyList<Transform> Flames => flames;

    public void SetCount(int count)
    {
        if (count < 0) count = 0;
        while (flames.Count > count)
        {
            int last = flames.Count - 1;
            if (flames[last] != null) CardVfx.Stop(flames[last].gameObject);
            flames.RemoveAt(last); radius.RemoveAt(last); speed.RemoveAt(last); angle.RemoveAt(last);
        }
        var prefab = RunSettings.Current.vfxStatusClip;
        if (prefab == null) return;
        while (flames.Count < count)
        {
            var go = CardVfx.Play(prefab, transform.position, null, float.PositiveInfinity);
            var animator = go.GetComponent<Animator>();
            if (animator != null) animator.Play(FireState, 0, Random.value);
            flames.Add(go.transform);
            radius.Add(Random.Range(MinRadius, MaxRadius));
            speed.Add(Random.Range(-MaxAngularSpeed, MaxAngularSpeed));
            angle.Add(Random.Range(0f, Mathf.PI * 2f));
            Place(flames.Count - 1);
        }
    }

    private void Update() => Tick(Time.deltaTime);

    // Gira só com o jogo rodando; a posição sempre acompanha o herói.
    public void Tick(float deltaTime)
    {
        bool active = GameplayGate.IsActive;
        for (int i = 0; i < flames.Count; i++)
        {
            if (active) angle[i] += speed[i] * deltaTime;
            Place(i);
        }
    }

    private void Place(int i)
    {
        if (flames[i] == null) return;
        Vector3 c = transform.position;
        flames[i].position = new Vector3(c.x + Mathf.Cos(angle[i]) * radius[i], c.y + Mathf.Sin(angle[i]) * radius[i], c.z);
    }

    // Herói desligado/destruído: as chamas voltam para a fila (quem usa sincroniza de novo pelo SetCount).
    private void OnDisable() => SetCount(0);
}
