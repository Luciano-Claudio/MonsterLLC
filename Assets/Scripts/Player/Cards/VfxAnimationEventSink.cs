using UnityEngine;

// Os efeitos das cartas reaproveitam clipes de heróis/bosses, que trazem AnimationEvents feitos pros scripts
// originais (projétil, bomba, raio...). Aqui eles só tocam o visual: este componente recebe os eventos e não faz
// nada, pra Unity não reclamar "has no receiver" a cada execução.
public class VfxAnimationEventSink : MonoBehaviour
{
    public void AnimationImpactEndEvent() { }
    public void AnimationExplodeHitEvent() { }
    public void AnimationExplodeEndEvent() { }
    public void AnimationProjectileEffectHitEvent() { }
    public void AnimationExplosionHitEvent() { }
    public void AnimationExplosionEndEvent() { }
    public void AnimationRayLandEvent() { }
    public void AnimationHealWaveEvent() { }
}
