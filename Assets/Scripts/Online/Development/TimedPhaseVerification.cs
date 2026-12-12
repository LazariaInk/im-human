#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using ImHuman.Presentation;
using UnityEditor;
using UnityEngine;

namespace ImHuman.Online
{
    // Run against a disposable dev/fake-provider backend at localhost:18092.
    internal static class TimedPhaseVerification
    {
        private static readonly List<ShipSession> clients = new();
        private static readonly BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        private static string report;
        [MenuItem("I'm Human/Tests/Timed phases network (localhost 18092)")]
        public static async void Run()
        {
            if (clients.Count != 0) return;
            report = "";
            EditorApplication.update += Tick;
            int code = 0;
            try
            {
                UnitChecks();
                for (int i = 0; i < 2; i++) clients.Add(new ShipSession(new Uri("ws://127.0.0.1:18092/ws"), "Timer" + Guid.NewGuid().ToString("N").Substring(0, 8), "original",
                    new ShipProfile { nickname = "Timer" + i, appearance = WireAppearance.FromLocal(AvatarAppearance.DefaultMini) }));
                await Wait(() => clients.All(c => c.Ready && !c.Busy), "handshake");
                await Command(clients[0], "CREATE_ROOM", "{}");
                await Command(clients[1], "JOIN_ROOM", JsonUtility.ToJson(new RoomRef { roomId = clients[0].Room.roomId }));
                await Wait(() => clients.All(c => c.Room?.phase == "QUESTION"), "countdown", 80);
                string oldTurn = clients[0].Room.match.turnId;
                await Wait(() => clients.All(c => c.Room.match.turnId != oldTurn), "question deadline", 45);
                Check(clients[0].Room.match.lastHalf?.outcome == "QUESTION_TIMEOUT" && clients[0].Room.match.lastHalf.teamPoints == -1, "question penalty");
                Pass("question timeout advances and publishes server penalty");

                await Ask();
                var responder = clients.Single(c => c.Room.match.respondents.Any(r => r.respondentId == c.Room.match.selfId));
                responder.TurnCommand("SUBMIT_ANSWER", "Un răspuns trimis devreme.");
                await Wait(() => responder.Room.match.ownAnswerSubmitted && !responder.Busy, "answer ACK");
                Check(responder.Room.phase == "ANSWER" && clients.All(c => c.Room.match.respondents.All(r => r.answer == null)), "early publication");
                double before = responder.PhaseClock.Remaining(EditorApplication.timeSinceStartup);
                await Task.Delay(300);
                typeof(ShipSession).GetMethod("Reconnect", Private).Invoke(responder, new object[] { "Test resume" });
                await Wait(() => responder.Ready && !responder.Busy, "resume");
                Check(responder.Room.phase == "ANSWER" && responder.Room.match.ownAnswerSubmitted, "submitted answer not restored");
                double after = responder.PhaseClock.Remaining(EditorApplication.timeSinceStartup);
                Check(after > 0 && after < before, "countdown reset on resume");
                Pass("early answer hidden; resume preserves deadline and ownAnswerSubmitted");
                await Wait(() => clients.All(c => c.Room.phase == "VOTE"), "publication at deadline", 45);
                Check(clients[0].Room.match.respondents.All(r => r.answer != null && r.voteEligible), "simultaneous publication");
                await Vote();
                await Next();

                await Ask();
                await Wait(() => clients.All(c => c.Room.phase == "VOTE"), "human timeout", 45);
                var timed = clients[0].Room.match;
                Check(timed.earlyReveals?.Length == 1 && timed.earlyReveals[0].timedOut && timed.earlyReveals[0].identified, "early reveal absent");
                Check(timed.respondents.Count(r => r.voteEligible) == 2 && timed.respondents.Single(r => !r.voteEligible).answer == null, "ineligible human");
                await Vote();
                Pass("missing human is early-revealed; two-target ballot accepted");
                await Next();

                await Ask();
                oldTurn = clients[0].Room.match.turnId;
                clients[0].TurnCommand("DEV_RESET_ROOM");
                await Wait(() => clients.All(c => c.Room?.match == null), "reset in ANSWER");
                Check(clients.All(c => !c.PhaseClock.Active && !c.CanSubmitText), "old clock retained");
                await Task.Delay(5500);
                Check(clients.All(c => c.Room?.match == null), "old answer callback survived reset");
                Pass("reset during ANSWER clears clocks and old callbacks");
            }
            catch (Exception error) { code = 1; report += "FAIL " + error + Environment.NewLine; Debug.LogException(error); }
            finally
            {
                EditorApplication.update -= Tick;
                foreach (var client in clients) client.Dispose(); clients.Clear();
                Directory.CreateDirectory("AssetReview");
                File.WriteAllText("AssetReview/timed-phase-verification.txt", report);
                if (Application.isBatchMode) EditorApplication.Exit(code);
            }
        }

        private static void UnitChecks()
        {
            var clock = new ShipPhaseClock();
            var snapshot = new WirePayload { matchId = "m", phase = "ANSWER", serverTime = "2040-01-01T12:00:00Z",
                match = new ShipMatch { turnId = "t", phaseDeadline = "2040-01-01T12:00:17Z" } };
            clock.Apply(snapshot, 100);
            Check(Math.Abs(clock.Remaining(105) - 12) < .001 && !clock.CanSubmit(117), "server-relative clock");
            snapshot.serverTime = "2040-01-01T12:00:10Z"; clock.Apply(snapshot, 110);
            Check(Math.Abs(clock.Remaining(110) - 7) < .001, "SYNC countdown");
            snapshot.serverTime = "2040-01-01T12:00:00Z"; clock.Apply(snapshot, 111);
            Check(Math.Abs(clock.Remaining(111) - 6) < .001, "stale ACK extended clock");
            snapshot.match = null; clock.Apply(snapshot, 111); Check(!clock.Active, "reset clock");
            var responses = new[] { new RespondentAnswer { respondentId = "a", voteEligible = false },
                new RespondentAnswer { respondentId = "b", voteEligible = true }, new RespondentAnswer { respondentId = "c", voteEligible = true } };
            Check(ShipBallotRules.Complete(responses, new[] { new VoteChoice { respondentId = "b", choice = "AI" }, new VoteChoice { respondentId = "c", choice = "HUMAN" } }), "two-target ballot");
            responses[2].voteEligible = false;
            Check(ShipBallotRules.Complete(responses, new[] { new VoteChoice { respondentId = "b", choice = "AI" } }), "one-target ballot");
            Check(!ShipBallotRules.Complete(responses, new[] { new VoteChoice { respondentId = "a", choice = "AI" } }), "expired target accepted");
            var final = ShipWireJson.Decode("{\"v\":1,\"payload\":{\"phase\":\"FINISHED\",\"match\":{\"result\":{\"outcome\":\"AI_TIMEOUT\",\"teamPoints\":0,\"respondents\":[]}}}}");
            Check(final.payload.match.result.respondents.Length == 0 && final.payload.match.result.outcome == "AI_TIMEOUT", "empty final reveal");
            Pass("clock ignores PC wall time, expires locally without scoring, rejects stale clock; 1/2-target ballots and empty final parse");
        }

        private static void Tick() { foreach (var client in clients.ToArray()) client.Tick(EditorApplication.timeSinceStartup); }
        private static void Check(bool condition, string message) { if (!condition) throw new Exception(message); }
        private static void Pass(string message) { report += "PASS " + message + Environment.NewLine; Debug.Log("PASS " + message); }
        private static async Task Wait(Func<bool> condition, string message, int seconds = 15)
        {
            var end = DateTime.UtcNow.AddSeconds(seconds);
            while (!condition()) { if (DateTime.UtcNow >= end) throw new Exception("Timeout: " + message); await Task.Delay(30); }
        }
        private static async Task Command(ShipSession client, string type, string payload)
        {
            await Wait(() => !client.Busy, type + " ready");
            typeof(ShipSession).GetMethod("SendJson", Private).Invoke(client, new object[] { type, payload });
            await Wait(() => !client.Busy, type + " ACK"); Check(client.Status == "Conectat", client.Status);
        }
        private static async Task Ask()
        {
            var asker = clients.Single(c => c.Room.match.selfId == c.Room.match.questionerId);
            await Wait(() => !asker.Busy, "ask ready"); asker.TurnCommand("ASK_QUESTION", "Ce ai mâncat azi?");
            await Wait(() => clients.All(c => c.Room.phase == "ANSWER"), "ANSWER");
        }
        private static async Task Vote()
        {
            var voter = clients.Single(c => c.Room.match.participants.Single(p => p.participantId == c.Room.match.selfId).team == c.Room.match.askingTeam);
            await Wait(() => !voter.Busy, "vote ready");
            Check(voter.CastBallot(ShipBallotRules.Targets(voter.Room.match.respondents).Select(r => new VoteChoice { respondentId = r.respondentId, choice = "AI" }).ToArray()), "vote refused locally");
            await Wait(() => clients.All(c => c.Room.phase == "REVEAL"), "REVEAL");
        }
        private static async Task Next()
        {
            clients[0].TurnCommand("DEV_NEXT_TURN");
            await Wait(() => clients.All(c => c.Room.phase == "QUESTION"), "next QUESTION");
        }
        [Serializable] private sealed class RoomRef { public string roomId; }
    }
}
#endif
