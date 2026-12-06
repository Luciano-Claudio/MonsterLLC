using System.Collections.Generic;
using UnityEngine;

// Pausa do gameplay (lida pelo GameplayGate). Etapas 1+2 (revisão final, achado 4): vários sistemas
// pausam ao mesmo tempo (câmera de encontro de boss 1x por minuto, menu de pausa, tela de cartas).
// Cada um pausa com o próprio dono (PauseBy/ResumeBy) e o jogo só volta quando TODOS liberarem —
// antes era um bool só e o primeiro Resume() despausava por baixo do menu/cartas.
// Pause()/Resume() sem dono continuam valendo (Bag, popup do baú) como um dono "legado".
public class TimeManager : MonoBehaviour
{
    public static TimeManager Instance { get; private set; }

    private static readonly object LegacyOwner = new object();
    private readonly HashSet<object> owners = new();
    // Alguma pausa FORÇADA pelo jogo desde a última volta (ver ResumeGrace).
    private bool forcedSinceResume;

    public bool IsPaused => owners.Count > 0;

    private void Awake()
    {
        Instance = this;
        ResumeGrace.Reset();
    }

    // Conta só com o jogo rodando — pausa de novo no meio da proteção congela o tempo dela.
    private void Update()
    {
        if (!IsPaused) ResumeGrace.Tick(Time.deltaTime);
    }

    public void Pause() => PauseBy(LegacyOwner);
    public void Resume() => ResumeBy(LegacyOwner);

    // forced: pausa que o JOGO impõe (cartas, especialização, câmera do chefe). Ao fim da última
    // pausa, se alguma foi forçada, começa a proteção da volta (ResumeGrace). Esc/Bag: forced = false.
    public void PauseBy(object owner, bool forced = false)
    {
        if (owner == null) return;
        owners.Add(owner);
        if (forced) forcedSinceResume = true;
    }

    public void ResumeBy(object owner)
    {
        if (owner == null || !owners.Remove(owner)) return;
        if (owners.Count > 0 || !forcedSinceResume) return;
        forcedSinceResume = false;
        ResumeGrace.Begin();
    }

    // Saída da run (menu): nenhuma pausa sobrevive.
    public void ResumeAll()
    {
        owners.Clear();
        forcedSinceResume = false;
        ResumeGrace.Reset();
    }
}
