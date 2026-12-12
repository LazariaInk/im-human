using System;
using System.Collections;
using System.Linq;
using ImHuman.Online;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace ImHuman.Presentation
{
    // Offline presentation fixtures only. Online deadlines and penalties remain server-owned.
    public sealed class TimedRoundPreview : MonoBehaviour
    {
        [Min(3)] public float previewSeconds = 12;
        private ShipPreviewController ship;
        private CrewTerminalView terminal;
        private CrewResponseHolograms holograms;
        private CrewGroupReveal reveal;
        private readonly ShipPhaseClock clock = new();
        private WirePayload snapshot;
        private Transform[] seats;
        private string phase, notice;
        private bool timeoutHuman, transitioning;
        private Coroutine animation;
        private string turn;
        private int sequence;
        private static string Question => ImHuman.Localization.UiLocale.T("Ce ai face dacă ai avea o zi liberă pe Pământ?");
        private double Now => Time.realtimeSinceStartupAsDouble;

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
            ship = FindAnyObjectByType<ShipPreviewController>();
            ship.GetComponent<ShipOnlineController>().enabled = false;
            ship.GetComponent<ShipMenuDance>()?.Hide();
            ship.CleanCapture = true;
            ship.IsTurnDemoActive = true;
            ship.GetComponent<ShipAudioDirector>().ShowQuickControls = false;
            terminal = gameObject.AddComponent<CrewTerminalView>();
            terminal.Build(ship.previewCamera, 0, true, ship.GetComponent<ShipAudioDirector>());
            terminal.SubmitRequested += Submit;
            holograms = gameObject.AddComponent<CrewResponseHolograms>();
            holograms.Confirmed += Vote;
            reveal = gameObject.AddComponent<CrewGroupReveal>();
            seats = ship.seats.Where(s => s != null && s.position.z > 0).OrderBy(s => s.position.x).ToArray();
            Scenario(7);
        }

        private ShipMatch Fixture()
        {
            turn = "preview-" + ++sequence;
            return new ShipMatch
            {
                mode = "THREE_RESPONDENTS", turnId = turn, round = 1, half = 1, askingTeam = "BLUE", question = Question,
                respondents = new[]
                {
                    new RespondentAnswer { respondentId = "a", voteEligible = true },
                    new RespondentAnswer { respondentId = "b", voteEligible = true },
                    new RespondentAnswer { respondentId = "c", voteEligible = true }
                }
            };
        }

        private void Scenario(int mode)
        {
            if (animation != null) StopCoroutine(animation);
            animation = null; transitioning = false;
            reveal.Close(); holograms.Clear(); timeoutHuman = mode == 3;
            notice = ImHuman.Localization.UiLocale.T("SIMULARE OFFLINE · date exemplu");
            snapshot = new WirePayload { matchId = "preview", match = Fixture() };
            if (mode == 7) { Publish(); return; }
            if (mode == 6)
            {
                phase = "FINISHED"; snapshot.phase = phase;
                snapshot.match.result = new TurnResult { outcome = "AI_TIMEOUT", respondents = Array.Empty<RespondentResult>() };
                clock.Apply(snapshot, Now); terminal.SetMonitorVisible(false); ship.Overview();
                notice = ImHuman.Localization.UiLocale.T("Tura anulată din cauza unei probleme tehnice · fără reveal");
                return;
            }
            phase = mode == 2 ? "QUESTION" : "ANSWER";
            snapshot.phase = phase;
            snapshot.serverTime = DateTimeOffset.UtcNow.ToString("O");
            snapshot.match.phaseDeadline = DateTimeOffset.UtcNow.AddSeconds(previewSeconds).ToString("O");
            clock.Apply(snapshot, Now);
            terminal.SetMonitorVisible(true);
            ship.FocusTerminal(terminal.Screen);
            if (phase == "QUESTION") terminal.EditQuestion();
            else if (timeoutHuman) terminal.Waiting(ImHuman.Localization.UiLocale.T("Așteptăm răspunsurile…"));
            else terminal.EditAnswer(Question);
        }

        private void Submit()
        {
            if (!clock.CanSubmit(Now) || string.IsNullOrWhiteSpace(terminal.Draft)) return;
            if (phase == "QUESTION") { Scenario(1); return; }
            snapshot.match.ownAnswerSubmitted = true;
            terminal.Waiting(ImHuman.Localization.UiLocale.T("Răspunsul tău a fost trimis.\nAșteptăm răspunsurile…"));
        }

        private void Update()
        {
            if (ship == null) return;
            var keys = Keyboard.current;
            if (keys != null && !terminal.IsTyping)
            {
                if (keys.digit1Key.wasPressedThisFrame) Scenario(1);
                if (keys.digit2Key.wasPressedThisFrame) Scenario(2);
                if (keys.digit3Key.wasPressedThisFrame) Scenario(3);
                if (keys.digit7Key.wasPressedThisFrame) Scenario(7);
                if (keys.digit6Key.wasPressedThisFrame) Scenario(6);
                if (keys.digit4Key.wasPressedThisFrame && phase is "QUESTION" or "ANSWER")
                {
                    snapshot.serverTime = DateTimeOffset.UtcNow.ToString("O");
                    clock.Apply(snapshot, Now);
                    notice = ImHuman.Localization.UiLocale.T("SYNC simulat · termenul și răspunsul trimis sunt păstrate");
                }
                if (keys.digit5Key.wasPressedThisFrame) { Scenario(2); notice = ImHuman.Localization.UiLocale.T("Reset în ANSWER simulat · termen nou, răspunsurile vechi eliminate"); }
            }
            if (!transitioning && phase is "QUESTION" or "ANSWER" && !clock.CanSubmit(Now))
            {
                terminal.LockInput();
                if (phase == "ANSWER") Publish();
                else animation = StartCoroutine(ExpiredQuestion());
            }
        }

        private IEnumerator ExpiredQuestion()
        {
            transitioning = true;
            notice = ImHuman.Localization.UiLocale.T("Întrebarea nu a fost trimisă · Albastru −1 punct (simulare)");
            terminal.Waiting(notice);
            yield return new WaitForSecondsRealtime(2);
            animation = null;
            yield return ship.Reshuffle(() => Scenario(1));
            notice = ImHuman.Localization.UiLocale.T("Jumătate nouă · remapare simulată");
            transitioning = false;
        }

        private Transform Seat(string id) => seats[Array.FindIndex(snapshot.match.respondents, r => r.respondentId == id)];

        private void Publish()
        {
            phase = snapshot.phase = "VOTE";
            snapshot.match.phaseDeadline = null;
            clock.Apply(snapshot, Now);
            var responses = snapshot.match.respondents;
            responses[0].answer = timeoutHuman ? null : ImHuman.Localization.UiLocale.T("La mare. Mi-e dor de apă care nu plutește prin cabină.");
            responses[0].voteEligible = !timeoutHuman;
            responses[1].answer = ImHuman.Localization.UiLocale.T("Aș dormi până târziu, apoi aș ieși la o pizza cu prietenii.");
            responses[2].answer = ImHuman.Localization.UiLocale.T("Un duș lung. Fără să număr fiecare picătură.");
            terminal.SetMonitorVisible(false);
            ship.FrameCrewVotingRow(1);
            snapshot.match.earlyReveals = timeoutHuman ? new[] { HumanTimeout() } : Array.Empty<RespondentResult>();
            holograms.Show(ship.previewCamera, turn, Question, responses,
                new[] { "1 · Crew A7F2", "2 · Crew C9D1", "3 · Crew E4B8" }, Seat, null, true, snapshot.match.earlyReveals);
            if (timeoutHuman)
            {
                snapshot.match.earlyReveals = new[] { HumanTimeout() };
                reveal.ShowEarly(ship, snapshot.match.earlyReveals, Seat);
            }
        }

        private RespondentResult HumanTimeout() => new RespondentResult
        {
            respondentId = "a", identity = "HUMAN", nickname = "Alex", identified = true, timedOut = true,
            appearance = WireAppearance.FromLocal(AvatarAppearance.DefaultMini)
        };

        private void Vote(VoteChoice[] votes)
        {
            if (!ShipBallotRules.Complete(snapshot.match.respondents, votes)) return;
            snapshot.match.ownVotes = votes;
            holograms.Hide();
            phase = snapshot.phase = "REVEAL";
            snapshot.match.result = new TurnResult
            {
                outcome = "VOTED", respondents = snapshot.match.respondents.Select((r, i) => new RespondentResult
                {
                    respondentId = r.respondentId, identity = i == 0 ? "HUMAN" : "AI", nickname = i == 0 ? "Alex" : i == 1 ? "Nova" : "Flint",
                    appearance = i == 0 ? WireAppearance.FromLocal(AvatarAppearance.DefaultMini) : null,
                    timedOut = !r.voteEligible,
                    identified = !r.voteEligible || votes.Any(v => v.respondentId == r.respondentId && v.choice == (i == 0 ? "HUMAN" : "AI"))
                }).ToArray()
            };
            animation = StartCoroutine(reveal.Play(ship, ship.GetComponent<ShipAudioDirector>(), snapshot.match, Seat));
            notice = ImHuman.Localization.UiLocale.T("Reveal de probă · fețele și numele rămân vizibile");
        }

        private void OnGUI()
        {
            using var theme = CrewUiTheme.Use();
            if (ship == null) return;
            if (phase is "QUESTION" or "ANSWER") CrewPhaseTimer.Draw(phase, clock.Remaining(Now), clock.Fraction(Now), clock.Active);
            float width = Mathf.Min(350, Screen.width * .29f);
            GUILayout.BeginArea(new Rect(12, Screen.height - 154, width, 148), GUI.skin.box);
            GUILayout.Label(notice);
            GUILayout.Label(ImHuman.Localization.UiLocale.T("1 Răspuns · 2 Întrebare expirată · 3 Om absent"));
            GUILayout.Label(ImHuman.Localization.UiLocale.T("4 SYNC · 5 Reset · 6 AI timeout · 7 Vot"));
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(ImHuman.Localization.UiLocale.T("Răspuns + timer"))) Scenario(1);
            if (GUILayout.Button(ImHuman.Localization.UiLocale.T("Om absent"))) Scenario(3);
            if (GUILayout.Button(ImHuman.Localization.UiLocale.T("Vot"))) Scenario(7);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(ImHuman.Localization.UiLocale.T("Întrebare"))) Scenario(2);
            if (GUILayout.Button("SYNC") && phase is "QUESTION" or "ANSWER")
            { snapshot.serverTime = DateTimeOffset.UtcNow.ToString("O"); clock.Apply(snapshot, Now); notice = ImHuman.Localization.UiLocale.T("SYNC simulat · countdown păstrat"); }
            if (GUILayout.Button(ImHuman.Localization.UiLocale.T("Reset"))) Scenario(2);
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }
    }
}



