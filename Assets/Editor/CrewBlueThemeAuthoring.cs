using System;
using System.IO;
using ImHuman.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace ImHuman.EditorTools
{
    // Vector-like UI primitives authored as small, nine-sliced native Unity assets.
    // The supplied Wenrexa PNGs, models and the user's RectTransforms are untouched.
    internal static class CrewBlueThemeAuthoring
    {
        private const string Request = "Temp/apply-blue-cartoon.request";
        private const string Shapes = "Assets/Resources/UI/BlueCartoon/";
        private const string Sprites = "Assets/UI/BlueCartoon/";
        [InitializeOnLoadMethod] private static void Schedule()
        { if (File.Exists(Request)) EditorApplication.delayCall += Apply; }

        [MenuItem("I'm Human/UI/Apply blue cartoon theme")]
        internal static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            Generate();
            Directory.CreateDirectory("AssetReview/MenuBackup");
            File.Copy(ShipMenuCanvasBuilder.PrefabPath, "AssetReview/MenuBackup/blue-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".prefab.txt", true);
            var root = PrefabUtility.LoadPrefabContents(ShipMenuCanvasBuilder.PrefabPath);
            try { Style(root.GetComponent<ShipMenuCanvasView>()); PrefabUtility.SaveAsPrefabAsset(root, ShipMenuCanvasBuilder.PrefabPath); }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            foreach (var view in UnityEngine.Object.FindObjectsByType<ShipMenuCanvasView>(FindObjectsInactive.Include))
            {
                Style(view); EditorSceneManager.MarkSceneDirty(view.gameObject.scene);
                if (view.gameObject.scene.path == "Assets/Scenes/ShipPreview.unity") EditorSceneManager.SaveScene(view.gameObject.scene);
            }
            AssetDatabase.SaveAssets();
            if (File.Exists(Request)) File.Delete(Request);
            Debug.Log("Blue cartoon theme saved. Layout remains editable; original PNGs retained.");
        }

        private static void Generate()
        {
            Directory.CreateDirectory(Shapes); Directory.CreateDirectory(Sprites);
            Shape("panel", new Color(.065f, .15f, .29f), new Color(.09f, .21f, .38f), new Color(.22f, .40f, .65f));
            Shape("surface", new Color(.075f, .17f, .31f), new Color(.105f, .23f, .40f), new Color(.22f, .39f, .61f));
            Shape("surface-hover", new Color(.12f, .25f, .43f), new Color(.15f, .31f, .50f), CrewBluePalette.Accent);
            Shape("primary", new Color(.25f, .57f, .91f), new Color(.48f, .78f, 1), new Color(.65f, .86f, 1), true);
            Shape("primary-hover", new Color(.32f, .66f, .98f), new Color(.64f, .86f, 1), new Color(.83f, .94f, 1), true);
            Shape("primary-pressed", new Color(.23f, .51f, .82f), new Color(.39f, .68f, .96f), new Color(.52f, .76f, 1));
            Shape("secondary", new Color(.10f, .25f, .46f), new Color(.16f, .35f, .58f), new Color(.29f, .51f, .77f), true);
            Shape("secondary-hover", new Color(.16f, .34f, .58f), new Color(.24f, .46f, .72f), CrewBluePalette.Accent, true);
            Shape("secondary-pressed", new Color(.09f, .22f, .42f), new Color(.13f, .30f, .52f), new Color(.35f, .56f, .82f));
            Shape("disabled", new Color(.10f, .16f, .25f), new Color(.14f, .22f, .33f), new Color(.23f, .31f, .43f));
            Shape("input", new Color(.04f, .095f, .19f), new Color(.055f, .13f, .245f), new Color(.23f, .37f, .56f));
            Shape("input-focused", new Color(.055f, .13f, .25f), new Color(.075f, .18f, .32f), CrewBluePalette.Accent);
            Shape("checked", new Color(.29f, .63f, .96f), new Color(.54f, .81f, 1), CrewBluePalette.Accent);
            Shape("progress-track", new Color(.06f, .13f, .24f), new Color(.06f, .13f, .24f), new Color(.22f, .36f, .55f), false, 96, 18, 8);
            Shape("progress-fill", new Color(.28f, .60f, .93f), new Color(.54f, .83f, 1), new Color(.65f, .87f, 1), false, 96, 18, 8);
            Shape("slider-thumb", new Color(.56f, .78f, 1), new Color(.85f, .95f, 1), new Color(.36f, .65f, .94f), false, 28, 48, 9);
        }
        private static void Shape(string name, Color bottom, Color top, Color border, bool depth = false, int w = 96, int h = 96, float radius = 16)
        {
            string path = Shapes + name + ".asset";
            if (AssetDatabase.LoadAssetAtPath<Texture2D>(path) != null) return;
            var texture = new Texture2D(w, h, TextureFormat.RGBA32, false) { name = "Blue cartoon " + name, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color[w * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                Vector2 q = new Vector2(Mathf.Abs(x + .5f - w / 2f) - (w / 2f - radius - 1), Mathf.Abs(y + .5f - h / 2f) - (h / 2f - radius - 1));
                float distance = new Vector2(Mathf.Max(q.x, 0), Mathf.Max(q.y, 0)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0) - radius;
                var color = Color.Lerp(bottom, top, y / (float)(h - 1));
                if (depth && y < 6) color = Color.Lerp(bottom, CrewBluePalette.DeepInk, .55f);
                if (distance > -1.5f) color = border;
                color.a = Mathf.Clamp01(.5f - distance);
                if (name == "checked" && (Segment(new Vector2(x, y), new Vector2(25, 48), new Vector2(42, 32)) < 4 || Segment(new Vector2(x, y), new Vector2(42, 32), new Vector2(72, 66)) < 4)) color = CrewBluePalette.DeepInk;
                pixels[y * w + x] = color;
            }
            texture.SetPixels(pixels); texture.Apply(); AssetDatabase.CreateAsset(texture, path);
            var sprite = Sprite.Create(texture, new Rect(0, 0, w, h), Vector2.one * .5f, 100, 0, SpriteMeshType.FullRect, Vector4.one * Mathf.Min(20, Mathf.Min(w, h) / 3));
            sprite.name = "Blue cartoon " + name; AssetDatabase.CreateAsset(sprite, Sprites + name + ".asset");
        }
        private static float Segment(Vector2 p, Vector2 a, Vector2 b)
        { var ab = b - a; return Vector2.Distance(p, a + Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude) * ab); }
        private static Sprite Art(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(Sprites + name + ".asset");

        internal static void Style(ShipMenuCanvasView view)
        {
            if (view.tipTitle != null)
            {
                view.tipTitle.resizeTextForBestFit = true;
                view.tipTitle.resizeTextMinSize = 17;
                view.tipTitle.resizeTextMaxSize = 21;
                view.tipTitle.horizontalOverflow = HorizontalWrapMode.Wrap;
            }
            foreach (var text in view.GetComponentsInChildren<Text>(true))
            {
                bool heading = text.font != null && text.font.name.IndexOf("Rajdhani", StringComparison.OrdinalIgnoreCase) >= 0;
                text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                if (heading) text.fontStyle = FontStyle.Bold;
                bool muted = text.color.r < .7f && text.color.g < .8f;
                text.color = muted ? CrewBluePalette.Muted : heading ? CrewBluePalette.Accent : CrewBluePalette.Ink;
                Keep(text);
            }
            foreach (var image in view.GetComponentsInChildren<Image>(true))
            {
                if (image.GetComponent<Selectable>() != null) continue;
                if (image.gameObject == view.settings) { image.color = new Color(.025f, .055f, .12f, .78f); Keep(image); continue; }
                if (image.name == "Accent line") { image.color = new Color(.46f, .77f, 1, .45f); Keep(image); continue; }
                string old = image.sprite != null ? Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(image.sprite)) : null;
                string shape = CrewBluePalette.Shape(old ?? "surface");
                if (shape == null) shape = old != null && Art(old) != null ? old : "surface";
                Paint(image, shape);
            }
            foreach (var button in view.GetComponentsInChildren<Button>(true))
            {
                bool primary = button == view.play || button == view.accept || button == view.save;
                Paint(button.GetComponent<Image>(), primary ? "primary" : "secondary");
                button.transition = Selectable.Transition.SpriteSwap;
                button.spriteState = new SpriteState { highlightedSprite = Art(primary ? "primary-hover" : "secondary-hover"),
                    selectedSprite = Art(primary ? "primary-hover" : "secondary-hover"), pressedSprite = Art(primary ? "primary-pressed" : "secondary-pressed"), disabledSprite = Art("disabled") };
                var text = button.GetComponentInChildren<Text>(true);
                if (text != null) { text.fontStyle = FontStyle.Bold; text.color = primary ? CrewBluePalette.DeepInk : CrewBluePalette.Ink; Keep(text); }
                Keep(button);
            }
            foreach (var input in view.GetComponentsInChildren<InputField>(true))
            {
                Paint(input.GetComponent<Image>(), "input"); input.transition = Selectable.Transition.SpriteSwap;
                input.spriteState = new SpriteState { highlightedSprite = Art("input-focused"), selectedSprite = Art("input-focused"), pressedSprite = Art("input-focused"), disabledSprite = Art("disabled") };
                input.caretColor = CrewBluePalette.Accent; input.selectionColor = new Color(.24f, .48f, .85f, .5f);
                input.textComponent.color = CrewBluePalette.Ink;
                if (input.placeholder != null) input.placeholder.color = CrewBluePalette.Muted;
                Keep(input, input.textComponent, input.placeholder);
            }
            var dropdown = view.language; Paint(dropdown.GetComponent<Image>(), "secondary");
            dropdown.transition = Selectable.Transition.SpriteSwap;
            dropdown.spriteState = new SpriteState { highlightedSprite = Art("secondary-hover"), selectedSprite = Art("secondary-hover"), pressedSprite = Art("secondary-pressed") }; Keep(dropdown);
            foreach (var slider in view.GetComponentsInChildren<Slider>(true)) Paint(slider.GetComponent<Image>(), "progress-track");
            foreach (var toggle in view.GetComponentsInChildren<Toggle>(true)) Paint(toggle.GetComponent<Image>(), "secondary");
        }
        private static void Paint(Image image, string shape)
        {
            if (image == null) return;
            image.sprite = image.overrideSprite = Art(shape); image.color = Color.white; image.material = null;
            image.canvasRenderer.SetColor(Color.white);
            if (image.type != Image.Type.Filled) image.type = Image.Type.Sliced;
            Keep(image);
        }
        private static void Keep(params UnityEngine.Object[] items)
        {
            foreach (var item in items)
            {
                if (item == null) continue; EditorUtility.SetDirty(item);
                if (PrefabUtility.IsPartOfPrefabInstance(item)) PrefabUtility.RecordPrefabInstancePropertyModifications(item);
            }
        }
    }
}
