using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ImHuman.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace ImHuman.EditorTools
{
    public static class VintageCrewReview
    {
        public static void CaptureRuntime()
        {
            var controller = UnityEngine.Object.FindAnyObjectByType<ShipPreviewController>();
            if (controller == null || !EditorApplication.isPlaying) return;
            Camera camera = controller.previewCamera;
            Vector3 position = camera.transform.position;
            Quaternion rotation = camera.transform.rotation;
            float fov = camera.fieldOfView;
            try
            {
                camera.transform.position = new Vector3(5.5f, 2.75f, -4.5f);
                camera.transform.LookAt(new Vector3(-.6f, 1.4f, .5f));
                camera.fieldOfView = 70;
                Render(camera, "in-ship");
            }
            finally { camera.transform.SetPositionAndRotation(position, rotation); camera.fieldOfView = fov; }
        }

        [MenuItem("I'm Human/Capture Vintage Crew %#k")]
        public static void Capture()
        {
            if (AssetDatabase.IsAssetImportWorkerProcess()) return;
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            { Debug.LogWarning("Exit Play Mode before capturing the temporary art review."); return; }
            Scene previous = SceneManager.GetActiveScene();
            var source = UnityEngine.Object.FindAnyObjectByType<ShipPreviewController>();
            if (source == null) throw new InvalidOperationException("Open ShipPreview first.");
            var lights = UnityEngine.Object.FindObjectsByType<Light>().ToDictionary(l => l, l => l.enabled);
            Scene temp = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(temp);
            var crew = new List<SpaceBuddySeatPreview>();
            bool asyncBefore = ShaderUtil.allowAsyncCompilation;
            try
            {
                Directory.CreateDirectory("AssetReview/VintageCrew");
                foreach (Light light in lights.Keys) light.enabled = false;
                RenderSettings.ambientMode = AmbientMode.Flat;
                RenderSettings.ambientLight = new Color(.55f, .60f, .65f);
                RenderSettings.skybox = null;
                RenderSettings.fog = false;
                foreach (Transform seat in source.seats)
                {
                    GameObject clone = UnityEngine.Object.Instantiate(seat.gameObject);
                    clone.name = seat.name;
                    SceneManager.MoveGameObjectToScene(clone, temp);
                    var character = clone.GetComponent<SpaceBuddySeatPreview>();
                    if (character == null) character = clone.AddComponent<SpaceBuddySeatPreview>();
                    character.Apply();
                    if (!character.PreviewActive || character.Helmet == null || !character.Helmet.IsReady)
                        throw new InvalidOperationException("Crew model/reveal failed on " + seat.name);
                    crew.Add(character);
                    foreach (Transform child in clone.GetComponentsInChildren<Transform>(true)) child.gameObject.layer = 30;
                }
                if (crew.Count != 6 || crew.Count(c => c.BlueTeam) != 3) throw new InvalidOperationException("Expected 3 blue + 3 coral crew.");
                var lightObject = new GameObject("Review key").AddComponent<Light>();
                lightObject.type = LightType.Directional;
                lightObject.intensity = 1.2f;
                lightObject.color = new Color(1, .91f, .80f);
                lightObject.transform.rotation = Quaternion.Euler(35, -30, 0);
                var fill = new GameObject("Review fill").AddComponent<Light>();
                fill.type = LightType.Directional;
                fill.intensity = .5f;
                fill.color = new Color(.62f, .80f, 1);
                fill.transform.rotation = Quaternion.Euler(25, 140, 0);
                Camera camera = new GameObject("Review camera").AddComponent<Camera>();
                camera.cullingMask = 1 << 30;
                var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
                floor.layer = 30;
                floor.transform.position = new Vector3(0, -.06f, 0);
                floor.transform.localScale = new Vector3(13, .08f, 9);
                floor.GetComponent<Renderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/ShipPreview/Materials/Hull.mat");
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(.12f, .18f, .22f);
                camera.nearClipPlane = .03f;
                camera.fieldOfView = 45;
                camera.transform.position = new Vector3(7.5f, 5.6f, -9.5f);
                camera.transform.LookAt(new Vector3(0, 1.25f, 0));
                ShaderUtil.allowAsyncCompilation = false;
                Render(camera, "crew-six");
                foreach (int index in new[] { 0, 3 })
                {
                    SpaceBuddySeatPreview character = crew[index];
                    Vector3 focus = character.Helmet.FaceAnchor.position;
                    camera.fieldOfView = 45;
                    camera.transform.position = focus + character.transform.forward * 2.8f + Vector3.up * .2f;
                    camera.transform.LookAt(focus + Vector3.up * .12f);
                    string prefix = character.BlueTeam ? "blue" : "coral";
                    Render(camera, prefix + "-closed");
                    character.Helmet.SetOpen(1, true);
                    Render(camera, prefix + "-human");
                    character.Helmet.SetOpen(1, false);
                    Render(camera, prefix + "-empty");
                    character.Helmet.Close();
                }
                string report = "PASS: six prepared characters, 3 blue + 3 coral; six articulated visors; HUMAN/AI art capture completed.\n"
                    + string.Join("\n", crew.Select(c => c.name + ": head=" + c.Head.position + ", focus=" + c.Helmet.FaceAnchor.position));
                File.WriteAllText("AssetReview/VintageCrew/validation.txt", report);
                Debug.Log(report);
            }
            catch (Exception e)
            {
                File.WriteAllText("AssetReview/VintageCrew/validation-error.txt", e.ToString());
                Debug.LogException(e);
            }
            finally
            {
                ShaderUtil.allowAsyncCompilation = asyncBefore;
                foreach (var light in lights) if (light.Key != null) light.Key.enabled = light.Value;
                SceneManager.SetActiveScene(previous);
                EditorSceneManager.CloseScene(temp, true);
            }
        }

        private static void Render(Camera camera, string name)
        {
            var target = new RenderTexture(1440, 1000, 24);
            var image = new Texture2D(1440, 1000, TextureFormat.RGB24, false);
            RenderTexture old = RenderTexture.active;
            try
            {
                camera.targetTexture = target;
                camera.Render();
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, 1440, 1000), 0, 0);
                image.Apply();
                File.WriteAllBytes("AssetReview/VintageCrew/" + name + ".png", image.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture = null;
                RenderTexture.active = old;
                UnityEngine.Object.DestroyImmediate(target);
                UnityEngine.Object.DestroyImmediate(image);
            }
        }
    }
}
