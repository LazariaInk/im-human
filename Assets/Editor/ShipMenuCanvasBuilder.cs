using System.IO;
using ImHuman.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

namespace ImHuman.EditorTools
{
    // One-time authoring tool. Runtime never rebuilds or rearranges the prefab.
    public static class ShipMenuCanvasBuilder
    {
        public const string PrefabPath = "Assets/Resources/UI/MainMenuCanvas.prefab";
        private const string Request = "Temp/create-menu-canvas.request";
        [InitializeOnLoadMethod] private static void Schedule()
        {
            if (File.Exists(Request)) EditorApplication.delayCall += Requested;
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                foreach (var view in Object.FindObjectsByType<ShipMenuCanvasView>(FindObjectsInactive.Include))
                    view.ApplyGuideVisibility();
            };
        }
        private static void Requested()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogWarning("Stop Play Mode to install editable menu."); return; }
            Install(); File.Delete(Request);
        }
        [MenuItem("I'm Human/UI/Select editable menu")]
        public static void SelectMenu()
        {
            var view = Object.FindAnyObjectByType<ShipMenuCanvasView>(FindObjectsInactive.Include);
            Selection.activeGameObject = view != null ? view.gameObject : AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            EditorGUIUtility.PingObject(Selection.activeObject);
        }
        [MenuItem("I'm Human/UI/Install editable menu in ShipPreview")]
        public static void Install()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null) prefab = Build(); // Never overwrite the user's layout.
            Upgrade();
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/ShipPreview.unity");
            if (Object.FindAnyObjectByType<ShipMenuCanvasView>(FindObjectsInactive.Include) == null)
                PrefabUtility.InstantiatePrefab(prefab, scene);
            EditorSceneManager.SaveScene(scene); SelectMenu();
            Debug.Log("Editable menu installed. Edit MainMenuCanvas RectTransforms outside Play Mode; Ctrl+S saves the scene.");
        }

        private static void Upgrade()
        {
            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                var v = root.GetComponent<ShipMenuCanvasView>(); v.background.enabled = false;
                if (v.searchProgress == null)
                {
                    v.searchProgress = Image(Node("Searching pulse", v.play.transform, 20, 60, 280, 4), "progress-fill");
                    v.searchProgress.type = UnityEngine.UI.Image.Type.Filled; v.searchProgress.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
                    v.searchProgress.gameObject.SetActive(false);
                }
                var template = v.language.template;
                if (template.Find("Opaque list background") == null)
                {
                    var r = Node("Opaque list background", template, 0, 0, 0, 0); Stretch(r); r.SetAsFirstSibling();
                    r.gameObject.AddComponent<Image>().color = new Color(.015f, .055f, .06f, .98f);
                }
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        [MenuItem("I'm Human/UI/Edit main menu layout")]
        public static void EditHome() => Edit(false);
        [MenuItem("I'm Human/UI/Edit settings layout")]
        public static void EditSettings() => Edit(true);
        private static void Edit(bool settings)
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("Stop Play Mode before editing the saved layout."); return; }
            var view = Object.FindAnyObjectByType<ShipMenuCanvasView>(FindObjectsInactive.Include);
            if (view == null) { SelectMenu(); return; }
            Undo.RecordObject(view.canvas, "Preview UI layout"); view.canvas.enabled = true;
            Undo.RecordObject(view.settings, "Preview settings"); view.settings.SetActive(settings);
            view.matchFound.SetActive(false); view.background.enabled = false;
            Selection.activeGameObject = settings ? view.settings.transform.GetChild(0).gameObject : view.home.gameObject;
            var sceneView = EditorWindow.GetWindow<SceneView>(); sceneView.in2DMode = true; sceneView.FrameSelected();
        }

        private static GameObject Build()
        {
            var root = new GameObject("MainMenuCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(ShipMenuCanvasView));
            var v = root.GetComponent<ShipMenuCanvasView>();
            v.canvas = root.GetComponent<Canvas>(); v.canvas.renderMode = RenderMode.ScreenSpaceOverlay; v.canvas.sortingOrder = 100;
            var scaler = root.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1440, 900); scaler.matchWidthOrHeight = .5f;
            v.background = Node("Camera feed", root.transform, 0, 0, 1440, 900).gameObject.AddComponent<RawImage>();
            Stretch(v.background.rectTransform); v.background.raycastTarget = false;
            v.background.enabled = false;
            var home = Node("Home - arrange these panels", root.transform, 0, 0, 1440, 900); Stretch(home);
            v.home = home.gameObject.AddComponent<CanvasGroup>();
            var brand = Node("Brand", home, 32, 28, 500, 100);
            Label("Title", brand, 0, 0, 500, 65, "I'M HUMAN", 46, true);
            v.welcome = Label("Welcome", brand, 0, 63, 500, 28, "BUN VENIT LA BORD", 17, true);
            var party = Panel("Crew and party chat", home, 32, 150, 345, 610);
            Label("Heading", party, 25, 25, 295, 36, "ECHIPAJUL TĂU", 26, true);
            v.partyCount = Label("Occupancy", party, 25, 65, 295, 28, "1 / 3 · party de probă", 15);
            Label("Leader", party, 25, 98, 295, 28, "● LIDER · TU", 18, true);
            v.memberNames = new Text[2]; v.memberStates = new Text[2]; v.memberActions = new Button[2];
            for (int i = 0; i < 2; i++)
            {
                float y = 132 + i * 100;
                var member = Panel("Member " + (i + 1), party, 24, y, 297, 96, "surface");
                v.memberNames[i] = Label("Nickname", member, 12, 7, 270, 24, "Loc liber", 17);
                v.memberStates[i] = Label("State", member, 12, 31, 270, 18, "Invită un prieten", 12);
                v.memberActions[i] = Button("Accept or remove", member, 8, 52, 280, 34, "Acceptă de probă");
            }
            v.inviteName = Input("Friend nickname", party, 25, 337, 190, 36, "Nickname prieten", 32);
            v.invite = Button("Invite", party, 220, 337, 100, 36, "Invită");
            v.partyNotice = Label("Invite hint", party, 25, 375, 295, 34, "Invitații simulate pentru moment", 13);
            Label("Chat heading", party, 25, 412, 290, 25, "CHAT DE ECHIPĂ", 17, true);
            v.partyHistory = Label("Chat history", party, 25, 442, 295, 92, "Sistem: bine ai venit în Party.", 15);
            v.chatDraft = Input("Chat message", party, 25, 546, 190, 38, "Scrie echipajului…", 200);
            v.send = Button("Send message", party, 220, 546, 100, 38, "Trimite");
            var nav = Node("Navigation", home, -32, 30, 250, 220); Anchor(nav, new Vector2(1, 1), new Vector2(1, 1));
            v.settingsButton = Button("Settings", nav, 0, 0, 250, 46, "SETĂRI");
            v.character = Button("Character", nav, 0, 56, 250, 46, "PERSONAJ");
            v.exit = Button("Exit", nav, 0, 112, 250, 46, "IEȘIRE");
            v.helpButton = Button("Help", nav, 0, 174, 250, 40, "CUM SE JOACĂ");
            var help = Panel("How to play", nav, 0, 228, 250, 244); v.help = help.gameObject;
            Label("Heading", help, 22, 20, 205, 32, "GHID DE BORD", 22, true);
            v.helpCopy = Label("Guide", help, 22, 58, 205, 168,
                "Pune o întrebare celor trei adversari.\n\nCitește răspunsurile, alege OM sau AI pentru fiecare și confirmă.\n\nTrei runde. Fiecare alegere corectă: +1. Greșită: −1.", 16);
            v.ApplyGuideVisibility();
            v.play = Button("Play - move or resize me", home, 0, 40, 320, 70, "JOACĂ", true);
            Anchor(v.play.GetComponent<RectTransform>(), new Vector2(.5f, 0), new Vector2(.5f, 0));
            v.playCaption = v.play.GetComponentInChildren<Text>();
            v.searchProgress = Image(Node("Searching pulse", v.play.transform, 20, 60, 280, 4), "progress-fill");
            v.searchProgress.type = UnityEngine.UI.Image.Type.Filled; v.searchProgress.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
            v.searchProgress.gameObject.SetActive(false);
            v.status = Label("Search status", home, 0, 125, 500, 70, "", 18);
            Anchor(v.status.rectTransform, new Vector2(.5f, 0), new Vector2(.5f, 0)); v.status.alignment = TextAnchor.MiddleCenter;
            v.offline = Button("Offline demo", home, 32, 30, 170, 38, "Demo offline");
            Anchor(v.offline.GetComponent<RectTransform>(), new Vector2(0, 0), new Vector2(0, 0));

            var modal = Node("Settings overlay", root.transform, 0, 0, 1440, 900); Stretch(modal);
            var shade = modal.gameObject.AddComponent<Image>(); shade.color = new Color(0, .02f, .03f, .65f);
            v.settings = modal.gameObject;
            var settings = Panel("Settings panel - edit size here", modal, 0, 0, 630, 610); Center(settings);
            Label("Caption", settings, 32, 25, 560, 24, "PREFERINȚELE TALE", 16, true);
            Label("Title", settings, 32, 55, 560, 54, "Setări", 40, true);
            v.audioTab = Button("Audio tab", settings, 32, 126, 178, 42, "Audio");
            v.profileTab = Button("Game tab", settings, 226, 126, 178, 42, "Joc");
            v.connectionTab = Button("Connection tab", settings, 420, 126, 178, 42, "Conexiune");
            var audio = Node("Audio page", settings, 32, 188, 566, 320); v.audioPage = audio.gameObject;
            Label("Heading", audio, 0, 0, 566, 30, "MIXAJ · modificările se aud imediat", 18, true);
            v.music = Slider("Music", audio, 58, "Muzică", out v.musicValue);
            v.ambient = Slider("Ambient", audio, 142, "Ambient", out v.ambientValue);
            v.effects = Slider("Effects", audio, 226, "Efecte", out v.effectsValue);
            var profile = Node("Profile page", settings, 32, 188, 566, 320); v.profilePage = profile.gameObject;
            Label("Name label", profile, 0, 0, 560, 32, "Numele jucătorului", 19);
            v.nickname = Input("Player nickname", profile, 0, 40, 566, 48, "Nume în lobby și la reveal", 32);
            Label("Language label", profile, 0, 116, 560, 32, "Limba întrebărilor și răspunsurilor", 19);
            v.language = Dropdown(profile, 0, 156, 566, 48);
            var connection = Node("Connection page", settings, 32, 188, 566, 320); v.connectionPage = connection.gameObject;
            Label("Region", connection, 0, 0, 566, 28, "Regiune · Auto", 18, true);
            Label("Address label", connection, 0, 40, 566, 27, "Adresă WebSocket", 18);
            v.serverAddress = Input("Server address", connection, 0, 72, 566, 46, "ws://server/ws", 200);
            Label("Access label", connection, 0, 145, 566, 30, "Acces playtest (Nickname:cod)", 18);
            v.credential = Input("Playtest credential", connection, 0, 183, 566, 46, "Doar pentru playtest", 32);
            v.credential.contentType = InputField.ContentType.Password;
            Label("Access hint", connection, 0, 240, 566, 50, "Codul rămâne în memorie până închizi jocul.", 15);
            v.save = Button("Save and return", settings, 32, 530, 566, 52, "Salvează și revino", true);
            modal.gameObject.SetActive(false);

            var found = Panel("Match found", root.transform, 0, 0, 560, 340); Center(found); v.matchFound = found.gameObject;
            Label("Title", found, 32, 28, 495, 54, "ECHIPAJ GĂSIT", 34, true);
            v.roomCaption = Label("Room details", found, 32, 100, 495, 100, "Camera disponibilă", 20);
            v.accept = Button("Accept", found, 32, 220, 235, 64, "Acceptă", true);
            v.decline = Button("Decline", found, 285, 220, 235, 64, "Refuză"); found.gameObject.SetActive(false);
            ShipMenuHomeLayout.Configure(v);
            ShipMenuInputLayout.StyleAll(v);
            if (Resources.Load<Texture2D>("UI/BlueCartoon/primary") != null) CrewBlueThemeAuthoring.Style(v);
            Directory.CreateDirectory("Assets/Resources/UI");
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath); Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets(); return prefab;
        }

        internal static RectTransform Node(string name, Transform parent, float x, float y, float w, float h)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>(); rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0, 1); rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -y); rect.sizeDelta = new Vector2(w, h); return rect;
        }
        private static void Anchor(RectTransform r, Vector2 anchor, Vector2 pivot)
        {
            var old = r.anchoredPosition; r.anchorMin = r.anchorMax = anchor; r.pivot = pivot;
            r.anchoredPosition = new Vector2(old.x, anchor.y == 0 ? -old.y : old.y);
        }
        internal static void Stretch(RectTransform r) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; }
        private static void Center(RectTransform r) { r.anchorMin = r.anchorMax = r.pivot = Vector2.one * .5f; r.anchoredPosition = Vector2.zero; }
        internal static Sprite Art(string name)
        {
            string dir = "Assets/UI/Sprites"; Directory.CreateDirectory(dir);
            string path = dir + "/" + name + ".asset";
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path); if (sprite != null) return sprite;
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/UI/Wenrexa/" + name + ".png");
            sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), Vector2.one * .5f, 100, 0, SpriteMeshType.FullRect, Vector4.one * 14);
            AssetDatabase.CreateAsset(sprite, path); return sprite;
        }
        internal static Image Image(RectTransform rect, string art)
        { var image = rect.gameObject.AddComponent<Image>(); image.sprite = Art(art); image.type = UnityEngine.UI.Image.Type.Sliced; return image; }
        internal static RectTransform Panel(string name, Transform parent, float x, float y, float w, float h, string art = "panel")
        { var r = Node(name, parent, x, y, w, h); Image(r, art); return r; }
        internal static Text Label(string name, Transform parent, float x, float y, float w, float h, string value, int size, bool heading = false)
        {
            var text = Node(name, parent, x, y, w, h).gameObject.AddComponent<Text>();
            text.font = heading ? AssetDatabase.LoadAssetAtPath<Font>("Assets/Resources/Fonts/Rajdhani-Bold.ttf") : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (text.font == null) text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.text = value; text.fontSize = size; text.color = heading ? new Color(.4f, .94f, .82f) : new Color(.89f, .96f, .95f);
            text.raycastTarget = false; text.supportRichText = false; return text;
        }
        internal static Button Button(string name, Transform parent, float x, float y, float w, float h, string caption, bool primary = false)
        {
            var r = Node(name, parent, x, y, w, h); var image = Image(r, primary ? "button-primary-active" : "button");
            var b = r.gameObject.AddComponent<Button>(); b.targetGraphic = image; b.transition = Selectable.Transition.SpriteSwap;
            b.spriteState = new SpriteState { highlightedSprite = Art(primary ? "button-primary-hover" : "button-hover"),
                pressedSprite = Art(primary ? "button-primary-active" : "button-active"), disabledSprite = Art("button-disabled") };
            var label = Label("Label", r, 12, 2, w - 24, h - 4, caption, primary ? 24 : 19, true);
            Stretch(label.rectTransform); label.rectTransform.offsetMin = new Vector2(10, 2); label.rectTransform.offsetMax = new Vector2(-10, -2);
            label.alignment = TextAnchor.MiddleCenter; return b;
        }
        private static InputField Input(string name, Transform parent, float x, float y, float w, float h, string hint, int limit)
        {
            var r = Node(name, parent, x, y, w, h); var image = Image(r, "input");
            var input = r.gameObject.AddComponent<InputField>(); input.targetGraphic = image; input.characterLimit = limit;
            input.textComponent = Label("Text", r, 12, 6, w - 24, h - 12, "", 18); input.textComponent.alignment = TextAnchor.MiddleLeft;
            var placeholder = Label("Placeholder", r, 12, 6, w - 24, h - 12, hint, 16); placeholder.color = new Color(.5f, .65f, .65f);
            placeholder.alignment = TextAnchor.MiddleLeft; input.placeholder = placeholder;
            foreach (var t in new[] { input.textComponent, placeholder }) { Stretch(t.rectTransform); t.rectTransform.offsetMin = new Vector2(12, 6); t.rectTransform.offsetMax = new Vector2(-12, -6); }
            return input;
        }
        private static Slider Slider(string name, Transform parent, float y, string title, out Text value)
        {
            var row = Node(name, parent, 0, y, 566, 74); Label("Title", row, 0, 0, 440, 26, title, 19);
            value = Label("Value", row, 470, 0, 96, 26, "100%", 18); value.alignment = TextAnchor.MiddleRight;
            var track = Node("Slider", row, 0, 38, 566, 24); Image(track, "progress-track");
            var slider = track.gameObject.AddComponent<Slider>();
            var fillArea = Node("Fill area", track, 10, 5, 546, 14); Stretch(fillArea); fillArea.offsetMin = new Vector2(10, 5); fillArea.offsetMax = new Vector2(-10, -5);
            var fill = Node("Fill", fillArea, 0, 0, 0, 0); Stretch(fill); Image(fill, "progress-fill"); slider.fillRect = fill;
            var handleArea = Node("Handle area", track, 0, 0, 566, 24); Stretch(handleArea);
            var handle = Node("Handle", handleArea, 0, 0, 20, 32); handle.anchorMin = handle.anchorMax = handle.pivot = Vector2.one * .5f;
            slider.handleRect = handle; slider.targetGraphic = Image(handle, "slider-thumb"); slider.value = .5f; return slider;
        }
        private static Dropdown Dropdown(Transform parent, float x, float y, float w, float h)
        {
            var r = Node("Language dropdown", parent, x, y, w, h); var image = Image(r, "button");
            var d = r.gameObject.AddComponent<Dropdown>(); d.targetGraphic = image;
            d.captionText = Label("Selection", r, 16, 8, w - 32, h - 16, "Text original  ▾", 19);
            var template = Panel("Template", r, 0, h, w, 220, "surface");
            var scroll = template.gameObject.AddComponent<ScrollRect>(); scroll.horizontal = false;
            var viewport = Node("Viewport", template, 8, 8, w - 16, 204); viewport.gameObject.AddComponent<RectMask2D>(); scroll.viewport = viewport;
            var content = Node("Content", viewport, 0, 0, w - 16, 40); scroll.content = content;
            var item = Node("Item", content, 0, 0, w - 16, 40); Image(item, "button");
            var toggle = item.gameObject.AddComponent<Toggle>(); toggle.targetGraphic = item.GetComponent<Image>();
            var check = Node("Selected", item, 8, 8, 20, 20); toggle.graphic = Image(check, "toggle-on");
            d.itemText = Label("Label", item, 40, 4, w - 70, 32, "Language", 18);
            d.template = template; d.options.Clear();
            foreach (var option in new[] { "Text original", "Română", "English", "Deutsch", "Русский" }) d.options.Add(new Dropdown.OptionData(option));
            template.gameObject.SetActive(false); d.RefreshShownValue(); return d;
        }
    }
}
