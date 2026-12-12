using System;
using System.Collections.Generic;
using System.Linq;
using ImHuman.Presentation;
using UnityEngine;

namespace ImHuman.Online
{
    internal sealed class ShipFrontMenu
    {
        private GUIStyle title, subtitle, body, button, primary, input, panel;
        private GUIStyle sliderTrack, sliderThumb, settingsTab, selectedTab;
        private GUIStyle partyPanel, memberCard;
        private GUIStyle winPanel, losePanel, winTitle, loseTitle;
        private Matrix4x4 previousMatrix;
        private sealed class PartyMember
        {
            internal string Name;
            internal bool Joined;
        }

        private static readonly (string title, string text)[] Tips =
        {
            ("Trei răspunsuri", "Aceeași întrebare merge la toți cei trei adversari. Alege OM sau AI pentru fiecare respondent eligibil și confirmă buletinul complet."),
            ("Privește în jur", "Ține apăsat click dreapta la masă ca să vezi echipajul. Eliberează pentru a reveni la terminal."),
            ("Când e rândul tău", "Dacă răspunzi, încearcă să faci echipa adversă să voteze greșit."),
            ("Trei runde", "Fiecare identificare corectă aduce +1, fiecare greșeală −1. Echipa primește media votanților. Joacă toate cele șase jumătăți.")
        };
        private readonly List<PartyMember> party = new();
        private readonly Queue<string> partyChat = new();
        private string inviteName = "";
        private string partyDraft = "", partyError;
        private Vector2 partyChatScroll, partyPanelScroll;
        private int tipIndex;
        private bool inviteOpen;
        private bool tipsExpanded;
        private bool dropdownOpen;
        private string dropdownLabel;
        private Vector2 settingsScroll;
        internal enum Action { None, Play, Cancel, Settings, Character, Offline, Exit }

        private static float WardrobeScale => Mathf.Min(1.25f, Screen.width / 920f, Screen.height / 600f);
        internal static float WardrobePanelEdge => 426f * WardrobeScale;

        internal void WardrobeSection(string heading)
        {
            GUILayout.Space(6);
            GUILayout.Label(ImHuman.Localization.UiLocale.T(heading), subtitle);
        }

        internal void Begin(string heading, string caption, bool showcase = false, bool centered = false, bool wardrobe = false, bool? won = null)
        {
            EnsureStyles();
            previousMatrix = GUI.matrix;
            float scale = wardrobe ? WardrobeScale : Mathf.Min(1.35f, Screen.width / 680f, Screen.height / 650f);
            GUI.matrix = previousMatrix * Matrix4x4.Scale(new Vector3(scale, scale, 1));
            float width = Screen.width / scale;
            float height = Screen.height / scale;
            var previousColor = GUI.color;
            GUI.color = new Color(.012f, .027f, .045f, showcase ? .15f : .54f);
            GUI.DrawTexture(new Rect(0, 0, width, height), Texture2D.whiteTexture);
            GUI.color = previousColor;
            float top = centered ? Mathf.Max(82, height * .22f) : wardrobe ? Mathf.Max(24, height * .10f) : 104;
            GUILayout.BeginArea(new Rect(centered ? (width - 515) / 2 : 26,
                top, wardrobe ? 400 : 515, height - top - 16));
            if (wardrobe) GUILayout.BeginVertical(panel, GUILayout.ExpandHeight(true));
            else GUILayout.BeginVertical(won.HasValue ? (won.Value ? winPanel : losePanel) : panel);
            GUILayout.Label(ImHuman.Localization.UiLocale.T(caption), subtitle);
            GUILayout.Label(ImHuman.Localization.UiLocale.T(heading), won.HasValue ? (won.Value ? winTitle : loseTitle) : title);
            GUILayout.Space(12);
        }

        internal Action Home(string name, bool searching, bool modal, bool cancellingAllowed, string status)
        {
            EnsureStyles();
            float scale = Mathf.Clamp(Screen.height / 720f, .65f, 1.35f);
            float margin = 30 * scale;
            var oldEnabled = GUI.enabled;
            GUI.enabled = oldEnabled && !modal;
            var play = new Rect((Screen.width - 300 * scale) * .5f,
                Screen.height - 100 * scale, 300 * scale, 64 * scale);
            bool hover = play.Contains(Event.current.mousePosition);
            string label = searching ? (hover && cancellingAllowed ? ImHuman.Localization.UiLocale.T("ANULEAZĂ") : ImHuman.Localization.UiLocale.T("CĂUTĂM ECHIPAJ…")) : ImHuman.Localization.UiLocale.T("JOACĂ");
            var action = Action.None;
            GUI.enabled = oldEnabled && !modal && (!searching || cancellingAllowed);
            if (MenuButton(play, label, primary)) action = searching ? Action.Cancel : Action.Play;
            if (!searching) CrewUiTheme.Icon(new Rect(play.x + 24 * scale, play.y + 22 * scale, 18 * scale, 18 * scale), "play");
            else CrewUiTheme.Progress(new Rect(play.x + 26 * scale, play.yMax + 8 * scale, play.width - 52 * scale, 4 * scale),
                .3f + .5f * Mathf.PingPong(Time.unscaledTime * .35f, 1));
            GUI.enabled = oldEnabled && !modal && !searching;

            float rightWidth = Mathf.Min(224 * scale, Screen.width * .28f);
            var settings = new Rect(Screen.width - margin - rightWidth, margin, rightWidth, 43 * scale);
            var character = new Rect(settings.x, settings.yMax + 7 * scale, rightWidth, settings.height);
            if (MenuButton(settings, ImHuman.Localization.UiLocale.T("SETĂRI"), button)) action = Action.Settings;
            CrewUiTheme.Icon(new Rect(settings.x + 14 * scale, settings.y + 12 * scale, 18 * scale, 18 * scale), "settings");
            if (MenuButton(character, "PERSONAJ", button)) action = Action.Character;
            var exit = new Rect(character.x, character.yMax + 7 * scale, rightWidth, settings.height);
            if (MenuButton(exit, ImHuman.Localization.UiLocale.T("IEȘIRE"), button)) action = Action.Exit;
            CrewUiTheme.Icon(new Rect(exit.x + 14 * scale, exit.y + 12 * scale, 18 * scale, 18 * scale), "exit");

            if (MenuButton(new Rect(margin, Screen.height - 53 * scale, 145 * scale, 29 * scale),
                ImHuman.Localization.UiLocale.T("Demo offline"), button)) action = Action.Offline;
            GUI.enabled = oldEnabled;

            var brand = new GUIStyle(title) { fontSize = Mathf.RoundToInt(46 * scale) };
            GUI.Label(new Rect(margin, margin, Screen.width * .50f, 60 * scale), "I'M HUMAN", brand);
            GUI.Label(new Rect(margin + 2, margin + 48 * scale, Screen.width * .44f, 25 * scale),
                ImHuman.Localization.UiLocale.T("BUN VENIT LA BORD, ") + name, subtitle);
            float partyWidth = Mathf.Min(330 * scale, Screen.width * .33f);
            if (!modal)
            {
                float top = margin + 95 * scale;
                DrawPartyDock(new Rect(margin, top, partyWidth, Mathf.Min(460 * scale, Screen.height - top - 86 * scale)), name);
                var help = new Rect(exit.x, exit.yMax + 14 * scale, exit.width, 36 * scale);
                if (MenuButton(help, ImHuman.Localization.UiLocale.T("CUM SE JOACĂ  ") + (tipsExpanded ? "−" : "+"), button)) tipsExpanded = !tipsExpanded;
                if (tipsExpanded) DrawTip(new Rect(help.x, help.yMax + 10 * scale, help.width, 195 * scale), scale);
            }
            if (!string.IsNullOrEmpty(status) && !modal)
            {
                float width = Mathf.Max(180, Mathf.Min(500, Screen.width - 2 * (margin + partyWidth + 8)));
                var centered = new GUIStyle(body) { alignment = TextAnchor.LowerCenter };
                GUI.Label(new Rect((Screen.width - width) / 2, play.y - 69, width, 62), status, centered);
            }
            return action;
        }

        private void DrawTip(Rect card, float scale)
        {
            float width = card.width;
            var tip = Tips[tipIndex];
            GUI.Box(card, GUIContent.none, panel);
            float pad = 12 * scale;
            GUI.Label(new Rect(card.x + pad, card.y + 8 * scale, width - pad * 2, 21 * scale),
                ImHuman.Localization.UiLocale.T("GHID DE BORD   ") + (tipIndex + 1) + "/" + Tips.Length, subtitle);
            GUI.Label(new Rect(card.x + pad, card.y + 30 * scale, width - pad * 2, 22 * scale),
                ImHuman.Localization.UiLocale.T(tip.title), new GUIStyle(body) { fontStyle = FontStyle.Bold });
            var copy = new GUIStyle(body) { fontSize = Mathf.Clamp(Mathf.RoundToInt(14 * scale), 11, 17) };
            GUI.Label(new Rect(card.x + pad, card.y + 54 * scale, width - pad * 2, 70 * scale), ImHuman.Localization.UiLocale.T(tip.text), copy);
            var next = new Rect(card.xMax - pad - 32 * scale, card.yMax - 30 * scale, 32 * scale, 22 * scale);
            if (MenuButton(new Rect(next.x - 38 * scale, next.y, next.width, next.height), "‹", button, secondary: true))
                tipIndex = (tipIndex + Tips.Length - 1) % Tips.Length;
            if (MenuButton(next, "›", button, secondary: true)) tipIndex = (tipIndex + 1) % Tips.Length;
        }

        private void DrawPartyDock(Rect area, string leader)
        {
            GUILayout.BeginArea(area);
            GUILayout.BeginVertical(partyPanel);
            partyPanelScroll = GUILayout.BeginScrollView(partyPanelScroll, GUILayout.MaxHeight(Mathf.Max(30, area.height - 22)));
            GUILayout.Label(ImHuman.Localization.UiLocale.T("ECHIPAJUL TĂU"), CrewUiTheme.Text(22, true));
            GUILayout.Label((party.Count(member => member.Joined) + 1) + ImHuman.Localization.UiLocale.T(" / 3 locuri ocupate · party de probă"), CrewUiTheme.Text(12, false, CrewUiTheme.Muted));
            GUILayout.Space(4);
            GUILayout.BeginVertical(memberCard);
            DrawPartyIdentity(leader, ImHuman.Localization.UiLocale.T("LIDER · TU"), true);
            GUILayout.EndVertical();
            for (int i = 0; i < 2; i++)
            {
                if (i < party.Count) DrawMember(party[i]);
                else if (MenuLayoutButton(ImHuman.Localization.UiLocale.T("+  Invită un prieten"), settingsTab, GUILayout.Height(28)))
                    inviteOpen = !inviteOpen;
            }
            if (inviteOpen && party.Count < 2) DrawInvite(leader);
            GUILayout.Space(9);
            DrawPartyChat(leader);
            GUILayout.EndScrollView();
            GUILayout.EndVertical();
            GUILayout.EndArea();
        }

        private void DrawMember(PartyMember member)
        {
            GUILayout.BeginVertical(memberCard);
            DrawPartyIdentity(member.Name, member.Joined ? ImHuman.Localization.UiLocale.T("ÎN ECHIPĂ (SIMULAT)") : ImHuman.Localization.UiLocale.T("INVITAȚIE ÎN AȘTEPTARE"), member.Joined);
            GUILayout.BeginHorizontal();
            if (!member.Joined && MenuLayoutButton(ImHuman.Localization.UiLocale.T("Acceptă de probă"), settingsTab, GUILayout.Height(24)))
            {
                member.Joined = true;
                AddPartyMessage(ImHuman.Localization.UiLocale.T("Sistem: ") + member.Name + ImHuman.Localization.UiLocale.T(" a intrat în echipă (simulat)."));
            }
            bool remove = MenuLayoutButton(member.Joined ? ImHuman.Localization.UiLocale.T("Scoate") : ImHuman.Localization.UiLocale.T("Anulează"), settingsTab,
                GUILayout.Width(76), GUILayout.Height(24));
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();
            if (remove)
            {
                party.Remove(member);
                if (member.Joined) AddPartyMessage(ImHuman.Localization.UiLocale.T("Sistem: ") + member.Name + ImHuman.Localization.UiLocale.T(" a ieșit din echipă."));
            }
        }

        private void DrawInvite(string leader)
        {
            GUILayout.Space(4);
            inviteName = Field(ImHuman.Localization.UiLocale.T("Nickname prieten"), inviteName, 32);
            if (partyError != null) Label(partyError);
            if (!MenuLayoutButton(ImHuman.Localization.UiLocale.T("Invită de probă"), primary, GUILayout.Height(29))) return;
            string name = inviteName.Trim();
            if (name.Length == 0 || name.Any(char.IsControl))
            {
                partyError = ImHuman.Localization.UiLocale.T("Scrie nickname-ul prietenului.");
                return;
            }
            if (string.Equals(name, leader, StringComparison.OrdinalIgnoreCase) ||
                party.Any(member => string.Equals(member.Name, name, StringComparison.OrdinalIgnoreCase)))
            {
                partyError = ImHuman.Localization.UiLocale.T("Numele este deja în echipă sau în lista de invitații.");
                return;
            }
            party.Add(new PartyMember { Name = name });
            inviteName = "";
            partyError = null;
            inviteOpen = false;
        }

        private void DrawPartyIdentity(string name, string status, bool joined)
        {
            GUILayout.BeginVertical();
            Label(name);
            var badge = new GUIStyle(subtitle);
            badge.normal.textColor = joined ? new Color(.52f, .92f, .68f) : new Color(1f, .78f, .47f);
            GUILayout.Label("●  " + status, badge);
            GUILayout.EndVertical();
        }

        private void DrawPartyChat(string leader)
        {
            GUILayout.Label(ImHuman.Localization.UiLocale.T("CHAT DE ECHIPĂ"), subtitle);
            partyChatScroll = GUILayout.BeginScrollView(partyChatScroll, GUILayout.Height(82));
            if (partyChat.Count == 0) Label("Sistem: bine ai venit în Party.");
            foreach (string line in partyChat) Label(line);
            GUILayout.EndScrollView();
            GUILayout.BeginHorizontal();
            const string partyInput = "Party chat message";
            bool submit = ConsumeChatEnter(partyInput);
            GUI.SetNextControlName(partyInput);
            partyDraft = GUILayout.TextField(partyDraft, 200, input, GUILayout.Height(34), GUILayout.ExpandWidth(true));
            if (string.IsNullOrEmpty(partyDraft) && GUI.GetNameOfFocusedControl() != partyInput)
                CrewUiTheme.Placeholder(GUILayoutUtility.GetLastRect(), ImHuman.Localization.UiLocale.T("Scrie echipajului…"));
            const string sendLabel = "Trimite";
            float sendWidth = Mathf.Ceil(primary.CalcSize(new GUIContent(sendLabel)).x) + 12;
            bool send = MenuLayoutButton(sendLabel, primary, GUILayout.Width(sendWidth), GUILayout.Height(34));
            GUILayout.EndHorizontal();
            if ((!send && !submit) || string.IsNullOrWhiteSpace(partyDraft)) return;
            AddPartyMessage(leader + ": " + partyDraft.Trim());
            partyDraft = "";
        }

        private void AddPartyMessage(string line)
        {
            if (partyChat.Count == 20) partyChat.Dequeue();
            partyChat.Enqueue(line);
            partyChatScroll.y = float.MaxValue;
        }

        internal void End()
        {
            GUILayout.EndVertical();
            GUILayout.EndArea();
            GUI.matrix = previousMatrix;
        }

        internal ShipAudioDirector ClickAudio { get; set; }

        private bool MenuButton(Rect rect, string label, GUIStyle style, bool secondary = false)
        {
            if (!GUI.Button(rect, ImHuman.Localization.UiLocale.T(label), style)) return false;
            if (secondary)
            {
                ClickAudio?.GameClick();
                return true;
            }
            ClickAudio?.MenuClick();
            return true;
        }

        private bool MenuLayoutButton(string label, GUIStyle style, params GUILayoutOption[] options)
        {
            if (!GUILayout.Button(ImHuman.Localization.UiLocale.T(label), style, options)) return false;
            ClickAudio?.MenuClick();
            return true;
        }

        internal bool Button(string label, bool accent = false, bool playClick = true)
        {
            if (!GUILayout.Button(ImHuman.Localization.UiLocale.T(label), accent ? primary : button, GUILayout.Height(40))) return false;
            if (playClick) ClickAudio?.MenuClick();
            return true;
        }

        internal void Label(string value) => GUILayout.Label(ImHuman.Localization.UiLocale.T(value), body);

        internal int Choice(string label, int index, string[] choices)
        {
            index = Mathf.Clamp(index, 0, choices.Length - 1);
            const float rowHeight = 32;
            var rowText = new GUIStyle(body) { alignment = TextAnchor.MiddleLeft,
                margin = new RectOffset(), padding = new RectOffset(), wordWrap = false };
            var arrow = new GUIStyle(button) { alignment = TextAnchor.MiddleCenter,
                margin = new RectOffset(), padding = new RectOffset() };
            GUILayout.BeginHorizontal(GUILayout.Height(rowHeight));
            GUILayout.Label(label, rowText, GUILayout.Width(120), GUILayout.Height(rowHeight));
            if (GUILayout.Button("‹", arrow, GUILayout.Width(34), GUILayout.Height(rowHeight)))
            {
                index = (index + choices.Length - 1) % choices.Length;
                ClickAudio?.GameClick();
            }
            var value = new GUIContent(ImHuman.Localization.UiLocale.T(choices[index]), $"{index + 1} / {choices.Length}");
            GUILayout.Space(5);
            GUILayout.Label(value, rowText, GUILayout.Height(rowHeight));
            if (GUILayout.Button("›", arrow, GUILayout.Width(34), GUILayout.Height(rowHeight)))
            {
                index = (index + 1) % choices.Length;
                ClickAudio?.GameClick();
            }
            GUILayout.EndHorizontal();
            GUILayout.Space(5);
            return index;
        }

        internal string Field(string label, string value, int limit)
        {
            Label(label);
            return GUILayout.TextField(value, limit, input, GUILayout.Height(33));
        }

        internal string PasswordField(string label, string value, int limit)
        {
            Label(label);
            return GUILayout.PasswordField(value, '•', limit, input, GUILayout.Height(33));
        }

        internal int SettingsTabs(int selected)
        {
            GUILayout.BeginHorizontal();
            string[] names = { ImHuman.Localization.UiLocale.T("Audio"), ImHuman.Localization.UiLocale.T("Joc"), ImHuman.Localization.UiLocale.T("Conexiune") };
            for (int i = 0; i < names.Length; i++)
                if (MenuLayoutButton(ImHuman.Localization.UiLocale.T(names[i]), selected == i ? selectedTab : settingsTab, GUILayout.Height(34)))
                {
                    if (selected != i)
                    {
                        dropdownOpen = false;
                        settingsScroll = Vector2.zero;
                    }
                    selected = i;
                }
            GUILayout.EndHorizontal();
            GUILayout.Space(16);
            return selected;
        }

        internal void BeginSettingsSection(string heading, string description)
        {
            settingsScroll = GUILayout.BeginScrollView(settingsScroll, GUILayout.Height(218));
            GUILayout.Label(ImHuman.Localization.UiLocale.T(heading), subtitle);
            Label(description);
            GUILayout.Space(10);
        }

        internal void EndSettingsSection()
        {
            GUILayout.EndScrollView();
            GUILayout.Space(12);
        }

        internal void ResetSettingsPanel()
        {
            dropdownOpen = false;
            settingsScroll = Vector2.zero;
        }

        internal int Dropdown(string label, int selected, string[] choices)
        {
            Label(label);
            bool open = dropdownOpen && dropdownLabel == label;
            if (Button(ImHuman.Localization.UiLocale.T(choices[selected]) + (open ? "   ▴" : "   ▾")))
            { dropdownOpen = !open; dropdownLabel = label; open = dropdownOpen; }
            if (!open) return selected;
            for (int i = 0; i < choices.Length; i++)
                if (MenuLayoutButton(ImHuman.Localization.UiLocale.T(choices[i]), i == selected ? selectedTab : settingsTab, GUILayout.Height(28)))
                {
                    dropdownOpen = false;
                    return i;
                }
            return selected;
        }

        internal void Audio(ShipAudioDirector audio)
        {
            if (audio == null) return;
            float music = Volume(ImHuman.Localization.UiLocale.T("Muzică"), audio.MusicVolume);
            float ambient = Volume(ImHuman.Localization.UiLocale.T("Ambient"), audio.AmbientVolume);
            float effects = Volume(ImHuman.Localization.UiLocale.T("Efecte"), audio.EffectsVolume);
            if (music != audio.MusicVolume || ambient != audio.AmbientVolume || effects != audio.EffectsVolume)
                audio.SetVolumes(music, ambient, effects);
        }

        private float Volume(string label, float value)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, body);
            GUILayout.Label(Mathf.RoundToInt(value * 100) + "%", body, GUILayout.Width(46));
            GUILayout.EndHorizontal();
            value = GUILayout.HorizontalSlider(value, 0, 1, sliderTrack, sliderThumb);
            GUILayout.Space(10);
            return value;
        }

        internal void Lobby(WirePayload room, string selfId, double countdownEnd)
        {
            int connected = room.members?.Count(member => member.connected) ?? 0;
            Label(ImHuman.Localization.UiLocale.T("Camera ") + room.roomId + "   •   " + connected + " / " + room.maxPlayers + ImHuman.Localization.UiLocale.T(" conectați"));
            if (room.phase == "COUNTDOWN")
            {
                double seconds = Math.Ceiling(Math.Max(0, countdownEnd - Time.realtimeSinceStartupAsDouble));
                GUILayout.Label(seconds > 0 ? ImHuman.Localization.UiLocale.T("ÎMBARCARE ÎN") : ImHuman.Localization.UiLocale.T("PREGĂTIM NAVA"), subtitle);
                if (seconds > 0) GUILayout.Label(seconds.ToString("00") + " s", CrewUiTheme.Text(42, true));
            }
            else Label("Așteptăm al doilea jucător.");
            Label("3 runde · 3 adversari · un buletin pentru respondenții eligibili.");
            foreach (var member in room.members ?? Array.Empty<CrewMember>())
            {
                GUILayout.BeginVertical(memberCard);
                GUILayout.Label(member.displayName + (member.participantId == selfId ? ImHuman.Localization.UiLocale.T("  ·  tu") : ""), CrewUiTheme.Text(20, true));
                GUILayout.Label(member.connected ? ImHuman.Localization.UiLocale.T("● Conectat") : ImHuman.Localization.UiLocale.T("○ Reconectare…"), CrewUiTheme.Text(12, false,
                    member.connected ? CrewUiTheme.Accent : CrewUiTheme.Warning));
                GUILayout.EndVertical();
            }

        }

        internal GUIStyle HologramPanel { get { EnsureStyles(); return partyPanel; } }
        internal GUIStyle ChatInput { get { EnsureStyles(); return input; } }

        internal bool PanelButton(string text, bool selected, params GUILayoutOption[] options)
        {
            EnsureStyles();
            return MenuLayoutButton(text, selected ? selectedTab : settingsTab, options);
        }

        internal static bool ConsumeChatEnter(string field)
        {
            var current = Event.current;
            if (current.type != EventType.KeyDown || GUI.GetNameOfFocusedControl() != field ||
                (current.keyCode != KeyCode.Return && current.keyCode != KeyCode.KeypadEnter)) return false;
            current.Use();
            return true;
        }

        private void EnsureStyles()
        {
            if (panel != null) return;
            panel = CrewUiTheme.Panel("panel", 24);
            partyPanel = CrewUiTheme.Panel("panel-header", 19);
            memberCard = CrewUiTheme.Panel("surface", 12);
            title = CrewUiTheme.Text(36, true);
            subtitle = CrewUiTheme.Text(13, true, CrewUiTheme.Accent);
            body = CrewUiTheme.Text(15);
            input = CrewUiTheme.Input();
            button = CrewUiTheme.Button();
            primary = CrewUiTheme.Button(true, 21);
            winPanel = CrewUiTheme.Panel("panel-header");
            losePanel = CrewUiTheme.Panel("panel-header");
            winTitle = new GUIStyle(title) { fontSize = 48, alignment = TextAnchor.MiddleCenter };
            winTitle.normal.textColor = new Color(.5f, 1f, .72f);
            loseTitle = new GUIStyle(winTitle);
            loseTitle.normal.textColor = new Color(1f, .53f, .6f);
            settingsTab = new GUIStyle(button) { fontSize = 15 };
            selectedTab = new GUIStyle(settingsTab);
            selectedTab.normal.background = CrewUiTheme.Texture("button-active");
            selectedTab.normal.textColor = CrewUiTheme.Accent;
            sliderTrack = CrewUiTheme.SliderTrack();
            sliderThumb = CrewUiTheme.SliderThumb();
        }

        internal void Release()
        {
            // Imported theme assets are shared Resources, not textures owned by a menu instance.
        }
    }
}








