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
    internal static class MenuFriendsAuthoring
    {
        const string Request = "Temp/friends-preview.request";
        [InitializeOnLoadMethod] static void Schedule()
        { if (File.Exists(Request)) EditorApplication.delayCall += Apply; }
        [MenuItem("I'm Human/UI/Install friends preview")]
        static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            Directory.CreateDirectory("AssetReview/MenuBackup");
            File.Copy(B.PrefabPath, "AssetReview/MenuBackup/friends-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".prefab.txt", true);
            var root = PrefabUtility.LoadPrefabContents(B.PrefabPath);
            try { Build(root.GetComponent<ShipMenuCanvasView>()); PrefabUtility.SaveAsPrefabAsset(root, B.PrefabPath); }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            foreach (var view in UnityEngine.Object.FindObjectsByType<ShipMenuCanvasView>(FindObjectsInactive.Include))
            {
                Build(view); EditorSceneManager.MarkSceneDirty(view.gameObject.scene);
                if (view.gameObject.scene.path == "Assets/Scenes/ShipPreview.unity") EditorSceneManager.SaveScene(view.gameObject.scene);
            }
            AssetDatabase.SaveAssets(); File.Delete(Request); Debug.Log("Friends preview installed; Steam is not connected.");
        }
        static void Build(ShipMenuCanvasView view)
        {
            var panel = view.friendsPanel.GetComponent<RectTransform>();
            if (panel.GetComponent<MenuFriendsPreview>() != null) return;
            panel.sizeDelta = new Vector2(420, 530);
            foreach (Transform child in panel) child.gameObject.SetActive(false);
            var heading = B.Label("Friends heading", panel, 20, 18, 340, 36, "Prieteni", 28, true);
            var close = B.Button("Close friends list", panel, 365, 18, 34, 34, "×"); view.closeFriends = close;
            B.Label("Preview source", panel, 20, 58, 380, 25, "LISTĂ DE PROBĂ · STEAM NECONECTAT", 12);
            view.inviteName.transform.SetParent(panel, false);
            var search = view.inviteName.GetComponent<RectTransform>(); search.anchoredPosition = new Vector2(20, -92); search.sizeDelta = new Vector2(380, 42);
            view.inviteName.gameObject.SetActive(true); view.inviteName.text = "";
            if (view.inviteName.placeholder is Text placeholder) placeholder.text = "Caută un prieten…";
            var preview = panel.gameObject.AddComponent<MenuFriendsPreview>(); preview.menu = view; preview.search = view.inviteName;
            string[] names = { "Luna", "PixelPilot", "Mara", "Cosmo", "Alex" };
            string[] states = { "În I'm Human · În meniu", "În I'm Human · În meci", "Online", "Online", "Offline" };
            string[] initials = { "LU", "PP", "MA", "CO", "AX" };
            preview.rows = new MenuFriendsPreview.FriendRow[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                var row = B.Node("Friend - " + names[i], panel, 20, 148 + i * 62, 380, 56);
                row.gameObject.AddComponent<Image>().color = new Color(.06f, .15f, .28f, .9f);
                var tile = B.Node("Steam avatar placeholder", row, 4, 4, 48, 48);
                var avatar = tile.gameObject.AddComponent<RawImage>(); avatar.color = Color.white;
                avatar.texture = Avatar(i);
                var initialsText = B.Label("Avatar initials", tile, 0, 0, 48, 48, initials[i], 17, true); initialsText.alignment = TextAnchor.MiddleCenter;
                B.Label("Nickname", row, 64, 4, 184, 25, names[i], 18, true);
                var state = B.Label("Presence", row, 64, 31, 184, 20, states[i], 12);
                var button = B.Button("Invite friend", row, 250, 10, 124, 36, "Invită");
                preview.rows[i] = new MenuFriendsPreview.FriendRow { id = "mock-" + i, nickname = names[i], presence = states[i], online = i != 4,
                    root = row.gameObject, avatar = avatar, state = state, invite = button, caption = button.GetComponentInChildren<Text>() };
            }
            preview.notice = B.Label("Friends notice", panel, 20, 466, 380, 48, "Avatare de probă. La integrare folosim imaginile Steam.", 13);
            CrewBlueThemeAuthoring.Style(view);
            foreach (var row in preview.rows) row.caption.fontSize = 13;
            EditorUtility.SetDirty(view);
            if (PrefabUtility.IsPartOfPrefabInstance(view)) PrefabUtility.RecordPrefabInstancePropertyModifications(view);
        }
        static Texture2D Avatar(int index)
        {
            const string dir = "Assets/Resources/UI/FriendAvatars";
            Directory.CreateDirectory(dir);
            string path = dir + "/mock-" + index + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path); if (existing != null) return existing;
            var texture = new Texture2D(48, 48, TextureFormat.RGBA32, false) { name = "Mock Steam avatar " + index };
            var color = Color.HSVToRGB((.56f + index * .17f) % 1, .55f, .65f);
            var pixels = new Color[48 * 48];
            for (int y = 0; y < 48; y++) for (int x = 0; x < 48; x++) pixels[y * 48 + x] = color * (.7f + .3f * y / 47f);
            texture.SetPixels(pixels); texture.Apply(); AssetDatabase.CreateAsset(texture, path); return texture;
        }
    }
}
