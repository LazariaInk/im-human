using System;
using System.Collections.Generic;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ImHuman.Presentation
{
    // Serialized view only. Networking and persistence remain in ShipOnlineController.
    public sealed class ShipMenuCanvasView : MonoBehaviour
    {
        public enum Command { Play, Cancel, Settings, Character, Offline, Exit, Accept, Decline, SaveSettings }
        public event Action<Command> Requested;
        public event Action<float, float, float> VolumesChanged;
        public event Action<int> RoomSelected;
        public Canvas canvas;
        public RawImage background;
        public CanvasGroup home;
        public GameObject settings, matchFound, audioPage, profilePage, connectionPage, help;
        public Text welcome, status, playCaption, roomCaption, partyCount, partyHistory, partyNotice;
        public Button play, settingsButton, character, offline, exit, accept, decline, save;
        public Button audioTab, profileTab, connectionTab, helpButton;
        public Text helpCopy;
        public int homeLayoutVersion;
        public Button friendsButton, closeFriends, previousTip, nextTip;
        public GameObject friendsPanel, partyDock;
        public Text profileName, partyRoster, tipTitle, tipIndex, connectionCaption, versionCaption, friendsEmpty;
        public RawImage profilePortrait;
        public Image searchProgress;
        public Slider music, ambient, effects;
        public Text musicValue, ambientValue, effectsValue;
        public InputField nickname, serverAddress, credential;
        public Dropdown language;
        public InputField inviteName, chatDraft;
        public Button invite, send;
        public Button[] memberActions;
        public Text[] memberNames;
        public Text[] memberStates;
        private readonly List<(string name, bool joined)> party = new();
        private readonly Queue<string> messages = new();
        private bool searching, cancelAllowed, settingsWereOpen, pointerOnPlay;
        private string leader;
        private bool friendsOpen;
        private int currentTip;
        private double searchStarted;
        private bool typographyReady;
        private RectTransform roomList;
        private readonly List<Button> roomRows = new();
        private Vector2Int typographySize;
        private static readonly (string title, string text)[] Tips =
        {
            ("Cine se ascunde în cască?", "Aceeași întrebare ajunge la trei adversari. Citește fiecare răspuns și alege OM sau AI."),
            ("Un singur buletin", "Alege pentru toți cei care au răspuns, apoi confirmă. Alegerile tale sunt personale."),
            ("Fă-i să se îndoiască", "Când răspunzi, încearcă să păcălești echipa adversă. Un răspuns prea perfect te poate da de gol."),
            ("Gândește împreună", "În meci, ține F pentru a vorbi cu echipa ta. Microfonul nu pornește cât timp scrii."),
            ("Fiecare alegere contează", "O identificare corectă: +1. O greșeală: −1. Echipa primește media votanților, după trei runde.")
        };

        private void Awake()
        {
            Bind(play, () => Emit(searching ? Command.Cancel : Command.Play));
            Bind(settingsButton, () => Emit(Command.Settings)); Bind(character, () => Emit(Command.Character));
            Bind(offline, () => Emit(Command.Offline)); Bind(exit, () => Emit(Command.Exit));
            Bind(accept, () => Emit(Command.Accept)); Bind(decline, () => Emit(Command.Decline));
            Bind(save, () => Emit(Command.SaveSettings));
            Bind(audioTab, () => Page(0)); Bind(profileTab, () => Page(1)); Bind(connectionTab, () => Page(2));
            ApplyGuideVisibility();
            Bind(friendsButton, () => { friendsOpen = !friendsOpen; SocialVisibility(); });
            Bind(closeFriends, () => { friendsOpen = false; SocialVisibility(); });
            Bind(previousTip, () => ShowTip(-1)); Bind(nextTip, () => ShowTip(1));
            Bind(invite, Invite); Bind(send, SendChat);
            for (int i = 0; i < memberActions.Length; i++) { int slot = i; Bind(memberActions[i], () => Member(slot)); }
            music.onValueChanged.AddListener(_ => Volume()); ambient.onValueChanged.AddListener(_ => Volume()); effects.onValueChanged.AddListener(_ => Volume());
            chatDraft.onEndEdit.AddListener(_ => { if (UnityEngine.InputSystem.Keyboard.current?.enterKey.isPressed == true) SendChat(); });
            var trigger = play.gameObject.AddComponent<EventTrigger>();
            AddPointer(trigger, EventTriggerType.PointerEnter, true); AddPointer(trigger, EventTriggerType.PointerExit, false);
            Page(0); RefreshParty();
            ShowTip(0);
            if (versionCaption != null) versionCaption.text = "PLAYTEST  /  " + Application.version;
            offline.gameObject.SetActive(Application.isEditor || Debug.isDebugBuild);
            canvas.enabled = false; // The controller explicitly presents the menu, including after additive preview loads.
            gameObject.AddComponent<ImHuman.Localization.MenuLocaleView>().Build(this);
        }

        private void AddPointer(EventTrigger trigger, EventTriggerType type, bool over)
        {
            var entry = new EventTrigger.Entry { eventID = type };
            entry.callback.AddListener(_ => { pointerOnPlay = over; PlayLabel(); }); trigger.triggers.Add(entry);
        }
        private static void Bind(Button button, UnityEngine.Events.UnityAction action) { if (button != null) button.onClick.AddListener(action); }
        private void Emit(Command command) => Requested?.Invoke(command);
        private void Volume()
        {
            VolumeLabels(); VolumesChanged?.Invoke(music.value, ambient.value, effects.value);
        }
        private void VolumeLabels()
        {
            SetText(musicValue, Mathf.RoundToInt(music.value * 100) + "%");
            SetText(ambientValue, Mathf.RoundToInt(ambient.value * 100) + "%");
            SetText(effectsValue, Mathf.RoundToInt(effects.value * 100) + "%");
        }
        private void Page(int index)
        {
            audioPage.SetActive(index == 0); profilePage.SetActive(index == 1); connectionPage.SetActive(index == 2);
        }
        // Decorative labels may be deliberately removed while authoring the Canvas.
        // Never recreate them or change the author's layout at runtime.
        private static void SetText(Text target, string value) { if (target != null) target.text = value; }
        public void ApplyGuideVisibility()
        {
            if (help != null && !help.activeSelf) help.SetActive(true);
            if (helpButton != null && helpButton.gameObject.activeSelf) helpButton.gameObject.SetActive(false);
        }
        private void PlayLabel()
        {
            int elapsed = (int)Math.Max(0, Time.unscaledTimeAsDouble - searchStarted);
            SetText(playCaption, searching ? pointerOnPlay && cancelAllowed ? ImHuman.Localization.UiLocale.T("ANULEAZĂ CĂUTAREA") : ImHuman.Localization.UiLocale.F("CĂUTĂM ECHIPAJ · {0:00}:{1:00}", elapsed / 60, elapsed % 60) : ImHuman.Localization.UiLocale.T("JOACĂ"));
        }
        private void ShowTip(int step)
        {
            currentTip = (currentTip + step + Tips.Length) % Tips.Length;
            SetText(tipTitle, ImHuman.Localization.UiLocale.T(Tips[currentTip].title));
            if (homeLayoutVersion >= 2) SetText(helpCopy, ImHuman.Localization.UiLocale.T(Tips[currentTip].text));
            SetText(tipIndex, $"{currentTip + 1:00} / {Tips.Length:00}");
        }
        public void RefreshLocalizedCopy() { ShowTip(0); PlayLabel(); RefreshParty(); }
        private void SocialVisibility()
        {
            if (friendsPanel != null) friendsPanel.SetActive(friendsOpen);
            if (partyDock != null) partyDock.SetActive(!friendsOpen && party.Exists(p => p.joined));
        }
        public bool CloseFriendsIfOpen()
        {
            if (!friendsOpen) return false;
            friendsOpen = false; SocialVisibility(); return true;
        }
        private IEnumerator RefreshTypography()
        {
            // The initial Canvas and the legacy IMGUI fallback share dynamic fonts.
            // Rebuild after their first atlas requests have settled.
            yield return null;
            Canvas.ForceUpdateCanvases();
            foreach (var text in GetComponentsInChildren<Text>(true)) text.SetAllDirty();
        }

        public void Present(bool visible, string name, bool searching, bool cancelAllowed, string message,
            bool showSettings, bool showMatch, string room, bool canAccept, bool canDecline,
            string address, string access, int selectedLanguage, float musicVolume, float ambientVolume, float effectsVolume)
        {
            canvas.enabled = visible;
            if (!visible) { settingsWereOpen = false; return; }
            var size = new Vector2Int(Screen.width, Screen.height);
            if (Application.isPlaying && (!typographyReady || typographySize != size))
            { typographyReady = true; typographySize = size; StartCoroutine(RefreshTypography()); }
            ApplyGuideVisibility();
            leader = name; SetText(welcome, ImHuman.Localization.UiLocale.T("BUN VENIT LA BORD, ") + name);
            SetText(profileName, name);
            if (searching && !this.searching) searchStarted = Time.unscaledTimeAsDouble;
            this.searching = searching; this.cancelAllowed = cancelAllowed; PlayLabel();
            SetText(connectionCaption, searching ? ImHuman.Localization.UiLocale.T("●  CONECTARE LA ECHIPAJ") : ImHuman.Localization.UiLocale.T("●  CLIENT PREGĂTIT"));
            if (searchProgress != null)
            { searchProgress.gameObject.SetActive(searching); searchProgress.fillAmount = .25f + .65f * Mathf.PingPong(Time.unscaledTime * .4f, 1); }
            bool modal = showSettings || showMatch;
            home.interactable = home.blocksRaycasts = !modal;
            home.alpha = modal ? .3f : 1;
            play.interactable = !searching || cancelAllowed;
            settingsButton.interactable = character.interactable = offline.interactable = exit.interactable = !searching;
            SetText(status, message ?? "");
            settings.SetActive(showSettings); matchFound.SetActive(showMatch && !showSettings);
            SetText(roomCaption, room ?? ""); accept.interactable = canAccept; decline.interactable = canDecline;
            if (showSettings && !settingsWereOpen)
            {
                nickname.SetTextWithoutNotify(name); serverAddress.SetTextWithoutNotify(address); credential.SetTextWithoutNotify(access);
                language.SetValueWithoutNotify(selectedLanguage); language.RefreshShownValue();
                music.SetValueWithoutNotify(musicVolume); ambient.SetValueWithoutNotify(ambientVolume); effects.SetValueWithoutNotify(effectsVolume);
                VolumeLabels(); Page(0);
            }
            settingsWereOpen = showSettings;
        }

        // Rooms come from the server, so their rows are runtime copies of the authored Decline button.
        // Everything else in the panel keeps the author's layout; the panel only grows to fit them.
        public void PresentRooms(string[] labels, int selected, Func<int, bool> available)
        {
            if (roomList == null) BuildRoomList();
            while (roomRows.Count < labels.Length)
            {
                int index = roomRows.Count;
                var row = Instantiate(decline, roomList);
                row.name = "Room " + (index + 1);
                row.onClick = new Button.ButtonClickedEvent();
                row.onClick.AddListener(() => RoomSelected?.Invoke(index));
                row.gameObject.AddComponent<LayoutElement>().preferredHeight = RoomRowHeight;
                roomRows.Add(row);
            }
            for (int i = 0; i < roomRows.Count; i++)
            {
                roomRows[i].gameObject.SetActive(i < labels.Length);
                if (i >= labels.Length) continue;
                roomRows[i].interactable = available(i);
                SetText(roomRows[i].GetComponentInChildren<Text>(), (i == selected ? "●  " : "") + labels[i]);
            }
        }

        private const float RoomRowHeight = 46;
        private void BuildRoomList()
        {
            const float extra = 100;
            var panel = (RectTransform)matchFound.transform;
            panel.sizeDelta += Vector2.up * extra;
            foreach (var button in new[] { accept, decline })
            {
                var rect = (RectTransform)button.transform;
                rect.anchoredPosition += Vector2.down * extra * rect.anchorMin.y;
            }
            var caption = roomCaption.rectTransform;
            var view = new GameObject("Room list", typeof(RectTransform), typeof(Image), typeof(RectMask2D), typeof(ScrollRect)).GetComponent<RectTransform>();
            view.SetParent(caption.parent, false);
            view.anchorMin = caption.anchorMin; view.anchorMax = caption.anchorMax; view.pivot = caption.pivot;
            view.sizeDelta = caption.sizeDelta + Vector2.up * extra; view.anchoredPosition = caption.anchoredPosition;
            view.GetComponent<Image>().color = Color.clear; // Receives the scroll wheel between rows.
            roomList = new GameObject("Rows", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter)).GetComponent<RectTransform>();
            roomList.SetParent(view, false);
            roomList.anchorMin = new Vector2(0, 1); roomList.anchorMax = roomList.pivot = Vector2.one;
            roomList.sizeDelta = Vector2.zero;
            var layout = roomList.GetComponent<VerticalLayoutGroup>();
            layout.spacing = 6; layout.childControlHeight = layout.childControlWidth = true; layout.childForceExpandHeight = false;
            roomList.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = view.GetComponent<ScrollRect>();
            scroll.content = roomList; scroll.viewport = view; scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 25;
        }

        private void Invite()
        {
            string name = inviteName.text.Trim();
            if (name.Length == 0 || string.Equals(name, leader, StringComparison.OrdinalIgnoreCase) ||
                Array.Exists(name.ToCharArray(), char.IsControl) || party.Exists(p => string.Equals(p.name, name, StringComparison.OrdinalIgnoreCase)))
            { SetText(partyNotice, ImHuman.Localization.UiLocale.T("Alege un nickname diferit.")); return; }
            if (party.Count >= 2) return;
            party.Add((name, false)); inviteName.text = ""; SetText(partyNotice, ImHuman.Localization.UiLocale.T("Invitație de probă trimisă.")); RefreshParty();
        }
        public string PreviewFriendState(string name)
        {
            int index = party.FindIndex(p => p.name == name);
            return index < 0 ? null : party[index].joined ? "În echipaj" : "Invitat";
        }
        public bool PreviewInviteFriend(string name)
        {
            if (party.Count >= 2 || PreviewFriendState(name) != null) return false;
            party.Add((name, false));
            SetText(partyNotice, ImHuman.Localization.UiLocale.T("Invitație de probă trimisă.")); RefreshParty(); return true;
        }
        public void PreviewAcceptFriend(string name)
        {
            int slot = party.FindIndex(p => p.name == name && !p.joined);
            if (slot >= 0) Member(slot);
        }
        public void PreviewRemoveFriend(string name)
        {
            int slot = party.FindIndex(p => p.name == name);
            if (slot >= 0) { party.RemoveAt(slot); RefreshParty(); }
        }
        private void Member(int slot)
        {
            if (slot >= party.Count) return;
            var member = party[slot];
            if (!member.joined) { party[slot] = (member.name, true); AddMessage(ImHuman.Localization.UiLocale.T("Sistem: ") + member.name + ImHuman.Localization.UiLocale.T(" s-a alăturat (simulat).")); }
            else { party.RemoveAt(slot); AddMessage(ImHuman.Localization.UiLocale.T("Sistem: ") + member.name + ImHuman.Localization.UiLocale.T(" a ieșit.")); }
            if (!member.joined) friendsOpen = false;
            RefreshParty();
        }
        private void RefreshParty()
        {
            SetText(partyCount, (1 + party.FindAll(p => p.joined).Count) + ImHuman.Localization.UiLocale.T(" / 3 locuri · party de probă"));
            var joined = party.FindAll(p => p.joined);
            SetText(partyRoster, string.Join("\n", joined.ConvertAll(p => "●  " + p.name)));
            if (friendsEmpty != null) friendsEmpty.gameObject.SetActive(party.Count == 0);
            for (int i = 0; i < memberNames.Length; i++)
            {
                bool occupied = i < party.Count;
                SetText(memberNames[i], occupied ? party[i].name : ImHuman.Localization.UiLocale.T("Loc liber"));
                SetText(memberStates[i], occupied ? party[i].joined ? ImHuman.Localization.UiLocale.T("CONECTAT · SIMULAT") : ImHuman.Localization.UiLocale.T("INVITAȚIE ÎN AȘTEPTARE") : ImHuman.Localization.UiLocale.T("Invită un prieten mai jos"));
                if (homeLayoutVersion >= 2) memberNames[i].transform.parent.gameObject.SetActive(occupied && friendsPanel.GetComponent<MenuFriendsPreview>() == null);
                memberActions[i].gameObject.SetActive(occupied);
                SetText(memberActions[i].GetComponentInChildren<Text>(), occupied && party[i].joined ? ImHuman.Localization.UiLocale.T("Scoate") : ImHuman.Localization.UiLocale.T("Acceptă de probă"));
            }
            SocialVisibility();
        }
        private void SendChat()
        {
            if (string.IsNullOrWhiteSpace(chatDraft.text)) return;
            AddMessage(leader + ": " + chatDraft.text.Trim()); chatDraft.text = "";
        }
        private void AddMessage(string text)
        {
            messages.Enqueue(text); if (messages.Count > 5) messages.Dequeue(); SetText(partyHistory, string.Join("\n", messages));
        }
        private void OnDisable() { if (canvas != null) canvas.enabled = false; }
    }
}
