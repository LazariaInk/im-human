using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using ImHuman.Online;

namespace ImHuman.Presentation
{
    // Actual world-space input and buttons, attached to the physical monitor.
    public sealed class CrewTerminalView : MonoBehaviour
    {
        public event Action OpenRequested, SubmitRequested, HumanRequested, AIRequested, CloseRequested;
        public Transform Screen { get; private set; }
        public string TeamName { get; private set; }
        private string DisplayTeamName => online
            ? ImHuman.Localization.UiLocale.T(TeamName == "BLUE" ? "ECHIPA ALBASTRĂ" : "ECHIPA ROȘIE")
            : ImHuman.Localization.UiLocale.T(TeamName);
        private GameObject readingArea;
        private CanvasGroup interaction;
        public string Draft => field.text;
        internal void PreviewDraft(string text) { field.text = text; field.DeactivateInputField(); }
        public bool IsTyping => field != null && field.isFocused;
        private readonly List<Material> materials = new List<Material>();
        private Font font;
        private Text status, message, firstCaption, secondCaption;
        private InputField field;
        private Button first, second, close;
        private Action firstAction, secondAction;
        private bool editing;
        private bool online;
        private CrewBallotView ballot;
        internal event Action<VoteChoice[]> BallotRequested;
        private Text answerText;
        private ScrollRect answerScroll;
        private Text scoreLabel;
        private GameObject monitorHousing;
        private bool projected;
        private Text phaseTimerLabel;
        private Image phaseTimerTrack, phaseTimerFill;

        public void Build(ShipPreviewController ship, int team, bool online = false, ShipAudioDirector audio = null)
        {
            if (Screen != null) return;
            this.online = online;
            projected = ship.CabinHolograms;
            Transform terminal = new GameObject("Crew Link - physical terminal").transform;
            terminal.SetParent(transform, false);
            TeamName = online ? (team == 0 ? "BLUE" : "RED") : (team == 0 ? ImHuman.Localization.UiLocale.T("ECHIPA A") : ImHuman.Localization.UiLocale.T("ECHIPA B"));
            terminal.name = "Terminal " + TeamName;
            terminal.position = new Vector3(0, 1.13f, team == 0 ? -0.88f : 0.88f);
            terminal.rotation = Quaternion.Euler(-10, team == 0 ? 180 : 0, 0);
            Screen = new GameObject("Screen focus").transform;
            Screen.SetParent(terminal, false);
            Vector2 screenSize = projected ? new Vector2(.85f, .49f) : BuildMonitor(terminal, ship.TerminalMonitorPrefab);
            if (projected)
                foreach (var seat in ship.seats)
                    if (seat != null && Mathf.Abs(seat.position.x) < .1f && (seat.position.z < 0 ? 0 : 1) == team)
                        PositionAtCabin(seat);
            if (EventSystem.current == null)
            {
                var events = new GameObject("Terminal input", typeof(EventSystem), typeof(InputSystemUIInputModule));
                events.transform.SetParent(transform, false);
                events.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
            }
            font = CrewUiTheme.BodyFont;
            var obj = new GameObject("World screen", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
            obj.transform.SetParent(Screen, false);
            obj.transform.localRotation = Quaternion.Euler(0, 180, 0);
            obj.transform.localScale = new Vector3(screenSize.x / 900, screenSize.y / 560, .0011f);
            var canvasRect = obj.GetComponent<RectTransform>();
            canvasRect.sizeDelta = new Vector2(900, 560);
            interaction = obj.AddComponent<CanvasGroup>();
            var screenBackground = obj.AddComponent<Image>();
            CrewUiTheme.Image(screenBackground, "panel");
            if (projected) screenBackground.color = new Color(.8f, .96f, 1f, .9f);
            screenBackground.raycastTarget = false;
            Canvas canvas = obj.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = ship.previewCamera;
            Label("Brand", canvasRect, new Rect(30, 14, 700, 48), team == 0 ? ImHuman.Localization.UiLocale.T("ECHIPA ALBASTRĂ") : ImHuman.Localization.UiLocale.T("ECHIPA ROȘIE"), 32);
            status = Label("Status", canvasRect, new Rect(30, 70, 550, 32), "", 23);
            phaseTimerLabel = Label("Phase countdown", canvasRect, new Rect(580, 70, 290, 32), "", 21);
            phaseTimerLabel.alignment = TextAnchor.MiddleRight;
            phaseTimerTrack = Box("Phase progress track", canvasRect, new Rect(30, 104, 840, 7)).gameObject.AddComponent<Image>();
            CrewUiTheme.Image(phaseTimerTrack, "progress-track"); phaseTimerTrack.raycastTarget = false;
            phaseTimerFill = Box("Phase progress fill", phaseTimerTrack.transform, new Rect(0, 0, 840, 7)).gameObject.AddComponent<Image>();
            CrewUiTheme.Image(phaseTimerFill, "progress-fill"); phaseTimerFill.raycastTarget = false;
            message = Label("Message", canvasRect, new Rect(30, 116, 840, 112), "", 25);
            message.resizeTextForBestFit = true;
            message.resizeTextMinSize = 18;
            message.resizeTextMaxSize = 25;
            var input = Box("Typing surface", canvasRect, new Rect(30, 230, 840, 188));
            CrewUiTheme.Image(input.gameObject.AddComponent<Image>(), "input");
            field = input.gameObject.AddComponent<InputField>();
            field.targetGraphic = input.GetComponent<Image>();
            field.textComponent = Label("Text", input, new Rect(16, 12, 808, 160), "", 27);
            var hint = Label("Hint", input, new Rect(16, 12, 808, 160), ImHuman.Localization.UiLocale.T("Scrie aici..."), 27);
            hint.color = CrewUiTheme.Muted;
            field.placeholder = hint;
            field.lineType = InputField.LineType.MultiLineSubmit;
            field.onEndEdit.AddListener(_ =>
            {
                var keyboard = UnityEngine.InputSystem.Keyboard.current;
                if (keyboard == null || keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed) return;
                if (!(keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame)) return;
                if (editing && interaction.interactable && field.interactable && first.interactable &&
                    !string.IsNullOrWhiteSpace(field.text)) first.onClick.Invoke();
            });
            field.customCaretColor = true;
            field.caretColor = CrewUiTheme.Accent;
            field.onValueChanged.AddListener(_ => { if (editing) first.interactable = !string.IsNullOrWhiteSpace(field.text); });
            first = MakeButton("Primary", canvasRect, new Rect(30, 446, 400, 64), out firstCaption);
            second = MakeButton("Secondary", canvasRect, new Rect(450, 446, 420, 64), out secondCaption);
            first.onClick.AddListener(() => audio?.GameClick());
            first.onClick.AddListener(() => firstAction?.Invoke());
            second.onClick.AddListener(() => audio?.GameClick());
            second.onClick.AddListener(() => secondAction?.Invoke());
            Text exit;
            close = MakeButton("Back", canvasRect, new Rect(760, 16, 110, 48), out exit);
            exit.text = ImHuman.Localization.UiLocale.T("INAPOI");
            exit.fontSize = 18;
            close.onClick.AddListener(() => audio?.GameClick());
            close.onClick.AddListener(() => CloseRequested?.Invoke());
            Label("Footer", canvasRect, new Rect(30, 524, 830, 28), online ? ImHuman.Localization.UiLocale.T("LEGĂTURĂ DE ECHIPĂ") : ImHuman.Localization.UiLocale.T("SIMULARE LOCALĂ"), 17);
            scoreLabel = Label("Score", canvasRect, new Rect(435, 524, 430, 28), "", 19);
            scoreLabel.alignment = TextAnchor.MiddleRight;
            BuildScroll(canvasRect);
            ballot = new GameObject("Ballot viewport", typeof(RectTransform)).AddComponent<CrewBallotView>();
            ballot.Build(canvasRect, font);
            ballot.Changed += () => { first.interactable = ballot.Complete; firstCaption.text = ballot.Progress; };
            Idle();
        }

        internal void PositionAtCabin(Transform seat)
        {
            if (!projected || seat == null) return;
            bool arcade = seat.TryGetComponent(out SpaceBuddySeatPreview buddy) && buddy.ArcadePose;
            Vector3 offset = arcade ? new Vector3(0, 1.70f, 1.40f) : new Vector3(0, 1.62f, .9f);
            Screen.parent.SetPositionAndRotation(seat.TransformPoint(offset),
                Quaternion.LookRotation(-seat.forward, Vector3.up));
        }

        private Vector2 BuildMonitor(Transform terminal, GameObject prefab)
        {
            if (prefab != null)
            {
                monitorHousing = Instantiate(prefab, terminal, false);
                monitorHousing.name = "Colony terminal monitor";
                monitorHousing.transform.localScale = new Vector3(3.12f, 2.45f, .95f);
                foreach (var collider in monitorHousing.GetComponentsInChildren<Collider>())
                    collider.enabled = false;

                // CR_Monitor_Small_2 glass is recessed within the front bezel.
                Screen.localPosition = new Vector3(0, .537f, .229f);
                return new Vector2(.88f, .465f);
            }

            monitorHousing = new GameObject("Monitor housing");
            monitorHousing.transform.SetParent(terminal, false);
            Transform housing = monitorHousing.transform;
            Material hull = Mat(new Color(0.13f, 0.21f, 0.28f));
            Material dark = Mat(new Color(0.012f, 0.04f, 0.065f));
            Material cyan = Mat(CrewUiTheme.Accent, true);
            Part("Foot", housing, new Vector3(0, .04f, -.02f), new Vector3(.65f, .08f, .4f), hull);
            Part("Stand", housing, new Vector3(0, .2f, -.05f), new Vector3(.12f, .34f, .12f), hull);
            Part("Monitor body", housing, new Vector3(0, .56f, 0), new Vector3(1.17f, .82f, .12f), hull);
            Part("Screen glass", housing, new Vector3(0, .58f, .071f), new Vector3(1.04f, .65f, .025f), dark);
            Part("Status light", terminal, new Vector3(0, .22f, .08f), new Vector3(.55f, .025f, .025f), cyan);
            Screen.localPosition = new Vector3(0, .58f, .091f);
            return new Vector2(.99f, .616f);
        }

        private void BuildScroll(RectTransform rect)
        {
            var viewport = Box("Scroll viewport", rect, new Rect(30, 116, 840, 300));
            CrewUiTheme.Image(viewport.gameObject.AddComponent<Image>(), "surface");
            viewport.gameObject.AddComponent<RectMask2D>();
            answerText = Label("Scrollable message", viewport, new Rect(14, 8, 780, 284), "", 27);
            answerScroll = viewport.gameObject.AddComponent<ScrollRect>();
            answerScroll.viewport = viewport;
            answerScroll.content = answerText.rectTransform;
            answerScroll.horizontal = false;
            answerScroll.vertical = true;
            answerScroll.inertia = false;
            answerScroll.movementType = ScrollRect.MovementType.Clamped;
            answerScroll.scrollSensitivity = 34;
            var bar = Box("Scrollbar", viewport, new Rect(812, 0, 24, 300));
            CrewUiTheme.Image(bar.gameObject.AddComponent<Image>(), "progress-track");
            var handle = Box("Handle", bar, new Rect(0, 0, 24, 60));
            Image handleImage = handle.gameObject.AddComponent<Image>();
            CrewUiTheme.Image(handleImage, "slider-thumb");
            var scrollbar = bar.gameObject.AddComponent<Scrollbar>();
            scrollbar.handleRect = handle;
            scrollbar.targetGraphic = handleImage;
            scrollbar.direction = Scrollbar.Direction.BottomToTop;
            answerScroll.verticalScrollbar = scrollbar;
            answerScroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
            readingArea = viewport.gameObject;
        }

        public void Idle()
        {
            ReadOnly(ImHuman.Localization.UiLocale.T("PREGATIT"), ImHuman.Localization.UiLocale.T("Terminalul ") + DisplayTeamName + ImHuman.Localization.UiLocale.T(".\nTura incepe automat."));
            close.gameObject.SetActive(false);
            Buttons(ImHuman.Localization.UiLocale.T("CONTINUA DEMONSTRATIA"), () => OpenRequested?.Invoke());
        }
        public void SetScore(string text)
        {
            if (scoreLabel != null) scoreLabel.text = text;
        }

        public void SetPhaseCountdown(string phase, double seconds, float fraction, bool available, bool needsAction)
        {
            if (phaseTimerLabel == null) return;
            bool visible = available && phase is "QUESTION" or "ANSWER";
            phaseTimerLabel.gameObject.SetActive(visible);
            phaseTimerTrack.gameObject.SetActive(visible);
            if (!visible) return;
            bool urgent = needsAction && seconds <= 5;
            float pulse = .65f + .35f * (.5f + .5f * Mathf.Sin(Time.unscaledTime * 9));
            Color color = urgent ? new Color(1, .22f, .28f, pulse) : CrewUiTheme.Accent;
            phaseTimerLabel.color = color;
            phaseTimerLabel.text = seconds <= 0 ? ImHuman.Localization.UiLocale.T("TIMP EXPIRAT") :
                (urgent ? "! " : "") + (phase == "QUESTION" ? ImHuman.Localization.UiLocale.T("ÎNTREBARE") : ImHuman.Localization.UiLocale.T("RĂSPUNS")) + $" · {Math.Ceiling(seconds):00}s";
            phaseTimerFill.color = color;
            phaseTimerFill.rectTransform.sizeDelta = new Vector2(840 * Mathf.Clamp01(fraction), 7);
        }

        public void VoteRecorded(string text)
        {
            Waiting(text);
            status.text = ImHuman.Localization.UiLocale.T("VOT ÎNREGISTRAT");
        }

        public void EditQuestion()
        { Editor(ImHuman.Localization.UiLocale.T("PUNE ÎNTREBAREA"), DisplayTeamName + ImHuman.Localization.UiLocale.T(" întreabă echipa adversă."), online ? 1000 : 240); }
        public void EditAnswer(string question)
        { Editor(ImHuman.Localization.UiLocale.T("E RÂNDUL TĂU SĂ RĂSPUNZI"), question, 2000); }
        private void Editor(string title, string prompt, int limit)
        {
            StopAllCoroutines();
            editing = false;
            if (ballot != null) ballot.gameObject.SetActive(false);
            interaction.interactable = true;
            readingArea.SetActive(false);
            message.gameObject.SetActive(true);
            status.text = title;
            message.text = prompt;
            message.rectTransform.sizeDelta = new Vector2(840, 112);
            field.gameObject.SetActive(true);
            field.characterLimit = limit;
            field.text = "";
            close.gameObject.SetActive(!online);
            close.interactable = true;
            Buttons(ImHuman.Localization.UiLocale.T("TRIMITE · ENTER"), () => SubmitRequested?.Invoke());
            editing = true;
            first.interactable = false;
            StartCoroutine(FocusInput());
        }
        private IEnumerator FocusInput()
        {
            yield return new WaitForSeconds(.15f);
            field.ActivateInputField();
        }
        public void Voting(string question, string answer)
        {
            ReadOnly(ImHuman.Localization.UiLocale.T("VOTEAZĂ OM / AI"), ImHuman.Localization.UiLocale.T("ÎNTREBARE") + "\n" + question + "\n\n" + ImHuman.Localization.UiLocale.T("RĂSPUNS") + "\n" + answer);
            Buttons(ImHuman.Localization.UiLocale.T("OM"), () => HumanRequested?.Invoke(), ImHuman.Localization.UiLocale.T("AI"), () => AIRequested?.Invoke());
        }
        internal void Ballot(string turnId, string question, RespondentAnswer[] responses, string[] names, VoteChoice[] ownVotes, bool eligible)
        {
            bool submitted = ownVotes?.Length > 0;
            bool wasBallot = ballot.gameObject.activeSelf;
            if (!wasBallot) ReadOnly(ImHuman.Localization.UiLocale.T("ALEGE OM / AI PENTRU FIECARE"), question);
            readingArea.SetActive(false);
            status.text = submitted ? ImHuman.Localization.UiLocale.T("BULETIN ÎNREGISTRAT") : eligible ? ImHuman.Localization.UiLocale.F("ALEGE {0} IDENTITĂȚI · DERULEAZĂ", ShipBallotRules.Targets(responses).Length) : ImHuman.Localization.UiLocale.T("ECHIPA ADVERSĂ VOTEAZĂ");
            ballot.Show(turnId, question, responses, names, ownVotes, eligible);
            Buttons(ballot.Progress, () => BallotRequested?.Invoke(ballot.Choices));
            first.gameObject.SetActive(eligible || submitted);
            first.interactable = ballot.Complete;
            second.gameObject.SetActive(false);
        }

        public void Result(string result)
        {
            ReadOnly(ImHuman.Localization.UiLocale.T("REZULTAT"), result);
            first.gameObject.SetActive(false);
            second.gameObject.SetActive(false);
        }
        public void Waiting(string text)
        {
            ReadOnly(ImHuman.Localization.UiLocale.T("ASTEAPTA"), text);
            first.gameObject.SetActive(false);
            second.gameObject.SetActive(false);
            close.gameObject.SetActive(false);
            LockInput();
        }
        public void LockInput()
        {
            StopAllCoroutines();
            interaction.interactable = false;
            field.DeactivateInputField();
        }

        public void SetOnlinePending(bool pending)
        {
            interaction.interactable = !pending;
            if (ballot != null && ballot.gameObject.activeSelf)
            { ballot.SetPending(pending); first.interactable = ballot.Complete; }
            if (pending) { StopAllCoroutines(); field.DeactivateInputField(); }
        }

        public void SetPresentationOpacity(float opacity)
        {
            interaction.alpha = Mathf.Clamp01(opacity);
        }

        public void SetMonitorVisible(bool visible)
        {
            if (projected) Screen.gameObject.SetActive(visible);
            else monitorHousing.SetActive(visible);
            SetPresentationOpacity(visible ? 1 : 0);
        }

        public void SetRetracted(bool retracted)
        {
            Screen.parent.localScale = Vector3.one * (retracted ? .63f : 1f);
        }

        public void UpdateOnlineQuestion(string question)
        {
            if (editing) message.text = question;
        }
        private void ReadOnly(string title, string text)
        {
            StopAllCoroutines();
            editing = false;
            if (ballot != null) ballot.gameObject.SetActive(false);
            field.DeactivateInputField();
            field.gameObject.SetActive(false);
            status.text = title;
            message.gameObject.SetActive(false);
            readingArea.SetActive(true);
            interaction.interactable = true;
            answerText.text = text;
            answerText.rectTransform.sizeDelta = new Vector2(780, Mathf.Max(284, answerText.preferredHeight + 24));
            Canvas.ForceUpdateCanvases();
            answerScroll.StopMovement();
            answerScroll.verticalNormalizedPosition = 1;
            close.gameObject.SetActive(!online);
            close.interactable = true;
        }
        private void Buttons(string caption, Action action, string other = null, Action otherAction = null)
        {
            first.gameObject.SetActive(true);
            firstCaption.text = caption;
            firstAction = action;
            first.interactable = true;
            second.interactable = true;
            second.gameObject.SetActive(other != null);
            secondCaption.text = other ?? "";
            secondAction = otherAction;
        }
        private RectTransform Box(string name, Transform parent, Rect bounds)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(bounds.x, -bounds.y);
            rect.sizeDelta = bounds.size;
            return rect;
        }
        private Text Label(string name, Transform parent, Rect bounds, string value, int size)
        {
            var text = Box(name, parent, bounds).gameObject.AddComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.text = value;
            text.color = CrewUiTheme.Ink;
            if (name is "Brand" or "Status" or "Caption") { text.font = CrewUiTheme.HeadingFont; text.fontStyle = FontStyle.Bold; text.color = CrewUiTheme.Accent; }
            text.raycastTarget = false;
            text.supportRichText = false;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            return text;
        }
        private Button MakeButton(string name, Transform parent, Rect bounds, out Text caption)
        {
            var rect = Box(name, parent, bounds);
            var image = rect.gameObject.AddComponent<Image>();
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            CrewUiTheme.ApplyButton(button, name == "Primary");
            caption = Label("Caption", rect, new Rect(4, 2, bounds.width - 8, bounds.height - 4), "", 25);
            caption.alignment = TextAnchor.MiddleCenter;
            caption.color = name == "Primary" ? CrewBluePalette.DeepInk : CrewUiTheme.Ink;
            Navigation nav = button.navigation;
            nav.mode = Navigation.Mode.None;
            button.navigation = nav;
            return button;
        }
        private Material Mat(Color color, bool glow = false)
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.SetColor("_BaseColor", color);
            if (glow) { material.EnableKeyword("_EMISSION"); material.SetColor("_EmissionColor", color); }
            materials.Add(material);
            return material;
        }
        private GameObject Part(string name, Transform parent, Vector3 position, Vector3 scale, Material material)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = material;
            Destroy(go.GetComponent<Collider>());
            return go;
        }
        private void OnDestroy() { foreach (Material mat in materials) if (mat != null) Destroy(mat); }
    }
}

