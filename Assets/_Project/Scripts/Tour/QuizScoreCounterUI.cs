using TMPro;
using UnityEngine;

namespace OdisseiaVR.Tour
{
    /// <summary>
    /// Exibe em tempo real os acertos, erros e o progresso da pergunta atual acima do PainelQuiz.
    /// </summary>
    public sealed class QuizScoreCounterUI : MonoBehaviour
    {
        [Header("Textos do Contador")]
        [SerializeField] private TextMeshProUGUI hitsText;
        [SerializeField] private TextMeshProUGUI errorsText;
        [SerializeField] private TextMeshProUGUI progressText;

        private TourSessionStats boundStats;

        public void Bind(TourSessionStats stats)
        {
            Unbind();
            boundStats = stats;
            if (boundStats != null)
            {
                boundStats.ScoreChanged += UpdateScore;
                UpdateScore(boundStats.TotalHits, boundStats.TotalErrors);
            }
        }

        public void UpdateProgress(int currentQuestionNumber, int totalQuestions)
        {
            if (progressText != null)
            {
                progressText.text = $"{currentQuestionNumber} / {totalQuestions}";
            }
        }

        private void UpdateScore(int hits, int errors)
        {
            if (hitsText != null) hitsText.text = hits.ToString();
            if (errorsText != null) errorsText.text = errors.ToString();
        }

        private void Unbind()
        {
            if (boundStats != null)
            {
                boundStats.ScoreChanged -= UpdateScore;
                boundStats = null;
            }
        }

        private void OnDestroy() => Unbind();
    }
}