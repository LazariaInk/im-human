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
    // Explicit editor-only acceptance test against a separately started fake-provider backend.
    internal static class ThreeRespondentsVerification
    {
        private static readonly List<ShipSession> sessions = new();
        private static readonly BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        private static string results = "";

        [MenuItem("I'm Human/Tests/Three respondents network (localhost 18091)")]
        public static async void Run()
        {
            if (sessions.Count != 0) return;
            EditorApplication.update += Tick;
            results = "";
            int exitCode = 0;
            try
            {
                VerifyTranslation();
                await Task.WhenAll(Game(2), Game(3), Game(4));
                Report("PASS all: three full rounds, mixed ballots, negative scores, draw, resume, rematch.");
            }
            catch (Exception error)
            {
                exitCode = 1;
                Report("FAIL " + error);
            }
            finally
            {
                EditorApplication.update -= Tick;
                foreach (var session in sessions) session.Dispose();
                sessions.Clear();
                Directory.CreateDirectory("AssetReview");
                File.WriteAllText("AssetReview/three-respondents-verification.txt", results);
                if (Application.isBatchMode) EditorApplication.Exit(exitCode);
            }
        }

        private static void Tick()
        {
            foreach (var session in sessions.ToArray())
            {
                session.Tick(EditorApplication.timeSinceStartup);
                // No scenes here: this test covers match rules. See SceneSyncVerification for loading.
                session.ConfirmScene();
            }
        }

        private static void Report(string text) { results += text + Environment.NewLine; Debug.Log(text); }
        private static void Check(bool value, string text) { if (!value) throw new Exception(text); }
        private static async Task Wait(Func<bool> ready, string reason, int seconds = 15)
        {
            var end = DateTime.UtcNow.AddSeconds(seconds);
            while (!ready())
            {
                if (DateTime.UtcNow >= end) throw new Exception("Timeout: " + reason);
                await Task.Delay(30);
            }
        }

        private static async Task Command(ShipSession session, string type, string payload)
        {
            await Wait(() => !session.Busy, "ready for " + type);
            typeof(ShipSession).GetMethod("SendJson", Private).Invoke(session, new object[] { type, payload });
            await Wait(() => !session.Busy, "ACK " + type);
            Check(session.Status == "Conectat", type + " failed: " + session.Status);
        }

        private static async Task Resume(ShipSession session)
        {
            typeof(ShipSession).GetMethod("Reconnect", Private).Invoke(session, new object[] { "Acceptance reconnect" });
            await Wait(() => session.Ready && !session.Busy, "resume");
        }

        private static async Task Game(int count)
        {
            var clients = new List<ShipSession>();
            for (int i = 0; i < count; i++)
            {
                string name = $"Test{count}_{i}";
                var session = new ShipSession(new Uri("ws://127.0.0.1:18091/ws"), name, "ro",
                    new ShipProfile { nickname = name, appearance = WireAppearance.FromLocal(AvatarAppearance.DefaultMini) });
                clients.Add(session);
                sessions.Add(session);
            }
            await Wait(() => clients.All(s => s.Ready && !s.Busy), "handshake");
            await Command(clients[0], "CREATE_ROOM", "{}");
            string room = clients[0].Room.roomId;
            var roomRef = JsonUtility.ToJson(new RoomRef { roomId = room });
            foreach (var session in clients.Skip(1)) await Command(session, "JOIN_ROOM", roomRef);
            await VerifyCommunication(clients);
            await Wait(() => clients.All(s => s.Room?.match?.mode == "THREE_RESPONDENTS"), "60-second countdown", 80);
            await Wait(() => clients.All(s => s.Room.phase == "QUESTION"), "all scenes confirmed");
            var expectedTeam = new Dictionary<string, float> { ["BLUE"] = 0, ["RED"] = 0 };
            var expectedPlayers = clients.ToDictionary(s => $"Test{count}_{clients.IndexOf(s)}", _ => 0);
            var previousIds = new HashSet<string>();
            bool testedResume = false;
            for (int half = 0; half < 6; half++)
            {
                var match = clients[0].Room.match;
                Check(match.round == half / 2 + 1 && match.half == half % 2 + 1, "round counters");
                var ids = match.participants.Select(p => p.participantId).ToArray();
                Check(ids.All(id => !previousIds.Contains(id)), "public IDs reused");
                previousIds.UnionWith(ids);
                string turn = match.turnId;
                await Wait(() => clients.All(c => c.Room.match.turnId == turn), "all turn snapshots");
                if (half < 2) await VerifyCommunication(clients);
                var asker = clients.Single(c => c.Room.match.selfId == match.questionerId);
                asker.TurnCommand("ASK_QUESTION", "Ce ai mâncat azi?");
                await Wait(() => clients.All(c => c.Room.phase == "ANSWER"), "ANSWER");
                Check(clients.All(c => c.Room.match.respondents.Length == 3 &&
                    c.Room.match.respondents.All(r => r.answer == null)), "early answers leaked");
                var responders = clients.Where(c => c.Room.match.respondents.Any(r => r.respondentId == c.Room.match.selfId)).ToArray();
                foreach (var responder in responders)
                {
                    responder.TurnCommand("SUBMIT_ANSWER", "Un răspuns de test.");
                    await Wait(() => responder.Room.match.ownAnswerSubmitted || responder.Room.phase != "ANSWER", "answer ACK");
                    if (!testedResume && responders.Length > 1)
                    {
                        await Resume(responder);
                        Check(responder.Room.phase == "ANSWER" && responder.Room.match.ownAnswerSubmitted,
                            "submitted answer not restored while teammate is still writing");
                        testedResume = true;
                    }
                }
                if (!testedResume && responders.Length > 0 && half == 0)
                {
                    await Resume(responders[0]);
                    Check(responders[0].Room.phase != "ANSWER" || responders[0].Room.match.ownAnswerSubmitted, "answer lost after resume");
                    testedResume = true;
                }
                await Wait(() => clients.All(c => c.Room.phase == "VOTE"), "VOTE", 40);
                var voters = clients.Where(c => c.Room.match.participants.Single(p => p.participantId == c.Room.match.selfId).team == match.askingTeam).ToArray();
                Check(!voters[0].CastBallot(new VoteChoice[2]), "incomplete ballot accepted");
                int sum = 0;
                for (int voter = 0; voter < voters.Length; voter++)
                {
                    var client = voters[voter];
                    var state = client.Room.match;
                    // Both teams are represented. Test code can inspect a teammate's projection to construct known ballots.
                    var truth = clients.SelectMany(c => c.Room.match.participants)
                        .Where(p => p.identity != null).GroupBy(p => p.participantId).ToDictionary(g => g.Key, g => g.First().identity);
                    int correct = count == 2 ? (half / 2 == 0 ? 3 : half / 2 == 1 ? 0 : 2) :
                        match.askingTeam == "BLUE" ? (voter == 0 ? 3 : 1) : (voter == 0 ? 1 : 0);
                    sum += correct * 2 - 3;
                    string nickname = $"Test{count}_{clients.IndexOf(client)}";
                    expectedPlayers[nickname] += correct * 2 - 3;
                    var votes = state.respondents.Select((r, index) => new VoteChoice
                    {
                        respondentId = r.respondentId,
                        choice = index < correct ? truth[r.respondentId] : truth[r.respondentId] == "AI" ? "HUMAN" : "AI"
                    }).ToArray();
                    Check(client.CastBallot(votes), "full ballot refused locally");
                    await Wait(() => !client.Busy, "vote ACK");
                    Check(client.Room.match.ownVotes?.Length == 3, "own ballot missing");
                    Check(voters.Skip(voter + 1).All(other => other.Room.match.ownVotes == null),
                        "another voter's ballot leaked");
                    if (voter == 0 && voters.Length > 1 && half == 0)
                    {
                        await Resume(client);
                        Check(client.Room.match.ownVotes?.Length == 3, "own ballot lost after resume");
                        Check(!client.CastBallot(votes), "second ballot allowed locally");
                    }
                }
                await Wait(() => clients.All(c => c.Room.phase is "REVEAL" or "FINISHED"), "reveal");
                var completed = clients[0].Room.match;
                float delta = sum / (float)voters.Length;
                expectedTeam[match.askingTeam] += delta;
                Check(Mathf.Abs(completed.result.teamPoints - delta) < .001f, "team average");
                Check(completed.result.respondents.Length == 3 &&
                    completed.result.respondents.Select(r => r.respondentId).OrderBy(x => x)
                    .SequenceEqual(completed.respondents.Select(r => r.respondentId).OrderBy(x => x)), "reveal IDs");
                Check(completed.result.respondents.Where(r => r.identity == "HUMAN")
                    .All(r => r.appearance?.version == 1 && expectedPlayers.ContainsKey(r.nickname)), "reveal profile");
                foreach (var row in completed.scoreboard.rows) Check(Mathf.Abs(row.points - expectedTeam[row.team]) < .001f, "team score");
                Check(completed.scoreboard.completedHalves == half + 1, "completed halves");
                if (half < 5)
                {
                    clients[0].TurnCommand("DEV_NEXT_TURN");
                    await Wait(() => clients.All(c => c.Room.phase == "QUESTION" && c.Room.match.turnId != turn), "next half");
                }
            }
            var board = clients[0].Room.match.scoreboard;
            Check(board.players.Length == count, "final human count");
            foreach (var player in board.players)
            {
                Check(player.points == expectedPlayers[player.nickname], "personal points");
                Check(player.points == player.correctGuesses - player.incorrectGuesses, "personal correct-minus-incorrect");
            }
            if (count == 2) Check(board.finishReason == "DRAW" && board.winnerTeam == null, "draw");
            await Resume(clients[0]);
            Check(clients[0].Room.phase == "FINISHED" && clients[0].Room.match.result.respondents.Length == 3, "final resume");
            clients[0].TurnCommand("DEV_RESET_ROOM");
            await Wait(() => clients.All(c => string.IsNullOrEmpty(c.Room?.matchId)), "rematch");
            Report($"PASS {count} humans: six halves, three answers, mixed ballots, rotated IDs, profiles, lobby/team chat+PCM, resume, final and rematch.");
            foreach (var client in clients) { client.Dispose(); sessions.Remove(client); }
        }

        private static async Task VerifyCommunication(List<ShipSession> clients)
        {
            var messages = new int[clients.Count];
            var voices = new int[clients.Count];
            var chatHandlers = new List<Action<WirePayload>>();
            var voiceHandlers = new List<Action<byte[]>>();
            string text = "Probe" + Guid.NewGuid().ToString("N");
            var sender = clients[0];
            // JsonUtility materializes the lobby's null match as an empty object; matchId is authoritative.
            var match = string.IsNullOrEmpty(sender.Room.matchId) ? null : sender.Room.match;
            string team = match?.participants.Single(p => p.participantId == match.selfId).team;
            bool[] recipients = clients.Select(client => match == null ||
                client.Room.match.participants.Single(p => p.participantId == client.Room.match.selfId).team == team).ToArray();
            try
            {
                for (int i = 0; i < clients.Count; i++)
                {
                    int index = i;
                    Action<WirePayload> chat = message => { if (message.text == text) messages[index]++; };
                    Action<byte[]> voice = frame => voices[index]++;
                    chatHandlers.Add(chat); voiceHandlers.Add(voice);
                    clients[i].ChatReceived += chat; clients[i].VoiceReceived += voice;
                }
                await Wait(() => !sender.Busy, "chat ready");
                Check(sender.SendChat(text, false), "chat locally rejected");
                await Wait(() => !sender.Busy && clients.Select((_, i) => !recipients[i] || messages[i] == 1).All(x => x), "chat recipients");
                await Wait(() => clients.All(c => c.VoiceReady), "voice ACK");
                Check(VoiceWire.TryHeader(sender.Room.roomId, sender.Room.matchId, out var header), "voice header");
                sender.SendVoice(VoiceWire.Encode(header, new float[VoiceWire.Samples]));
                await Wait(() => clients.Select((_, i) => i == 0 || !recipients[i] || voices[i] == 1).All(x => x), "voice recipients");
                await Task.Delay(200);
                for (int i = 0; i < clients.Count; i++)
                {
                    Check(messages[i] == (recipients[i] ? 1 : 0), "chat team isolation");
                    Check(voices[i] == (i != 0 && recipients[i] ? 1 : 0), "voice team isolation");
                }
            }
            finally
            {
                for (int i = 0; i < chatHandlers.Count; i++)
                { clients[i].ChatReceived -= chatHandlers[i]; clients[i].VoiceReceived -= voiceHandlers[i]; }
            }
        }

        private static void VerifyTranslation()
        {
            string id = Guid.NewGuid().ToString();
            string quoted = JsonUtility.ToJson(new TextValue { value = "Salut " + (char)34 + "echipă" + (char)34 + "!" });
            string stringValue = quoted.Substring(quoted.IndexOf(':') + 1).TrimEnd('}');
            string json = "{\"v\":1,\"payload\":{\"translation\":{\"language\":\"ro\",\"text\":{\"question\":\"Q\",\"answer." + id + "\":" + stringValue + "}}}}";
            Check(ShipWireJson.Decode(json).payload.translation.text.Answer(id, "fallback") == "Salut \"echipă\"!", "dynamic translation");
            Report("PASS per-respondent translation keys and escaped text.");
        }

        [Serializable] private sealed class RoomRef { public string roomId; }
        [Serializable] private sealed class TextValue { public string value; }
    }
}
#endif
