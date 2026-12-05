# Etapa 1 — Sombras em elipse — Plano

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Cada prefab de herói, pet e monstro ganha um filho `Shadow` com uma elipse escura em pixel art nos pés,
afastada do corpo nos voadores.

**Architecture:**
- Regra pura `BlobShadowRules`: tamanho, máscara da elipse e opacidade.
- Script de Editor que gera a elipse como PNG de verdade (asset), com a máscara da regra.
- Componente `BlobShadow`, que segue o sprite dono em runtime.
- Comando de Editor que adiciona o filho em todos os prefabs.

O sprite é um asset, e não uma textura de runtime, para o prefab serializar uma referência válida e a sombra
aparecer no Editor.

**Tech Stack:** Unity 6000.3.8f1, URP 2D, NUnit EditMode.

**Spec:** `docs/superpowers/specs/2026-12-05-etapa1-sombras-elipse-design.md`

## Global Constraints

- PPU 8, `FilterMode.Point`, sem compressão: pixel art sem borrão.
- Camadas de desenho:
  - criaturas: `Foreground`, ordem ≥ 0;
  - tilemaps: `Default`;
  - sombra: `Foreground`, ordem **-100**.
- O filho `Shadow` entra como **último** filho, para não ser pego por `GetComponentInChildren` antes do sprite
  da criatura.
- Prefabs só mudam via `PrefabUtility.LoadPrefabContents` / `SaveAsPrefabAsset`, nesta sequência:
  1. árvore git limpa;
  2. backup em `.superpowers/backups/shadows/`;
  3. salvar;
  4. `AssetDatabase.ImportAsset(ForceUpdate)`;
  5. `git diff` conferido.
- Evals em preview scene. Sem estáticos vazando. Assets temporários apagados.
- Prosa e comentários em pt-BR.

## Review Focus

1. **Criatura sem collider trigger na raiz.** Usar a largura padrão de 1 unidade, sem pular o prefab. Coberto
   na Task 4 pelo fallback e pelo relatório de quem caiu nele.
2. **Prefab rodado 2x.** Não pode duplicar a sombra. Testado no eval da Task 4.
3. **Dono invisível ou transparente** (morte, Worm enterrado, teleporte). A sombra some ou esmaece. Testes de
   `FinalAlpha` na Task 1 e eval na Task 3.
4. **Usuário muda a largura no Inspector.** O sprite troca para o asset do novo tamanho, criado se faltar.
   Testado no eval da Task 3.
5. **Prefab com prefab aninhado** (`m_SourcePrefab`). O diff só pode adicionar o filho novo. Conferido no diff
   da Task 4.

---

### Task 1: `BlobShadowRules`

**Files:**
- Create: `Assets/Scripts/Core/Visual/BlobShadowRules.cs`
- Test: `Assets/Tests/EditMode/BlobShadowRulesTests.cs`

**Interfaces:**
- `public static Vector2Int SizeFromWidth(float worldWidth, bool flying)`
- `public static bool IsInsideEllipse(int x, int y, int w, int h)`
- `public static float FinalAlpha(bool ownerVisible, float ownerAlpha, float baseAlpha)`
- Constantes:
  - `PixelsPerUnit = 8`
  - `GroundAlpha = 0.35f`
  - `FlyingAlpha = 0.22f`
  - `FlyingScale = 0.75f`
  - `FlyingOffsetY = -0.5f`
  - `SortingOrder = -100`

**Regras:**
- Voadores: largura do mundo × `FlyingScale`.
- `w = 2*round(width*8/2)`, limitado a [6, 64].
- `h = max(2, 2*round(w*0.4/2))`.
- Pixel (x,y) entra na elipse se `((x+0.5-w/2)/(w/2))² + ((y+0.5-h/2)/(h/2))² ≤ 1`.
- `FinalAlpha` = 0 se o dono está invisível; senão `clamp01(ownerAlpha) * baseAlpha`.

- [ ] **Step 1: Testes que falham**

```csharp
Assert.AreEqual(new Vector2Int(8, 4),   BlobShadowRules.SizeFromWidth(1f, false));
Assert.AreEqual(new Vector2Int(16, 6),  BlobShadowRules.SizeFromWidth(2f, false));
Assert.AreEqual(new Vector2Int(8, 4),   BlobShadowRules.SizeFromWidth(1.2f, true));
Assert.AreEqual(new Vector2Int(6, 2),   BlobShadowRules.SizeFromWidth(0.1f, false));
Assert.AreEqual(new Vector2Int(64, 26), BlobShadowRules.SizeFromWidth(20f, false));
Assert.IsFalse(BlobShadowRules.IsInsideEllipse(0, 0, 8, 4));
Assert.IsTrue (BlobShadowRules.IsInsideEllipse(0, 1, 8, 4));
Assert.IsTrue (BlobShadowRules.IsInsideEllipse(4, 2, 8, 4));
Assert.IsFalse(BlobShadowRules.IsInsideEllipse(7, 3, 8, 4));
Assert.AreEqual(0f,     BlobShadowRules.FinalAlpha(false, 1f, 0.35f), 1e-4f);
Assert.AreEqual(0.35f,  BlobShadowRules.FinalAlpha(true, 1f, 0.35f), 1e-4f);
Assert.AreEqual(0.175f, BlobShadowRules.FinalAlpha(true, 0.5f, 0.35f), 1e-4f);
Assert.AreEqual(0.35f,  BlobShadowRules.FinalAlpha(true, 3f, 0.35f), 1e-4f);
```

- [ ] **Step 2: Recompilar.** Esperado: CS0103 (`BlobShadowRules` não existe).
- [ ] **Step 3: Implementar.**
- [ ] **Step 4: Suíte.** Esperado: passed = 512 + novos, falhas só os 3 BagTests conhecidos.
- [ ] **Step 5: Commit** `feat(visual): regras da sombra em elipse`.

### Task 2: Gerador do asset da elipse (Editor)

**Files:**
- Create: `Assets/Editor/Visual/BlobShadowSpriteAssets.cs`

**Interfaces:**
- `public static Sprite GetOrCreate(int w, int h, string folder = DefaultFolder)`
- `DefaultFolder = "Assets/Sprites/Effects/BlobShadows"`
- Arquivo: `BlobShadow_{w}x{h}.png`.

**Geração:**
- Pixels pretos com alpha 255 dentro de `IsInsideEllipse`, alpha 0 fora.
- Importer: Sprite Single, PPU 8, Point, sem compressão, sem mipmap, pivô central.
- Já existe → retorna o existente sem regravar.

- [ ] **Step 1: Eval.** `GetOrCreate(8, 4, pasta temporária)`. Conferir:
  - sprite 8x4, PPU 8, filtro Point;
  - pixel (0,0) com alpha 0 e (4,2) com alpha 1;
  - segunda chamada retorna o mesmo asset (mesmo GUID).
  - Depois, apagar a pasta temporária.
- [ ] **Step 2: Implementar e rodar o eval.** Esperado: tudo OK.
- [ ] **Step 3: Commit** `feat(visual): gerador do sprite da sombra em elipse`.

### Task 3: Componente `BlobShadow`

**Files:**
- Create: `Assets/Scripts/World/BlobShadow.cs`

**Interfaces:**
- `[ExecuteAlways][RequireComponent(typeof(SpriteRenderer))] public class BlobShadow : MonoBehaviour`
- Campos:
  - `public int widthPx = 8, heightPx = 4;`
  - `[Range(0,1)] public float alpha = BlobShadowRules.GroundAlpha;`
  - `public SpriteRenderer owner;`
- `public void Apply()`: copia `sortingLayerID` do dono e aplica a ordem `BlobShadowRules.SortingOrder`.

**Comportamento:**
- `LateUpdate`: `sr.enabled = owner != null && owner.gameObject.activeInHierarchy && owner.enabled`. A cor é
  preta com alpha `FinalAlpha(visível, owner.color.a, alpha)`.
- `OnValidate` (só no Editor, via `EditorApplication.delayCall`): se o sprite atual não tem o tamanho
  `widthPx×heightPx`, chama `BlobShadowSpriteAssets.GetOrCreate` e atribui. A chamada passa por um gancho
  estático em `BlobShadow`, preenchido pelo Editor com `[InitializeOnLoadMethod]`. Assim o runtime não
  referencia código de Editor.

- [ ] **Step 1: Eval em preview scene.** Montar um dono com `SpriteRenderer` e um filho com `BlobShadow`.
  Conferir:
  - `owner.enabled = false` → a sombra fica desligada depois de `LateUpdate`;
  - dono com alpha 0.5 → alpha da sombra 0.175;
  - ordem -100 e mesma camada do dono;
  - trocar `widthPx` para 12 e chamar o caminho do `OnValidate` → sprite 12 de largura.
  - Depois, apagar o sprite 12x4 se ele foi criado só para o teste.
- [ ] **Step 2: Implementar e rodar o eval.** Esperado: tudo OK.
- [ ] **Step 3: Commit** `feat(visual): componente BlobShadow que segue o sprite dono`.

### Task 4: Aplicar em todos os prefabs

**Files:**
- Create: `Assets/Editor/Visual/BlobShadowPrefabApplier.cs`
- Modify: os prefabs de criatura em `Assets/Prefabs/{Monstros,Bosses,MiniBosses,Heros}`.

**Interfaces:**
- Menu `Tools/Sombras/Aplicar em todas as criaturas`.
- `public static Report ApplyAll(IEnumerable<string> prefabPaths)`
- `public static bool ApplyTo(GameObject root, out string note)`

**Regras:**
- Criatura = raiz com `EnemyController`, `HeroController` ou `PetController` (ou subclasse).
- Já tem filho `Shadow` → pula.
- Largura: o `Collider2D` trigger da **raiz**:
  - Box: `size.x`;
  - Circle: `2*radius`;
  - Capsule: `size.x`.
  - Escala considerada; sem trigger → 1 unidade e anota no relatório.
- Voadores, pelo nome do prefab: Bat, Flying_Skull, Burning_Skull, Ghost, Wraith, Spectre, Gargoyle, Imp,
  Observer, Winged, Air_Elemental, Divine_Angel, Dragon_Hatchling, Fire_Draco, Dragon, Undead_Dragon, Phoenix.
  Ganham `localPosition.y = FlyingOffsetY` e `alpha = FlyingAlpha`.
- O filho fica por último. `owner` = `SpriteRenderer` da raiz.

- [ ] **Step 1: Eval em uma cópia temporária do Goblin e do Bat.** Conferir:
  - `Shadow` criado como último filho;
  - Goblin: tamanho conforme a regra e y = 0;
  - Bat: y = -0.5 e alpha 0.22;
  - rodar de novo → continua 1 só.
  - Depois, apagar as cópias.
- [ ] **Step 2: Rodar em todos.** Antes: `git status` limpo e backup. Depois: relatório (quantos aplicados,
  quantos pulados, quantos sem trigger).
- [ ] **Step 3: Conferir o diff.** Script que confere, para cada `.prefab` mudado, que só houve **adição** de
  linhas, exceto a linha `m_Children` do Transform raiz. Esperado: 0 prefabs com remoção inesperada.
- [ ] **Step 4: Suíte.** Esperado igual à Task 1.
- [ ] **Step 5: Commit** `feat(visual): sombras em elipse em todos os heróis, pets e monstros`.
- [ ] **Step 6: Pedir ao usuário para testar pelo Main_Menu.** Sem push sem perguntar.
