using System;
using System.Collections;
using System.IO;
using System.Linq;
using ImHuman.Online;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace ImHuman.Presentation
{
    // Website illustration fixtures. Uses the game's terminal/reveal UI, never a live session.
    public sealed class HowToPlayStudio : MonoBehaviour
    {
        private static string Question => ImHuman.Localization.UiLocale.T("Ce ai face dacă ai avea o zi liberă pe Pământ?");
        private ShipPreviewController ship;
        private CrewTerminalView terminal;
        private CrewGroupReveal reveal;
        private CrewResponseHolograms responses;
        private ShipMatch match;
        private Transform[] row;
        private VoteChoice[] ballot;
        private readonly MatchHologram hologram = new();
        private int step = 1;
        private Coroutine revealing;

        private IEnumerator Start()
        {
#if UNITY_EDITOR
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode("Assets/Scenes/ShipPreview.unity",
                new LoadSceneParameters(LoadSceneMode.Additive));
#else
            yield return SceneManager.LoadSceneAsync("ShipPreview", LoadSceneMode.Additive);
#endif
            yield return null;
            SceneManager.SetActiveScene(SceneManager.GetSceneByName("ShipPreview"));
            ship = FindFirstObjectByType<ShipPreviewController>();
            if (ship == null) yield break;
            ship.GetComponent<ShipOnlineController>().enabled = false;
            ship.GetComponent<ShipMenuDance>()?.Hide();
            ship.CleanCapture = true;
            ship.IsTurnDemoActive = true;
            var audio = ship.GetComponent<ShipAudioDirector>();
            if (audio != null) audio.ShowQuickControls = false;
            terminal = gameObject.AddComponent<CrewTerminalView>();
            terminal.Build(ship.previewCamera, 0, true, audio);
            terminal.BallotRequested += votes => { ballot = votes; Show(3); };
            reveal = gameObject.AddComponent<CrewGroupReveal>();
            responses = gameObject.AddComponent<CrewResponseHolograms>();
            row = ship.seats.Where(seat => seat.position.z > 0).OrderBy(seat => seat.position.x).ToArray();
            match = new ShipMatch
            {
                mode = "THREE_RESPONDENTS", turnId = "website-guide", askingTeam = "BLUE", round = 1, half = 1,
                question = Question,
                respondents = new[]
                {
                    new RespondentAnswer { respondentId = "guide-1", answer = ImHuman.Localization.UiLocale.T("M-aș duce la mare. Mi-e dor de apă care nu plutește prin cabină.") },
                    new RespondentAnswer { respondentId = "guide-2", answer = ImHuman.Localization.UiLocale.T("Aș dormi până târziu, apoi aș ieși cu prietenii la o pizza.") },
                    new RespondentAnswer { respondentId = "guide-3", answer = ImHuman.Localization.UiLocale.T("Primul lucru? Un duș lung. Fără să număr fiecare picătură.") }
                },
                scoreboard = new Scoreboard
                {
                    totalRounds = 3, completedHalves = 6, winnerTeam = "BLUE", finishReason = "ROUNDS",
                    rows = new[] { new ScoreRow { team = "BLUE", points = 5 }, new ScoreRow { team = "RED", points = 2 } },
                    players = new[]
                    {
                        new PlayerScoreRow { nickname = "Mara", team = "BLUE", points = 7, correctGuesses = 8, incorrectGuesses = 1 },
                        new PlayerScoreRow { nickname = "Radu", team = "BLUE", points = 3, correctGuesses = 6, incorrectGuesses = 3 },
                        new PlayerScoreRow { nickname = "Alex", team = "RED", points = 3, correctGuesses = 6, incorrectGuesses = 3 },
                        new PlayerScoreRow { nickname = "Eva", team = "RED", points = 1, correctGuesses = 5, incorrectGuesses = 4 }
                    }
                }
            };
            ballot = match.respondents.Select((r, i) => new VoteChoice { respondentId = r.respondentId, choice = i == 2 ? "AI" : "HUMAN" }).ToArray();
            foreach (var response in match.respondents) response.voteEligible = true;
            Show(1);
#if UNITY_EDITOR
            if (File.Exists("Temp/capture-guide.request")) StartCoroutine(ExportGuide());
#endif
            Debug.Log("How to play studio: keys 1–5 select steps; F9 saves PNG to Screenshots/HowToPlay. No server required.");
        }

        private IEnumerator ExportGuide()
        {
            string directory = "Screenshots/HowToPlay/2026-11-29";
            Directory.CreateDirectory(directory);
            int[] steps = { 1, 2, 4 };
            string[] names = { "01-pune-intrebarea.png", "02-ghiceste-om-sau-ai.png", "03-dezvaluirea.png" };
            for (int i = 0; i < steps.Length; i++)
            {
                Show(steps[i]);
                if (steps[i] == 1) terminal.SetOnlinePending(false);
                yield return new WaitForSeconds(5);
                yield return new WaitForEndOfFrame();
                ScreenCapture.CaptureScreenshot(Path.Combine(directory, names[i]), 2);
                yield return new WaitForSeconds(2);
            }
            if (File.Exists("Temp/capture-guide.request")) File.Delete("Temp/capture-guide.request");
            Debug.Log("Three how-to-play screenshots exported.");
        }

        private void Update()
        {
            var keys = Keyboard.current;
            if (ship == null || keys == null) return;
            if (keys.digit1Key.wasPressedThisFrame) Show(1);
            if (keys.digit2Key.wasPressedThisFrame) Show(2);
            if (keys.digit3Key.wasPressedThisFrame) Show(3);
            if (keys.digit4Key.wasPressedThisFrame) Show(4);
            if (keys.digit5Key.wasPressedThisFrame) Show(5);
            if (keys.f9Key.wasPressedThisFrame)
            {
                string directory = Path.Combine(Application.isEditor ? Directory.GetCurrentDirectory() : Application.persistentDataPath, "Screenshots", "HowToPlay");
                Directory.CreateDirectory(directory);
                string path = Path.Combine(directory, $"step-{step}-{DateTime.Now:yyyyMMdd-HHmmss-fff}.png");
                ScreenCapture.CaptureScreenshot(path, 2);
                Debug.Log("Guide photo requested: " + path);
            }
        }

        public void PreviewStep(int next) => Show(next);

        private void Show(int next)
        {
            if (revealing != null) StopCoroutine(revealing);
            revealing = null;
            reveal.Close();
            responses.Clear();
            step = next;
            terminal.SetMonitorVisible(step < 4);
            terminal.SetScore(ImHuman.Localization.UiLocale.T("Runda 1 / 3 · Jumătatea 1 / 2"));
            string[] names = { "1 · Crew A7F2", "2 · Crew C9D1", "3 · Crew E4B8" };
            if (step == 1)
            {
                terminal.EditQuestion();
                terminal.PreviewDraft(Question);
                terminal.LockInput();
                terminal.SetPhaseCountdown("QUESTION", 23, 23f / 30, true, true);
            }
            else if (step < 4)
            {
                terminal.Ballot(match.turnId + (step == 2 ? "-choose" : "-confirmed"), Question, match.respondents, names,
                    step == 3 ? ballot : null, step == 2);
                terminal.SetOnlinePending(false);
            }
            if (step == 2)
            {
                terminal.SetMonitorVisible(false);
                responses.Show(ship.previewCamera, match.turnId, Question, match.respondents, names,
                    id => row[Array.FindIndex(match.respondents, r => r.respondentId == id)], null, true);
                ship.FrameCrewVotingRow(1);
            }
            else if (step < 4) ship.FocusTerminal(terminal.Screen);
            else if (step == 4)
            {
                match.result = new TurnResult
                {
                    teamPoints = ballot.Select((v, i) => v.choice == (i == 0 ? "HUMAN" : "AI") ? 1 : -1).Sum(),
                    respondents = match.respondents.Select((r, i) => new RespondentResult
                    {
                        respondentId = r.respondentId, identity = i == 0 ? "HUMAN" : "AI",
                        nickname = i == 0 ? "Alex" : i == 1 ? "Nova" : "Flint",
                        appearance = i == 0 ? WireAppearance.FromLocal(AvatarAppearance.DefaultMini) : null
                    }).ToArray()
                };
                revealing = StartCoroutine(reveal.Play(ship, ship.GetComponent<ShipAudioDirector>(), match,
                    id => row[Array.FindIndex(match.respondents, r => r.respondentId == id)]));
            }
            else ship.Overview();
        }

        private void OnGUI()
        {
            using var theme = CrewUiTheme.Use();
            if (ship == null) return;
            if (step == 5) hologram.Final(match.scoreboard, "BLUE", false, () => { });
        }

        private void OnDestroy() => hologram.Release();
    }
}


