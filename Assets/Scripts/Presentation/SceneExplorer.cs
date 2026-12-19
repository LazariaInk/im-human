#if UNITY_EDITOR
using System.Linq;
using ImHuman.Online;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace ImHuman.Presentation
{
    // Editor-only free camera for inspecting match scenes. It switches off the game's own
    // camera, menu and networking in Play Mode, so nothing is saved and no server is needed.
    internal sealed class SceneExplorer : MonoBehaviour
    {
        private const string Requested = "ImHuman.SceneExplorer";
        private const float PanelWidth = 250;
        private static readonly string[] SceneNames = ShipSceneCatalog.SceneNames.ToArray();

        private ShipPreviewController ship;
        private Transform view;
        private Vector3 startPosition;
        private Quaternion startRotation;
        private float yaw, pitch, speed = 3;
        private bool looking, panel = true, crew = true;
        private Vector2 scroll;

        [MenuItem("I'm Human/Explorează scenele %#e", priority = 0)]
        private static void Open()
        {
            SessionState.SetBool(Requested, true);
            EditorApplication.EnterPlaymode();
        }

        [MenuItem("I'm Human/Explorează scenele %#e", true)]
        private static bool CanOpen() => !EditorApplication.isPlayingOrWillChangePlaymode;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Begin()
        {
            if (!SessionState.GetBool(Requested, false)) return;
            SessionState.EraseBool(Requested);
            var host = new GameObject("Scene explorer");
            DontDestroyOnLoad(host);
            host.AddComponent<SceneExplorer>();
        }

        private void OnEnable() => SceneManager.sceneLoaded += Enter;
        private void OnDisable()
        {
            SceneManager.sceneLoaded -= Enter;
            Look(false);
        }

        private void Enter(Scene scene, LoadSceneMode mode)
        {
            if (mode == LoadSceneMode.Additive) return;
            ship = FindAnyObjectByType<ShipPreviewController>();
            view = null;
            if (ship == null || !SceneNames.Contains(scene.name))
            {
                // Started from another scene: show the first match scene instead.
                SceneManager.LoadScene(SceneNames[0]);
                return;
            }
            // Runs before Start, so the main menu and its dancer are never built.
            if (ship.TryGetComponent(out ShipOnlineController online)) online.enabled = false;
            ship.enabled = false;
            if (ship.TryGetComponent(out ShipAudioDirector audio)) audio.ShowQuickControls = false;
            view = ship.previewCamera.transform;
            startPosition = view.position;
            startRotation = view.rotation;
            crew = true;
            MoveTo(startPosition, startRotation);
        }

        private void MoveTo(Vector3 position, Quaternion rotation)
        {
            Vector3 angles = rotation.eulerAngles;
            yaw = angles.y;
            pitch = Mathf.DeltaAngle(0, angles.x);
            view.SetPositionAndRotation(position, Quaternion.Euler(pitch, yaw, 0));
        }

        // Eye level of one player, looking at the middle of the opposite team.
        private void SitAt(int index)
        {
            Transform seat = ship.seats[index];
            Vector3 eyes = seat.position + Vector3.up * 1.75f + seat.forward * .35f;
            var opposite = ship.seats.Where(other => other.position.z > 0 != seat.position.z > 0).ToArray();
            Vector3 target = opposite.Aggregate(Vector3.zero, (sum, other) => sum + other.position) / opposite.Length + Vector3.up * 1.4f;
            MoveTo(eyes, Quaternion.LookRotation(target - eyes));
        }

        private void Look(bool value)
        {
            if (looking == value) return;
            looking = value;
            Cursor.lockState = value ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !value;
        }

        private void Update()
        {
            var keys = Keyboard.current;
            var mouse = Mouse.current;
            if (view == null || keys == null || mouse == null) return;
            if (keys.hKey.wasPressedThisFrame) panel = !panel;
            if (keys.rKey.wasPressedThisFrame) MoveTo(startPosition, startRotation);
            for (int i = 0; i < SceneNames.Length && i < 9; i++)
                if (keys[Key.Digit1 + i].wasPressedThisFrame) { SceneManager.LoadScene(SceneNames[i]); return; }

            Look(mouse.rightButton.isPressed && Application.isFocused);
            if (looking)
            {
                Vector2 delta = mouse.delta.ReadValue() * .12f;
                yaw += delta.x;
                pitch = Mathf.Clamp(pitch - delta.y, -89, 89);
                view.rotation = Quaternion.Euler(pitch, yaw, 0);
            }
            bool overPanel = panel && mouse.position.ReadValue().x < PanelWidth * Scale;
            float wheel = mouse.scroll.ReadValue().y;
            if (wheel != 0 && !overPanel) speed = Mathf.Clamp(speed * (wheel > 0 ? 1.2f : 1 / 1.2f), .3f, 20);

            Vector3 move = new(Axis(keys.dKey, keys.aKey), 0, Axis(keys.wKey, keys.sKey));
            move = view.rotation * move + Vector3.up * Axis(keys.eKey, keys.qKey);
            float boost = keys.leftShiftKey.isPressed ? 3 : 1;
            view.position += Vector3.ClampMagnitude(move, 1) * (speed * boost * Time.unscaledDeltaTime);
        }

        private static float Axis(UnityEngine.InputSystem.Controls.KeyControl positive, UnityEngine.InputSystem.Controls.KeyControl negative) =>
            (positive.isPressed ? 1 : 0) - (negative.isPressed ? 1 : 0);

        private static float Scale => Mathf.Clamp(Screen.height / 760f, .65f, 2);

        private void OnGUI()
        {
            if (!panel || view == null) return;
            using var theme = CrewUiTheme.Use();
            GUI.matrix = Matrix4x4.Scale(new Vector3(Scale, Scale, 1));
            GUILayout.BeginArea(new Rect(10, 10, PanelWidth, Screen.height / Scale - 20), GUI.skin.box);
            scroll = GUILayout.BeginScrollView(scroll);
            GUILayout.Label("SCENE", CrewUiTheme.Text(18, true));
            string current = SceneManager.GetActiveScene().name;
            for (int i = 0; i < SceneNames.Length; i++)
                if (GUILayout.Button((SceneNames[i] == current ? "●  " : "") + (i + 1) + " · " + SceneNames[i])) SceneManager.LoadScene(SceneNames[i]);

            GUILayout.Space(8);
            GUILayout.Label("VEZI DE PE LOCUL", CrewUiTheme.Text(18, true));
            for (int team = 0; team < 2; team++)
            {
                GUILayout.BeginHorizontal();
                int number = 0;
                for (int i = 0; i < ship.seats.Length; i++)
                    if ((ship.seats[i].position.z < 0 ? 0 : 1) == team && GUILayout.Button((team == 0 ? "A" : "B") + ++number)) SitAt(i);
                GUILayout.EndHorizontal();
            }
            if (GUILayout.Button("Cadrul inițial (R)")) MoveTo(startPosition, startRotation);
            if (GUILayout.Button(crew ? "Ascunde astronauții" : "Arată astronauții"))
            {
                crew = !crew;
                foreach (var seat in ship.seats) seat.gameObject.SetActive(crew);
            }

            GUILayout.Space(8);
            GUILayout.Label("Click dreapta ținut: privești\nW A S D: te miști\nQ / E: jos / sus\nShift: mai repede\nRotița: viteza (" +
                speed.ToString("0.0") + " m/s)\nH: ascunde panoul", CrewUiTheme.Text(13));
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }
    }
}
#endif
