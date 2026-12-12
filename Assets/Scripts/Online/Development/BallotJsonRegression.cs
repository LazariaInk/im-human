#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ImHuman.Online
{
    internal static class BallotJsonRegression
    {
        private const string Request = "Temp/verify-ballot-json.request";

        [InitializeOnLoadMethod]
        private static void ScheduleRequestedTest()
        {
            if (File.Exists(Request)) EditorApplication.delayCall += Run;
        }

        [MenuItem("I'm Human/Tests/Ballot JSON regression")]
        public static void Run()
        {
            string report = "";
            try
            {
                foreach (var value in new[] { "null", "[]" })
                {
                    var match = ShipWireJson.Decode(Envelope("\"ownVotes\":" + value)).payload.match;
                    if (match.ownVotes != null) throw new Exception("Unsubmitted ballot not normalized: " + value);
                    report += "PASS unsubmitted " + value + Environment.NewLine;
                }
                if (ShipWireJson.Decode(Envelope("\"round\":1")).payload.match.ownVotes != null)
                    throw new Exception("Missing ownVotes was treated as submitted");
                report += "PASS missing ownVotes" + Environment.NewLine;
                const string votes = "[{\"respondentId\":\"a\",\"choice\":\"HUMAN\"},{\"respondentId\":\"b\",\"choice\":\"AI\"},{\"respondentId\":\"c\",\"choice\":\"AI\"}]";
                var submitted = ShipWireJson.Decode(Envelope("\"ownVotes\":" + votes)).payload.match.ownVotes;
                if (submitted?.Length != 3 || submitted[0].choice != "HUMAN" || submitted[2].respondentId != "c")
                    throw new Exception("Confirmed ballot was changed");
                report += "PASS confirmed ballot preserved for resume" + Environment.NewLine;
                VerifyButtons();
                report += "PASS UI: empty ballot editable, 3 choices required, confirmed ballot locked" + Environment.NewLine;
                var raw = JsonUtility.FromJson<WireMessage>(Envelope("\"ownVotes\":null")).payload.match.ownVotes;
                report += "Unity raw null-array: " + (raw == null ? "null" : "length=" + raw.Length) + Environment.NewLine;
                Debug.Log(report);
            }
            catch (Exception error) { report += "FAIL " + error; Debug.LogException(error); }
            finally
            {
                Directory.CreateDirectory("AssetReview");
                File.WriteAllText("AssetReview/ballot-json-regression.txt", report);
                if (File.Exists(Request)) File.Delete(Request);
            }
        }

        private static string Envelope(string properties) => "{\"v\":1,\"payload\":{\"match\":{" + properties + "}}}";

        private static void VerifyButtons()
        {
            var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
            try
            {
                var root = new GameObject("Ballot regression", typeof(RectTransform));
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, scene);
                var view = new GameObject("Ballot", typeof(RectTransform)).AddComponent<ImHuman.Presentation.CrewBallotView>();
                view.transform.SetParent(root.transform, false);
                view.Build(root.GetComponent<RectTransform>(), Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));
                var responses = new[] { new RespondentAnswer { respondentId = "a", answer = "A" },
                    new RespondentAnswer { respondentId = "b", answer = "B" }, new RespondentAnswer { respondentId = "c", answer = "C" } };
                var names = new[] { "A", "B", "C" };
                foreach (var response in responses) response.voteEligible = true;
                view.Show("test", "Q", responses, names, Array.Empty<VoteChoice>(), true);
                var select = view.GetType().GetMethod("Select", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                select.Invoke(view, new object[] { 0, "HUMAN" });
                select.Invoke(view, new object[] { 1, "AI" });
                if (view.Complete) throw new Exception("Two choices enabled confirmation");
                select.Invoke(view, new object[] { 2, "AI" });
                if (!view.Complete) throw new Exception("Empty ownVotes blocked three local choices");
                var votes = view.Choices;
                view.Show("test", "Translated question", responses, names, null, true);
                if (!view.Complete) throw new Exception("Snapshot cleared local choices");
                view.Show("test", "Q", responses, names, votes, true);
                if (view.Complete) throw new Exception("Confirmed ballot still editable");
                select.Invoke(view, new object[] { 0, "AI" });
                if (view.Choices[0].choice != "HUMAN") throw new Exception("Confirmed choice changed");
                responses[0].voteEligible = false;
                view.Show("timed-out-human", "Q", responses, names, null, true);
                select.Invoke(view, new object[] { 0, "HUMAN" });
                if (view.Choices.Length != 2 || view.Complete) throw new Exception("Timed-out respondent stayed in ballot");
                select.Invoke(view, new object[] { 1, "AI" });
                select.Invoke(view, new object[] { 2, "AI" });
                if (!view.Complete || view.Choices.Any(v => v.respondentId == "a")) throw new Exception("Two-target UI ballot failed");
                var holograms = root.AddComponent<ImHuman.Presentation.CrewResponseHolograms>();
                var camera = root.AddComponent<Camera>();
                holograms.Show(camera, "holo-1", "Q", responses, names, _ => root.transform, null, true);
                FillHologramChoices(holograms);
                if (!holograms.HasCompleteBallot) throw new Exception("Hologram two-target choices failed");
                holograms.SetPending(true);
                if (holograms.HasCompleteBallot) throw new Exception("Pending hologram still confirms");
                holograms.Clear();
                holograms.Show(camera, "holo-2", "Q", responses, names, _ => root.transform, null, true);
                FillHologramChoices(holograms);
                if (!holograms.HasCompleteBallot) throw new Exception("Pending state survived hologram reset");
            }
            finally { UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene); }
        }

        private static void FillHologramChoices(ImHuman.Presentation.CrewResponseHolograms holograms)
        {
            const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            var cards = (System.Collections.IEnumerable)holograms.GetType().GetField("cards", flags).GetValue(holograms);
            foreach (var card in cards) card.GetType().GetField("Choice", flags).SetValue(card, "AI");
        }
    }
}
#endif
