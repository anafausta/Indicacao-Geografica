using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OdisseiaVR.Tour
{
    public sealed class QuestionStat
    {
        public string QuestionText { get; }
        public int Attempts { get; private set; }
        public int Errors { get; private set; }
        public bool Completed { get; private set; }
        public bool FirstTryCorrect => Completed && Errors == 0;

        public QuestionStat(string questionText)
        {
            QuestionText = questionText;
        }

        public void RegisterAttempt(bool isCorrect)
        {
            Attempts++;
            if (isCorrect)
                Completed = true;
            else
                Errors++;
        }
    }

    public enum ExplorerRank
    {
        CuriousVisitor,    // < 70% de primeira
        ExperiencedExplorer, // 70% a 99% de primeira
        HeritageMaster     // 100% de primeira
    }

    /// <summary>
    /// Armazena as métricas de desempenho e gamificação da sessão atual do tour.
    /// </summary>
    public sealed class TourSessionStats
    {
        private readonly Dictionary<string, QuestionStat> questionStats = new Dictionary<string, QuestionStat>();
        private readonly HashSet<string> openedHotspotIds = new HashSet<string>();

        private float startTime;
        private int currentStreak;

        public int TotalHits { get; private set; }
        public int TotalErrors { get; private set; }
        public int BestStreak { get; private set; }
        public int TotalHotspotsAvailable { get; private set; }
        public int UniqueHotspotsOpened => openedHotspotIds.Count;
        public float ElapsedSeconds => Time.unscaledTime - startTime;

        public int TotalQuestions => questionStats.Count;
        public int FirstTryCount => questionStats.Values.Count(q => q.FirstTryCorrect);

        public event Action<int, int> ScoreChanged; // (acertos, erros)

        public void Reset()
        {
            questionStats.Clear();
            openedHotspotIds.Clear();
            TotalHits = 0;
            TotalErrors = 0;
            currentStreak = 0;
            BestStreak = 0;
            TotalHotspotsAvailable = 0;
            startTime = Time.unscaledTime;
            ScoreChanged?.Invoke(TotalHits, TotalErrors);
        }

        public void RegisterHotspotsAvailable(int count)
        {
            TotalHotspotsAvailable += Mathf.Max(0, count);
        }

        public void RegisterHotspotOpened(string hotspotId)
        {
            if (!string.IsNullOrWhiteSpace(hotspotId))
            {
                openedHotspotIds.Add(hotspotId);
            }
        }

        public void RegisterAnswer(string questionText, bool isCorrect)
        {
            string key = questionText ?? string.Empty;
            if (!questionStats.TryGetValue(key, out QuestionStat stat))
            {
                stat = new QuestionStat(key);
                questionStats[key] = stat;
            }

            stat.RegisterAttempt(isCorrect);

            if (isCorrect)
            {
                TotalHits++;
                currentStreak++;
                if (currentStreak > BestStreak)
                    BestStreak = currentStreak;
            }
            else
            {
                TotalErrors++;
                currentStreak = 0;
            }

            ScoreChanged?.Invoke(TotalHits, TotalErrors);
        }

        /// <summary>Retorna a pergunta com maior número de erros (ou null se não houve erros).</summary>
        public QuestionStat GetMostMissedQuestion()
        {
            return questionStats.Values
                .Where(q => q.Errors > 0)
                .OrderByDescending(q => q.Errors)
                .FirstOrDefault();
        }

        /// <summary>Retorna a primeira pergunta acertada sem nenhum erro.</summary>
        public QuestionStat GetFirstTryHighlight()
        {
            return questionStats.Values.FirstOrDefault(q => q.FirstTryCorrect);
        }

        public ExplorerRank GetRank()
        {
            if (TotalQuestions == 0) return ExplorerRank.CuriousVisitor;

            float ratio = (float)FirstTryCount / TotalQuestions;
            if (ratio >= 1f) return ExplorerRank.HeritageMaster;
            if (ratio >= 0.7f) return ExplorerRank.ExperiencedExplorer;
            return ExplorerRank.CuriousVisitor;
        }
    }
}