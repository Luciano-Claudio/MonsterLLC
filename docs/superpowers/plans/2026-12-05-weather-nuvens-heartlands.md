# Sombras de nuvem do Heartlands — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Sombras de nuvem procedurais (RuleTile `Clouds`) andando com o vento no Heartlands, estrutura de 1 efeito por mapa.

**Architecture:** Regras puras em `Assets/Scripts/Core/Weather/CloudShadowRules.cs` (ruído, retângulo de células visível) + `MapCatalog.WeatherOf`. Um `WeatherEffects` (MonoBehaviour) num GameObject `Weather_Effects` da cena cria em runtime um Grid + Tilemap filho, move o Grid com o vento (snap 1/8) e pinta/apaga faixas em volta da câmera; fade à noite via `DayTimer.Instance.IsNight`.

**Tech Stack:** Unity 6000.3.8f1, Tilemap + RuleTile (2D Tilemap Extras), NUnit EditMode.

**Spec:** docs/superpowers/specs/2026-12-05-weather-nuvens-heartlands-design.md

## Global Constraints
- Ruído: célula tem nuvem se `PerlinNoise((x+seedX)*escala,(y+seedY)*escala) < cobertura` (mesma regra de `TerrainMask.ShouldPaintOverlay`).
- Defaults: vento (1, 0.35) normalizado, 0.6 u/s, escala 0.06, cobertura 0.35, margem 3 células, fade 2 s.
- Posição do Grid arredondada a 1/8 de unidade (PPU 8).
- Sorting layer `Foreground`, ordem 1000 (acima de herói/monstro/props, abaixo da UI).
- Seed: `MainMenuUI.CurrentRun.worldSeed` (fallback 0).
- Heartlands = CloudShadows; demais mapas = None.
- Domain reload OFF: estáticos resetados em SubsystemRegistration.
- Cena só via API do Unity, backup em `.superpowers/backups/`, diff depois. Rodar em Main_Menu e _TestScene (ambas têm o gerador).

## Review Focus
- Câmera atravessa uma área enorme rápido (teleporte/dash): retângulo novo sem interseção com o antigo deve repintar tudo, sem deixar nuvem velha → teste `Disjoint_rects_paint_all_and_clear_all`.
- Run nova com outra seed na mesma sessão (domain reload OFF): nuvens antigas apagadas e repintadas → limpeza no `Begin` da run.
- Mapa ≠ Heartlands: nenhum Tilemap pintado, componente ocioso.
- Grid deslocado em valor negativo: `FloorToInt` (não truncar) no cálculo das células → teste com coordenadas negativas.
- Noite: alpha vai a 0 sem desligar a pintura (voltar de dia sem buraco).

---

### Task 1: Regras puras + WeatherOf

**Files:**
- Create: `Assets/Scripts/Core/Weather/CloudShadowRules.cs`
- Modify: `Assets/Scripts/Core/WorldGeneration/MapCatalog.cs`
- Test: `Assets/Tests/EditMode/CloudShadowRulesTests.cs`, `Assets/Tests/EditMode/MapCatalogTests.cs`

**Interfaces — Produces:**
- `public enum WeatherKind { None, CloudShadows }`; `MapCatalog.WeatherOf(string map) -> WeatherKind`
- `CloudShadowRules.IsCloud(int x, int y, float seedX, float seedY, float scale, float coverage) -> bool`
- `CloudShadowRules.VisibleCells(Vector2 camMin, Vector2 camMax, Vector2 gridOffset, int margin) -> RectInt` (células no espaço do tilemap; min com FloorToInt, max inclusivo via FloorToInt, + margem)
- `CloudShadowRules.SnapToPixel(Vector2 p, float ppu=8) -> Vector2`

- [ ] Testes: `Heartlands_has_cloud_shadows_others_none`; `IsCloud_matches_terrain_mask_rule` (compara com `TerrainMask.ShouldPaintOverlay` em várias células); `Coverage_zero_never_one_always` (0 → false, 1.01 → true); `VisibleCells_subtracts_grid_offset_and_adds_margin` (cam (0,0)-(10,5), offset (2.5,0), margem 3 → xMin=-6, yMin=-3, xMax inclusivo 10, yMax 8); `VisibleCells_floors_negative` (cam (-0.5,-0.5)-(0.5,0.5), offset 0, margem 0 → min (-1,-1)); `SnapToPixel_rounds_to_eighths` ((0.06,0.07)→(0.0,0.125)).
- [ ] Rodar `.superpowers/tools/edittests.sh` → falha de compilação/teste.
- [ ] Implementar.
- [ ] Rodar suite → verde.
- [ ] Commit `feat(weather): regras das sombras de nuvem e clima por mapa`.

### Task 2: WeatherEffects + cena

**Files:**
- Create: `Assets/Scripts/World/WeatherEffects.cs`
- Modify (via API): `Assets/Scenes/Main_Menu.unity`, `Assets/Scenes/_TestScene.unity` — GameObject raiz `Weather_Effects` com `WeatherEffects` (cloudTile = `Clouds.asset`).

**Interfaces — Consumes:** Task 1.

- Campos serializados: `TileBase cloudTile`, `Vector2 windDirection=(1,0.35)`, `float windSpeed=0.6`, `float noiseScale=0.06`, `float coverage=0.35`, `int margin=3`, `float nightFadeSeconds=2`, `string sortingLayer="Foreground"`, `int sortingOrder=1000`.
- Awake: cria filho `Cloud_Grid` (Grid, cellSize 1) com filho `Cloud_Shadows` (Tilemap + TilemapRenderer, sem collider).
- Run começa em `GameEvents.OnHeroSpawned`: decide `MapCatalog.WeatherOf(CurrentRun.map)`; limpa tilemap, zera offset, seed offsets = `WorldHash.Hash2DFloat(.., channel: 950, seed) * 10000`; ativo só se CloudShadows.
- LateUpdate (ativo): offset += dir*speed*dt; `grid.position = SnapToPixel(offset)`; `VisibleCells` da `Camera.main` (ortho bounds); se mudou: apagar células do retângulo velho fora do novo, pintar as do novo fora do velho (SetTilesBlock por faixa); alpha do `tilemap.color` → 0 à noite / 1 de dia com `MoveTowards(1/nightFadeSeconds)`.
- [ ] Teste `Disjoint_rects_paint_all_and_clear_all` em CloudShadowRulesTests para `CloudShadowRules.Diff(RectInt old, RectInt now, List<RectInt> toClear, List<RectInt> toPaint)` (faixas; disjuntos → 1 clear = old, 1 paint = now; iguais → nada; deslocado 1 em x → 1 faixa cada de largura 1). Adicionar `Diff` em CloudShadowRules.
- [ ] Implementar WeatherEffects; recompilar sem erros.
- [ ] Eval: instanciar em cena temporária com seed fixa, simular cam e offset, checar tiles pintados == `IsCloud` nas células visíveis; limpar.
- [ ] Adicionar `Weather_Effects` às 2 cenas via API (backup + diff; reverter ortho size da câmera se mudar).
- [ ] Suite verde; commit `feat(weather): sombras de nuvem andando no Heartlands`.
