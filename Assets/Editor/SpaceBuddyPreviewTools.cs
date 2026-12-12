using System;
using System.IO;
using ImHuman.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ImHuman.EditorTools
{
    public static class SpaceBuddyPreviewTools
    {
        // Explicit batch validation only; never executed by asset import callbacks.
        public static void Validate()
        {
            if (AssetDatabase.IsAssetImportWorkerProcess()) throw new InvalidOperationException("Main editor only.");
            EditorSceneManager.OpenScene(ShipPreviewBuilder.ScenePath);
            var controller = UnityEngine.Object.FindAnyObjectByType<ShipPreviewController>();
            if (controller == null || controller.seats.Length == 0) throw new InvalidOperationException("No preview seats.");
            Transform seat = controller.seats[0];
            var preview = seat.gameObject.AddComponent<SpaceBuddySeatPreview>();
            preview.Apply();
            if (!preview.PreviewActive) throw new InvalidOperationException("Space Buddy preview failed; see previous log errors.");
            var renderers = seat.GetComponentsInChildren<SkinnedMeshRenderer>();
            if (renderers.Length == 0) throw new InvalidOperationException("No imported skinned mesh.");
            foreach (Renderer renderer in renderers)
                foreach (Material material in renderer.sharedMaterials)
                    if (material == null || material.shader == null || !material.shader.isSupported)
                        throw new InvalidOperationException("Unsupported imported material/shader.");
            Directory.CreateDirectory("AssetReview");
            string report = "Preview active: true\nSeat: " + seat.name + "\nHead: " + preview.Head.position
                + "\nSkinned renderers: " + renderers.Length + "\nNo dance animation running.\n";
            File.WriteAllText("AssetReview/SpaceBuddy-validation.txt", report);
            Debug.Log(report);
            Camera camera = controller.previewCamera;
            ShaderUtil.allowAsyncCompilation = false;
            Render(camera, "AssetReview/SpaceBuddy-overview.png");
            camera.transform.position = preview.Head.position + seat.forward * 2.6f + Vector3.up * .1f;
            camera.transform.LookAt(preview.Head.position - Vector3.up * .35f);
            camera.fieldOfView = 42;
            Render(camera, "AssetReview/SpaceBuddy-closeup.png");
            // Do not save the temporary posing/camera changes into the user's scene.
        }

        private static void Render(Camera camera, string path)
        {
            var target = new RenderTexture(1280, 900, 24);
            var image = new Texture2D(1280, 900, TextureFormat.RGB24, false);
            RenderTexture previous = RenderTexture.active;
            try
            {
                camera.targetTexture = target;
                camera.Render();
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, 1280, 900), 0, 0);
                image.Apply();
                File.WriteAllBytes(path, image.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture = null;
                RenderTexture.active = previous;
                UnityEngine.Object.DestroyImmediate(target);
                UnityEngine.Object.DestroyImmediate(image);
            }
        }
    }
}
