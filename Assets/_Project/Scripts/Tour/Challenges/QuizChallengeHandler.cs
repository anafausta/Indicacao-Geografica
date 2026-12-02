using System;
using System.Collections;
using OdisseiaVR.Tour.Data;
using UnityEngine;

namespace OdisseiaVR.Tour.Challenges
{
    /// <summary>Executa um desafio de pergunta e resposta sobre um panorama 360, gerando hotspots interativos.</summary>
    public sealed class QuizChallengeHandler : IChallengeHandler
    {
        private readonly ITourView view;
        private readonly PanoramaPresenter panorama;
        private readonly TourAudio audio;
        private readonly HotspotManager hotspotManager;
        private readonly TourSessionStats stats;
        private readonly MonoBehaviour coroutineHost;
        private readonly float feedbackDelay;

        private QuizChallenge quiz;
        private Action onCompleted;
        private Coroutine feedbackRoutine;

        public ChallengeKind Kind => ChallengeKind.Quiz;

        public QuizChallengeHandler(ITourView view, PanoramaPresenter panorama, TourAudio audio,
                                    HotspotManager hotspotManager, float feedbackDelay,
                                    MonoBehaviour coroutineHost, TourSessionStats stats = null)
        {
            this.view = view;
            this.panorama = panorama;
            this.audio = audio;
            this.hotspotManager = hotspotManager;
            this.feedbackDelay = feedbackDelay;
            this.coroutineHost = coroutineHost;
            this.stats = stats;
        }

        public void Begin(ChallengeContext context)
        {
            quiz = (QuizChallenge)context.Challenge;
            onCompleted = context.OnCompleted;

            audio.PlayMusic(context.Location.BackgroundMusic);
            panorama.Show(quiz.Panorama, quiz.InitialYRotation);

            if (hotspotManager != null && quiz.Hotspots != null)
            {
                stats?.RegisterHotspotsAvailable(quiz.Hotspots.Count);
                hotspotManager.SpawnHotspots(quiz.Hotspots, quiz.InitialYRotation);
            }

            view.AnswerSelected += OnAnswerSelected;
            view.ShowQuiz(quiz.Question, quiz.Answers);
        }

        public void End()
        {
            view.AnswerSelected -= OnAnswerSelected;

            if (hotspotManager != null)
            {
                hotspotManager.ClearHotspots();
            }

            if (feedbackRoutine != null && coroutineHost != null)
            {
                coroutineHost.StopCoroutine(feedbackRoutine);
            }

            feedbackRoutine = null;
            quiz = null;
            onCompleted = null;
        }

        private void OnAnswerSelected(int index)
        {
            if (quiz == null || feedbackRoutine != null) return;

            feedbackRoutine = coroutineHost.StartCoroutine(ShowFeedback(index));
        }

        private IEnumerator ShowFeedback(int index)
        {
            bool isCorrect = quiz.IsCorrect(index);

            // Registra a tentativa nas estatísticas do tour
            stats?.RegisterAnswer(quiz.Question, isCorrect);

            view.SetInteractable(false);
            view.MarkAnswer(index, isCorrect);
            if (isCorrect) audio.PlayCorrect(); else audio.PlayIncorrect();

            yield return new WaitForSeconds(feedbackDelay);

            feedbackRoutine = null;

            if (isCorrect)
            {
                if (hotspotManager != null)
                {
                    hotspotManager.ClearHotspots();
                }

                onCompleted?.Invoke();
            }
            else
            {
                view.ShowQuiz(quiz.Question, quiz.Answers);
            }
        }
    }
}