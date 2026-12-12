using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using ImHuman.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace ImHuman.EditorTools
{
    public static class ShipPreviewBuilder
    {
        public const string ScenePath = "Assets/Scenes/ShipPreview.unity";
        private const string Art = "Assets/Art/ShipKit/";
        private const string Materials = "Assets/Art/ShipPreview/Materials/";
        private static readonly Dictionary<string, Material> Cache = new Dictionary<string, Material>();

        [MenuItem("I'm Human/Open Ship Preview")]
        public static void Open()
        {
            EnsureEditorReady();
            if (!File.Exists(ScenePath)) { Create(); return; }
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(ScenePath);
        }

        [MenuItem("I'm Human/Create Ship Preview")]
        public static void Create()
        {
            EnsureEditorReady();
            if (File.Exists(ScenePath)) { Open(); return; }
            bool previousScenesClean = true;
            for (int i = 0; i < SceneManager.sceneCount; i++)
                previousScenesClean &= !SceneManager.GetSceneAt(i).isDirty;
            Scene previous = SceneManager.GetActiveScene();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            Directory.CreateDirectory(Materials);
            Cache.Clear();
            try
            {
                BuildScene();
                AssetDatabase.SaveAssets();
                EditorSceneManager.SaveScene(scene, ScenePath);
                File.WriteAllText("AssetReview/ship-preview-built.txt", "Created " + ScenePath + "\n" + DateTime.UtcNow.ToString("O"));
            }
            catch
            {
                SceneManager.SetActiveScene(previous);
                EditorSceneManager.CloseScene(scene, true);
                throw;
            }
            if (previousScenesClean)
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            else
            {
                SceneManager.SetActiveScene(previous);
                EditorSceneManager.CloseScene(scene, true);
                Debug.Log("ShipPreview created. Open it from I'm Human > Open Ship Preview after saving your work.");
            }
        }

        private static void EnsureEditorReady()
        {
            if (AssetDatabase.IsAssetImportWorkerProcess())
                throw new InvalidOperationException("Scene tools must run in the main Unity Editor, not an asset import worker.");
            if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Wait for import and compilation to finish, and exit Play Mode before using scene tools.");
        }

        private static void BuildScene()
        {
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.39f, 0.46f, 0.58f);
            RenderSettings.skybox = null;
            RenderSettings.fog = false;
            Material navy = Solid("Hull", new Color(0.065f, 0.105f, 0.16f), 0.55f);
            Material white = Solid("Suit Ivory", new Color(0.84f, 0.88f, 0.87f), 0.2f);
            Material joint = Solid("Suit Joints", new Color(0.10f, 0.16f, 0.21f));
            Material visor = Solid("Visor", new Color(0.025f, 0.085f, 0.13f), 0.8f);
            Material cyan = Solid("Signal Cyan", new Color(0.15f, 0.85f, 1f), 0, true);
            Material amber = Solid("Signal Amber", new Color(1f, 0.61f, 0.21f), 0, true);
            Material space = Solid("Deep Space", new Color(0.004f, 0.009f, 0.025f));
            Material upholstery = AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/ShipCrew/Seat Upholstery.mat") ?? joint;
            var room = new GameObject("01 - Observation Lounge").transform;
            Primitive("Foundation", PrimitiveType.Cube, room, new Vector3(0, -0.22f, 0), new Vector3(14, 0.4f, 11), navy);
            for (int x = 0; x < 4; x++)
                for (int z = 0; z < 3; z++)
                    Model("Floor_Squared_01_6x6", room, new Vector3(-4.5f + x * 3, 0, -3 + z * 3), new Vector3(3, 0.12f, 3), 0);
            for (int i = 0; i < 4; i++)
            {
                Model("Wall_Simple_01_Long", room, new Vector3(-4.5f + i * 3, 0, 4.8f), new Vector3(3, 4.4f, 0.5f), 0);
                Primitive("Wall light", PrimitiveType.Cube, room, new Vector3(-4.5f + i * 3, 3.8f, 4.45f), new Vector3(2.6f, 0.08f, 0.07f), amber);
            }
            // Side wall kept low so the overview camera can read the whole table.
            for (int z = 0; z < 3; z++)
                Model("Wall_Simple_01_Long", room, new Vector3(-6.4f, 0, -3 + z * 3), new Vector3(3, 2.8f, 0.45f), 90);
            // Complete enclosure: the presentation camera now lives inside the room.
            Primitive("Interior - Ceiling", PrimitiveType.Cube, room, new Vector3(0, 4.75f, 0), new Vector3(13.6f, 0.25f, 11), navy);
            Primitive("Interior - Front wall", PrimitiveType.Cube, room, new Vector3(0, 2.3f, -5.35f), new Vector3(13.6f, 4.8f, 0.25f), navy);
            Primitive("Interior - Right wall", PrimitiveType.Cube, room, new Vector3(6.7f, 2.3f, 0), new Vector3(0.25f, 4.8f, 11), navy);
            Primitive("Interior - Left backing", PrimitiveType.Cube, room, new Vector3(-6.7f, 2.3f, 0), new Vector3(0.25f, 4.8f, 11), navy);
            Primitive("Interior - Rear backing", PrimitiveType.Cube, room, new Vector3(0, 2.3f, 5.15f), new Vector3(13.6f, 4.8f, 0.25f), navy);
            for (int side = -1; side <= 1; side += 2)
                Primitive("Interior - Ceiling strip", PrimitiveType.Cube, room, new Vector3(side * 3.8f, 4.59f, 0), new Vector3(0.12f, 0.035f, 9.5f), cyan);
            Primitive("Observation window", PrimitiveType.Cube, room, new Vector3(0, 2.55f, 4.43f), new Vector3(5.5f, 2.2f, 0.08f), space);
            for (int i = 0; i < 2; i++)
            {
                Primitive("Window rim", PrimitiveType.Cube, room, new Vector3(0, 1.4f + i * 2.3f, 4.32f), new Vector3(5.7f, 0.06f, 0.07f), cyan);
                Primitive("Window rim", PrimitiveType.Cube, room, new Vector3(-2.85f + i * 5.7f, 2.55f, 4.32f), new Vector3(0.06f, 2.3f, 0.07f), cyan);
                Model("Column_01_Big", room, new Vector3(-6.1f + i * 12.2f, 0, 4.6f), new Vector3(0.7f, 4.6f, 0.7f), 0);
            }
            var random = new System.Random(31);
            for (int i = 0; i < 55; i++)
            {
                float x = (float)random.NextDouble() * 5.2f - 2.6f;
                float y = (float)random.NextDouble() * 1.95f + 1.55f;
                float size = i % 9 == 0 ? 0.035f : 0.017f;
                Primitive("Star", PrimitiveType.Sphere, room, new Vector3(x, y, 4.35f), Vector3.one * size, white);
            }
            var table = new GameObject("02 - Briefing Table").transform;
            Model("Table_01", table, Vector3.zero, new Vector3(6.6f, 1.04f, 2.5f), 0);
            Primitive("Table inset", PrimitiveType.Cube, table, new Vector3(0, 1.06f, 0), new Vector3(5.8f, 0.06f, 1.8f), navy);
            Primitive("Hologram plinth", PrimitiveType.Cylinder, table, new Vector3(0, 1.15f, 0), new Vector3(0.72f, 0.07f, 0.72f), cyan);
            Primitive("Hologram core", PrimitiveType.Sphere, table, new Vector3(0, 1.64f, 0), Vector3.one * 0.44f, cyan);
            for (int side = -1; side <= 1; side += 2)
                Primitive("Table edge", PrimitiveType.Cube, table, new Vector3(0, 1.05f, side * 1.22f), new Vector3(6.1f, 0.045f, 0.045f), cyan);
            var crew = new GameObject("03 - Placeholder Crew (presentation only)").transform;
            var seats = new List<Transform>();
            for (int side = -1; side <= 1; side += 2)
                for (int i = 0; i < 3; i++)
                {
                    Vector3 pos = new Vector3((i - 1) * 2.1f, 0.12f, side * 2.25f);
                    float yaw = side == -1 ? 0 : 180;
                    Transform astronaut = new GameObject("Astronaut " + (seats.Count + 1)).transform;
                    astronaut.SetParent(crew);
                    astronaut.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
                    Astronaut(astronaut, white, joint, visor, cyan);
                    BuildChair(astronaut, navy, upholstery, cyan);
                    seats.Add(astronaut);
                }
            var lights = new GameObject("04 - Lighting").transform;
            Light key = AddLight("Warm key", lights, LightType.Directional, new Vector3(0, 5, -4), new Color(1f, 0.88f, 0.72f), 1.65f, 20);
            key.transform.rotation = Quaternion.Euler(42, -32, 0);
            key.shadows = LightShadows.Soft;
            Light fill = AddLight("Cool fill", lights, LightType.Directional, new Vector3(0, 4, 4), new Color(0.45f, 0.75f, 1f), 0.7f, 20);
            fill.transform.rotation = Quaternion.Euler(30, 150, 0);
            AddLight("Table glow", lights, LightType.Point, new Vector3(0, 2.4f, 0), new Color(0.2f, 0.8f, 1), 4f, 7);
            AddLight("Warm lounge", lights, LightType.Point, new Vector3(-4, 3, 1), new Color(1, 0.65f, 0.35f), 5f, 9);
            var cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            cameraObject.tag = "MainCamera";
            Camera camera = cameraObject.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.012f, 0.025f, 0.05f);
            camera.fieldOfView = 70;
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 80;
            camera.transform.position = new Vector3(5.5f, 2.75f, -4.5f);
            camera.transform.LookAt(new Vector3(-0.6f, 1.4f, 0.5f));
            var controller = new GameObject("05 - Visual Preview Controls").AddComponent<ShipPreviewController>();
            controller.previewCamera = camera;
            controller.seats = seats.ToArray();
            BuildLoungeDetails();
        }

        [Serializable]
        private sealed class LoungeLayout { public LoungePart[] parts; }

        [Serializable]
        private sealed class LoungePart
        {
            public string name;
            public Vector3 position;
            public Vector3 scale;
            public string material;
            public bool sphere;
        }

        private static void BuildLoungeDetails()
        {
            var text = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Art/ShipPreview/lounge-details.json");
            if (text == null) throw new InvalidOperationException("Lounge detail layout is missing.");
            LoungeLayout layout = JsonUtility.FromJson<LoungeLayout>(text.text);
            var root = new GameObject("06 - Lounge Interior Details").transform;
            foreach (LoungePart part in layout.parts)
            {
                Material material = AssetDatabase.LoadAssetAtPath<Material>(part.material);
                if (material == null) throw new InvalidOperationException("Missing detail material: " + part.material);
                Primitive(part.name, part.sphere ? PrimitiveType.Sphere : PrimitiveType.Cube,
                    root, part.position, part.scale, material);
            }
        }

        private static Material Solid(string name, Color color, float metallic = 0, bool emissive = false)
        {
            if (Cache.TryGetValue(name, out Material cached)) return cached;
            string assetPath = Materials + name + ".mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (mat == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null) throw new InvalidOperationException("URP Lit shader unavailable.");
                mat = new Material(shader) { name = name };
                mat.SetColor("_BaseColor", color);
                mat.SetFloat("_Metallic", metallic);
                mat.SetFloat("_Smoothness", 0.45f);
                if (emissive)
                {
                    mat.EnableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor", color * 1.4f);
                }
                AssetDatabase.CreateAsset(mat, assetPath);
            }
            Cache[name] = mat;
            return mat;
        }

        private static Material ModelMaterial(string name, string modelName)
        {
            var match = Regex.Match(name, @"HD_(Wall|Stuff|Floor)_\d{2}", RegexOptions.IgnoreCase);
            string atlas = match.Success ? match.Value : modelName.StartsWith("Floor") ? "HD_Floor_01"
                : modelName.StartsWith("Wall") || modelName.StartsWith("Column") ? "HD_Wall_01" : "HD_Stuff_01";
            string texturePath = Art + "Textures/" + atlas + "_Dif_Style_02_Alb.png";
            Material mat = Solid("Kit " + atlas, Color.white, 0.25f);
            Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            if (texture != null && mat.GetTexture("_BaseMap") != texture)
            {
                mat.SetTexture("_BaseMap", texture);
                EditorUtility.SetDirty(mat);
            }
            return mat;
        }

        private static GameObject Model(string name, Transform parent, Vector3 position, Vector3 size, float yaw)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Art + "Models/" + name + ".FBX");
            if (asset == null) throw new InvalidOperationException("Missing model: " + name);
            var wrapper = new GameObject(name).transform;
            wrapper.SetParent(parent);
            wrapper.position = position;
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(asset, wrapper);
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = Quaternion.identity;
            instance.transform.localScale = Vector3.one;
            Renderer[] renderers = instance.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) throw new InvalidOperationException("Empty mesh: " + name);
            Bounds bounds = renderers[0].bounds;
            foreach (Renderer renderer in renderers)
            {
                bounds.Encapsulate(renderer.bounds);
                Material[] source = renderer.sharedMaterials;
                for (int i = 0; i < source.Length; i++)
                    source[i] = ModelMaterial(source[i] != null ? source[i].name : "", name);
                renderer.sharedMaterials = source;
            }
            Vector3 scale = new Vector3(size.x / Mathf.Max(bounds.size.x, 0.001f),
                size.y / Mathf.Max(bounds.size.y, 0.001f), size.z / Mathf.Max(bounds.size.z, 0.001f));
            instance.transform.localScale = scale;
            Vector3 offset = bounds.center - position;
            offset.y = bounds.min.y - position.y;
            instance.transform.localPosition = -Vector3.Scale(offset, scale);
            wrapper.rotation = Quaternion.Euler(0, yaw, 0);
            return wrapper.gameObject;
        }

        private static GameObject Primitive(string name, PrimitiveType type, Transform parent, Vector3 position, Vector3 scale, Material material)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = material;
            UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        private static void BuildChair(Transform parent, Material frame, Material cushion, Material signal)
        {
            var chair = new GameObject("Lounge Chair").transform;
            chair.SetParent(parent, false);
            Primitive("Seat frame", PrimitiveType.Cube, chair, new Vector3(0, 0.40f, 0), new Vector3(1.02f, 0.13f, 0.93f), frame);
            Primitive("Seat cushion", PrimitiveType.Cube, chair, new Vector3(0, 0.50f, 0), new Vector3(0.89f, 0.14f, 0.81f), cushion);
            Primitive("Back frame", PrimitiveType.Cube, chair, new Vector3(0, 0.99f, -0.46f), new Vector3(1.02f, 1.12f, 0.15f), frame);
            Primitive("Back cushion", PrimitiveType.Cube, chair, new Vector3(0, 1.02f, -0.35f), new Vector3(0.86f, 0.91f, 0.13f), cushion);
            Primitive("Back light", PrimitiveType.Cube, chair, new Vector3(0, 1.42f, -0.55f), new Vector3(0.65f, 0.035f, 0.025f), signal);
            for (int side = -1; side <= 1; side += 2)
            {
                Primitive("Armrest", PrimitiveType.Cube, chair, new Vector3(side * 0.55f, 0.73f, 0), new Vector3(0.12f, 0.10f, 0.78f), cushion);
                Primitive("Arm support", PrimitiveType.Cube, chair, new Vector3(side * 0.55f, 0.56f, 0.22f), new Vector3(0.07f, 0.29f, 0.07f), frame);
                for (int end = -1; end <= 1; end += 2)
                    Primitive("Chair leg", PrimitiveType.Cube, chair, new Vector3(side * 0.40f, 0.19f, end * 0.34f), new Vector3(0.09f, 0.38f, 0.09f), frame);
            }
        }

        private static void Astronaut(Transform root, Material suit, Material joint, Material visor, Material signal)
        {
            Primitive("Torso", PrimitiveType.Capsule, root, new Vector3(0, 1.2f, 0), new Vector3(0.65f, 0.46f, 0.48f), suit);
            Primitive("Helmet rim", PrimitiveType.Sphere, root, new Vector3(0, 1.9f, 0), Vector3.one * 0.78f, suit);
            Primitive("Visor", PrimitiveType.Sphere, root, new Vector3(0, 1.91f, 0.24f), new Vector3(0.61f, 0.48f, 0.36f), visor);
            Primitive("Chest panel", PrimitiveType.Cube, root, new Vector3(0, 1.28f, 0.25f), new Vector3(0.32f, 0.28f, 0.09f), joint);
            Primitive("Status light", PrimitiveType.Cube, root, new Vector3(0, 1.34f, 0.31f), new Vector3(0.2f, 0.035f, 0.025f), signal);
            for (int side = -1; side <= 1; side += 2)
            {
                Primitive("Arm", PrimitiveType.Capsule, root, new Vector3(side * 0.43f, 1.14f, 0.04f), new Vector3(0.22f, 0.27f, 0.22f), suit);
                Primitive("Glove", PrimitiveType.Sphere, root, new Vector3(side * 0.43f, 0.87f, 0.12f), Vector3.one * 0.24f, joint);
                Primitive("Thigh", PrimitiveType.Cube, root, new Vector3(side * 0.18f, 0.7f, 0.22f), new Vector3(0.27f, 0.27f, 0.65f), suit);
                Primitive("Shin", PrimitiveType.Capsule, root, new Vector3(side * 0.18f, 0.4f, 0.45f), new Vector3(0.25f, 0.25f, 0.25f), suit);
                Primitive("Boot", PrimitiveType.Cube, root, new Vector3(side * 0.18f, 0.13f, 0.56f), new Vector3(0.29f, 0.22f, 0.45f), joint);
            }
        }

        private static Light AddLight(string name, Transform parent, LightType type, Vector3 position, Color color, float intensity, float range)
        {
            var light = new GameObject(name).AddComponent<Light>();
            light.transform.SetParent(parent);
            light.transform.position = position;
            light.type = type;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            return light;
        }

        [MenuItem("I'm Human/Capture Ship Preview")]
        private static void CapturePreview()
        {
            EnsureEditorReady();
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath)
                throw new InvalidOperationException("Open ShipPreview before taking a capture.");
            Capture(scene);
        }

        private static void Capture(Scene scene)
        {
            Camera camera = null;
            foreach (GameObject root in scene.GetRootGameObjects())
                if (root.TryGetComponent(out Camera found)) camera = found;
            if (camera == null) return;
            var rt = new RenderTexture(1440, 900, 24);
            var image = new Texture2D(1440, 900, TextureFormat.RGB24, false);
            RenderTexture old = RenderTexture.active;
            try
            {
                camera.targetTexture = rt;
                camera.Render();
                RenderTexture.active = rt;
                image.ReadPixels(new Rect(0, 0, 1440, 900), 0, 0);
                image.Apply();
                File.WriteAllBytes("AssetReview/ShipPreview.png", image.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture = null;
                RenderTexture.active = old;
                UnityEngine.Object.DestroyImmediate(rt);
                UnityEngine.Object.DestroyImmediate(image);
            }
        }
    }
}
