using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ImHuman.Online
{
    internal sealed class ShipCommunication : IDisposable
    {
        private const string InputName = "Crew chat message";
        private readonly ShipVoice voice;
        private readonly Queue<WirePayload> messages = new();
        private readonly HashSet<string> messageIds = new();
        private readonly float[] decodedVoice = new float[VoiceWire.Samples];
        private ShipSession session;
        private string roomId, matchId, turnId, draft = "";
        private Vector2 scroll;
        private bool expanded = true, typing, clearFocus, teamTab;
        private bool voteLayout, beforeVoteExpanded;

        internal bool IsTyping => typing;
        internal void SetVoteLayout(bool value)
        {
            if (value == voteLayout) return;
            if (value) { beforeVoteExpanded = expanded; expanded = false; }
            else expanded = beforeVoteExpanded;
            voteLayout = value;
        }

        internal ShipCommunication(Transform host) { voice = new ShipVoice(host); }

        internal void Bind(ShipSession value)
        {
            if (session == value) return;
            if (session != null)
            {
                session.ChatReceived -= ReceiveChat;
                session.VoiceReceived -= ReceiveVoice;
            }
            session = value;
            if (session != null)
            {
                session.ChatReceived += ReceiveChat;
                session.VoiceReceived += ReceiveVoice;
            }
            RefreshChannel();
        }

        private void RefreshChannel()
        {
            string nextRoom = session?.Room?.roomId;
            string nextMatch = session?.Room?.matchId ?? "";
            string nextTurn = session?.Room?.match?.turnId;
            if (nextRoom == roomId && nextMatch == matchId && nextTurn == turnId) return;
            turnId = nextTurn;
            roomId = nextRoom;
            matchId = nextMatch;
            messages.Clear();
            messageIds.Clear();
            draft = "";
            scroll = Vector2.zero;
            typing = false;
            teamTab = false;
            clearFocus = true;
            voice.SetChannel(roomId, matchId);
        }

        private void ReceiveChat(WirePayload message)
        {
            RefreshChannel();
            if (message.channel == "TEAM" && session?.Room?.match is ShipMatch current &&
                !Array.Exists(current.participants ?? Array.Empty<CrewMember>(), person => person.participantId == message.senderId)) return;
            if (string.IsNullOrEmpty(message.messageId) || !messageIds.Add(message.messageId)) return;
            if (messages.Count >= 40) messageIds.Remove(messages.Dequeue().messageId);
            messages.Enqueue(message);
            scroll.y = float.MaxValue;
        }

        private void ReceiveVoice(byte[] frame)
        {
            RefreshChannel();
            if (session?.Room?.match is ShipMatch match)
            {
                string sender;
                if (!VoiceWire.TryHeader(roomId, matchId, out var header) ||
                    !VoiceWire.TryDecode(header, frame, out sender, decodedVoice) ||
                    !Array.Exists(match.participants ?? Array.Empty<CrewMember>(), member => member.participantId == sender))
                    return;
            }
            voice.Receive(frame);
        }

        internal void Tick(bool terminalTyping)
        {
            RefreshChannel();
            if (session == null) return;
            if (!session.VoiceReady || !session.Ready) voice.ClearAudio();
            voice.Tick(session, typing || terminalTyping);
        }

        internal void StopCapture() => voice.StopCapture();

        internal void Draw(WirePayload room, ShipFrontMenu menu)
        {
            if (clearFocus)
            {
                if (GUI.GetNameOfFocusedControl() == InputName) GUI.FocusControl(null);
                clearFocus = false;
            }

            float width = Mathf.Min(350, Screen.width * .46f);
            float top = voteLayout ? Screen.height - 190 : 110;
            float height = Mathf.Max(180, Mathf.Min(343, Screen.height - top - 22));
            GUILayout.BeginArea(new Rect(Screen.width - width - 15, top, width, height));
            GUILayout.BeginVertical(menu.HologramPanel);
            bool inMatch = !string.IsNullOrEmpty(room.matchId);
            if (menu.PanelButton(ImHuman.Localization.UiLocale.T("Comunicare") + (expanded ? "   ▾" : "   ▸"), false))
            {
                expanded = !expanded;
                if (!expanded && GUI.GetNameOfFocusedControl() == InputName) GUI.FocusControl(null);
            }

            GUILayout.BeginHorizontal();
            GUILayout.Label(Presentation.CrewUiTheme.Texture("icon-audio"), GUILayout.Width(18), GUILayout.Height(18));
            GUILayout.Label(voice.Recording ? ImHuman.Localization.UiLocale.T("● Microfon activ") :
                voice.Error ?? (session.VoiceReady ? ImHuman.Localization.UiLocale.T("Ține F ca să vorbești") : ImHuman.Localization.UiLocale.T("Voce indisponibilă")),
                Presentation.CrewUiTheme.Text(12, false, voice.Recording ? Presentation.CrewUiTheme.Accent : Presentation.CrewUiTheme.Muted));
            GUILayout.EndHorizontal();
            if (expanded)
            {
                GUILayout.BeginHorizontal();
                if (menu.PanelButton(ImHuman.Localization.UiLocale.T("Toți"), !teamTab)) { teamTab = false; scroll.y = float.MaxValue; }
                GUI.enabled = inMatch;
                if (menu.PanelButton(ImHuman.Localization.UiLocale.T("Echipa"), teamTab)) { teamTab = true; scroll.y = float.MaxValue; }
                GUI.enabled = true;
                GUILayout.EndHorizontal();
                DrawRoster(room, menu);
                scroll = GUILayout.BeginScrollView(scroll, GUILayout.ExpandHeight(true));
                var messageStyle = new GUIStyle(GUI.skin.label) { richText = false, wordWrap = true };
                foreach (var message in messages)
                {
                    bool teamMessage = message.channel == "TEAM";
                    if (teamTab && !teamMessage) continue;
                    messageStyle.normal.textColor = teamMessage ? new Color(.38f, .84f, 1f) : new Color(.89f, .96f, 1f);
                    GUILayout.Label((teamMessage ? ImHuman.Localization.UiLocale.T("[Echipă] ") : "") + message.senderName + ": " + message.text, messageStyle);
                }
                GUILayout.EndScrollView();
                GUILayout.BeginHorizontal();
                bool submit = ShipFrontMenu.ConsumeChatEnter(InputName);
                GUI.SetNextControlName(InputName);
                draft = GUILayout.TextField(draft, 300, menu.ChatInput, GUILayout.Height(30), GUILayout.ExpandWidth(true));
                if (string.IsNullOrEmpty(draft) && GUI.GetNameOfFocusedControl() != InputName)
                    Presentation.CrewUiTheme.Placeholder(GUILayoutUtility.GetLastRect(), ImHuman.Localization.UiLocale.T("Scrie un mesaj…"));
                bool previous = GUI.enabled;
                GUI.enabled = previous && session.Ready && !session.Busy && !string.IsNullOrWhiteSpace(draft);
                bool clicked = menu.PanelButton("Trimite", true, GUILayout.Width(88));
                if ((clicked || submit) && GUI.enabled && session.SendChat(draft, inMatch && !teamTab))
                    draft = "";
                GUI.enabled = previous;
                GUILayout.EndHorizontal();
                if (session.ChatError != null)
                    GUILayout.Label(session.ChatError == "STALE_CHANNEL" ? ImHuman.Localization.UiLocale.T("Canal schimbat. Trimite din nou.") :
                        ImHuman.Localization.UiLocale.T("Mesajul a fost refuzat (") + session.ChatError + ").");
            }
            typing = expanded && GUI.GetNameOfFocusedControl() == InputName;
            if (typing) voice.StopCapture();
            GUILayout.EndVertical();
            GUILayout.EndArea();
        }

        private void DrawRoster(WirePayload room, ShipFrontMenu menu)
        {
            var match = room.match;
            var people = room.members ?? Array.Empty<CrewMember>();
            string selfId = session.ParticipantId;
            bool inMatch = !string.IsNullOrEmpty(room.matchId) && match != null;
            if (inMatch)
            {
                selfId = match.selfId;
                var participants = match.participants ?? Array.Empty<CrewMember>();
                string team = participants.FirstOrDefault(p => p.participantId == selfId)?.team;
                people = string.IsNullOrEmpty(team) ? Array.Empty<CrewMember>() :
                    participants.Where(p => p.team == team && p.identity == "HUMAN").ToArray();
            }

            foreach (var person in people)
            {
                if ((!inMatch && !person.connected) || string.IsNullOrEmpty(person.participantId)) continue;
                bool self = person.participantId == selfId;
                GUILayout.BeginHorizontal();
                GUILayout.Label(person.displayName + (voice.IsSpeaking(person.participantId) || self && voice.Recording ? "  ●" : "") +
                    (self ? ImHuman.Localization.UiLocale.T(" (tu)") : ""));
                if (!self && menu.PanelButton(voice.IsMuted(person.participantId) ? ImHuman.Localization.UiLocale.T("Unmute") : ImHuman.Localization.UiLocale.T("Mute"), false, GUILayout.Width(72)))
                    voice.ToggleMute(person.participantId);
                GUILayout.EndHorizontal();
            }
        }

        public void Dispose()
        {
            Bind(null);
            voice.Dispose();
        }
    }
}
