#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ImHuman.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ImHuman.Online
{
    // Editor-only Play Mode test against a separately started fake-provider backend.
    // Player one is the real controller; player two is a bare session that confirms late.
    // Batch: -executeMethod ImHuman.Online.SceneSyncVerification.Run, without -quit. Environment:
    // SCENE_TEST_URL, SCENE_TEST_FIRST, SCENE_TEST_SECOND (throwaway credentials), SCENE_TEST_ID (expected sceneId).
    internal sealed class SceneSyncVerification : MonoBehaviour
    {
        private const string Active = "ImHuman.SceneSyncVerification";
        private static string results = "";
        private ShipSession slow;

        [MenuItem("I'm Human/Tests/Scene sync network (environment)")]
        public static void Run()
        {
            SessionState.SetBool(Active, true);
            EditorSceneManager.OpenScene(ShipSceneCatalog.BuildPaths()[0]);
            EditorApplication.EnterPlaymode();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Begin()
        {
            if (!SessionState.GetBool(Active, false)) return;
            SessionState.EraseBool(Active);
            results = "";
            var host = new GameObject("Scene sync verification");
            DontDestroyOnLoad(host);
            // Assigned before the scene starts, so the controller adopts it without saving user settings.
            ShipSceneSync.Session = Session("SCENE_TEST_FIRST", "Fast");
            host.AddComponent<SceneSyncVerification>();
        }

        private static string Env(string name) => Environment.GetEnvironmentVariable(name) ?? throw new Exception("Missing " + name);
        private static ShipSession Session(string credential, string name) => new(new Uri(Env("SCENE_TEST_URL")), Env(credential), "original",
            new ShipProfile { nickname = name, appearance = WireAppearance.FromLocal(AvatarAppearance.DefaultMini) });

        private static void Pass(string text) { results += "PASS " + text + Environment.NewLine; Debug.Log("SCENE TEST PASS " + text); }
        private static void Check(bool value, string text) { if (!value) throw new Exception(text); Pass(text); }

        private void Update() => slow?.Tick(Time.realtimeSinceStartupAsDouble);

        private IEnumerator Start()
        {
            var stack = new Stack<IEnumerator>();
            stack.Push(Scenario());
            int exit = 0;
            while (stack.Count > 0)
            {
                object step = null;
                try
                {
                    if (!stack.Peek().MoveNext()) { stack.Pop(); continue; }
                    step = stack.Peek().Current;
                }
                catch (Exception error)
                {
                    results += "FAIL " + error + Environment.NewLine;
                    Debug.LogError("SCENE TEST FAIL " + error);
                    exit = 1;
                    break;
                }
                if (step is IEnumerator nested) stack.Push(nested);
                else yield return step;
            }
            slow?.Dispose();
            Directory.CreateDirectory("AssetReview");
            File.WriteAllText("AssetReview/scene-sync-verification-" + (Environment.GetEnvironmentVariable("SCENE_TEST_ID") ?? "none") + ".txt", results);
            if (Application.isBatchMode || !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("SCENE_TEST_SHOTS"))) EditorApplication.Exit(exit);
            else EditorApplication.ExitPlaymode();
        }

        private static IEnumerator Until(Func<bool> ready, string reason, float seconds = 20)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (!ready())
            {
                if (Time.realtimeSinceStartup > end)
                    throw new Exception("Timed out: " + reason + " / " + ShipSceneSync.Session?.Status + " / " + ShipSceneSync.Session?.Room?.phase);
                yield return null;
            }
        }

        private static ShipSession Fast => ShipSceneSync.Session;

        // Optional visual record; needs the editor window, not batch mode.
        private static IEnumerator Shot(string name)
        {
            string folder = Environment.GetEnvironmentVariable("SCENE_TEST_SHOTS");
            if (string.IsNullOrEmpty(folder)) yield break;
            yield return new WaitForSecondsRealtime(1.5f);
            ScreenCapture.CaptureScreenshot(Path.Combine(folder, name + ".png"));
            yield return new WaitForSecondsRealtime(.5f);
        }

        private IEnumerator Scenario()
        {
            string sceneId = Env("SCENE_TEST_ID");
            bool known = ShipSceneCatalog.TryGet(sceneId, out string scene);
            string home = SceneManager.GetActiveScene().name;
            slow = Session("SCENE_TEST_SECOND", "Slow");
            yield return Until(() => Fast.Ready && slow.Ready && Fast.Servers.Length > 0, "both sessions connected");
            Check(Fast.Servers.Length == 3, "LIST_SERVERS shows three rooms");
            var canvas = FindAnyObjectByType<ShipMenuCanvasView>(FindObjectsInactive.Include);
            yield return Until(() => canvas.matchFound.activeSelf, "room picker visible");
            yield return null;
            Check(canvas.matchFound.GetComponentsInChildren<UnityEngine.UI.Button>().Count(b => b.name.StartsWith("Room ")) == 3, "picker lists every room");

            yield return Shot("rooms");
            string room = Fast.Servers[1].roomId;
            Fast.Join(room);
            yield return Until(() => Fast.Room != null, "first join");
            slow.Join(room);
            yield return Until(() => slow.Room != null, "second join");
            yield return Until(() => Fast.Room.phase == "LOADING" && slow.Room.phase == "LOADING", "countdown to LOADING", 90);
            string match = Fast.Room.matchId;
            var connection = Fast;
            Check(Fast.Room.match.sceneId == sceneId && slow.Room.match.sceneId == sceneId, "both players receive " + sceneId);

            if (!known)
            {
                yield return new WaitForSecondsRealtime(4);
                Check(!Fast.Room.match.loading.ownReady && Fast.Room.match.loading.readyPlayers == 0, "unknown scene is never confirmed");
                Check(SceneManager.GetActiveScene().name == home, "no other scene is substituted");
                yield return Shot("unknown");
                yield break;
            }

            yield return Until(() => Fast.Room.match.loading.ownReady, "fast client confirms");
            Check(SceneManager.GetActiveScene().name == scene, "confirmed from the loaded scene " + scene);
            Check(ReferenceEquals(connection, Fast) && Fast.Ready, "connection survived the scene change");
            var ship = FindAnyObjectByType<ShipPreviewController>();
            Check(ship.seats.All(seat => seat.GetComponent<SpaceBuddySeatPreview>().PreviewActive), "six characters initialized before confirmation");
            Check(FindObjectsByType<CrewTerminalView>(FindObjectsInactive.Include).Length == 2, "two terminals after the scene change");
            yield return new WaitForSecondsRealtime(4);
            Check(Fast.Room.phase == "LOADING" && Fast.Room.match.loading.readyPlayers == 1 && Fast.Room.match.loading.totalPlayers == 2,
                "fast client waits at 1 / 2");
            Check(FindAnyObjectByType<ShipPreviewController>() == ship, "repeated snapshots do not reload the scene");
            yield return Shot("loading");

            Fast.DropForTest();
            yield return Until(() => !slow.Room.match.loading.ownReady && slow.Room.match.loading.readyPlayers == 0, "disconnect clears confirmation");
            yield return Until(() => Fast.Ready && Fast.Room.match.loading.ownReady, "confirmation repeated after reconnect");
            Pass("reconnect during LOADING confirms again");

            slow.ConfirmScene();
            yield return Until(() => Fast.Room.phase == "QUESTION" && slow.Room.phase == "QUESTION", "QUESTION after the last confirmation");
            double left = Fast.PhaseClock.Remaining(Time.realtimeSinceStartupAsDouble);
            Check(left > 28 && left <= 30.01, "full question timer after the last confirmation: " + left.ToString("0.0"));

            yield return new WaitForSecondsRealtime(3);
            yield return Shot("question");
            Fast.DropForTest();
            yield return Until(() => Fast.Ready && Fast.Room?.phase == "QUESTION", "resume in a running match");
            left = Fast.PhaseClock.Remaining(Time.realtimeSinceStartupAsDouble);
            Check(left < 27.5 && Fast.Room.matchId == match, "resume keeps the running timer: " + left.ToString("0.0"));

            Fast.Leave();
            yield return Until(() => SceneManager.GetActiveScene().name == home && Fast?.Room == null, "leave returns to the menu scene");
            yield return null; yield return null;
            Check(FindObjectsByType<ShipOnlineController>().Length == 1, "one controller after returning to the menu");
            yield return Shot("menu");
        }
    }
}
#endif
