# Aba Controls + gamepad Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task.

**Goal:** Troca de teclas na aba Controls + jogo jogável no controle (twin-stick e menus).
**Architecture:** Mapa `PlayerControls.inputactions` ganha esquemas Keyboard&Mouse/Gamepad, botões de controle e a ação `AimStick`. `PlayerControlsFactory` cria todas as cópias com as teclas salvas (JSON de overrides em PlayerPrefs) e reaplica nas vivas quando muda. Regras puras (linhas da tabela, rótulos, mira twin-stick) no Core com testes.
**Spec:** docs/superpowers/specs/2026-12-04-controles-design.md

## Global Constraints
- PlayerPrefs `input.bindings` (JSON do `SaveBindingOverridesAsJson`).
- Esquemas/grupos: `Keyboard&Mouse`, `Gamepad`. Linha → coluna: `Input1` = Keyboard&Mouse, `Input1 (1)` = Gamepad.
- Domain reload OFF; cenas pela API do Unity com backup + diff.

## Review Focus
- Esc durante a captura não pode voltar/abrir menu (flag `RebindCapture.Active`).
- Tecla repetida troca com a outra ação (só no mesmo grupo).
- Cópias de controles já habilitadas recebem a troca na hora.
- Mouse mexido depois do controle volta a mirar pelo mouse.
- Reset Default limpa tudo e atualiza os rótulos.

### Task 1: Mapa de input
Modify `Assets/PlayerControls.inputactions` (JSON) → regenera `Assets/PlayerControls.cs`.
- Esquemas `Keyboard&Mouse` (Keyboard, Mouse) e `Gamepad` (Gamepad); bindings atuais no grupo Keyboard&Mouse.
- Gamepad: Move `<Gamepad>/leftStick`, Attack `buttonSouth`, Ultimate `buttonNorth`, SecondaryAbility `buttonEast`, Interact `buttonWest`, Pause `start`.
- Nova ação `AimStick` (Value, Vector2) `<Gamepad>/rightStick`.
- Eval: asset carrega, `PlayerControls` tem `Gameplay.AimStick`, contagem de bindings por grupo.

### Task 2: Regras puras (Core)
Create `Assets/Scripts/Core/Input/ControlRules.cs`; Test `Assets/Tests/EditMode/ControlRulesTests.cs`.
- `ControlRow { string row; string action; string part; bool gamepadRebindable; }`, `ControlRules.Rows` (Primary_Attack→Attack, Ultimate→Ultimate, Survival_Skill→SecondaryAbility, Move_UP/DOWN/LEFT/RIGHT→Move up/down/left/right, Interact→Interact, Menu→Pause), `ControlRules.Find(row)`.
- `ControlRules.GamepadLabel(path)`: textos da tabela do usuário (South→"Bottom Action, Sony Cross, Xbox A, Nintendo B" etc.), leftStick→"Left Stick"; desconhecido → null.
- `TwinStickAim.Resolve(Vector2 stick, Vector2 move, float deadzone, Vector2 last)` → direção normalizada (stick > move > last).

### Task 3: Fábrica + mira
Create `Assets/Scripts/Input/PlayerControlsFactory.cs`; Modify os 5 `new PlayerControls()`; HeroController mira.
- `PlayerControlsFactory.Create()`, `Save(InputActionAsset edited)`, `ResetDefaults()`, `event Changed`, `CurrentJson`.
- HeroController: `UpdateAimFromInput()` — mouse se `Mouse.current.delta` ≠ 0 ou último dispositivo é mouse; senão gamepad com `TwinStickAim`; distância gamepad = 999 (alcance máximo).
- Eval: override aplicado numa cópia viva muda o binding efetivo.

### Task 4: Aba Controls
Create `Assets/Scripts/UI/ControlsSettingsUI.cs`, `RebindCapture` (flag estática); `PopupController.ShowModal/HideModal`; SettingsTabsUI adiciona; remover as 2 linhas nas cenas; MainMenuNavigationUI/PauseMenuUI ignoram Pause durante captura.
- Eval: rótulos padrão, override simulado troca rótulo e salva, duplicata troca, Reset volta.

### Task 5: Controle nos menus
Create `Assets/Scripts/UI/GamepadMenuSupport.cs` (runner): ao usar o controle sem seleção válida, seleciona o 1º Selectable ativo e interagível do canvas mais alto; B = voltar (MainMenuNavigationUI sempre; PauseMenuUI só aberto). CardScreenUI: ao abrir a confirmação, seleciona o botão de confirmar.
- Suíte + commit.
