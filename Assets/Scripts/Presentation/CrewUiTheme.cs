using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ImHuman.Presentation
{
    // One visual system shared by IMGUI menus, holograms and world-space terminal UI.
    // Shared blue cartoon shapes; Wenrexa remains the source for utility icons.
    internal static class CrewUiTheme
    {
        internal static readonly Color Ink = CrewBluePalette.Ink;
        internal static readonly Color Muted = CrewBluePalette.Muted;
        internal static readonly Color Accent = CrewBluePalette.Accent;
        internal static readonly Color Warning = new(1f, .66f, .36f);
        private static readonly Dictionary<string, Texture2D> textures = new();
        private static readonly Dictionary<string, Sprite> sprites = new();
        private static GUISkin skin;
        private static Font bodyFont;
        internal static Font BodyFont => bodyFont != null ? bodyFont : bodyFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        internal static Font HeadingFont => BodyFont;

        internal static Texture2D Texture(string name)
        {
            if (!textures.TryGetValue(name, out var texture) || texture == null)
            {
                var shape = CrewBluePalette.Shape(name);
                texture = shape == null ? null : Resources.Load<Texture2D>("UI/BlueCartoon/" + shape);
                texture ??= Resources.Load<Texture2D>("UI/Wenrexa/" + name);
                textures[name] = texture;
            }
            return texture;
        }

        internal static GUIStyle Text(int size = 16, bool heading = false, Color? color = null)
        {
            var style = new GUIStyle { font = heading ? HeadingFont : BodyFont, fontSize = size,
                fontStyle = heading ? FontStyle.Bold : FontStyle.Normal,
                wordWrap = true, richText = false, padding = new RectOffset(0, 0, 3, 3) };
            style.normal.textColor = color ?? Ink;
            return style;
        }

        internal static GUIStyle Panel(string asset = "panel", int padding = 22)
        {
            var style = new GUIStyle { border = new RectOffset(30, 30, 30, 30),
                padding = new RectOffset(padding, padding, padding, padding) };
            style.normal.background = Texture(asset);
            return style;
        }

        internal static GUIStyle Button(bool primary = false, int size = 17)
        {
            var style = Text(size, true);
            style.alignment = TextAnchor.MiddleCenter;
            style.wordWrap = false;
            style.border = new RectOffset(primary ? 13 : 20, primary ? 13 : 20, 14, 14);
            style.padding = new RectOffset(14, 14, 5, 5);
            style.margin = new RectOffset(2, 2, 3, 3);
            style.normal.background = Texture(primary ? "button-primary" : "button");
            style.hover.background = Texture(primary ? "button-primary-hover" : "button-hover");
            style.active.background = Texture(primary ? "button-primary-active" : "button-active");
            style.focused.background = style.hover.background;
            style.onNormal.background = style.onHover.background = Texture("button-active");
            style.normal.textColor = primary ? CrewBluePalette.DeepInk : Ink;
            style.hover.textColor = style.active.textColor = style.focused.textColor = primary ? CrewBluePalette.DeepInk : Color.white;
            style.onNormal.textColor = style.onHover.textColor = Accent;
            return style;
        }

        internal static GUIStyle Input()
        {
            var style = Text(16);
            style.normal.background = Texture("input");
            style.focused.background = Texture("input-focused");
            style.border = new RectOffset(14, 14, 14, 14);
            style.padding = new RectOffset(13, 13, 9, 8);
            style.alignment = TextAnchor.MiddleLeft;
            return style;
        }

        internal static GUIStyle SliderTrack()
        {
            var style = new GUIStyle { fixedHeight = 9, border = new RectOffset(8, 8, 4, 4), margin = new RectOffset(4, 4, 12, 12) };
            style.normal.background = Texture("progress-track"); return style;
        }

        internal static GUIStyle SliderThumb()
        {
            var style = new GUIStyle { fixedWidth = 18, fixedHeight = 25, overflow = new RectOffset(0, 0, 8, 8) };
            style.normal.background = style.hover.background = style.active.background = Texture("slider-thumb"); return style;
        }

        internal static void DrawPanel(Rect rect, string asset = "panel") => GUI.Box(rect, GUIContent.none, Panel(asset));

        internal static void Progress(Rect rect, float fraction, Color? tint = null)
        {
            GUI.DrawTexture(rect, Texture("progress-track"), ScaleMode.StretchToFill);
            if (fraction <= 0) return;
            var before = GUI.color;
            GUI.color = tint ?? Color.white;
            GUI.BeginGroup(new Rect(rect.x, rect.y, rect.width * Mathf.Clamp01(fraction), rect.height));
            GUI.DrawTexture(new Rect(0, 0, rect.width, rect.height), Texture("progress-fill"), ScaleMode.StretchToFill);
            GUI.EndGroup(); GUI.color = before;
        }

        internal static void Icon(Rect rect, string name, Color? tint = null)
        {
            var texture = Texture("icon-" + name); if (texture == null) return;
            var previous = GUI.color; GUI.color = tint ?? Color.white;
            GUI.DrawTexture(rect, texture, ScaleMode.ScaleToFit); GUI.color = previous;
        }

        internal static void Placeholder(Rect rect, string text)
        {
            if (Event.current.type != EventType.Repaint) return;
            var style = Text(14, false, Muted);
            style.alignment = TextAnchor.MiddleLeft; style.padding = new RectOffset(13, 0, 0, 0);
            GUI.Label(rect, text, style);
        }

        internal static IDisposable Use()
        {
            var previous = GUI.skin;
            if (skin == null)
            {
                skin = UnityEngine.Object.Instantiate(previous);
                skin.name = "Crew / Blue cartoon";
                skin.font = BodyFont; skin.label = Text(); skin.box = Panel("surface", 12);
                skin.button = Button(); skin.textField = Input(); skin.textArea = Input();
                skin.horizontalSlider = SliderTrack(); skin.horizontalSliderThumb = SliderThumb();
                skin.verticalScrollbar.normal.background = Texture("progress-track");
                skin.verticalScrollbarThumb.normal.background = skin.verticalScrollbarThumb.hover.background = Texture("slider-thumb");
                skin.verticalScrollbarThumb.border = new RectOffset(6, 6, 8, 8);
                skin.verticalScrollbar.fixedWidth = 9;
                skin.verticalScrollbarUpButton.fixedHeight = skin.verticalScrollbarDownButton.fixedHeight = 0;
                skin.settings.cursorColor = Accent;
                skin.settings.selectionColor = new Color(.22f, .48f, .86f, .65f);
            }
            GUI.skin = skin; return new SkinScope(previous);
        }

        private readonly struct SkinScope : IDisposable
        {
            private readonly GUISkin previous;
            internal SkinScope(GUISkin previous) { this.previous = previous; }
            public void Dispose() { GUI.skin = previous; }
        }

        internal static Sprite Sprite(string name)
        {
            if (sprites.TryGetValue(name, out var sprite) && sprite != null) return sprite;
            var texture = Texture(name); if (texture == null) return null;
            int border = Math.Min(14, Math.Min(texture.width, texture.height) / 3);
            sprite = UnityEngine.Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
                Vector2.one * .5f, 100, 0, SpriteMeshType.FullRect, Vector4.one * border);
            sprite.name = "Wenrexa / " + name;
            sprites[name] = sprite; return sprite;
        }

        internal static void Image(Image image, string name)
        { image.sprite = Sprite(name); image.type = UnityEngine.UI.Image.Type.Sliced; image.color = Color.white; }

        internal static void ApplyButton(UnityEngine.UI.Button button, bool primary = false)
        {
            Image(button.GetComponent<Image>(), primary ? "button-primary" : "button");
            button.transition = Selectable.Transition.SpriteSwap;
            button.spriteState = new SpriteState { highlightedSprite = Sprite(primary ? "button-primary-hover" : "button-hover"),
                pressedSprite = Sprite(primary ? "button-primary-active" : "button-active"),
                selectedSprite = Sprite(primary ? "button-primary-hover" : "button-hover"), disabledSprite = Sprite("button-disabled") };
        }
    }
}
