using System.Collections.Generic;
using UnityEngine;

// Rework do Mage (2026-12-14) — Brasas da Immolation: monstro que morre queimando solta 1 chama que orbita o Mage por
// MageSpecRules.EmberSeconds (o efeito de chamas orbitando, o mesmo do Cinder Halo). Cada chama acende a queima da
// Immolation em quem toca (HeroStateCardEffects.CinderHaloBurn). Fica num filho do Mage com o PRÓPRIO OrbitingEffects
// — o Cinder Halo usa o do herói (GetComponent na raiz) e os dois não podem disputar a contagem.
public class MageEmbers : MonoBehaviour
{
    private OrbitingEffects orbit;
    private readonly List<float> expiries = new();
    private readonly List<HeroStateCardEffects.CinderTouch> touches = new();

    public System.Func<float> BurnDps; // dps da queima nova no momento do toque
    public System.Func<int> Cap;       // MageSpecRules.EmberCap(cartas)

    public int Count => expiries.Count;

    public void Add() => MageSpecRules.AddEmber(expiries, CardRunState.RunSeconds, Cap != null ? Cap() : 0);

    public void Clear()
    {
        expiries.Clear();
        touches.Clear();
        if (orbit != null) orbit.SetCount(0);
    }

    private void Update()
    {
        if (!GameplayGate.IsActive) return;
        float now = CardRunState.RunSeconds;
        for (int i = expiries.Count - 1; i >= 0; i--) if (expiries[i] <= now) expiries.RemoveAt(i);
        if (orbit == null)
        {
            if (expiries.Count == 0) return;
            orbit = gameObject.AddComponent<OrbitingEffects>();
        }
        if (orbit.Flames.Count != expiries.Count) orbit.SetCount(expiries.Count);
        if (expiries.Count > 0 && BurnDps != null) HeroStateCardEffects.CinderHaloBurn(orbit, touches, BurnDps());
    }

    // As chamas são da fila de VFX (não filhas): devolve tudo se o Mage some.
    private void OnDestroy() => Clear();
}
