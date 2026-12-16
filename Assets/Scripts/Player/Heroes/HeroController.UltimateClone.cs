using System.Collections.Generic;
using UnityEngine;

// Ultimate por clone (2026-12-11, usuário — docs/superpowers/specs/2026-12-11-ultimate-por-clone-design.md): usar a
// Ultimate solta um clone parado (CompanionSummoner.SpawnUltimateClone) que faz a animação e o efeito; o herói não
// entra na animação da Ultimate e não para o primário. Exceções ficam como antes (UltimateByClone = false: Rogue
// Bombardeiro e os heróis ainda inativos).
public abstract partial class HeroController
{
    protected virtual bool UltimateByClone => false;
    // Quantas vezes o clone da Ultimate repete a animação (1 efeito por repetição) antes de sumir. Blood Mage: anéis.
    public virtual int UltimateCloneCasts => 1;
    // Área (Oração, facas, lâminas, Folhas/Cabeçada): com Auto, nasce no maior grupo. Mirada (bola de fogo, bomba): ao
    // lado do herói, no mouse ou no monstro mais perto.
    protected virtual bool UltimateCloneIsArea => true;
    protected virtual float UltimateCloneAreaRadius => AutoPlayRules.UltCrowdRadius;
    // Trava própria do clone (o CanUseUltimate dos heróis trava em isAttacking, que aqui não importa).
    protected virtual bool CanCastUltimateClone() => true;
    // O que o UseUltimate() do herói fazia além da animação (contadores).
    protected virtual void OnUltimateCloneCast() { }

    private CompanionSummoner ultimateSummoner;

    // Clique no ícone da Ultimate no HUD: o mouse está em cima do botão, então não vale como alvo no chão.
    private bool ultimateFromHudButton;
    public void TryUseUltimateFromHud()
    {
        ultimateFromHudButton = true;
        try { TryUseUltimate(); }
        finally { ultimateFromHudButton = false; }
    }

    private readonly Collider2D[] ultCloneHits = new Collider2D[256];
    private readonly List<EnemyController> ultCloneEnemies = new List<EnemyController>(128);
    private readonly List<Vector2> ultClonePositions = new List<Vector2>(128);

    // Sem summoner/prefab de clone = caminho antigo (o herói faz a Ultimate).
    private bool UsesUltimateClone
    {
        get
        {
            if (!UltimateByClone) return false;
            if (ultimateSummoner == null) ultimateSummoner = GetComponent<CompanionSummoner>();
            return ultimateSummoner != null && ultimateSummoner.HasUltimateClonePrefab;
        }
    }

    // auto = Auto Play ou Ultimate Automática (mira no monstro mais perto / maior grupo); senão, a mira do jogador.
    private bool CastUltimateClone(bool auto)
    {
        Vector2 hero = transform.position;
        ultCloneEnemies.Clear();
        ultClonePositions.Clear();
        int count = Physics2D.OverlapCircle(hero, UltimateCloneRules.MaxDistance, ContactFilter2D.noFilter, ultCloneHits);
        EnemyController.CollectDistinct(ultCloneHits, count, ultCloneEnemies);
        ultCloneEnemies.RemoveAll(e => e == null || e.IsDead);
        foreach (var e in ultCloneEnemies) ultClonePositions.Add(e.transform.position);

        EnemyController target = null;
        Vector2 aim;
        if (auto)
        {
            int nearest = UltimateCloneRules.NearestIndex(ultClonePositions, hero);
            if (nearest >= 0) target = ultCloneEnemies[nearest];
            aim = target != null ? ultClonePositions[nearest] - hero : RawAimDirection;
        }
        else aim = PlayerAimVector();
        // Guardado agora: o clone só solta o efeito no meio da animação, e o mouse já pode ter saído do lugar.
        Vector2? aimPoint = auto || aimWithGamepad || ultimateFromHudButton ? (Vector2?)null : hero + aim;

        Vector2 spawn = UltimateCloneRules.SpawnPoint(hero, aim, auto, UltimateCloneIsArea, ultClonePositions, UltimateCloneAreaRadius);
        // A mira sai do clone: alvo (auto) ou a direção do clone até o ponto mirado.
        Vector2 cloneAim = target != null ? (Vector2)target.transform.position - spawn : aim;
        if (!ultimateSummoner.SpawnUltimateClone(spawn, cloneAim, UltimateCloneIsArea ? null : target, aimPoint)) return false;
        OnUltimateCloneCast();
        return true;
    }

    // Mira do jogador agora, sem mexer na mira do herói (ele pode estar no meio do primário, com a mira travada).
    private Vector2 PlayerAimVector()
    {
        if (aimWithGamepad)
            return TwinStickAim.Resolve(controls.Gameplay.AimStick.ReadValue<Vector2>(), moveInput, GamepadAimDeadzone, RawAimDirection);
        var cam = Camera.main;
        if (cam == null) return RawAimDirection;
        Vector2 screen = controls.Gameplay.Look.ReadValue<Vector2>();
        Vector3 world = cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -cam.transform.position.z));
        Vector2 v = (Vector2)world - (Vector2)transform.position;
        return v.sqrMagnitude > 0.0001f ? v : RawAimDirection;
    }
}
