using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using ImHuman.Online;
using UnityEngine;

namespace ImHuman.Presentation
{
    // Authored offline fixtures exercise the same terminal ballot and group-reveal presentation as online.
    public sealed class LocalTurnDemo : MonoBehaviour
    {
        private ShipPreviewController cameraRig;
        private ShipAudioDirector audio;
        private readonly CrewTerminalView[] terminals = new CrewTerminalView[2];
        private readonly MatchHologram hologram = new();
        private readonly Dictionary<string, Transform> seats = new();
        private CrewGroupReveal reveal;
        private CrewResponseHolograms responseHolograms;
        private ShipMatch match;
        private bool running, transitioning, showingExample, submitted;
        private string phase;
        private int halfIndex;
        private const double PreviewPhaseSeconds = 15;
        private double phaseEnds;
        private bool previewExpired;
        private Scoreboard board;
        private int Asking => halfIndex % 2;
        private int Responding => 1 - Asking;

        private void Start()
        {
            cameraRig = GetComponent<ShipPreviewController>();
            audio = GetComponent<ShipAudioDirector>();
            reveal = gameObject.AddComponent<CrewGroupReveal>();
            reveal.useFaceKit = true;   // same as online: reveal emotions on the original face kit
            responseHolograms = gameObject.AddComponent<CrewResponseHolograms>();
            responseHolograms.Confirmed += votes => Vote(Asking, votes);
            cameraRig.IsTurnDemoActive = true;
            for (int i = 0; i < 2; i++)
            {
                int team = i;
                terminals[i] = gameObject.AddComponent<CrewTerminalView>();
                terminals[i].Build(cameraRig, i, true, audio);
                terminals[i].SubmitRequested += () => Submit(team);
                terminals[i].BallotRequested += ballot => Vote(team, ballot);
            }
            Restart();
        }

        private void Restart()
        {
            StopAllCoroutines();
            halfIndex = 0;
            board = new Scoreboard
            {
                totalRounds = 3, rows = new[] { new ScoreRow { team = "BLUE" }, new ScoreRow { team = "RED" } },
                players = new[]
                {
                    new PlayerScoreRow { team = "BLUE", nickname = "Petrea" },
                    new PlayerScoreRow { team = "BLUE", nickname = "Eva" },
                    new PlayerScoreRow { team = "RED", nickname = "Edic" },
                    new PlayerScoreRow { team = "RED", nickname = "Cristi" }
                }
            };
            StartCoroutine(BeginTurn(false));
        }

        private IEnumerator BeginTurn(bool blackout)
        {
            transitioning = true;
            running = true;
            showingExample = false;
            reveal.Close();
            responseHolograms.Clear();
            foreach (var terminal in terminals) terminal.SetMonitorVisible(true);
            if (blackout) yield return cameraRig.Reshuffle(BuildTurn);
            else BuildTurn();
            yield return cameraRig.ApproachTerminal(terminals[Asking].Screen);
            terminals[Asking].EditQuestion();
            StartPreviewClock();
            transitioning = false;
        }

        private void BuildTurn()
        {
            seats.Clear();
            string team = Asking == 0 ? "BLUE" : "RED";
            match = new ShipMatch
            {
                mode = "THREE_RESPONDENTS", turnId = Guid.NewGuid().ToString(),
                askingTeam = team, round = halfIndex / 2 + 1, half = halfIndex % 2 + 1, scoreboard = board
            };
            var people = new List<CrewMember>();
            for (int i = 0; i < 2; i++)
            {
                var row = cameraRig.seats.Where(s => s != null && (s.position.z < 0 ? 0 : 1) == i)
                    .OrderBy(s => s.position.x).ToArray();
                for (int index = 0; index < row.Length; index++)
                {
                    string id = Guid.NewGuid().ToString();
                    people.Add(new CrewMember { participantId = id, displayName = $"Crew {id.Substring(0, 4)}", team = i == 0 ? "BLUE" : "RED" });
                    seats[id] = row[index];
                }
            }
            match.participants = people.ToArray();
            match.questionerId = people.First(p => p.team == team).participantId;
            match.respondents = people.Where(p => p.team != team).Select(p =>
                new RespondentAnswer { respondentId = p.participantId, voteEligible = true }).ToArray();
            terminals[Asking].PositionAtCabin(seats[match.questionerId]);
            terminals[Responding].PositionAtCabin(seats[match.respondents[0].respondentId]);
            phase = "QUESTION";
            submitted = false;
            foreach (var terminal in terminals) terminal.Waiting(ImHuman.Localization.UiLocale.T("O întrebare pentru toți cei trei adversari."));
        }

        private void Submit(int team)
        {
            if (!running || transitioning || previewExpired || string.IsNullOrWhiteSpace(terminals[team].Draft)) return;
            if (phase == "QUESTION" && team == Asking)
            {
                match.question = terminals[team].Draft.Trim();
                StartCoroutine(ToAnswers());
            }
            else if (phase == "ANSWER" && team == Responding && !submitted)
            {
                submitted = match.ownAnswerSubmitted = true;
                match.respondents[0].answer = terminals[team].Draft.Trim();
                terminals[team].Waiting(ImHuman.Localization.UiLocale.T("Răspunsul tău este trimis. Celelalte două răspunsuri sunt pregătite."));
                StartCoroutine(ToVote());
            }
        }

        private IEnumerator ToAnswers()
        {
            transitioning = true;
            phase = "ANSWER";
            terminals[Asking].Waiting(match.question + Environment.NewLine + Environment.NewLine + ImHuman.Localization.UiLocale.T("Cei trei adversari răspund."));
            yield return cameraRig.ApproachTerminal(terminals[Responding].Screen);
            terminals[Responding].EditAnswer(match.question);
            StartPreviewClock();
            audio?.TerminalReady();
            transitioning = false;
        }

        private IEnumerator ToVote()
        {
            transitioning = true;
            // Offline preview mirrors simultaneous publication at the answer deadline.
            while (Time.realtimeSinceStartupAsDouble < phaseEnds) yield return null;
            match.respondents[1].answer = ImHuman.Localization.UiLocale.T("Aș lua o pauză cu echipa și o cafea.");
            match.respondents[2].answer = ImHuman.Localization.UiLocale.T("Probabil aș uita ce voiam să fac și m-aș întoarce după telefon.");
            match.ownAnswerSubmitted = false;
            phase = "VOTE";
            foreach (var terminal in terminals) terminal.SetMonitorVisible(false);
            responseHolograms.Show(cameraRig.previewCamera, match.turnId, match.question, match.respondents, Names(),
                id => seats.TryGetValue(id, out var seat) ? seat : null, null, true);
            responseHolograms.StartPreviewVoteTimer(15);
            cameraRig.FrameCrewVotingRow(Responding);
            audio?.MessageSent();
            transitioning = false;
        }

        private void StartPreviewClock()
        {
            phaseEnds = Time.realtimeSinceStartupAsDouble + PreviewPhaseSeconds;
            previewExpired = false;
        }

        private void Update()
        {
            bool timed = running && !showingExample && phase is "QUESTION" or "ANSWER";
            double remaining = Math.Max(0, phaseEnds - Time.realtimeSinceStartupAsDouble);
            for (int i = 0; i < terminals.Length; i++)
                terminals[i]?.SetPhaseCountdown(phase, remaining, (float)(remaining / PreviewPhaseSeconds),
                    timed && phaseEnds > 0, !transitioning && (phase == "QUESTION" ? i == Asking : i == Responding && !submitted));
            if (!timed || transitioning || previewExpired || remaining > 0 || phaseEnds <= 0) return;
            previewExpired = true;
            int team = phase == "QUESTION" ? Asking : Responding;
            terminals[team].LockInput();
            terminals[team].Waiting(ImHuman.Localization.UiLocale.T("Timp expirat · simulare vizuală.\nRepornește demo-ul pentru o nouă probă.\nÎn jocul online, serverul aplică penalizarea și continuă tura."));
        }

        private string[] Names() => match.respondents.Select((r, i) => $"{i + 1} · " +
            match.participants.First(p => p.participantId == r.respondentId).displayName).ToArray();

        private void Vote(int team, VoteChoice[] votes)
        {
            if (!running || transitioning || phase != "VOTE" || team != Asking || votes?.Length != 3) return;
            match.ownVotes = votes;
            responseHolograms.Hide();
            StartCoroutine(Reveal(votes));
        }

        private IEnumerator Reveal(VoteChoice[] votes)
        {
            transitioning = true;
            phase = "REVEAL";
            var results = match.respondents.Select((r, i) => new RespondentResult
            {
                respondentId = r.respondentId, identity = i == 0 ? "HUMAN" : "AI",
                nickname = i == 0 ? (Responding == 0 ? "Petrea" : "Edic") : i == 1 ? "Nova" : "Flint",
                appearance = i == 0 ? WireAppearance.FromLocal(AvatarAppearance.Load()) : null
            }).ToArray();
            foreach (var result in results)
                result.identified = votes.First(v => v.respondentId == result.respondentId).choice == result.identity;
            int points = results.Sum(result => votes.First(v => v.respondentId == result.respondentId).choice == result.identity ? 1 : -1);
            match.result = new TurnResult { respondents = results, teamPoints = points };
            board.rows[Asking].points += points;
            // Two authored demo voters share a ballot. The online server owns real averages and scores.
            foreach (var player in board.players.Where(p => p.team == match.askingTeam))
            {
                player.points += points;
                player.correctGuesses += (3 + points) / 2;
                player.incorrectGuesses += (3 - points) / 2;
            }
            board.completedHalves++;
            foreach (var terminal in terminals) terminal.SetMonitorVisible(false);
            yield return reveal.Play(cameraRig, audio, match, id => seats.TryGetValue(id, out var seat) ? seat : null);
            transitioning = false;
            if (halfIndex == 5)
            {
                phase = "FINISHED";
                board.winnerTeam = board.rows[0].points == board.rows[1].points ? null : board.rows[0].points > board.rows[1].points ? "BLUE" : "RED";
                board.finishReason = board.winnerTeam == null ? "DRAW" : "ROUNDS";
            }
        }

        private void OnGUI()
        {
            using var theme = CrewUiTheme.Use();
            if (!running || match == null) return;
            if (!transitioning && !showingExample && !previewExpired &&
                (phase is "QUESTION" or "ANSWER") && phaseEnds > 0 &&
                phaseEnds - Time.realtimeSinceStartupAsDouble <= 5)
                CrewPhaseTimer.DrawScreenAlert();
            if (phase == "VOTE") return;
            if (phase == "FINISHED" || showingExample)
            {
                hologram.Final(board, "BLUE", true, () => { if (showingExample) showingExample = false; else Restart(); },
                    showingExample ? ImHuman.Localization.UiLocale.T("Înapoi la demo") : ImHuman.Localization.UiLocale.T("Revanșă"));
                return;
            }
            if (!transitioning && (phase is "QUESTION" or "ANSWER")) return;
            if (phase == "VOTE" || phase == "ANSWER")
                foreach (var respondent in match.respondents)
                    hologram.Seat(cameraRig.previewCamera, seats[respondent.respondentId],
                        match.participants.First(p => p.participantId == respondent.respondentId).displayName,
                        phase == "VOTE" ? ImHuman.Localization.UiLocale.T("A răspuns") : ImHuman.Localization.UiLocale.T("Răspunde"));
            string instruction = phase switch
            {
                "QUESTION" => ImHuman.Localization.UiLocale.T("Scrie o întrebare pentru toți cei trei adversari."),
                "ANSWER" => ImHuman.Localization.UiLocale.T("Scrie răspunsul propriu. Demo-ul completează celelalte două răspunsuri."),
                "VOTE" => ImHuman.Localization.UiLocale.T("Alege OM sau AI pentru fiecare, apoi confirmă buletinul."),
                _ => $"{MatchHologram.TeamName(match.askingTeam)} · {MatchHologram.Points(match.result?.teamPoints ?? 0)} puncte"
            };
            hologram.Status(ImHuman.Localization.UiLocale.F("{0} · Runda {1}/3 · Jumătatea {2}/2", ImHuman.Localization.UiLocale.Phase(phase), match.round, match.half), instruction,
                ImHuman.Localization.UiLocale.F("Albastru {0} · Roșu {1}", MatchHologram.Points(board.rows[0].points), MatchHologram.Points(board.rows[1].points)), () =>
            {
                GUI.enabled = !transitioning;
                if (phase == "REVEAL" && GUILayout.Button(ImHuman.Localization.UiLocale.T("Jumătatea următoare")))
                {
                    halfIndex++;
                    StartCoroutine(BeginTurn(true));
                }
                if (GUILayout.Button(ImHuman.Localization.UiLocale.T("Vezi tabela de probă"))) showingExample = true;
                GUI.enabled = true;
            });
        }

        public void StopForArtPreview()
        {
            StopAllCoroutines();
            running = transitioning = false;
            reveal?.Close();
            responseHolograms?.Clear();
            cameraRig.IsTurnDemoActive = false;
            foreach (var terminal in terminals) { terminal.SetMonitorVisible(true); terminal.Idle(); }
            cameraRig.Overview();
        }
        private void OnDisable() { if (cameraRig != null) StopForArtPreview(); }
        private void OnDestroy() => hologram.Release();
    }
}


