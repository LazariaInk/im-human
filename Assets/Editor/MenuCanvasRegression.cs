using System;
using System.IO;
using ImHuman.Presentation;
using UnityEditor;
using UnityEngine;

namespace ImHuman.EditorTools
{
    internal static class MenuCanvasRegression
    {
        private const string Request = "Temp/verify-menu-labels.request";
        [InitializeOnLoadMethod] private static void Schedule()
        { if (File.Exists(Request)) EditorApplication.delayCall += Run; }

        [MenuItem("I'm Human/Tests/Menu without decorative labels")]
        public static void Run()
        {
            GameObject root = null;
            string report;
            try
            {
                // Isolated prefab contents: never alter or save the author's live scene.
                root = PrefabUtility.LoadPrefabContents(ShipMenuCanvasBuilder.PrefabPath);
                var view = root.GetComponent<ShipMenuCanvasView>();
                var rect = view.play.GetComponent<RectTransform>();
                rect.anchoredPosition += new Vector2(17, 23);
                var position = rect.anchoredPosition;
                UnityEngine.Object.DestroyImmediate(view.welcome.gameObject);
                UnityEngine.Object.DestroyImmediate(view.status.gameObject);
                UnityEngine.Object.DestroyImmediate(view.playCaption.gameObject);
                UnityEngine.Object.DestroyImmediate(view.roomCaption.gameObject);
                foreach (bool settings in new[] { false, true, false })
                    view.Present(true, "Test", false, false, "", settings, false, "", false, false,
                        "ws://localhost/ws", "", 0, .3f, .4f, .5f);
                if (rect.anchoredPosition != position) throw new Exception("UI position was overwritten");
                if (view.welcome != null) throw new Exception("Removed decorative label was recreated");
                report = "PASS deleted welcome/status/playCaption/roomCaption: home and settings render without exception\n" +
                    "PASS author layout preserved and deleted labels not recreated\n";
                Debug.Log(report);
            }
            catch (Exception error) { report = "FAIL " + error; Debug.LogException(error); }
            finally { if (root != null) PrefabUtility.UnloadPrefabContents(root); }
            Directory.CreateDirectory("AssetReview"); File.WriteAllText("AssetReview/menu-label-regression.txt", report);
            if (File.Exists(Request)) File.Delete(Request);
        }
    }
}
