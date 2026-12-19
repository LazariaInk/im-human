using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ImHuman.Presentation.Faces
{
    /// <summary>
    /// Development preview for the face kit (scene Assets/Scenes/Dev/CuteFaceKitPreview.unity).
    /// Builds a male and a female sample, bare or inside the opened game helmet, and lets you combine
    /// options and play emotions. It never touches the profile, the network or the match scenes.
    /// </summary>
    public sealed class CuteFaceKitPreview : MonoBehaviour
    {
        public sealed class Subject
        {
            public GameObject root;
            public CuteFaceKit kit;
            public CuteFaceEmotePlayer player;
            public SpaceBuddyHelmet helmet;
            public AvatarAppearance appearance;
            public CuteFaceLook look;
        }

        public Camera viewCamera;
        public bool inHelmet = true;
        public readonly List<Subject> subjects = new();
        private int selected;
        private int cameraPreset;
        private bool holdEmotion, effects = true, panel = true;
        private Vector2 scroll;
        private CuteFaceCatalog catalog;
        private static readonly string[] CameraNames = { "Prim-plan", "Unghi de joc", "Lateral 35°", "De sus" };

        private void Start()
        {
            catalog = CuteFaceCatalog.Load();
            if (viewCamera == null) viewCamera = Camera.main;
            Build(inHelmet);
        }

        public static AvatarAppearance SampleAppearance(bool female) => new AvatarAppearance
        {
            head = female ? 1 : 0, miniHair = female ? 1 : 3, miniSkin = female ? 0 : 2, miniHairColor = female ? 3 : 1,
        };

        /// <summary>Builds both samples. Also used by the editor capture tool, in Edit Mode.</summary>
        public void Build(bool helmet)
        {
            catalog ??= CuteFaceCatalog.Load();
            inHelmet = helmet;
            foreach (var s in subjects) if (s.root != null) DestroySafe(s.root);
            subjects.Clear();
            for (int i = 0; i < 2; i++)
            {
                bool female = i == 1;
                var look = catalog.FindPreset(female ? "sample_female" : "sample_male").Copy();
                var subject = new Subject { look = look, appearance = SampleAppearance(female) };
                Spawn(subject, new Vector3(female ? .55f : -.55f, 0, 0));
                subjects.Add(subject);
            }
            selected = Mathf.Clamp(selected, 0, subjects.Count - 1);
        }

        public void Rebuild(Subject subject)
        {
            Vector3 position = subject.root.transform.position;
            DestroySafe(subject.root);
            Spawn(subject, position);
        }

        private void Spawn(Subject subject, Vector3 position)
        {
            GameObject mini;
            if (inHelmet)
            {
                subject.root = new GameObject(subject.look.id + " (in helmet)");
                subject.root.transform.position = position;
                subject.root.transform.rotation = Quaternion.Euler(0, 180, 0);   // faces the camera at -Z
                var seat = subject.root.AddComponent<SpaceBuddySeatPreview>();
                seat.Apply();
                subject.helmet = seat.Helmet;
                if (subject.helmet == null || !subject.helmet.ApplyAppearance(subject.appearance)) return;
                subject.helmet.SetOpen(1, true);
                mini = subject.root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Cute Mini portrait")?.gameObject;
            }
            else
            {
                subject.root = new GameObject(subject.look.id + " (bare head)");
                subject.root.transform.position = position + Vector3.up * 1.2f;
                var holder = new GameObject("Holder").transform;
                holder.SetParent(subject.root.transform, false);
                holder.localScale = Vector3.one * .034f;
                mini = CuteMiniPortrait.Create(holder, subject.appearance, default, false);
                if (mini != null)
                {
                    // The portrait carries the helmet calibration; undo its tilt so the head faces the camera.
                    mini.transform.localRotation = Quaternion.Euler(0, 180, 0);
                    mini.transform.localPosition = Vector3.zero;
                }
            }
            if (mini == null) return;
            // Portraits already carry the kit (with the look derived from the appearance); show the edited look.
            subject.kit = mini.GetComponentInChildren<CuteFaceKit>(true) ?? CuteFaceKit.ReplaceMiniFace(mini, subject.look);
            subject.kit?.ApplyLook(subject.look);
            subject.player = subject.kit != null ? subject.kit.GetComponent<CuteFaceEmotePlayer>() : null;
            subject.player?.Set("neutral");
        }

        private static void DestroySafe(Object target)
        {
            if (Application.isPlaying) Destroy(target); else DestroyImmediate(target);
        }

        /// <summary>Puts the camera on a preset view of one subject (0 close, 1 game distance, 2 side, 3 above).</summary>
        public void Frame(Subject subject, int preset, Camera target = null)
        {
            target ??= viewCamera;
            if (subject?.kit == null || target == null) return;
            Vector3 center = subject.kit.FaceCenter, forward = subject.kit.FaceForward, up = subject.kit.FaceUp;
            Vector3 position = preset switch
            {
                1 or 4 => center + forward * 3.1f + Vector3.up * .55f,     // ShipPreviewController.FrameCrewRow distance
                2 => center + Quaternion.AngleAxis(35, Vector3.up) * forward * .75f,
                3 => center + forward * .7f + up * .45f,
                _ => center + forward * .62f,
            };
            target.fieldOfView = preset switch { 1 => 40, 4 => 8, _ => 35 };   // 4 = game angle, zoomed in
            target.transform.position = position;
            target.transform.LookAt(center, Vector3.up);
        }

        private void Update()
        {
            var keys = Keyboard.current;
            if (keys == null) return;
            if (keys.hKey.wasPressedThisFrame) panel = !panel;
            if (keys.tabKey.wasPressedThisFrame) selected = (selected + 1) % Mathf.Max(1, subjects.Count);
            if (subjects.Count > 0) Frame(subjects[selected], cameraPreset);
        }

        private string Cycle(string label, string value, IEnumerable<string> options)
        {
            var list = options.ToList();
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, GUILayout.Width(118));
            int index = Mathf.Max(0, list.IndexOf(value));
            if (GUILayout.Button("<", GUILayout.Width(26))) index = (index + list.Count - 1) % list.Count;
            GUILayout.Label(list[index], GUILayout.Width(96));
            if (GUILayout.Button(">", GUILayout.Width(26))) index = (index + 1) % list.Count;
            GUILayout.EndHorizontal();
            return list[index];
        }

        private void OnGUI()
        {
            if (!panel || subjects.Count == 0 || catalog == null) return;
            var s = subjects[selected];
            GUILayout.BeginArea(new Rect(10, 10, 320, Screen.height - 20), GUI.skin.box);
            scroll = GUILayout.BeginScrollView(scroll);
            GUILayout.Label("<b>KIT FACIAL CUTE MINI</b>  (H ascunde, Tab schimbă)");
            GUILayout.BeginHorizontal();
            for (int i = 0; i < subjects.Count; i++)
                if (GUILayout.Toggle(selected == i, i == 0 ? "Mostră masculină" : "Mostră feminină", GUI.skin.button)) selected = i;
            GUILayout.EndHorizontal();
            bool helmet = GUILayout.Toggle(inHelmet, "În casca jocului (viziera ridicată)");
            if (helmet != inHelmet) Build(helmet);
            GUILayout.BeginHorizontal();
            for (int i = 0; i < CameraNames.Length; i++)
                if (GUILayout.Toggle(cameraPreset == i, CameraNames[i], GUI.skin.button)) cameraPreset = i;
            GUILayout.EndHorizontal();

            GUILayout.Space(6);
            GUILayout.Label("<b>Aspect permanent</b>");
            var look = s.look;
            bool female = s.appearance.head == 1;
            look.eyeShape = Cycle("Ochi", look.eyeShape, catalog.eyeShapes.Select(e => e.id));
            look.iris = Cycle("Culoare iris", look.iris, catalog.irisColors.Select(e => e.id));
            look.lashes = Cycle("Gene", look.lashes, catalog.lashes);
            look.brows = Cycle("Sprâncene", look.brows, catalog.BrowStylesFor(female));
            look.browColor = Cycle("Culoare sprâncene", look.browColor, catalog.browColors.Select(e => e.id));
            if (female)
            {
                look.lips = Cycle("Buze", look.lips, catalog.LipSizesFor(true));
                look.lipColor = Cycle("Culoare buze", look.lipColor, catalog.lipColors.Select(e => e.id));
            }
            catalog.Enforce(look, female);
            look.mouthSize = Cycle("Gura", look.mouthSize, catalog.mouthSizes.Select(e => e.id));
            if (s.kit != null && GUI.changed) { s.kit.ApplyLook(look); s.player.Set(s.player.Current, effects); }
            GUILayout.BeginHorizontal();
            GUILayout.Label("Piele / păr", GUILayout.Width(118));
            if (GUILayout.Button("Piele " + s.appearance.miniSkin)) { s.appearance.miniSkin = (s.appearance.miniSkin + 1) % 5; Rebuild(s); }
            if (GUILayout.Button("Păr " + s.appearance.miniHairColor)) { s.appearance.miniHairColor = (s.appearance.miniHairColor + 1) % 8; Rebuild(s); }
            GUILayout.EndHorizontal();

            GUILayout.Space(6);
            GUILayout.Label("<b>Emoție temporară</b>");
            holdEmotion = GUILayout.Toggle(holdEmotion, "Ține emoția (altfel revine la neutru)");
            effects = GUILayout.Toggle(effects, "Efecte anime");
            for (int i = 0; i < catalog.emotions.Length; i += 2)
            {
                GUILayout.BeginHorizontal();
                for (int k = i; k < Mathf.Min(i + 2, catalog.emotions.Length); k++)
                    if (GUILayout.Button(catalog.emotions[k].id) && s.player != null) s.player.Play(catalog.emotions[k].id, holdEmotion ? -1 : CuteFaceEmotePlayer.DefaultHold, effects);
                GUILayout.EndHorizontal();
            }
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }
    }
}
