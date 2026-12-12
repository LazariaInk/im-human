using System;
using System.IO;
using ImHuman.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using B = ImHuman.EditorTools.ShipMenuCanvasBuilder;

namespace ImHuman.EditorTools
{
    // Authoring migration only: all positions below become normal serialized RectTransforms.
    internal static class ShipMenuHomeLayout
    {
        private const string Request = "Temp/redesign-home.request";
        [InitializeOnLoadMethod] private static void Schedule()
        { if (File.Exists(Request)) EditorApplication.delayCall += Apply; }

        [MenuItem("I'm Human/UI/Apply calmer home layout")]
        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            Directory.CreateDirectory("AssetReview/MenuBackup");
            string stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss");
            File.Copy(B.PrefabPath, "AssetReview/MenuBackup/menu-" + stamp + ".prefab.txt", true);
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (!string.IsNullOrEmpty(scene.path)) File.Copy(scene.path, "AssetReview/MenuBackup/scene-" + stamp + ".unity.txt", true);
            var root = PrefabUtility.LoadPrefabContents(B.PrefabPath);
            try { var view = root.GetComponent<ShipMenuCanvasView>(); Configure(view); Polish(view);
                if (Resources.Load<Texture2D>("UI/BlueCartoon/primary") != null) CrewBlueThemeAuthoring.Style(view);
                PrefabUtility.SaveAsPrefabAsset(root, B.PrefabPath); }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            AssetDatabase.ImportAsset(B.PrefabPath, ImportAssetOptions.ForceSynchronousImport);
            foreach (var view in UnityEngine.Object.FindObjectsByType<ShipMenuCanvasView>(FindObjectsInactive.Include))
            {
                // Adopt the redesigned Home even where the scene had old layout overrides.
                // Settings, the camera and the rest of the scene retain their author edits.
                foreach (var rect in view.home.GetComponentsInChildren<RectTransform>(true))
                    if (PrefabUtility.IsPartOfPrefabInstance(rect))
                        PrefabUtility.RevertObjectOverride(rect, InteractionMode.AutomatedAction);
                foreach (var graphic in view.home.GetComponentsInChildren<Graphic>(true))
                    if (PrefabUtility.IsPartOfPrefabInstance(graphic))
                        PrefabUtility.RevertObjectOverride(graphic, InteractionMode.AutomatedAction);
                view.ApplyGuideVisibility();
                PrefabUtility.RecordPrefabInstancePropertyModifications(view);
                EditorSceneManager.MarkSceneDirty(view.gameObject.scene);
            }
            AssetDatabase.SaveAssets();
            if (scene.path == "Assets/Scenes/ShipPreview.unity") EditorSceneManager.SaveScene(scene);
            if (File.Exists(Request)) File.Delete(Request);
            Debug.Log("Calmer main menu installed. Layout remains editable; original menu backed up in AssetReview/MenuBackup.");
        }

        internal static void Configure(ShipMenuCanvasView v)
        {
            if (v.homeLayoutVersion >= 2) return;
            var home = v.home.transform;
            B.Stretch((RectTransform)home); home.localScale = Vector3.one;
            var oldBrand = home.Find("Brand"); if (oldBrand != null) oldBrand.gameObject.SetActive(false);
            var oldNavigation = v.settingsButton.transform.parent;
            Pin((RectTransform)oldNavigation, home, new Vector2(1, 1), new Vector2(1, 1), -32, -32, 270, 44);
            Top(v.settingsButton, oldNavigation, 0, 0, 145, 42); StyleButton(v.settingsButton, 16);
            Top(v.exit, oldNavigation, 160, 0, 110, 42); StyleButton(v.exit, 16);
            Pin(v.play.GetComponent<RectTransform>(), home, new Vector2(.5f, 0), new Vector2(.5f, 0), 0, 48, 300, 68);
            StyleButton(v.play, 22, true);
            Pin(v.character.GetComponent<RectTransform>(), home, new Vector2(.5f, 0), new Vector2(.5f, 0), -270, 58, 180, 48);
            StyleButton(v.character, 18);
            v.friendsButton = B.Button("Friends - open drawer", home, 0, 0, 180, 48, "PRIETENI");
            Pin(v.friendsButton.GetComponent<RectTransform>(), home, new Vector2(.5f, 0), new Vector2(.5f, 0), 270, 58, 180, 48);
            StyleButton(v.friendsButton, 18);
            if (v.status == null) v.status = B.Label("Search status", home, 0, 0, 540, 48, "", 16);
            Pin(v.status.rectTransform, home, new Vector2(.5f, 0), new Vector2(.5f, 0), 0, 134, 540, 48);
            v.status.fontSize = 16; v.status.color = Muted; v.status.alignment = TextAnchor.MiddleCenter;

            var profile = B.Node("Your profile", home, 32, 28, 330, 88);
            var portrait = B.Node("Portrait crop - edit UV Rect", profile, 0, 5, 64, 76);
            Flat(portrait, new Color(.025f, .08f, .1f, .88f)); portrait.gameObject.AddComponent<RectMask2D>();
            var photo = B.Node("Portrait", portrait, 0, 0, 64, 76); v.profilePortrait = photo.gameObject.AddComponent<RawImage>();
            v.profilePortrait.uvRect = new Rect(.49f, .27f, .26f, .52f); v.profilePortrait.raycastTarget = false;
            v.profileName = B.Label("Nickname", profile, 82, 13, 245, 34, "Echipaj", 26, true);
            var role = B.Label("Profile caption", profile, 84, 49, 235, 24, "I'M HUMAN  /  CREW PROFILE", 12); role.color = Muted;
            Line(profile, 84, 79, 62);

            var tips = v.help.GetComponent<RectTransform>();
            Pin(tips, home, new Vector2(1, 0), new Vector2(1, 0), -32, 165, 302, 198);
            tips.gameObject.name = "Tips - always visible"; Flat(tips, Surface);
            var heading = tips.Find("Heading")?.GetComponent<Text>();
            if (heading != null) { Top(heading, tips, 22, 14, 205, 24); heading.text = "GHID DE BORD"; heading.fontSize = 13; heading.color = Muted; }
            v.tipTitle = B.Label("Tip title", tips, 22, 42, 258, 47, "Cine se ascunde în cască?", 21, true);
            Top(v.helpCopy, tips, 22, 91, 258, 66); v.helpCopy.fontSize = 16;
            v.helpCopy.text = "Aceeași întrebare ajunge la trei adversari. Citește fiecare răspuns și alege OM sau AI.";
            v.tipIndex = B.Label("Tip index", tips, 22, 164, 155, 22, "01 / 05", 12); v.tipIndex.color = Muted;
            v.previousTip = B.Button("Previous tip", tips, 211, 161, 32, 28, "‹");
            v.nextTip = B.Button("Next tip", tips, 248, 161, 32, 28, "›");
            StyleButton(v.previousTip, 18); StyleButton(v.nextTip, 18); Line(tips, 22, 1, 258);
            v.ApplyGuideVisibility();

            var dock = v.partyCount.transform.parent.GetComponent<RectTransform>();
            Top(dock, home, 32, 158, 330, 370); dock.name = "Party - visible with teammates"; Flat(dock, Surface); v.partyDock = dock.gameObject;
            var dockHeading = dock.Find("Heading")?.GetComponent<Text>();
            if (dockHeading != null) { Top(dockHeading, dock, 22, 18, 286, 32); dockHeading.text = "ECHIPAJUL TĂU"; dockHeading.fontSize = 23; }
            Top(v.partyCount, dock, 22, 51, 286, 22); v.partyCount.fontSize = 13; v.partyCount.color = Muted;
            var oldLeader = dock.Find("Leader"); if (oldLeader != null) oldLeader.gameObject.SetActive(false);
            v.partyRoster = B.Label("Connected teammates", dock, 22, 80, 286, 54, "", 19, true);
            var chatHeading = dock.Find("Chat heading")?.GetComponent<Text>();
            if (chatHeading != null) { Top(chatHeading, dock, 22, 145, 286, 24); chatHeading.fontSize = 13; chatHeading.color = Muted; }
            Top(v.partyHistory, dock, 22, 179, 286, 104); v.partyHistory.fontSize = 15;
            Top(v.chatDraft, dock, 22, 304, 188, 42); Top(v.send, dock, 216, 304, 92, 42); StyleButton(v.send, 17);
            Line(dock, 22, 1, 286);

            var friends = B.Node("Friends drawer - local preview", home, 32, 140, 354, 414); Flat(friends, Surface); v.friendsPanel = friends.gameObject;
            B.Label("Heading", friends, 22, 20, 245, 38, "Prieteni", 28, true);
            var disclaimer = B.Label("Preview disclaimer", friends, 22, 60, 310, 25, "INVITAȚII DE PROBĂ · SIMULATE", 12); disclaimer.color = Muted;
            v.closeFriends = B.Button("Close friends", friends, 298, 20, 34, 34, "×"); StyleButton(v.closeFriends, 20);
            Top(v.inviteName, friends, 22, 102, 205, 42); Top(v.invite, friends, 235, 102, 97, 42); StyleButton(v.invite, 17);
            for (int i = 0; i < v.memberNames.Length; i++)
            {
                var member = v.memberNames[i].transform.parent.GetComponent<RectTransform>();
                Top(member, friends, 22, 163 + i * 97, 310, 86); Flat(member, new Color(.045f, .10f, .12f, .9f));
                Top(v.memberNames[i], member, 12, 8, 286, 26); v.memberNames[i].fontSize = 18;
                Top(v.memberStates[i], member, 12, 36, 286, 18); v.memberStates[i].fontSize = 12; v.memberStates[i].color = Muted;
                Top(v.memberActions[i], member, 8, 55, 294, 27); StyleButton(v.memberActions[i], 14);
                member.gameObject.SetActive(false);
            }
            v.friendsEmpty = B.Label("Empty friends list", friends, 22, 171, 310, 135,
                "Mai distractiv cu prietenii.\n\nScrie un nickname și trimite o invitație de probă.", 18);
            Top(v.partyNotice, friends, 22, 365, 310, 30); v.partyNotice.fontSize = 13; v.partyNotice.color = Muted;
            v.partyNotice.text = ""; Line(friends, 22, 1, 310);
            friends.gameObject.SetActive(false); dock.gameObject.SetActive(false);

            v.versionCaption = B.Label("Build version", home, 0, 0, 210, 24, "PLAYTEST", 12); v.versionCaption.color = Muted;
            Pin(v.versionCaption.rectTransform, home, Vector2.zero, Vector2.zero, 32, 14, 210, 24);
            Pin(v.offline.GetComponent<RectTransform>(), home, Vector2.zero, Vector2.zero, 225, 12, 138, 28);
            StyleButton(v.offline, 12); v.offline.GetComponent<Image>().color = new Color(.5f, .7f, .75f, .35f);
            v.offline.GetComponentInChildren<Text>().text = "TEST OFFLINE";
            v.connectionCaption = B.Label("Client status", home, 0, 0, 270, 24, "●  CLIENT PREGĂTIT", 12);
            v.connectionCaption.color = Muted; v.connectionCaption.alignment = TextAnchor.MiddleRight;
            Pin(v.connectionCaption.rectTransform, home, new Vector2(1, 0), new Vector2(1, 0), -32, 14, 270, 24);
            v.homeLayoutVersion = 2;
            Polish(v);
            EditorUtility.SetDirty(v);
        }

        private static readonly Color Muted = new(.48f, .65f, .68f, 1);
        private static readonly Color Surface = new(.02f, .055f, .075f, .94f);
        private static void Polish(ShipMenuCanvasView v)
        {
            StyleButton(v.settingsButton, 18); StyleButton(v.exit, 18);
            v.profilePortrait.uvRect = new Rect(.37f, .27f, .26f, .52f);
            var tips = v.help.GetComponent<RectTransform>(); tips.sizeDelta = new Vector2(302, 238);
            Top(v.tipTitle, tips, 22, 42, 258, 54); v.tipTitle.fontSize = 24;
            Top(v.helpCopy, tips, 22, 100, 258, 92); v.helpCopy.fontSize = 20;
            Top(v.tipIndex, tips, 22, 212, 155, 22);
            Top(v.previousTip, tips, 211, 205, 32, 28); Top(v.nextTip, tips, 248, 205, 32, 28);
        }
        private static void Top(Component component, Transform parent, float x, float y, float w, float h) =>
            Pin(component.GetComponent<RectTransform>(), parent, new Vector2(0, 1), new Vector2(0, 1), x, -y, w, h);
        private static void Pin(RectTransform r, Transform parent, Vector2 anchor, Vector2 pivot, float x, float y, float w, float h)
        {
            r.SetParent(parent, false); r.localScale = Vector3.one; r.localRotation = Quaternion.identity;
            r.anchorMin = r.anchorMax = anchor; r.pivot = pivot; r.anchoredPosition = new Vector2(x, y); r.sizeDelta = new Vector2(w, h);
        }
        private static void Flat(RectTransform rect, Color color)
        {
            var image = rect.GetComponent<Image>() ?? rect.gameObject.AddComponent<Image>();
            image.sprite = null; image.type = UnityEngine.UI.Image.Type.Simple; image.color = color;
        }
        private static void Line(Transform parent, float x, float y, float width)
        { var line = B.Node("Accent line", parent, x, y, width, 1); Flat(line, new Color(.28f, .66f, .72f, .55f)); }
        private static void StyleButton(Button button, int size, bool primary = false)
        {
            button.GetComponent<Image>().color = primary ? new Color(.8f, 1, 1, 1) : new Color(.65f, .76f, .8f, .85f);
            var label = button.GetComponentInChildren<Text>(true); if (label != null) { label.fontSize = size; label.color = new Color(.85f, .94f, .95f); }
        }
    }
}
