using TMPro;
using UnityEngine;
using UnityEngine.UI;

// D9.5 — resumo do fim da run, montado pelo usuário na _TestScene (Canvas desativado, Sort Order
// abaixo do da transição pra o CircleWipe revelar). O RunSummaryUI chama Show no fim da run.
// 2026-12-04: dois painéis do usuário, os dois começam desativados — GameOver_Painel (morreu) e
// Victory_Painel (venceu); cada um com "Survival Time" (mm:ss) e "Total" (gold coletado NA run).
// Liga o Canvas (root) e SÓ o painel do resultado. O botão vai pro menu sem transição (RunExit).
public class RunSummaryScreen : MonoBehaviour
{
    [System.Serializable]
    public class ResultPanel
    {
        [Tooltip("O painel inteiro (começa desativado).")]
        public GameObject panel;
        [Tooltip("Survival_Time/Time — tempo sobrevivido (mm:ss).")]
        public TMP_Text timeText;
        [Tooltip("Total/Total_Value — gold coletado na run (\"XG\").")]
        public TMP_Text goldText;
        [Tooltip("Back_To_Menu.")]
        public Button backButton;
    }

    [Tooltip("Objeto que liga/desliga a tela inteira (o Canvas do resumo).")]
    [SerializeField] private GameObject root;
    [SerializeField] private ResultPanel gameOver = new();
    [SerializeField] private ResultPanel victory = new();

    public void Show(bool won, float secondsSurvived, int bossesKilled, int totalBosses)
    {
        Fill(won ? victory : gameOver, secondsSurvived);
        if (gameOver.panel != null) gameOver.panel.SetActive(!won);
        if (victory.panel != null) victory.panel.SetActive(won);
        (root != null ? root : gameObject).SetActive(true);
    }

    private static void Fill(ResultPanel p, float secondsSurvived)
    {
        if (p.timeText != null) p.timeText.text = RunSummaryRules.FormatTime(secondsSurvived);
        if (p.goldText != null) p.goldText.text = RunSummaryRules.GoldText(RunGold.Amount);
        if (p.backButton != null)
        {
            p.backButton.onClick.RemoveListener(RunExit.ToMainMenu);
            p.backButton.onClick.AddListener(RunExit.ToMainMenu);
        }
    }
}
