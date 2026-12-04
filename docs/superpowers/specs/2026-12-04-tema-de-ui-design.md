# Tema de UI escolhido pelo jogador — design curto

## Intenção
O jogador escolhe o estilo da UI no bloco **Theme** (Main Menu e Settings > Display). Existem 5 temas
(Classic padrão, Crystal, Gold, Emerald, Silver), cada um uma pasta em `Assets/Sprites/UI/UI_On_Game/`
com os mesmos arquivos e fatias, só com cores diferentes. Trocar o tema troca a pasta da UI inteira.
Tema novo no futuro = nova pasta + duplicar um toggle e renomear; nenhum código novo.

## Objetivos
- Trocar todas as sprites de UI que vêm das pastas de tema: `Image.sprite` e as sprites de estado dos
  botões/toggles (Highlighted, Pressed, Selected, Disabled).
- Vale nas duas cenas (`Main_Menu`, `_TestScene`) e nos prefabs que nascem durante o jogo
  (MonsterHealthBar, BossHealthBar, barra dos pés do herói).
- Escolha salva entre sessões (PlayerPrefs, igual ao idioma) e aplicada ao abrir o jogo.
- Os blocos Theme sincronizados: trocar num atualiza o outro.

## Não-objetivos
- Criar toggles sozinho a partir das pastas (o usuário duplica e renomeia).
- Mudar cor de texto, fontes ou sprites fora de `UI_On_Game/<tema>/`.

## Abordagens
- **A) Catálogo gerado sozinho (ESCOLHIDA).** Script de editor varre as subpastas de `UI_On_Game` e
  monta um ScriptableObject com, por tema, as sprites indexadas por *arquivo + nome da fatia*. Roda
  sozinho quando um PNG dessas pastas é importado/apagado/movido. No jogo, a troca é por essa chave.
  Arquivos não saem do lugar.
- B) Pastas em `Resources` carregadas por caminho: descartada — mexe na organização das pastas e o build
  carrega tudo de todos os temas sempre.

## Como funciona (decidido)
- **Chave de identidade:** `nome do PNG / nome da fatia` (ex.: `UI_Buttons_Painel/UI_Buttons_Painel_30`).
  Qualquer sprite de qualquer tema é reconhecida pela chave, então dá pra trocar de qualquer tema pra
  qualquer outro, não só a partir do Classic.
- **Toggles:** cada toggle do bloco Theme é ligado pelo **nome do GameObject = nome da pasta**. Toggle sem
  pasta correspondente: aviso no console e fica desativado. Só um ligado por vez.
- **Troca imediata** ao clicar no toggle (sem botão de confirmar), e salva na hora.
- **Tema salvo inexistente** (pasta apagada): volta pro Classic.
- **Botões animados** (`Button.controller` dos atributos da loja escreve a sprite por animação): essas
  imagens são re-tematizadas todo frame, depois do Animator.
- **Prefabs criados em runtime:** aplicam o tema ao nascer.

## Chamadas minhas (o usuário pode corrigir)
- Chave do PlayerPrefs `ui_theme`; padrão Classic.
- Catálogo em `Assets/Resources/UIThemeCatalog.asset` (mesmo padrão do RunSettings, pra prefabs que nascem
  em runtime acharem sem referência arrastada), gerado — não editar à mão.
- Fatia que falta num tema (pasta incompleta): mantém a sprite atual e avisa no console uma vez.

## Fica pro implementador
- Como achar as imagens (varredura da cena incluindo desativadas + gancho nos prefabs).
- Testes EditMode da tabela/chave e eval no editor da troca numa cena real.
