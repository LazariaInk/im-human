using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using ImHuman.Match;
using ImHuman.Presentation;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace ImHuman.EditorTools
{
    public sealed class VintageCrewSmokeTest
    {
        private static VintageCrewSmokeTest active;
        private IEnumerator routine;
        private static readonly BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        private readonly List<string> report = new List<string>();
        private LocalTurnDemo demo;
        private CrewTerminalView[] terminals;
        private ShipPreviewController cameraRig;

        [MenuItem("I'm Human/Run Vintage Crew Smoke Test %#&F9")]
        private static void Begin()
        {
            if (!EditorApplication.isPlaying) { Debug.LogWarning("Enter Play Mode first, then run the crew smoke test."); return; }
            if (active != null) return;
            active = new VintageCrewSmokeTest();
            active.routine = active.RunHarness();
            EditorApplication.update += active.Tick;
        }

        private void Tick()
        {
            if (EditorApplication.isPlaying && routine.MoveNext()) return;
            EditorApplication.update -= Tick;
            active = null;
        }

        private IEnumerator RunHarness()
        {
            Directory.CreateDirectory("AssetReview/VintageCrew");
            var steps = new Stack<IEnumerator>();
            steps.Push(Run());
            bool success = true;
            while (steps.Count > 0)
            {
                object current = null;
                bool next = false;
                try { next = steps.Peek().MoveNext(); if (next) current = steps.Peek().Current; }
                catch (Exception e) { report.Add("FAIL: " + e); success = false; break; }
                if (!next) { steps.Pop(); continue; }
                if (current is IEnumerator nested) steps.Push(nested); else yield return current;
            }
            report.Add(success ? "PASS: two alternating local turns and both imported visor reveals." : "FAILED: inspect the report above.");
            File.WriteAllLines("AssetReview/VintageCrew/playtest.txt", report);
            Debug.Log(string.Join("\n", report));
            if (success) { demo.StopForArtPreview(); VintageCrewReview.CaptureRuntime(); }
        }

        private MatchPhase? Phase()
        {
            var flow = (MatchFlow)typeof(LocalTurnDemo).GetField("flow", Private).GetValue(demo);
            return flow?.Phase;
        }
        private bool Moving() { return (bool)typeof(LocalTurnDemo).GetField("transitioning", Private).GetValue(demo); }
        private IEnumerator Until(Func<bool> condition, string stage, float timeout = 35)
        {
            float end = Time.realtimeSinceStartup + timeout;
            while (!condition())
            {
                if (Time.realtimeSinceStartup > end) throw new InvalidOperationException("Timeout: " + stage + ", phase=" + Phase());
                yield return null;
            }
            report.Add("OK: " + stage);
            File.WriteAllLines("AssetReview/VintageCrew/playtest-progress.txt", report);
        }
        private void Assert(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
            report.Add("OK: " + message);
            File.WriteAllLines("AssetReview/VintageCrew/playtest-progress.txt", report);
        }
        private Button Button(CrewTerminalView terminal, string name)
        {
            return terminal.Screen.parent.GetComponentsInChildren<Button>(true).Single(b => b.name == name);
        }
        private void Write(CrewTerminalView terminal, string text)
        {
            var field = terminal.Screen.parent.GetComponentInChildren<InputField>();
            Assert(field != null && field.IsInteractable(), terminal.TeamName + " input active");
            field.text = "   ";
            Assert(!Button(terminal, "Primary").IsInteractable(), "Whitespace cannot be submitted");
            field.text = text;
            Assert(Button(terminal, "Primary").IsInteractable(), "Nonempty message enables submit");
            Button(terminal, "Primary").onClick.Invoke();
        }

        private IEnumerator Run()
        {
            cameraRig = UnityEngine.Object.FindAnyObjectByType<ShipPreviewController>();
            demo = cameraRig.GetComponent<LocalTurnDemo>();
            yield return Until(() => cameraRig.seats.All(s => s.GetComponent<SpaceBuddySeatPreview>()?.PreviewActive ?? false), "Six imported crew members ready");
            var crew = cameraRig.seats.Select(s => s.GetComponent<SpaceBuddySeatPreview>()).ToArray();
            Assert(crew.Length == 6 && crew.Count(c => c.BlueTeam) == 3, "Three vintage-blue and three dusty-coral crew");
            terminals = cameraRig.GetComponents<CrewTerminalView>().OrderBy(t => t.TeamName).ToArray();
            Assert(terminals.Length == 2 && terminals[0].Screen.position.z < 0 && terminals[1].Screen.position.z > 0, "Terminals occupy opposing team sides");
            for (int turn = 0; turn < 2; turn++)
            {
                int asking = turn % 2, responding = 1 - asking;
                yield return Until(() => Phase() == MatchPhase.Question && !Moving(), "Turn " + (turn + 1) + " question camera settled");
                Assert(crew.All(c => !c.Helmet.IsOpen), "All visors closed before question");
                Write(terminals[asking], "Ce ai lua pe Lună? Tura " + (turn + 1));
                yield return Until(() => Phase() == MatchPhase.Answer && !Moving(), "Opposing team answer camera settled");
                string answer = string.Join(" ", Enumerable.Repeat("Aș lua o pătură, cacao și prietenii mei.", 18));
                Write(terminals[responding], answer);
                yield return Until(() => Phase() == MatchPhase.Voting && !Moving(), "Asking team voting camera settled");
                var scroll = terminals[asking].Screen.parent.GetComponentInChildren<ScrollRect>();
                Assert(scroll != null && scroll.content.rect.height > scroll.viewport.rect.height, "Long answer has scrollable content");
                scroll.verticalNormalizedPosition = 0;
                yield return null;
                Assert(scroll.verticalNormalizedPosition < .1f, "World-space answer scroll reaches bottom");
                Button(terminals[asking], turn == 0 ? "Primary" : "Secondary").onClick.Invoke();
                yield return Until(() => Phase() == MatchPhase.Results, "Imported visor opened for reveal");
                var helmetView = (HelmetRevealView)typeof(LocalTurnDemo).GetField("helmet", Private).GetValue(demo);
                var character = helmetView.GetComponent<SpaceBuddySeatPreview>();
                Assert((character.BlueTeam ? 0 : 1) == responding, "Revealed character belongs to responding team");
                Assert(character.Helmet.IsOpen, "Physical imported visor is open");
                var portrait = (GameObject)typeof(SpaceBuddyHelmet).GetField("portrait", Private).GetValue(character.Helmet);
                Assert(portrait.activeSelf == (turn == 0), turn == 0 ? "HUMAN portrait visible" : "AI helmet has no portrait");
                report.Add("TURN " + (turn + 1) + " COMPLETE");
            }
        }
    }
}
