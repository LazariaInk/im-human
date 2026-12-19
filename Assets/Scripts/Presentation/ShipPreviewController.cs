using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ImHuman.Presentation
{
    // Local art preview only. No match state or hidden player identities.
    public sealed class ShipPreviewController : MonoBehaviour
    {
        public Camera previewCamera;
        public Transform[] seats;
        [SerializeField] private GameObject terminalMonitorPrefab;
        [SerializeField] private bool cabinHolograms;
        [SerializeField, Tooltip("Keeps the voting camera in front of the own row in narrow rooms. 0 = no limit.")]
        private float maxRowDistance;
        internal GameObject TerminalMonitorPrefab => terminalMonitorPrefab;
        internal bool CabinHolograms => cabinHolograms;
        public bool IsTurnDemoActive { get; set; }
        public bool OnlineMode { get; set; }
        internal bool CleanCapture { get; set; }
        private bool offlineMode;
        private Vector3 overviewPosition;
        private Quaternion overviewRotation;
        private Vector3 targetPosition;
        private Quaternion targetRotation;
        private int selectedSeat;
        private float darkness;
        private CrewBlackoutOverlay blackoutOverlay;
        private bool blackingOut;
        private bool showingOverview = true;
        private bool showingMenuSet;
        private bool cameraMotion = true;
        private float motionTime;
        private bool artMode;
        private Renderer tableCore;
        private bool tableCoreWasEnabled;
        private int artSeat;
        private Coroutine artReveal;
        private bool seatedLookEnabled, seatedLookActive, seatedLookBlocked;
        private Vector2 seatedLookAngles;
        private CursorLockMode previousCursorLock;
        private bool previousCursorVisibility;

        private void Awake()
        {
            if (GetComponent<ShipAudioDirector>() == null) gameObject.AddComponent<ShipAudioDirector>();
            overviewPosition = targetPosition = previewCamera.transform.position;
            overviewRotation = targetRotation = previewCamera.transform.rotation;
            if (TryGetComponent<LocalTurnDemo>(out var local)) local.enabled = false;
            gameObject.AddComponent<ImHuman.Online.ShipOnlineController>();
            if (seats != null)
                foreach (Transform seat in seats)
                    if (seat != null && seat.GetComponent<SpaceBuddySeatPreview>() == null)
                        seat.gameObject.AddComponent<SpaceBuddySeatPreview>();
        }

        public void StartOfflineDemo()
        {
            if (OnlineMode || offlineMode) return;
            offlineMode = true;
            GetComponent<ShipAudioDirector>()?.SetMatchMusic(true);
            if (TryGetComponent<LocalTurnDemo>(out var local)) local.enabled = true;
            else gameObject.AddComponent<LocalTurnDemo>();
        }

        private void Update()
        {
            if (showingOverview && cameraMotion && !blackingOut)
            {
                motionTime += Time.deltaTime;
                // Small, slow movement inside the room; one full cycle takes about 45 seconds.
                float phase = motionTime * (Mathf.PI * 2f / 45f);
                targetPosition = overviewPosition + overviewRotation * new Vector3(
                    Mathf.Sin(phase) * 0.32f, Mathf.Sin(phase * 2f) * 0.06f,
                    (1f - Mathf.Cos(phase)) * 0.10f);
                Vector3 lookAt = overviewPosition + overviewRotation * Vector3.forward * 7.5f;
                targetRotation = Quaternion.LookRotation(lookAt - targetPosition);
            }
            UpdateSeatedLook();
            Quaternion rotation = targetRotation;
            if (seatedLookActive)
                rotation = Quaternion.AngleAxis(seatedLookAngles.x, Vector3.up) * rotation *
                           Quaternion.Euler(seatedLookAngles.y, 0, 0);
            float blend = 1f - Mathf.Exp(-3f * Time.deltaTime);
            previewCamera.transform.position = Vector3.Lerp(previewCamera.transform.position, targetPosition, blend);
            float rotationBlend = seatedLookActive ? 1f - Mathf.Exp(-16f * Time.deltaTime) : blend;
            previewCamera.transform.rotation = Quaternion.Slerp(previewCamera.transform.rotation, rotation, rotationBlend);
        }

        public void SetSeatedLookBlocked(bool blocked)
        {
            seatedLookBlocked = blocked;
            if (blocked) ReleaseSeatedLook();
        }

        public void StopSeatedLook()
        {
            seatedLookEnabled = false;
            ReleaseSeatedLook();
        }

        private void UpdateSeatedLook()
        {
            var mouse = Mouse.current;
            if (!seatedLookEnabled || seatedLookBlocked || !Application.isFocused || mouse == null ||
                !mouse.rightButton.isPressed)
            {
                ReleaseSeatedLook();
                return;
            }
            if (!seatedLookActive)
            {
                if (!mouse.rightButton.wasPressedThisFrame) return;
                previousCursorLock = Cursor.lockState;
                previousCursorVisibility = Cursor.visible;
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
                seatedLookActive = true;
                return;
            }
            Vector2 delta = mouse.delta.ReadValue() * .17f;
            seatedLookAngles.x = Mathf.Clamp(seatedLookAngles.x + delta.x, -68f, 68f);
            seatedLookAngles.y = Mathf.Clamp(seatedLookAngles.y - delta.y, -38f, 26f);
        }

        private void ReleaseSeatedLook()
        {
            if (!seatedLookActive) return;
            seatedLookActive = false;
            seatedLookAngles = Vector2.zero;
            Cursor.lockState = previousCursorLock;
            Cursor.visible = previousCursorVisibility;
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused) ReleaseSeatedLook();
        }

        private void OnDisable() => ReleaseSeatedLook();

        public void Overview()
        {
            SetTableHologramVisible(true);
            StopSeatedLook();
            showingOverview = true;
            showingMenuSet = false;
            targetPosition = overviewPosition;
            targetRotation = overviewRotation;
        }

        public void FrameMenu(Vector3 position, Vector3 lookAt, bool cut = false)
        {
            showingOverview = false;
            showingMenuSet = true;
            targetPosition = position;
            targetRotation = Quaternion.LookRotation(lookAt - position);
            if (cut) previewCamera.transform.SetPositionAndRotation(targetPosition, targetRotation);
        }

        public void CutToOverview()
        {
            Overview();
            previewCamera.transform.SetPositionAndRotation(targetPosition, targetRotation);
        }

        private void CloseUp()
        {
            if (seats == null || seats.Length == 0) return;
            CloseArtVisor();
            artSeat = selectedSeat++ % seats.Length;
            Transform seat = seats[artSeat];
            FocusSeat(seat);
        }

        private void CloseArtVisor()
        {
            GetComponent<ShipAudioDirector>()?.SetRevealFocus(false);
            if (artReveal != null) { StopCoroutine(artReveal); artReveal = null; }
            if (seats != null && artSeat < seats.Length) seats[artSeat].GetComponent<HelmetRevealView>()?.Close();
        }

        private int previewFace = -1;

        private bool PreviewButton(Rect rect, string label)
        {
            if (!GUI.Button(rect, label)) return false;
            GetComponent<ShipAudioDirector>()?.GameClick();
            return true;
        }

        private void StartReactionPreview(bool human, bool female, bool won)
        {
            CloseArtVisor();
            artReveal = StartCoroutine(ShowArtReveal(human, female, won));
        }

        private IEnumerator ShowArtReveal(bool human, bool? female = null, bool? won = null)
        {
            Transform seat = seats[artSeat];
            var view = seat.GetComponent<HelmetRevealView>();
            if (view == null) view = seat.gameObject.AddComponent<HelmetRevealView>();
            var audio = GetComponent<ShipAudioDirector>();
            audio?.SetRevealFocus(true);
            yield return ApproachRespondent(seat);
            audio?.SetRevealFocus(false);
            var appearance = AvatarAppearance.Load();
            if (female.HasValue)
            {
                appearance.useSunbox = false;
                appearance.head = female.Value ? 1 : 0;
                appearance.miniHair = AvatarAppearance.NormalizeMiniHair(appearance.head, appearance.miniHair);
            }
            if (human)
            {
                if (previewFace >= 0) appearance.miniFace = previewFace;
                else if (won.HasValue) appearance.miniFace = won.Value ? 7 : 9;
                view.SetPortrait(appearance);
            }
            yield return view.Reveal(human);
            string nickname = human ? (appearance.head == 1 ? "Mara" : "Alex") : "Nova";
            view.ShowNameTag(previewCamera, nickname, human);
            var buddy = seat.GetComponent<SpaceBuddySeatPreview>();
            buddy?.Idle?.SetActivity(won == true ? CrewActivity.Celebrate : CrewActivity.Puzzled);
            if (won.HasValue)
            {
                if (!human) buddy?.Helmet?.SetAiOutcome(!won.Value);
                float reaction = audio?.RespondentReaction(human, appearance.head == 1, won.Value) ?? 0;
                yield return new WaitForSeconds(reaction + .12f);
                audio?.RevealComplete();
            }
            artReveal = null;
        }

        private IEnumerator HideArtVisor()
        {
            var view = seats[artSeat].GetComponent<HelmetRevealView>();
            if (view != null) yield return view.Conceal();
            artReveal = null;
        }

        public void FocusSeat(Transform seat)
        {
            showingOverview = false;
            var buddy = seat.GetComponent<SpaceBuddySeatPreview>();
            Vector3 face = buddy != null && buddy.PreviewActive && buddy.Head != null
                ? (buddy.Helmet != null ? buddy.Helmet.FaceAnchor.position : buddy.Head.position) : seat.position + Vector3.up * 1.9f;
            targetPosition = face + seat.forward * 2.5f + Vector3.up * 0.25f;
            targetRotation = Quaternion.LookRotation(face - targetPosition);
        }

        public void FocusTerminal(Transform screen)
        {
            SetTableHologramVisible(true);
            showingOverview = false;
            if (cabinHolograms)
            {
                FocusCabinTerminal(screen);
                return;
            }
            // Physical approach to the screen; the UI stays in world space.
            float distance = Mathf.Max(0.72f, 0.62f / (2f * Mathf.Tan(previewCamera.fieldOfView * Mathf.Deg2Rad / 2f) * 0.72f));
            targetPosition = screen.position + screen.forward * distance;
            targetRotation = Quaternion.LookRotation(screen.position - targetPosition, screen.up);
        }

        public IEnumerator ApproachTerminal(Transform screen)
        {
            yield return ClearTableRoute();
            FocusTerminal(screen);
            yield return WaitForCamera();
        }

        public void FrameCrewTerminal(Transform screen, bool writing)
        {
            seatedLookEnabled = true;
            showingOverview = false;
            if (cabinHolograms)
            {
                FocusCabinTerminal(screen);
                return;
            }
            // Lift the eye line just above the monitor so the opposite helmets clear its top edge.
            float distance = writing ? 1.02f : 1.15f;
            Vector3 towardsCrew = Vector3.ProjectOnPlane(-screen.forward, Vector3.up).normalized;
            targetPosition = screen.position - towardsCrew * distance +
                             Vector3.up * (writing ? .64f : .73f);
            Vector3 lookAt = screen.position + towardsCrew * (writing ? .42f : .85f);
            targetRotation = Quaternion.LookRotation(lookAt - targetPosition);
        }

        private void FocusCabinTerminal(Transform screen)
        {
            // Stay between the helmet and the projection in the narrow cabin.
            targetPosition = screen.position + screen.forward * .50f + Vector3.up * .10f;
            targetRotation = Quaternion.LookRotation(screen.position - targetPosition, screen.up);
        }

        public IEnumerator ApproachRespondent(Transform seat)
        {
            yield return ClearTableRoute();
            FocusSeat(seat);
            yield return WaitForCamera();
        }

        private IEnumerator ClearTableRoute()
        {
            StopSeatedLook();
            showingOverview = false;
            // The side aisle/overhead waypoint avoids passing through either physical monitor.
            targetPosition = new Vector3(4.1f, 3.15f, 0);
            targetRotation = Quaternion.LookRotation(new Vector3(0, 1.5f, 0) - targetPosition);
            yield return WaitForCamera();
        }

        private IEnumerator WaitForCamera()
        {
            for (float elapsed = 0; elapsed < 4f; elapsed += Time.deltaTime)
            {
                if (Vector3.Distance(previewCamera.transform.position, targetPosition) < .07f
                    && Quaternion.Angle(previewCamera.transform.rotation, targetRotation) < 2f) yield break;
                yield return null;
            }
        }

        public void FrameCrewRow(int team)
        {
            SetTableHologramVisible(false);
            StopSeatedLook();
            showingOverview = showingMenuSet = false;
            var row = System.Array.FindAll(seats, seat => seat != null && (seat.position.z < 0 ? 0 : 1) == team);
            if (row.Length == 0) return;
            Vector3 focus = Vector3.zero;
            foreach (var seat in row)
                focus += seat.GetComponent<SpaceBuddySeatPreview>()?.Head?.position ?? seat.position + Vector3.up * 1.7f;
            focus /= row.Length;
            float width = 1.6f;
            foreach (var seat in row) width = Mathf.Max(width, Mathf.Abs(seat.position.x - focus.x) * 2 + 1.8f);
            float distance = Mathf.Max(3.1f, width / (2 * Mathf.Tan(previewCamera.fieldOfView * Mathf.Deg2Rad / 2) * previewCamera.aspect));
            if (cabinHolograms) distance += .4f;
            if (maxRowDistance > 0) distance = Mathf.Min(distance, maxRowDistance);
            targetPosition = focus + row[0].forward * distance + Vector3.up * .55f;
            targetRotation = Quaternion.LookRotation(focus - targetPosition);
        }

        public void FrameCrewVotingRow(int team)
        {
            FrameCrewRow(team);
            targetRotation = Quaternion.LookRotation(targetRotation * Vector3.forward * 6 + Vector3.up * .7f);
        }

        public void SetTableHologramVisible(bool visible)
        {
            if (tableCore == null)
            {
                foreach (var renderer in FindObjectsByType<Renderer>())
                    if (renderer.name == "Hologram core") { tableCore = renderer; tableCoreWasEnabled = renderer.enabled; break; }
            }
            if (tableCore != null) tableCore.enabled = visible && tableCoreWasEnabled;
        }

        internal IEnumerator Reshuffle(System.Action remap)
        {
            blackingOut = true;
            StopSeatedLook();
            GetComponent<ShipAudioDirector>()?.PowerDown();
            try
            {
                for (float t = 0; t < .3f; t += Time.unscaledDeltaTime)
                {
                    darkness = Mathf.Clamp01(t / .3f);
                    yield return null;
                }
                darkness = 1;
                remap();
                previewCamera.transform.SetPositionAndRotation(targetPosition, targetRotation);
                yield return new WaitForSecondsRealtime(.25f);
                GetComponent<ShipAudioDirector>()?.PowerUp();
                for (float t = 0; t < .4f; t += Time.unscaledDeltaTime)
                {
                    darkness = 1 - Mathf.Clamp01(t / .4f);
                    yield return null;
                }
            }
            finally { darkness = 0; blackingOut = false; }
        }

        private void LateUpdate()
        {
            if (blackoutOverlay == null) blackoutOverlay = gameObject.AddComponent<CrewBlackoutOverlay>();
            blackoutOverlay.Opacity = darkness;
        }

        private IEnumerator Blackout()
        {
            blackingOut = true;
            GetComponent<ShipAudioDirector>()?.PowerDown();
            for (float t = 0; t < 0.45f; t += Time.deltaTime)
            {
                darkness = Mathf.Clamp01(t / 0.45f);
                yield return null;
            }
            darkness = 1;
            yield return new WaitForSeconds(0.6f);
            GetComponent<ShipAudioDirector>()?.PowerUp();
            Overview();
            previewCamera.transform.SetPositionAndRotation(targetPosition, targetRotation);
            for (float t = 0; t < 0.7f; t += Time.deltaTime)
            {
                darkness = 1f - Mathf.Clamp01(t / 0.7f);
                yield return null;
            }
            darkness = 0;
            blackingOut = false;
        }

        private void OnGUI()
        {
            using var theme = CrewUiTheme.Use();
            if (CleanCapture) return;
            if (showingMenuSet) return;
            float scale = Mathf.Clamp(Screen.width / 1440f, 0.65f, 1.6f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            var title = new GUIStyle(GUI.skin.label) { fontSize = 34, fontStyle = FontStyle.Bold };
            var subtitle = new GUIStyle(GUI.skin.label) { fontSize = 14 };
            GUI.Label(new Rect(30, 22, 700, 50), "I'M HUMAN", title);
            GUI.Label(new Rect(32, 71, 850, 30), ImHuman.Localization.UiLocale.T("OBSERVATION LOUNGE  /  VISUAL PROTOTYPE 01"), subtitle);
            if (!offlineMode || (cabinHolograms && IsTurnDemoActive))
            {
                GUI.matrix = Matrix4x4.identity;
                return;
            }
            float bottom = Screen.height / scale - 92;
            GUI.Box(new Rect(24, bottom, 610, 74), GUIContent.none);
            GUI.enabled = !blackingOut && !IsTurnDemoActive;
            if (PreviewButton(new Rect(38, bottom + 13, 170, 32), ImHuman.Localization.UiLocale.T("Cadru general"))) Overview();
            if (PreviewButton(new Rect(220, bottom + 13, 190, 32), ImHuman.Localization.UiLocale.T("Urmatorul astronaut"))) CloseUp();
            if (PreviewButton(new Rect(422, bottom + 13, 198, 32), ImHuman.Localization.UiLocale.T("Blackout demo"))) StartCoroutine(Blackout());
            GUI.enabled = true;
            GUI.Label(new Rect(39, bottom + 48, 580, 22), ImHuman.Localization.UiLocale.T("Cosmonauti / lounge preview / fara multiplayer"));
            if (PreviewButton(new Rect(24, bottom - 37, 190, 29), cameraMotion ? ImHuman.Localization.UiLocale.T("Camera lenta: ON") : ImHuman.Localization.UiLocale.T("Camera lenta: OFF")))
            {
                cameraMotion = !cameraMotion;
                if (showingOverview) Overview();
            }
            if (PreviewButton(new Rect(226, bottom - 37, 190, 29), ImHuman.Localization.UiLocale.T("Prezentare echipaj")))
            {
                GetComponent<LocalTurnDemo>()?.StopForArtPreview();
                CloseArtVisor();
                artMode = true;
                artSeat = 0;
                selectedSeat = 1;
                if (seats != null && seats.Length > 0) FocusSeat(seats[0]);
            }
            if (artMode && !IsTurnDemoActive && seats != null && seats.Length > 0)
            {
                GUI.enabled = artReveal == null;
                if (PreviewButton(new Rect(24, bottom - 75, 190, 29), ImHuman.Localization.UiLocale.T("Viziera: HUMAN"))) artReveal = StartCoroutine(ShowArtReveal(true));
                if (PreviewButton(new Rect(226, bottom - 75, 190, 29), ImHuman.Localization.UiLocale.T("Viziera: AI"))) artReveal = StartCoroutine(ShowArtReveal(false));
                if (PreviewButton(new Rect(428, bottom - 75, 190, 29), ImHuman.Localization.UiLocale.T("Inchide viziera"))) artReveal = StartCoroutine(HideArtVisor());
                GUI.enabled = true;
                string[] emotes = { ImHuman.Localization.UiLocale.T("Nervos"), ImHuman.Localization.UiLocale.T("Mainile sus"), ImHuman.Localization.UiLocale.T("Salut") };
                CrewActivity[] activities = { CrewActivity.Angry, CrewActivity.HandsUp, CrewActivity.Wave };
                for (int i = 0; i < emotes.Length; i++)
                    if (PreviewButton(new Rect(24 + i * 122, bottom - 113, 116, 29), emotes[i]))
                        seats[artSeat].GetComponent<SpaceBuddySeatPreview>()?.Idle?.PlayEmote(activities[i]);
                GUI.enabled = artReveal == null;
                if (PreviewButton(new Rect(24, bottom - 189, 190, 29), ImHuman.Localization.UiLocale.T("AI: i-a pacalit")))
                    StartReactionPreview(false, false, true);
                if (PreviewButton(new Rect(226, bottom - 189, 190, 29), ImHuman.Localization.UiLocale.T("Masculin: a castigat")))
                    StartReactionPreview(true, false, true);
                if (PreviewButton(new Rect(428, bottom - 189, 190, 29), ImHuman.Localization.UiLocale.T("Feminin: a castigat")))
                    StartReactionPreview(true, true, true);
                if (PreviewButton(new Rect(24, bottom - 151, 190, 29), ImHuman.Localization.UiLocale.T("AI: a fost prins")))
                    StartReactionPreview(false, false, false);
                if (PreviewButton(new Rect(226, bottom - 151, 190, 29), ImHuman.Localization.UiLocale.T("Masculin: a pierdut")))
                    StartReactionPreview(true, false, false);
                if (PreviewButton(new Rect(428, bottom - 151, 190, 29), ImHuman.Localization.UiLocale.T("Feminin: a pierdut")))
                    StartReactionPreview(true, true, false);

                var faces = CuteMiniPortrait.FaceLabels;
                int options = faces.Length + 1;
                if (PreviewButton(new Rect(24, bottom - 227, 38, 29), "<"))
                    previewFace = (previewFace + options) % options - 1;
                if (PreviewButton(new Rect(226, bottom - 227, 38, 29), ">"))
                    previewFace = (previewFace + 2) % options - 1;
                GUI.Label(new Rect(71, bottom - 223, 154, 25),
                    previewFace < 0 ? ImHuman.Localization.UiLocale.T("Expresie: Auto") : faces[previewFace]);
                GUI.enabled = true;
            }
            GUI.matrix = Matrix4x4.identity;
            if (darkness > 0)
            {
                GUI.color = new Color(0, 0, 0, darkness);
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
                GUI.color = Color.white;
            }
        }
    }
}


