using System.Collections.Generic;
using UnityEngine;

// Tutor (docs/superpowers/specs/2026-12-09-tutor-design.md): o líder da guild fala uma vez por assunto em cada run.
// A intro pergunta Yes/No: No silencia o resto da run; Yes enfileira a fala do mapa logo em seguida.
public enum TutorTopic // só acrescentar no fim
{
    Intro, Map, Cards, Merchant, Chest, Boss, Night,
    UltimateReady, RerollDie, MiniBoss, LowHealth, VoidEvent, DivineGod,
}

public class TutorSession
{
    private readonly List<TutorTopic> queue = new List<TutorTopic>();
    private readonly HashSet<TutorTopic> used = new HashSet<TutorTopic>();

    public bool Declined { get; private set; }
    public bool Answered { get; private set; }
    public bool IntroDone => used.Contains(TutorTopic.Intro) && Current != TutorTopic.Intro;
    public int Pending => queue.Count;
    public TutorTopic? Current { get; private set; }

    // false se já falou, já está na fila ou o jogador recusou as dicas. A intro sempre vai para a frente.
    public bool Request(TutorTopic t)
    {
        if (Declined || used.Contains(t)) return false;
        used.Add(t);
        if (t == TutorTopic.Intro) queue.Insert(0, t);
        else queue.Add(t);
        return true;
    }

    // Próximo da fila sem tirar (o director decide se pode mostrar agora).
    public TutorTopic? Peek() => queue.Count > 0 ? queue[0] : (TutorTopic?)null;

    public TutorTopic? Next()
    {
        if (queue.Count == 0) { Current = null; return null; }
        Current = queue[0];
        queue.RemoveAt(0);
        return Current;
    }

    public void Finish() => Current = null;

    public void Answer(bool yes)
    {
        Answered = true;
        if (!yes)
        {
            Declined = true;
            queue.Clear();
            Current = null;
            return;
        }
        if (used.Add(TutorTopic.Map)) queue.Insert(0, TutorTopic.Map);
    }

    public void Reset()
    {
        queue.Clear();
        used.Clear();
        Declined = false;
        Answered = false;
        Current = null;
    }
}

public enum TutorPress { Completed, Close, Ignored }

// Texto digitado em tempo real: 60 letras/s. 1º toque completa, 2º fecha (a intro só fecha pelos botões).
public struct TutorTyping
{
    public const float CharsPerSecond = 60f;

    public int Length { get; private set; }
    public float Shown { get; private set; }
    public bool Complete => Shown >= Length;
    public bool Typing => Length > 0 && !Complete; // som de digitação: só enquanto digita
    public int Visible => Mathf.Min(Length, Mathf.FloorToInt(Shown));

    public void Start(int length)
    {
        Length = Mathf.Max(0, length);
        Shown = 0f;
    }

    public void Tick(float dt)
    {
        if (Complete) return;
        Shown = Mathf.Min(Length, Shown + Mathf.Max(0f, dt) * CharsPerSecond);
    }

    public TutorPress Press(bool isIntro)
    {
        if (!Complete) { Shown = Length; return TutorPress.Completed; }
        return isIntro ? TutorPress.Ignored : TutorPress.Close;
    }
}
