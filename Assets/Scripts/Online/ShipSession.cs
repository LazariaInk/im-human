using System;
using UnityEngine;

namespace ImHuman.Online
{
    internal sealed class ShipSession : IDisposable
    {
        private readonly Uri address;
        private readonly string credential;
        private readonly ShipProfile profile;
        private bool profileConfirmed;
        private ShipSocket socket;
        private string token, pendingId, pendingType, roomId;
        private double now, deadline, reconnectAt;
        private double backoff = .5;
        private bool stopped;
        private bool recoverMembership = true;
        internal string ParticipantId { get; private set; }
        internal string Language { get; private set; }
        internal string Status { get; private set; } = "Conectare...";
        internal WirePayload Room { get; private set; }
        internal RoomListing[] Servers { get; private set; } = Array.Empty<RoomListing>();
        internal bool Busy => pendingId != null;
        internal bool Ready { get; private set; }
        internal bool VoiceReady { get; private set; }
        internal string ChatError { get; private set; }
        internal event Action<WirePayload> ChatReceived;
        internal event Action<byte[]> VoiceReceived;
        internal bool Stopped => stopped;
        internal bool JoiningRoom => Room == null && roomId != null;
        internal double CountdownEnd { get; private set; }
        internal ShipPhaseClock PhaseClock { get; } = new();
        internal bool CanSubmitText => PhaseClock.CanSubmit(now);
        private string sceneConfirmation, sceneError;
        internal string SceneError => Room?.phase == "LOADING" && sceneConfirmation == SceneKey() ? sceneError : null;
        private string phaseNotice;
        private double noticeUntil;
        internal string PhaseNotice => now < noticeUntil ? ImHuman.Localization.UiLocale.T(phaseNotice) : null;

        internal ShipSession(Uri address, string credential, string language, ShipProfile profile)
        {
            this.address = address;
            this.credential = credential;
            this.profile = profile;
            Language = language;
        }

        internal void Tick(double time)
        {
            now = time;
            if (stopped) return;
            if (socket == null && now >= reconnectAt) socket = new ShipSocket(address);
            while (socket != null && socket.Events.TryDequeue(out var evt))
            {
                switch (evt.kind)
                {
                    case ShipSocket.Kind.Connected:
                        if (token == null) Send("AUTH_DEV", new NamePayload { displayName = credential });
                        else Send("RESUME", new TokenPayload { token = token });
                        break;
                    case ShipSocket.Kind.Text:
                        Process(evt.text);
                        break;
                    case ShipSocket.Kind.Voice:
                        if (VoiceReady) VoiceReceived?.Invoke(evt.voice);
                        break;
                    case ShipSocket.Kind.Disconnected:
                        Reconnect("Conexiune intrerupta. Reconectare...");
                        break;
                }
            }
            if (Busy && now >= deadline) Reconnect("Serverul nu a confirmat comanda. Resincronizare...");
        }

        private void Process(string text)
        {
            WireMessage message;
            try { message = ShipWireJson.Decode(text); }
            catch (ArgumentException) { return; }
            if (message?.v != 1 || message.payload == null) return;
            if (message.type == "ROOM_STATE")
            {
                // Reauthentication can restore existing server membership before a local JOIN.
                // Lobby uses session IDs; an active match omits members and projects selfId instead.
                if (recoverMembership && string.IsNullOrEmpty(roomId) && !string.IsNullOrEmpty(ParticipantId) &&
                    !string.IsNullOrEmpty(message.payload.roomId) &&
                    ContainsLocalMembership(message.payload, ParticipantId))
                {
                    roomId = message.payload.roomId;
                    Debug.Log("Restored room membership from server snapshot: " + roomId);
                }
                if (!string.IsNullOrEmpty(roomId) && roomId == message.payload.roomId) Apply(message.payload);
                return;
            }

            if (message.type == "CHAT_MESSAGE")
            {
                var chat = message.payload;
                if (Room != null && chat.roomId == Room.roomId &&
                    (chat.matchId ?? "") == (Room.matchId ?? "") &&
                     (string.IsNullOrEmpty(Room.matchId) ? chat.channel == "LOBBY" : chat.channel is "TEAM" or "ALL"))
                    ChatReceived?.Invoke(chat);
                return;
            }

            if (!Busy || message.requestId != pendingId) return;
            string command = pendingType;
            pendingId = pendingType = null;
            if (message.type == "ERROR")
            {
                string code = message.payload.code ?? "ERROR";
                Status = code;
                if (command is "SEND_CHAT" or "SEND_PUBLIC_CHAT") ChatError = code;
                if (code == "SESSION_IN_USE") Reconnect("Sesiunea veche se inchide. Reconectare...");
                else if (code == "UNAUTHENTICATED" && command != "AUTH_DEV")
                {
                    token = roomId = ParticipantId = null;
                    profileConfirmed = false;
                    Room = null;
                    PhaseClock.Apply(null, now);
                    Reconnect("Sesiune expirata. Reautentificare...");
                }
                else if (command == "AUTH_DEV" || command == "RESUME" || command == "SET_PROFILE") { Dispose(); Status = code; }
                else if (command == "SCENE_LOADED") { sceneError = code; Sync(); }
                else if (command == "JOIN_ROOM") { roomId = null; Room = null; }
                else if (code is "PHASE_EXPIRED" or "INVALID_PHASE")
                {
                    phaseNotice = "Timpul fazei s-a încheiat. Sincronizăm…";
                    noticeUntil = now + 5;
                    Sync();
                }
                else if (code == "STALE_TURN" || code == "STALE_CHANNEL") Sync();
                else if (command == "SET_VOICE") FinishHandshake();
                else if (command == "SYNC" && (code == "NOT_IN_ROOM" || code == "ROOM_NOT_FOUND"))
                {
                    roomId = null; Room = null; Ready = true;
                    ListRooms();
                }
                return;
            }
            if (message.type != "ACK") return;

            var payload = message.payload;
            Status = "Conectat";
            switch (command)
            {
                case "AUTH_DEV":
                case "RESUME":
                    if (command == "AUTH_DEV")
                    {
                        token = payload.token;
                        profileConfirmed = false;
                    }
                    ParticipantId = payload.participantId;
                    if (profileConfirmed) SetLanguage();
                    else Send("SET_PROFILE", profile);
                    break;
                case "SET_PROFILE":
                    profileConfirmed = true;
                    SetLanguage();
                    break;
                case "SET_LANGUAGE":
                    Apply(payload);
                    Send("SET_VOICE", new VoicePayload { enabled = true });
                    break;
                case "SET_VOICE":
                    VoiceReady = payload.enabled;
                    FinishHandshake();
                    break;
                case "SEND_PUBLIC_CHAT":
                case "SEND_CHAT":
                    ChatError = null;
                    break;
                case "SYNC":
                    Ready = true; backoff = .5;
                    Apply(payload);
                    break;
                case "LIST_SERVERS":
                    Ready = true; backoff = .5;
                    Servers = payload.servers ?? Array.Empty<RoomListing>();
                    break;
                case "CREATE_ROOM":
                case "JOIN_ROOM":
                    roomId = payload.roomId;
                    Apply(payload);
                    break;
                case "LEAVE_ROOM":
                    recoverMembership = false;
                    roomId = null;
                    Room = null;
                    PhaseClock.Apply(null, now);
                    break;
                default:
                    Apply(payload);
                    break;
            }
        }

        internal bool SendChat(string text, bool publicChat)
        {
            if (!Ready || Busy || Room == null || string.IsNullOrWhiteSpace(text) || text.Length > 300) return false;
            foreach (char character in text)
                if (char.IsControl(character)) return false;
            ChatError = null;
            text = text.Trim();
            string payload = string.IsNullOrEmpty(Room.matchId)
                ? "{\"matchId\":null," + JsonUtility.ToJson(new LobbyChatPayload { roomId = Room.roomId, text = text }).Substring(1)
                : JsonUtility.ToJson(new MatchChatPayload { roomId = Room.roomId, matchId = Room.matchId, text = text });
            SendJson(publicChat ? "SEND_PUBLIC_CHAT" : "SEND_CHAT", payload);
            return true;
        }

        internal void SendVoice(byte[] frame)
        {
            if (VoiceReady && Ready && Room != null && socket != null) _ = socket.SendVoice(frame);
        }

        private void FinishHandshake()
        {
            if (roomId == null) { Ready = true; ListRooms(); }
            else Sync();
        }

        private void SetLanguage() => Send("SET_LANGUAGE", new LanguagePayload { language = Language });

        private void Apply(WirePayload payload)
        {
            if (string.IsNullOrEmpty(payload.roomId) || payload.roomId != roomId ||
                (Room != null && payload.revision < Room.revision)) return;
            if (Room?.roomId != payload.roomId || (Room?.matchId ?? "") != (payload.matchId ?? "")) ChatError = null;
            Room = payload;
            PhaseClock.Apply(payload, now);
            if (DateTimeOffset.TryParse(payload.startsAt, out var start) &&
                DateTimeOffset.TryParse(payload.serverTime, out var serverTime))
                CountdownEnd = now + Math.Max(0, (start - serverTime).TotalSeconds);
        }

        internal static bool ContainsLocalMembership(WirePayload payload, string participantId)
        {
            if (payload == null || string.IsNullOrEmpty(participantId)) return false;
            if (Array.Exists(payload.members ?? Array.Empty<CrewMember>(),
                member => member != null && member.participantId == participantId)) return true;
            // selfId is a server-authored, per-recipient public ID, rotated at blackout.
            var match = payload.match;
            return !string.IsNullOrEmpty(payload.matchId) && !string.IsNullOrEmpty(match?.selfId) &&
                Array.Exists(match.participants ?? Array.Empty<CrewMember>(),
                    member => member != null && member.participantId == match.selfId && member.identity == "HUMAN");
        }

        private void Reconnect(string status)
        {
            Ready = false;
            // The server forgets a loading confirmation when the connection drops.
            RetryScene();
            VoiceReady = false;
            ChatError = null;
            pendingId = pendingType = null;
            socket?.Dispose();
            socket = null;
            Status = status;
            reconnectAt = now + backoff;
            backoff = Math.Min(5, backoff * 2);
        }

        internal void ListRooms() => Send("LIST_SERVERS", new EmptyPayload());
        internal void Leave()
        {
            if (Ready && Room != null) Send("LEAVE_ROOM", new RoomPayload { roomId = roomId });
        }
        internal void Join(string id)
        {
            if (!Ready || Busy || roomId != null) return;
            // Remember the attempted room so RESUME/SYNC can settle an unconfirmed JOIN.
            roomId = id;
            Send("JOIN_ROOM", new RoomPayload { roomId = id });
        }
        internal void Sync()
        {
            if (roomId != null) Send("SYNC", new RoomPayload { roomId = roomId });
        }

        private string SceneKey() => Room?.match == null ? null : Room.matchId + "/" + Room.match.sceneId;

        // Call only after the scene is loaded and initialized. Sends once per match and connection.
        internal void ConfirmScene()
        {
            if (!Ready || Busy || Room?.phase != "LOADING" || Room.match?.loading == null || Room.match.loading.ownReady ||
                sceneConfirmation == SceneKey()) return;
            sceneConfirmation = SceneKey();
            Send("SCENE_LOADED", new ScenePayload { roomId = roomId, matchId = Room.matchId, sceneId = Room.match.sceneId });
        }

#if UNITY_EDITOR
        internal void DropForTest() => Reconnect("Test");
#endif

        internal void RetryScene() => sceneConfirmation = sceneError = null;

        internal void TurnCommand(string command, string value = null)
        {
            if (!Ready || Room?.match == null || string.IsNullOrEmpty(Room.matchId) || command == "CAST_VOTE") return;
            if (command is "ASK_QUESTION" or "SUBMIT_ANSWER" && !CanSubmitText) return;
            string matchId = Room.matchId, turnId = Room.match.turnId;
            if (command == "ASK_QUESTION" || command == "SUBMIT_ANSWER")
                Send(command, new TextPayload { roomId = roomId, matchId = matchId, turnId = turnId, text = value });
            else
                Send(command, new TurnPayload { roomId = roomId, matchId = matchId, turnId = turnId });
        }

        internal bool CastBallot(VoteChoice[] votes)
        {
            if (!Ready || Busy || Room?.phase != "VOTE" || Room.match?.ownVotes?.Length > 0 ||
                !ShipBallotRules.Complete(Room.match.respondents, votes)) return false;
            Send("CAST_VOTE", new BallotPayload { roomId = roomId, matchId = Room.matchId, turnId = Room.match.turnId, votes = votes });
            return true;
        }

        private void Send<T>(string command, T payload) => SendJson(command, JsonUtility.ToJson(payload));

        private void SendJson(string command, string payload)
        {
            if (socket == null || Busy) return;
            pendingId = Guid.NewGuid().ToString("N");
            pendingType = command;
            deadline = now + 8;
            string json = "{\"v\":1,\"type\":\"" + command + "\",\"requestId\":\"" +
                          pendingId + "\",\"payload\":" + payload + "}";
            _ = socket.Send(json);
        }

        public void Dispose()
        {
            PhaseClock.Apply(null, now);
            stopped = true;
            Ready = false;
            VoiceReady = false;
            ChatError = null;
            pendingId = pendingType = null;
            socket?.Dispose();
            socket = null;
        }

        [Serializable] private struct VoicePayload { public bool enabled; }
        [Serializable] private struct LobbyChatPayload { public string roomId, text; }
        [Serializable] private struct MatchChatPayload { public string roomId, matchId, text; }
        [Serializable] private struct EmptyPayload { }
        [Serializable] private struct NamePayload { public string displayName; }
        [Serializable] private struct TokenPayload { public string token; }
        [Serializable] private struct LanguagePayload { public string language; }
        [Serializable] private struct RoomPayload { public string roomId; }
        [Serializable] private struct ScenePayload { public string roomId, matchId, sceneId; }
        [Serializable] private struct TurnPayload { public string roomId, matchId, turnId; }
        [Serializable] private struct TextPayload { public string roomId, matchId, turnId, text; }
        [Serializable] private struct BallotPayload { public string roomId, matchId, turnId; public VoteChoice[] votes; }
    }
}


