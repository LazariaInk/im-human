using System.Collections.Generic;
using System.IO;
using System.Linq;
using ImHuman.Presentation;
using ImHuman.Presentation.Faces;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace ImHuman.EditorTools
{
    /// <summary>Face kit setup: materials, FBX import, the preview scene and verification captures.</summary>
    public static class CuteFaceKitTools
    {
        private const string KitFolder = "Assets/Art/Characters/CuteFaceKit/Resources/CuteFaceKit";
        private const string PreviewScene = "Assets/Scenes/Dev/CuteFaceKitPreview.unity";
        private const string SheetFolder = "ArtSource/Characters/CuteMini/FaceKit";

        [MenuItem("I'm Human/Fețe/Previzualizare kit facial", priority = 20)]
        private static void OpenPreview()
        {
            if (!File.Exists(PreviewScene)) Setup();
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(PreviewScene);
            EditorApplication.EnterPlaymode();
        }

        [MenuItem("I'm Human/Fețe/Refă materialele și scena kitului", priority = 21)]
        public static void Setup()
        {
            ConfigureImport();
            CreateMaterials();
            CreatePreviewScene();
            AssetDatabase.SaveAssets();
            Debug.Log("FACEKIT setup done");
        }

        private static void ConfigureImport()
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(KitFolder + "/CuteFaceKit.fbx");
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.importAnimation = false;
            importer.animationType = ModelImporterAnimationType.None;
            importer.importBlendShapes = true;                           // lids close through shape keys
            importer.importBlendShapeNormals = ModelImporterNormals.None; // keep the head-matched normals
            importer.importCameras = importer.importLights = false;
            importer.meshCompression = ModelImporterMeshCompression.Off;
            importer.SaveAndReimport();
        }

        private static void CreateMaterials()
        {
            var catalog = JsonUtility.FromJson<CuteFaceCatalog>(File.ReadAllText(KitFolder + "/catalog.json"));
            Directory.CreateDirectory(KitFolder + "/Materials");
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            var unlit = Shader.Find("Universal Render Pipeline/Unlit");
            foreach (var entry in catalog.materials)
            {
                if (entry.name == "FK_Skin") continue;   // lids use CuteMini/Materials/Color with the skin tint
                string path = $"{KitFolder}/Materials/{entry.name}.mat";
                ColorUtility.TryParseHtmlString(entry.color, out var color);
                bool transparent = color.a < .999f || entry.name == "FK_Shade";   // the shade is opaque but fades in
                bool glow = transparent || entry.name is "FK_Glint" or "FK_TearLight" or "FK_Spark" or "FK_Glow";
                var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (material == null) { material = new Material(glow ? unlit : lit); AssetDatabase.CreateAsset(material, path); }
                material.shader = glow ? unlit : lit;
                material.SetColor("_BaseColor", color);
                if (transparent)
                {
                    // URP Unlit, alpha blended, drawn after the opaque face parts and under nothing else.
                    material.SetFloat("_Surface", 1); material.SetFloat("_Blend", 0);
                    material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                    material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                    material.SetFloat("_ZWrite", 0);
                    material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    material.SetOverrideTag("RenderType", "Transparent");
                    material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                }
                if (entry.name == "FK_Shade")
                {
                    // Top-to-bottom fade (crown full violet, gone below the eyes), written by the blend.
                    string ramp = KitFolder + "/ShadeGradient.png";
                    if (AssetImporter.GetAtPath(ramp) is TextureImporter importer && importer.wrapMode != TextureWrapMode.Clamp)
                    { importer.wrapMode = TextureWrapMode.Clamp; importer.SaveAndReimport(); }
                    material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(ramp));
                }
                if (!glow)
                {
                    material.SetFloat("_Smoothness", entry.name is "FK_Iris" or "FK_EyeWhite" or "FK_Tear" ? .62f : .28f);
                    material.SetFloat("_Metallic", 0);
                }
                EditorUtility.SetDirty(material);
            }
        }

        private static void CreatePreviewScene()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(PreviewScene));
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            BuildStage(out var camera);
            var preview = new GameObject("Face kit preview").AddComponent<CuteFaceKitPreview>();
            preview.viewCamera = camera;
            EditorSceneManager.SaveScene(scene, PreviewScene);
        }

        private static void BuildStage(out Camera camera)
        {
            camera = new GameObject("Preview camera", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>();
            camera.tag = "MainCamera";
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.10f, .12f, .17f);
            camera.nearClipPlane = .02f;
            camera.transform.position = new Vector3(0, 1.6f, -2.5f);
            var key = new GameObject("Key light", typeof(Light)).GetComponent<Light>();
            key.type = LightType.Directional; key.intensity = 1.15f; key.shadows = LightShadows.Soft;
            key.transform.rotation = Quaternion.Euler(28, 160, 0);
            var fill = new GameObject("Fill light", typeof(Light)).GetComponent<Light>();
            fill.type = LightType.Directional; fill.intensity = .45f; fill.shadows = LightShadows.None;
            fill.color = new Color(.75f, .85f, 1f);
            fill.transform.rotation = Quaternion.Euler(10, 215, 0);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.42f, .45f, .52f);
        }

        // ------------------------------------------------------------------ verification captures (Edit Mode)
        /// <summary>Batch entry: Unity -executeMethod ImHuman.EditorTools.CuteFaceKitTools.Capture</summary>
        public static void Capture()
        {
            Setup();
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            BuildStage(out var camera);
            var preview = new GameObject("Face kit preview").AddComponent<CuteFaceKitPreview>();
            preview.viewCamera = camera;
            var catalog = CuteFaceCatalog.Load();
            string[] emotions = catalog.emotions.Select(e => e.id).ToArray();
            int failures = 0;

            preview.Build(true);
            foreach (var s in preview.subjects)
            {
                if (s.kit == null) { Debug.LogError("FACEKIT no kit for " + s.look.id); failures++; continue; }
                Report(s);
            }
            // 1. every emotion in the helmet, close, both samples
            Sheet("unity-helmet-emotions.png", 7, 380, 380, preview.subjects.SelectMany(s => emotions.Select(e => (s, e, 0))).ToList(), preview, camera);
            // 2. game camera distance and side/top angles for a few strong emotions
            var strong = new[] { "neutral", "laugh", "shocked", "comic_angry", "crying", "embarrassed" };
            Sheet("unity-helmet-angles.png", 6, 360, 300,
                preview.subjects.SelectMany(s => new[] { 4, 2, 3 }.SelectMany(view => strong.Select(e => (s, e, view)))).ToList(), preview, camera);
            // 2b. reveal reactions (escaped / busted): close, game angle zoomed, side
            var reveal = new[] { "relieved", "evil_happy", "wink", "busted_angry", "busted_gloom" };
            Sheet("unity-helmet-reveal.png", 5, 380, 340,
                preview.subjects.SelectMany(s => new[] { 0, 4, 2 }.SelectMany(view => reveal.Select(e => (s, e, view)))).ToList(), preview, camera);
            // 3. permanent options on the male sample
            var male = preview.subjects[0];
            var looks = new List<CuteFaceLook>();
            foreach (var shape in catalog.eyeShapes) looks.Add(With(male.look, l => l.eyeShape = shape.id));
            foreach (var iris in catalog.irisColors) looks.Add(With(male.look, l => l.iris = iris.id));
            foreach (var brow in catalog.browStyles) looks.Add(With(male.look, l => l.brows = brow));
            foreach (var lips in catalog.lipSizes.Skip(1)) looks.Add(With(male.look, l => { l.lips = lips; l.lipColor = "rose"; }));
            foreach (var lash in catalog.lashes.Skip(1)) looks.Add(With(male.look, l => l.lashes = lash));
            foreach (var size in catalog.mouthSizes) looks.Add(With(male.look, l => { l.mouthSize = size.id; l.lips = "medium"; }));
            var original = male.look;
            RenderGrid("unity-helmet-options.png", 7, 340, 340, looks.Count, camera, i =>
            {
                male.kit.ApplyLook(looks[i]);
                male.player.Set(i >= looks.Count - 3 ? "happy" : "neutral");
                preview.Frame(male, 0, camera);
            });
            male.kit.ApplyLook(original);

            preview.Build(false);
            Sheet("unity-bare-emotions.png", 7, 300, 300, preview.subjects.SelectMany(s => emotions.Select(e => (s, e, 0))).ToList(), preview, camera);
            Debug.Log(failures == 0 ? "FACEKIT CAPTURE PASS" : "FACEKIT CAPTURE FAIL " + failures);
            if (Application.isBatchMode) EditorApplication.Exit(failures == 0 ? 0 : 1);
        }

        private static CuteFaceLook With(CuteFaceLook look, System.Action<CuteFaceLook> change)
        {
            var copy = look.Copy(); change(copy); return copy;
        }

        // Alignment and fit numbers for the journal: the kit must sit on the head, inside the helmet.
        private static void Report(CuteFaceKitPreview.Subject s)
        {
            var head = s.kit.transform.parent.GetComponentsInChildren<Renderer>().First(r => r.name.StartsWith("Head"));
            var parts = s.kit.GetComponentsInChildren<Renderer>();
            var bounds = parts[0].bounds;
            foreach (var r in parts) bounds.Encapsulate(r.bounds);
            Vector3 c = head.bounds.center;
            float headFront = Vector3.Dot(head.bounds.extents, Abs(s.kit.FaceForward));
            float kitFront = parts.Max(r => Vector3.Dot(r.bounds.center - c, s.kit.FaceForward));
            Debug.Log($"FACEKIT fit {s.look.id}: head size {head.bounds.size.ToString("F3")}, face parts {parts.Length}, " +
                      $"kit centre offset {(bounds.center - c).ToString("F3")}, front of parts {kitFront:F3} vs head extent {headFront:F3}");
            if (s.helmet != null)
            {
                var helmetRenderers = s.helmet.GetComponentsInChildren<Renderer>(true).Where(r => r.name.Contains("Helmet") || r.name.Contains("Visor")).ToArray();
                Debug.Log("FACEKIT helmet renderers: " + string.Join(", ", helmetRenderers.Select(r => r.name).Distinct()));
            }
        }

        private static Vector3 Abs(Vector3 v) => new(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));

        private static void Sheet(string file, int columns, int width, int height, List<(CuteFaceKitPreview.Subject s, string emotion, int view)> cells,
            CuteFaceKitPreview preview, Camera camera)
        {
            RenderGrid(file, columns, width, height, cells.Count, camera, i =>
            {
                var (s, emotion, view) = cells[i];
                foreach (var other in preview.subjects) other.root.SetActive(other == s);
                s.player.Set(emotion);
                preview.Frame(s, view, camera);
            });
            foreach (var s in preview.subjects) s.root.SetActive(true);
        }

        private static void RenderGrid(string file, int columns, int width, int height, int count, Camera camera, System.Action<int> setup)
        {
            int rows = (count + columns - 1) / columns;
            var sheet = new Texture2D(columns * width, rows * height, TextureFormat.RGB24, false);
            var rt = new RenderTexture(width, height, 24) { antiAliasing = 4 };
            camera.targetTexture = rt;
            for (int i = 0; i < count; i++)
            {
                setup(i);
                camera.Render();
                RenderTexture.active = rt;
                var tile = new Texture2D(width, height, TextureFormat.RGB24, false);
                tile.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                sheet.SetPixels((i % columns) * width, (rows - 1 - i / columns) * height, width, height, tile.GetPixels());
                Object.DestroyImmediate(tile);
            }
            camera.targetTexture = null; RenderTexture.active = null; rt.Release();
            Directory.CreateDirectory(SheetFolder);
            File.WriteAllBytes(Path.Combine(SheetFolder, file), sheet.EncodeToPNG());
            Debug.Log($"FACEKIT sheet {file}: {count} cells");
        }
    }
}
