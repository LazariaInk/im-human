using System;
using System.IO;
using ImHuman.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ImHuman.EditorTools
{
    public static class WenrexaReviewTools
    {
        [MenuItem("I'm Human/UI/Preview main menu %#F8")]
        public static void MainMenu() => Open("ShipPreview");

        [MenuItem("I'm Human/UI/Preview voting holograms %#F9")]
        public static void Voting() => Open("TimedRoundPreview");

        [MenuItem("I'm Human/UI/Preview results and terminals %#F7")]
        public static void HowTo() => Open("WebHowToPlay");

        [MenuItem("I'm Human/UI/Show results in running preview _F6")]
        public static void Results()
        {
            var preview = UnityEngine.Object.FindAnyObjectByType<HowToPlayStudio>();
            if (EditorApplication.isPlaying && preview != null) preview.PreviewStep(5);
            else Debug.LogWarning("Open Preview results and terminals first.");
        }

        private static void Open(string scene)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || SceneManager.GetActiveScene().isDirty)
            { Debug.LogWarning("Stop Play Mode and save the scene before opening a UI preview."); return; }
            EditorSceneManager.OpenScene("Assets/Scenes/" + scene + ".unity");
            EditorApplication.isPlaying = true;
        }

        [MenuItem("I'm Human/UI/Capture current view _F10")]
        public static void Capture()
        {
            if (!EditorApplication.isPlaying) { Debug.LogWarning("Enter Play Mode before capturing the interface."); return; }
            const string directory = "Screenshots/UI-Wenrexa";
            Directory.CreateDirectory(directory);
            string path = Path.Combine(directory, "ui-" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff") + ".png");
            ScreenCapture.CaptureScreenshot(path, 2);
            Debug.Log("UI capture requested: " + Path.GetFullPath(path));
        }

        [MenuItem("I'm Human/UI/Capture profile portrait _F5")]
        public static void Profile()
        {
            var view = UnityEngine.Object.FindAnyObjectByType<ShipMenuCanvasView>();
            var target = view != null && view.profilePortrait != null ? view.profilePortrait.texture as RenderTexture : null;
            if (target == null) return;
            var previous = RenderTexture.active;
            var image = new Texture2D(target.width, target.height, TextureFormat.RGBA32, false);
            try
            {
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0); image.Apply();
                Directory.CreateDirectory("AssetReview");
                File.WriteAllBytes("AssetReview/saved-profile-portrait.png", image.EncodeToPNG());
            }
            finally { RenderTexture.active = previous; UnityEngine.Object.DestroyImmediate(image); }
        }
    }
}
