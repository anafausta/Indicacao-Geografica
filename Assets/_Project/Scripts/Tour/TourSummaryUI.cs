using System;
using OdisseiaVR.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OdisseiaVR.Tour
{
    public sealed class TourSummaryUI : MonoBehaviour
    {
        [Header("Cabeçalho e Patente")]
        [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private TextMeshProUGUI rankBadgeText;

        [Header("Métricas Principais")]
        [SerializeField] private TextMeshProUGUI totalHitsText;
        [SerializeField] private TextMeshProUGUI totalErrorsText;
        [SerializeField] private TextMeshProUGUI firstTryText;

        [Header("Destaques das Perguntas")]
        [SerializeField] private TextMeshProUGUI mostMissedQuestionText;
        [SerializeField] private TextMeshProUGUI mostMissedBadgeText;
        [SerializeField] private TextMeshProUGUI firstTryHighlightText;

        [Header("Gamificação Extra")]
        [SerializeField] private TextMeshProUGUI bestStreakText;
        [SerializeField] private TextMeshProUGUI hotspotsExploredText;
        [SerializeField] private TextMeshProUGUI explorationTimeText;

        [Header("Ações")]
        [SerializeField] private Button returnLobbyButton;

        private Action onReturnLobby;
        private TourSessionStats currentStats;

        private void Awake()
        {
            if (returnLobbyButton != null)
                returnLobbyButton.onClick.AddListener(() => onReturnLobby?.Invoke());

            gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            LocalizationManager.OnLanguageChanged += OnLanguageChanged;
        }

        private void OnDisable()
        {
            LocalizationManager.OnLanguageChanged -= OnLanguageChanged;
        }

        private void OnLanguageChanged(AppLanguage newLang)
        {
            if (currentStats != null)
                ApplyContent(currentStats, newLang);
        }

        public void Show(TourSessionStats stats, Action onReturnToLobby)
        {
            // Ativa toda a cadeia de pais caso esteja dentro de algum objeto desativado
            Transform current = transform.parent;
            while (current != null)
            {
                if (!current.gameObject.activeSelf)
                    current.gameObject.SetActive(true);
                current = current.parent;
            }

            gameObject.SetActive(true);
            onReturnLobby = onReturnToLobby;
            currentStats = stats;

            if (stats != null)
            {
                try
                {
                    ApplyContent(stats, LocalizationManager.CurrentLanguage);
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[TourSummaryUI] Erro em ApplyContent: {ex}");
                }
            }
        }

        private void ApplyContent(TourSessionStats stats, AppLanguage lang)
        {
            if (titleText != null)
                titleText.text = GetLocalizedTitle(lang);

            if (rankBadgeText != null)
            {
                rankBadgeText.text = GetLocalizedRank(stats.GetRank(), lang);
                rankBadgeText.color = new Color32(26, 19, 0, 255);
            }

            if (totalHitsText != null)
                totalHitsText.text = stats.TotalHits.ToString();

            if (totalErrorsText != null)
                totalErrorsText.text = stats.TotalErrors.ToString();

            if (firstTryText != null)
                firstTryText.text = $"{stats.FirstTryCount} / {stats.TotalQuestions}";

            if (mostMissedQuestionText != null)
            {
                QuestionStat mostMissed = stats.GetMostMissedQuestion();
                mostMissedQuestionText.text = mostMissed != null
                    ? $"{mostMissed.QuestionText} ({mostMissed.Errors}x)"
                    : lang switch
                    {
                        AppLanguage.EN => "None! Flawless run!",
                        AppLanguage.ES => "¡Ninguna! ¡Recorrido perfecto!",
                        _ => "Nenhuma! Desempenho perfeito!"
                    };
            }

            if (firstTryHighlightText != null)
            {
                QuestionStat firstTry = stats.GetFirstTryHighlight();
                firstTryHighlightText.text = firstTry != null
                    ? firstTry.QuestionText
                    : lang switch
                    {
                        AppLanguage.EN => "Keep exploring to nail them on the first try!",
                        AppLanguage.ES => "¡Sigue explorando para acertar a la primera!",
                        _ => "Continue explorando para acertar de primeira!"
                    };
            }

            if (bestStreakText != null)
                bestStreakText.text = $"{stats.BestStreak}x";

            if (hotspotsExploredText != null)
                hotspotsExploredText.text = $"{stats.UniqueHotspotsOpened} / {stats.TotalHotspotsAvailable}";

            if (explorationTimeText != null)
            {
                TimeSpan t = TimeSpan.FromSeconds(stats.ElapsedSeconds);
                explorationTimeText.text = $"{t.Minutes:D2}:{t.Seconds:D2}";
            }

            FixContrastAndLabels(lang);
        }

        private void FixContrastAndLabels(AppLanguage lang)
        {
            Image rootImg = GetComponent<Image>();
            if (rootImg != null)
                rootImg.color = new Color32(18, 22, 30, 248);

            foreach (var img in GetComponentsInChildren<Image>(true))
            {
                if (img == rootImg || img.GetComponent<Button>() != null) continue;
                string n = img.gameObject.name.ToLowerInvariant();
                if (n.Contains("card") || n.Contains("box") || n.Contains("metric") || n.Contains("highlight"))
                    img.color = new Color32(28, 35, 48, 245);
            }

            foreach (var tmp in GetComponentsInChildren<TextMeshProUGUI>(true))
            {
                if (tmp == null) continue;

                if (!string.IsNullOrEmpty(tmp.text))
                {
                    tmp.text = tmp.text
                        .Replace("\u2713", "+")
                        .Replace("\u2715", "x")
                        .Replace("\u2605", "*")
                        .Replace("\u2302", "")
                        .Replace("□", "")
                        .Trim();
                }

                if (tmp == rankBadgeText || tmp.GetComponentInParent<Button>() != null)
                    tmp.color = new Color32(26, 19, 0, 255);

                if (tmp == titleText || tmp == rankBadgeText || tmp == totalHitsText ||
                    tmp == totalErrorsText || tmp == firstTryText || tmp == mostMissedQuestionText ||
                    tmp == firstTryHighlightText || tmp == bestStreakText ||
                    tmp == hotspotsExploredText || tmp == explorationTimeText)
                    continue;

                string upper = (tmp.text ?? string.Empty).ToUpperInvariant();

                if (upper.Contains("TOUR CONCLU") || upper.Contains("TOUR COMPLETED") || upper.Contains("TOUR COMPLETADO"))
                    tmp.text = lang == AppLanguage.EN ? "• TOUR COMPLETED" : lang == AppLanguage.ES ? "• TOUR COMPLETADO" : "• TOUR CONCLUÍDO";
                else if (upper.Contains("ACERTOS TOTAIS") || upper.Contains("TOTAL HITS") || upper.Contains("ACIERTOS TOTALES"))
                    tmp.text = lang == AppLanguage.EN ? "TOTAL HITS" : lang == AppLanguage.ES ? "ACIERTOS TOTALES" : "ACERTOS TOTAIS";
                else if (upper.Contains("ERROS TOTAIS") || upper.Contains("TOTAL ERRORS") || upper.Contains("ERRORES TOTALES"))
                    tmp.text = lang == AppLanguage.EN ? "TOTAL ERRORS" : lang == AppLanguage.ES ? "ERRORES TOTALES" : "ERROS TOTAIS";
                else if (upper.Contains("ACERTO DE PRIMEIRA") || upper.Contains("FIRST TRY") || upper.Contains("ACIERTO A LA PRIMERA"))
                    tmp.text = lang == AppLanguage.EN ? "FIRST TRY" : lang == AppLanguage.ES ? "ACIERTO A LA PRIMERA" : "ACERTO DE PRIMEIRA";
                else if (upper.Contains("MANDOU BEM DE PRIMEIRA") || upper.Contains("NAILED ON FIRST TRY") || upper.Contains("ACERTADA A LA PRIMERA"))
                    tmp.text = lang == AppLanguage.EN ? "NAILED ON FIRST TRY" : lang == AppLanguage.ES ? "ACERTADA A LA PRIMERA" : "MANDOU BEM DE PRIMEIRA";
                else if (upper.Contains("PERGUNTA QUE MAIS ERROU") || upper.Contains("MOST MISSED QUESTION") || upper.Contains("PREGUNTA MÁS FALLADA"))
                    tmp.text = lang == AppLanguage.EN ? "MOST MISSED QUESTION" : lang == AppLanguage.ES ? "PREGUNTA MÁS FALLADA" : "PERGUNTA QUE MAIS ERROU";
                else if (upper.Contains("SEQUÊNCIA MÁXIMA") || upper.Contains("SEQUENCIA MAXIMA") || upper.Contains("BEST STREAK") || upper.Contains("MEJOR RACHA"))
                    tmp.text = lang == AppLanguage.EN ? "BEST STREAK" : lang == AppLanguage.ES ? "MEJOR RACHA" : "SEQUÊNCIA MÁXIMA";
                else if (upper.Contains("CURIOSIDADE") || upper.Contains("CURIOSITY") || upper.Contains("CURIOSIDAD"))
                    tmp.text = lang == AppLanguage.EN ? "CURIOSITY" : lang == AppLanguage.ES ? "CURIOSIDAD" : "CURIOSIDADE";
                else if (upper.Contains("TEMPO DE EXPLORA") || upper.Contains("EXPLORATION TIME") || upper.Contains("TIEMPO DE EXPLORACI"))
                    tmp.text = lang == AppLanguage.EN ? "EXPLORATION TIME" : lang == AppLanguage.ES ? "TIEMPO DE EXPLORACIÓN" : "TEMPO DE EXPLORAÇÃO";
                else if (upper.Contains("VOLTAR AO LOBBY") || upper.Contains("RETURN TO LOBBY") || upper.Contains("VOLVER AL LOBBY"))
                    tmp.text = lang == AppLanguage.EN ? "RETURN TO LOBBY" : lang == AppLanguage.ES ? "VOLVER AL LOBBY" : "VOLTAR AO LOBBY";
                else if (upper.Contains("PROGRESSO REGISTRADO") || upper.Contains("PROGRESS RECORDED") || upper.Contains("PROGRESO REGISTRADO"))
                    tmp.text = lang == AppLanguage.EN ? "Progress recorded in the current OdisseiaVR session." : lang == AppLanguage.ES ? "Progreso registrado en la sesión actual de OdisseiaVR." : "Progresso registrado na sessão atual do OdisseiaVR.";
            }
        }

        private static string GetLocalizedTitle(AppLanguage lang) => lang switch
        {
            AppLanguage.EN => "EXPEDITION SUMMARY",
            AppLanguage.ES => "RESUMEN DE LA EXPEDICIÓN",
            _ => "RESUMO DA EXPEDIÇÃO"
        };

        private static string GetLocalizedRank(ExplorerRank rank, AppLanguage lang) => (rank, lang) switch
        {
            (ExplorerRank.HeritageMaster, AppLanguage.EN) => "Heritage Master",
            (ExplorerRank.HeritageMaster, AppLanguage.ES) => "Maestro del Patrimonio",
            (ExplorerRank.HeritageMaster, _) => "Mestre do Patrimônio",

            (ExplorerRank.ExperiencedExplorer, AppLanguage.EN) => "Experienced Explorer",
            (ExplorerRank.ExperiencedExplorer, AppLanguage.ES) => "Explorador Experimentado",
            (ExplorerRank.ExperiencedExplorer, _) => "Explorador Experiente",

            (_, AppLanguage.EN) => "Curious Visitor",
            (_, AppLanguage.ES) => "Visitante Curioso",
            _ => "Visitante Curioso"
        };
    }
}