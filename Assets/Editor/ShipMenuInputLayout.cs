using System;
using System.IO;
using ImHuman.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace ImHuman.EditorTools
{
    // Authoring only: no per-frame resizing or runtime override of the user's layout.
    internal static class ShipMenuInputLayout
    {
        private const string Request = "Temp/style-menu-inputs.request";
        [InitializeOnLoadMethod] private static void Schedule()
        { if (File.Exists(Request)) EditorApplication.delayCall += Apply; }

        [MenuItem("I'm Human/UI/Apply minimal input style")]
        internal static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            Directory.CreateDirectory("AssetReview/MenuBackup");
            File.Copy(ShipMenuCanvasBuilder.PrefabPath,
                "AssetReview/MenuBackup/inputs-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".prefab.txt", true);
            var root = PrefabUtility.LoadPrefabContents(ShipMenuCanvasBuilder.PrefabPath);
            try { StyleAll(root.GetComponent<ShipMenuCanvasView>()); PrefabUtility.SaveAsPrefabAsset(root, ShipMenuCanvasBuilder.PrefabPath); }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            foreach (var view in UnityEngine.Object.FindObjectsByType<ShipMenuCanvasView>(FindObjectsInactive.Include))
            {
                StyleAll(view);
                EditorSceneManager.MarkSceneDirty(view.gameObject.scene);
                if (view.gameObject.scene.path == "Assets/Scenes/ShipPreview.unity") EditorSceneManager.SaveScene(view.gameObject.scene);
            }
            AssetDatabase.SaveAssets();
            if (File.Exists(Request)) File.Delete(Request);
            Debug.Log("Minimal input style applied: full-height fields, quiet focus states, aligned action buttons.");
        }

        internal static void StyleAll(ShipMenuCanvasView view)
        {
            foreach (var input in new[] { view.inviteName, view.chatDraft, view.nickname, view.serverAddress, view.credential }) StyleField(input);
            StyleAction(view.invite); StyleAction(view.send);
            if (Resources.Load<Texture2D>("UI/BlueCartoon/primary") != null) CrewBlueThemeAuthoring.Style(view);
        }

        internal static void StyleField(InputField input)
        {
            if (input == null) return;
            var rect = input.GetComponent<RectTransform>(); rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 48);
            var image = input.GetComponent<Image>();
            image.sprite = image.overrideSprite = null; image.material = null; image.type = Image.Type.Simple; image.color = Color.white;
            input.targetGraphic = image; input.transition = Selectable.Transition.ColorTint;
            input.colors = Colors(new Color(.035f, .075f, .095f), new Color(.055f, .12f, .145f), new Color(.06f, .15f, .17f));
            input.customCaretColor = true; input.caretColor = new Color(.45f, .85f, .85f);
            input.selectionColor = new Color(.16f, .42f, .46f, .65f);
            TextStyle(input.textComponent, 18, new Color(.91f, .96f, .97f));
            TextStyle(input.placeholder as Text, 17, new Color(.46f, .60f, .64f));
            Persist(rect, image, input, input.textComponent, input.placeholder);
        }

        private static void StyleAction(Button button)
        {
            if (button == null) return;
            var rect = button.GetComponent<RectTransform>(); rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 48);
            var image = button.GetComponent<Image>();
            image.sprite = image.overrideSprite = null; image.material = null; image.type = Image.Type.Simple; image.color = Color.white;
            button.targetGraphic = image; button.transition = Selectable.Transition.ColorTint; button.spriteState = default;
            button.colors = Colors(new Color(.055f, .16f, .18f), new Color(.085f, .25f, .27f), new Color(.07f, .21f, .23f));
            var text = button.GetComponentInChildren<Text>(true);
            if (text != null) { text.fontSize = 19; text.alignment = TextAnchor.MiddleCenter; text.color = new Color(.86f, .96f, .96f); }
            Persist(rect, image, button, text);
        }

        private static ColorBlock Colors(Color normal, Color hover, Color selected)
        {
            var colors = ColorBlock.defaultColorBlock;
            colors.normalColor = normal; colors.highlightedColor = hover; colors.selectedColor = selected;
            colors.pressedColor = selected; colors.disabledColor = new Color(.03f, .055f, .065f, .6f);
            colors.colorMultiplier = 1; colors.fadeDuration = .1f; return colors;
        }
        private static void TextStyle(Text text, int size, Color color)
        {
            if (text == null) return;
            var rect = text.rectTransform; rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(12, 8); rect.offsetMax = new Vector2(-12, -8); rect.localScale = Vector3.one;
            text.fontSize = size; text.resizeTextForBestFit = false; text.alignment = TextAnchor.MiddleLeft; text.color = color;
            Persist(rect, text);
        }
        private static void Persist(params UnityEngine.Object[] objects)
        {
            foreach (var item in objects)
            {
                if (item == null) continue;
                EditorUtility.SetDirty(item);
                if (PrefabUtility.IsPartOfPrefabInstance(item)) PrefabUtility.RecordPrefabInstancePropertyModifications(item);
            }
        }
    }
}
