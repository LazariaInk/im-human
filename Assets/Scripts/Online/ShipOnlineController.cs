using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using ImHuman.Presentation;
using UnityEngine;

namespace ImHuman.Online
{
    public sealed class ShipOnlineController : MonoBehaviour
    {
        private static readonly string[] Languages = { "original", "ro", "en", "de", "ru" };
        private static readonly string[] LanguageLabels = { "Text original", "Română", "English", "Deutsch", "Русский" };
        private const string DefaultServerAddress = "ws://192.168.0.102:8081/ws";
        private const string PreviousDefaultServerAddress = "ws://127.0.0.1:8081/ws";
        private readonly Dictionary<string, Transform> seatsByActor = new();
        private readonly HashSet<(string match, string turn)> reveals = new();
        private readonly CrewTerminalView[] terminals = new CrewTerminalView[2];
        private ShipPreviewController ship;
        private ShipAudioDirector shipAudio;
        private CrewTurnMarker turnMarker;
        private ShipMenuDance menuDance;
        // Shared so the connection outlives this scene; see ShipSceneSync.
        private static ShipSession session { get => ShipSceneSync.Session; set => ShipSceneSync.Session = value; }
        private static string playtestCredential { get => ShipSceneSync.Credential; set => ShipSceneSync.Credential = value; }
        private ShipSceneSync scenes;
        private ShipCommunication communication;
        private WirePayload displayed;
        private Coroutine cameraMove;
        private CrewGroupReveal groupReveal;
        private CrewResponseHolograms responseHolograms;
        private readonly HashSet<string> halfNotices = new();
        private string halfNotice;
        private double halfNoticeUntil;
        private bool reshuffling;
        private string confirmedVoteTurn;
        private string displayName = "Unity", address = DefaultServerAddress, connectionError;
        private readonly ShipFrontMenu menu = new();
        private readonly MatchHologram hologram = new();
        private int language;
        private bool settingsOpen, leavingLobby;
        private ShipWardrobeStage wardrobe;
        private AvatarAppearance appearanceDraft;
        private string characterNameDraft;
        private Vector2 wardrobeScroll;
        private const int DisplayNameLimit = 32;
        private string characterError;
        private static readonly string[] HeadLabels = { "Masculin", "Feminin" };
        private static readonly string[] MiniSkinLabels = { "Deschis", "Natural", "Măsliniu", "Bronzat", "Închis" };
        private static readonly string[] FeminineHairLabels = { "Păr lung", "Codițe", "Dreaduri" };
        private static readonly int[] FeminineHairIds = { 1, 2, 3 };
        private static readonly string[] MasculineHairLabels = { "Fără păr", "Dreaduri", "Scurt" };
        private static readonly int[] MasculineHairIds = { 0, 3, 4 };
        private static readonly string[] MiniGlassesLabels = { "Fără ochelari", "Model 1", "Model 2", "Model 3" };
        private static readonly string[] MiniHatLabels = { "Fără", "Model 1", "Model 2", "Model 3", "Model 4" };
        private static readonly int[] MiniHatIds = { 0, 1, 3, 4, 5 };
        private static readonly string[] HiddenHairLabel = { "Fără păr" };
        private static readonly string[] MiniMaskLabels = { "Fără mască", "Mască" };
        private static readonly string[] MiniHairColorLabels = { "Original", "Negru", "Șaten", "Blond", "Arămiu", "Argintiu", "Roz", "Albastru" };
        private int settingsTab;
        private ShipMenuCanvasView menuCanvas;
        private double nextSearch;
        private bool offline, lastPending, revealing;
        private string renderedPhase, renderedTurn, mappedMatch;
        private string primaryAction;
        private int primaryTeam = -1;
        private bool verdictVisible, scoreVisible;

        private void Awake()
        {
            ship = GetComponent<ShipPreviewController>();
            scenes = new ShipSceneSync(ship);
            communication = new ShipCommunication(transform);
            shipAudio = GetComponent<ShipAudioDirector>();
            menu.ClickAudio = shipAudio;
            turnMarker = gameObject.AddComponent<CrewTurnMarker>();
            groupReveal = gameObject.AddComponent<CrewGroupReveal>();
            responseHolograms = gameObject.AddComponent<CrewResponseHolograms>();
            responseHolograms.Confirmed += votes => { if (primaryTeam >= 0) Vote(primaryTeam, votes); };
            if (shipAudio != null) shipAudio.ShowQuickControls = false;
            displayName = PlayerPrefs.GetString("ShipMenu.DisplayName", "Unity");
            if (PlayerPrefs.GetInt("ShipMenu.ProfileMigration", 0) == 0)
            {
                int separator = displayName.IndexOf(':');
                if (separator > 0 && separator < displayName.Length - 1)
                {
                    playtestCredential = displayName;
                    displayName = displayName.Substring(0, separator).Trim();
                    PlayerPrefs.SetString("ShipMenu.DisplayName", displayName);
                }
                PlayerPrefs.SetInt("ShipMenu.ProfileMigration", 1);
                PlayerPrefs.Save();
            }
            address = PlayerPrefs.GetString("ShipMenu.Address", DefaultServerAddress);
            if (PlayerPrefs.GetInt("ShipMenu.LanAddressMigration", 0) == 0)
            {
                if (address == PreviousDefaultServerAddress)
                {
                    address = DefaultServerAddress;
                    PlayerPrefs.SetString("ShipMenu.Address", address);
                }
                PlayerPrefs.SetInt("ShipMenu.LanAddressMigration", 1);
                PlayerPrefs.Save();
            }
            language = Mathf.Clamp(PlayerPrefs.GetInt("ShipMenu.Language", 0), 0, Languages.Length - 1);
        }

        private void Connect()
        {
            if (!Uri.TryCreate(address.Trim(), UriKind.Absolute, out var uri) ||
                (uri.Scheme != "ws" && uri.Scheme != "wss") || string.IsNullOrEmpty(uri.Host))
            {
                connectionError = ImHuman.Localization.UiLocale.T("Introdu o adresă WebSocket validă (ws:// sau wss://).");
                return;
            }
            if (!IsValidDisplayName(displayName))
            {
                connectionError = ImHuman.Localization.UiLocale.T("Alege un nume pentru sesiune.");
                return;
            }
            connectionError = null;
            SaveSettings();
            nextSearch = Time.realtimeSinceStartupAsDouble + 4;
            string nickname = displayName.Trim();
            string credential = string.IsNullOrWhiteSpace(playtestCredential) ? nickname : playtestCredential.Trim();
            var profile = new ShipProfile
            {
                nickname = nickname,
                appearance = WireAppearance.FromLocal(AvatarAppearance.Load())
            };
            session = new ShipSession(uri, credential, Languages[language], profile);
            BindSession();
        }

        // Also used by the controller of a newly loaded scene to take over the open connection.
        private void BindSession()
        {
            ship.OnlineMode = true;
            for (int i = 0; i < terminals.Length; i++)
            {
                if (terminals[i] != null)
                {
                    terminals[i].Screen.parent.gameObject.SetActive(true);
                    terminals[i].Waiting(ImHuman.Localization.UiLocale.T("Conectare la server..."));
                    continue;
                }
                int index = i;
                var terminal = gameObject.AddComponent<CrewTerminalView>();
                terminals[i] = terminal;
                terminal.Build(ship, i, true, shipAudio);
                terminal.Waiting(ImHuman.Localization.UiLocale.T("Conectare la server..."));
                terminal.SubmitRequested += () => Submit(index);
                terminal.BallotRequested += votes => Vote(index, votes);
            }
            communication.Bind(session);
        }

        private void Start()
        {
            menuCanvas = FindAnyObjectByType<ShipMenuCanvasView>(FindObjectsInactive.Include);
            if (menuCanvas == null)
            {
                var prefab = Resources.Load<GameObject>("UI/MainMenuCanvas");
                if (prefab != null) menuCanvas = Instantiate(prefab).GetComponent<ShipMenuCanvasView>();
            }
            if (menuCanvas != null)
            {
                menuCanvas.Requested += CanvasCommand;
                menuCanvas.RoomSelected += index =>
                {
                    if (session == null || index >= session.Servers.Length) return;
                    selectedRoomId = session.Servers[index].roomId;
                    shipAudio?.MenuClick();
                };
                menuCanvas.VolumesChanged += (music, ambient, effects) => shipAudio?.SetVolumes(music, ambient, effects);
                if (UnityEngine.EventSystems.EventSystem.current == null)
                {
                    var events = new GameObject("Menu input", typeof(UnityEngine.EventSystems.EventSystem), typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));
                    events.GetComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>().AssignDefaultActions();
                }
            }
            menuDance = gameObject.AddComponent<ShipMenuDance>();
            menuDance.CenteredMenu = menuCanvas != null && menuCanvas.homeLayoutVersion >= 2;
            if (session != null) BindSession();
            if (session?.Room == null) menuDance.Show(ship);
        }

        private void LateUpdate()
        {
            if (!offline && terminals != null)
            {
                var timedRoom = session?.Room;
                var clock = session?.PhaseClock;
                double now = Time.realtimeSinceStartupAsDouble;
                for (int i = 0; i < terminals.Length; i++)
                    terminals[i]?.SetPhaseCountdown(timedRoom?.phase, clock?.Remaining(now) ?? 0,
                        clock?.Fraction(now) ?? 0, !offline && clock?.Active == true,
                        session != null && !offline && !session.Busy && primaryTeam == i &&
                        (primaryAction is "ASK_QUESTION" or "SUBMIT_ANSWER"));
            }
            if (menuCanvas == null) return;
            bool visible = !offline && session?.Room == null && wardrobe == null && scenes.AtMenu;
            if (visible && menuCanvas.background != null) menuDance?.CanvasFeed(menuCanvas.background);
            if (visible && menuCanvas.profilePortrait != null && menuDance != null)
            {
                menuCanvas.profilePortrait.texture = menuDance.ProfilePortrait;
                menuCanvas.profilePortrait.uvRect = new Rect(0, 0, 1, 1);
            }
            var rooms = session?.Ready == true ? session.Servers : Array.Empty<RoomListing>();
            var candidate = SelectedRoom();
            if (visible && (candidate != null) != roomAnnounced)
            { roomAnnounced = candidate != null; if (roomAnnounced) shipAudio?.MatchFound(); }
            if (settingsOpen)
            {
                // Keep edits in memory as with the previous settings UI; only Save persists them.
                if (menuCanvas.settings.activeSelf)
                {
                    displayName = menuCanvas.nickname.text; address = menuCanvas.serverAddress.text;
                    playtestCredential = menuCanvas.credential.text; language = menuCanvas.language.value;
                }
            }
            menuCanvas.Present(visible, displayName.Trim(), session != null, session != null && !session.JoiningRoom,
                session != null ? SearchStatus() : connectionError, settingsOpen, rooms.Length > 0, "",
                candidate != null && !session.Busy && !session.JoiningRoom, session != null && !session.JoiningRoom,
                address, playtestCredential, language, shipAudio?.MusicVolume ?? 0, shipAudio?.AmbientVolume ?? 0, shipAudio?.EffectsVolume ?? 0);
            if (visible && !settingsOpen && rooms.Length > 0)
                menuCanvas.PresentRooms(rooms.Select(RoomLabel).ToArray(), Array.IndexOf(rooms, candidate),
                    index => rooms[index].joinable && !session.JoiningRoom);
            if (visible && UnityEngine.InputSystem.Keyboard.current?.escapeKey.wasPressedThisFrame == true)
            { if (settingsOpen) settingsOpen = false; else if (menuCanvas.CloseFriendsIfOpen()) { } else if (session != null && !session.JoiningRoom) ReturnToMenu(); }
        }

        private void CanvasCommand(ShipMenuCanvasView.Command command)
        {
            shipAudio?.MenuClick();
            switch (command)
            {
                case ShipMenuCanvasView.Command.Play: Connect(); break;
                case ShipMenuCanvasView.Command.Cancel: ReturnToMenu(); break;
                case ShipMenuCanvasView.Command.Settings: settingsOpen = true; break;
                case ShipMenuCanvasView.Command.Character: OpenCharacter(); break;
                case ShipMenuCanvasView.Command.Exit: ExitGame(); break;
                case ShipMenuCanvasView.Command.Offline:
                    offline = true; menuDance?.Hide(); if (shipAudio != null) shipAudio.ShowQuickControls = true; ship.StartOfflineDemo(); break;
                case ShipMenuCanvasView.Command.Accept:
                    var candidate = SelectedRoom();
                    if (candidate != null && !session.Busy && !session.JoiningRoom) session.Join(candidate.roomId);
                    break;
                case ShipMenuCanvasView.Command.Decline: ReturnToMenu(); break;
                case ShipMenuCanvasView.Command.SaveSettings:
                    displayName = menuCanvas.nickname.text; address = menuCanvas.serverAddress.text;
                    playtestCredential = menuCanvas.credential.text; language = menuCanvas.language.value;
                    SaveSettings(); settingsOpen = false; connectionError = null; break;
            }
        }

        private void OnDisable() { if (menuCanvas != null) menuCanvas.canvas.enabled = false; }

        private void Update()
        {
            double now = Time.realtimeSinceStartupAsDouble;
            session?.Tick(now);
            bool sceneReady = scenes.Prepare(session?.Room);
            if (session == null) return;
            if (leavingLobby && !session.Busy && session.Ready)
            {
                leavingLobby = false;
                if (session.Room == null)
                {
                    ReturnToMenu();
                    return;
                }
            }
            if (session.Room == null && session.Ready && !session.Busy && now >= nextSearch)
            {
                nextSearch = now + 4;
                session.ListRooms();
            }
            if (shipAudio != null)
                shipAudio.ShowQuickControls = session.Room?.match != null && !string.IsNullOrEmpty(session.Room.matchId);
            if (!sceneReady)
            {
                // Keep only the newest snapshot; the right scene presents it once it is ready.
                communication.StopCapture();
                return;
            }
            if (!reshuffling && session.Room != displayed)
            {
                if (session.Room != null && displayed == null) menuDance?.Hide();
                else if (session.Room == null) menuDance?.Show(ship);
                Present(session.Room);
            }
            // Confirm only what is on screen: seats mapped, terminals placed and characters built.
            if (!reshuffling && session.Room?.phase == "LOADING" && renderedPhase == "LOADING" &&
                mappedMatch == session.Room.matchId && scenes.CrewReady(now)) session.ConfirmScene();
            bool terminalTyping = primaryTeam >= 0 && terminals[primaryTeam].IsTyping;
            communication.Tick(terminalTyping);
            ship.SetSeatedLookBlocked(terminalTyping || communication.IsTyping);
            bool timedInput = session.Room?.phase is "QUESTION" or "ANSWER";
            bool pending = !session.Ready || session.Busy || (timedInput && !session.CanSubmitText);
            responseHolograms.SetPending(!session.Ready || session.Busy);
            if (pending != lastPending)
            {
                lastPending = pending;
                if (primaryTeam >= 0) terminals[primaryTeam].SetOnlinePending(pending);
            }
        }

        private static int TeamIndex(string team) => team == "BLUE" ? 0 : team == "RED" ? 1 : -1;
        private static CrewMember Self(ShipMatch match) => string.IsNullOrEmpty(match?.selfId)
            ? null : match.participants?.FirstOrDefault(p => p.participantId == match.selfId);

        private void Present(WirePayload room)
        {
            var match = string.IsNullOrEmpty(room?.matchId) ? null : room.match;
            if (match != null && mappedMatch == room.matchId && renderedTurn != null && renderedTurn != match.turnId)
            {
                if (!reshuffling) StartCoroutine(Reshuffle());
                return;
            }
            displayed = room;
            communication.SetVoteLayout(room?.phase == "VOTE");
            ship.CleanCapture = match != null;
            shipAudio?.SetMatchMusic(match != null);
            if (match == null)
            {
                if (mappedMatch != null) ResetVisuals();
                primaryTeam = -1;
                primaryAction = null;
                foreach (var terminal in terminals)
                    if (terminal != null)
                    {
                        terminal.SetRetracted(false);
                        terminal.Waiting(room == null ? ImHuman.Localization.UiLocale.T("Alege o cameră.") : ImHuman.Localization.UiLocale.T("Camera ") + room.roomId + Environment.NewLine + ImHuman.Localization.UiLocale.T("Așteptăm echipajul."));
                    }
                return;
            }

            if (match.mode != "THREE_RESPONDENTS")
            {
                primaryTeam = -1;
                primaryAction = null;
                connectionError = ImHuman.Localization.UiLocale.T("Actualizează backendul pentru mecanica THREE_RESPONDENTS.");
                foreach (var terminal in terminals) terminal?.Waiting(connectionError);
                return;
            }
            if (mappedMatch != room.matchId || renderedTurn == null)
            {
                ResetVisuals();
                mappedMatch = room.matchId;
                MapSeats(match);
            }
            var previousHalf = match.lastHalf;
            if (previousHalf == null && match.result?.outcome is "QUESTION_TIMEOUT" or "AI_TIMEOUT")
                previousHalf = new LastHalf { turnId = match.turnId, askingTeam = match.askingTeam, outcome = match.result.outcome, teamPoints = match.result.teamPoints };
            if (previousHalf != null && halfNotices.Add(room.matchId + "/" + previousHalf.turnId))
            {
                halfNotice = previousHalf.outcome == "QUESTION_TIMEOUT"
                    ? ImHuman.Localization.UiLocale.F("Întrebarea nu a fost trimisă · {0} −1 punct", MatchHologram.TeamName(previousHalf.askingTeam))
                    : previousHalf.outcome == "AI_TIMEOUT" ? ImHuman.Localization.UiLocale.T("Tura anulată din cauza unei probleme tehnice") : null;
                halfNoticeUntil = Time.realtimeSinceStartupAsDouble + 6;
            }
            bool newPhase = renderedTurn != match.turnId || renderedPhase != room.phase;
            var self = Self(match);
            int ownTeam = TeamIndex(self?.team);
            string previousAction = primaryAction;
            primaryAction = null;
            primaryTeam = -1;
            if (self?.identity == "HUMAN")
            {
                if (room.phase == "QUESTION" && match.selfId == match.questionerId) primaryAction = "ASK_QUESTION";
                if (room.phase == "ANSWER" && self.team != match.askingTeam && !match.ownAnswerSubmitted &&
                    Array.Exists(match.respondents ?? Array.Empty<RespondentAnswer>(), respondent => respondent.respondentId == match.selfId))
                    primaryAction = "SUBMIT_ANSWER";
                if (room.phase == "VOTE" && self.team == match.askingTeam && !(match.ownVotes?.Length > 0))
                    primaryAction = "CAST_VOTE";
                if (primaryAction != null) primaryTeam = ownTeam;
            }

            string question = match.question ?? "";
            var translation = room.translation?.language == session.Language ? room.translation.text : null;
            if (!string.IsNullOrEmpty(translation?.question)) question = translation.question;
            var responses = (match.respondents ?? Array.Empty<RespondentAnswer>()).Select(response =>
                new RespondentAnswer { respondentId = response.respondentId, voteEligible = response.voteEligible,
                    answer = room.phase == "ANSWER" ? null : translation?.Answer(response.respondentId, response.answer) ?? response.answer }).ToArray();
            string[] names = responses.Select(response => SeatName(match, response.respondentId)).ToArray();
            bool keepEditor = !newPhase && previousAction == primaryAction;
            Transform ownSeat = null;
            if (!string.IsNullOrEmpty(match.selfId)) seatsByActor.TryGetValue(match.selfId, out ownSeat);
            if (ship.CabinHolograms && ownTeam >= 0 && ownSeat != null)
                terminals[ownTeam].PositionAtCabin(ownSeat);
            // At the terminal the own astronaut would sit between the camera and the screen.
            LocalSeatVisibility.Apply(ownSeat, room.phase is "QUESTION" or "ANSWER" or "VOTE");

            for (int i = 0; i < terminals.Length; i++)
            {
                var terminal = terminals[i];
                terminal.SetRetracted(ownTeam >= 0 && i != ownTeam);
                if (room.phase is not ("REVEAL" or "FINISHED"))
                {
                    terminal.SetPresentationOpacity(1);
                    terminal.SetScore(CompactScore(match.scoreboard));
                }
                if (i != ownTeam) { terminal.Waiting(ImHuman.Localization.UiLocale.T("Terminalul echipei adverse.")); continue; }
                switch (room.phase)
                {
                    case "LOADING":
                        terminal.Waiting(ImHuman.Localization.UiLocale.T("Așteptăm ceilalți jucători…"));
                        break;
                    case "QUESTION":
                        if (primaryAction == "ASK_QUESTION")
                        {
                            if (!keepEditor) terminal.EditQuestion();
                        }
                        else terminal.Waiting(ImHuman.Localization.UiLocale.T("Echipa ") + MatchHologram.TeamName(match.askingTeam) + ImHuman.Localization.UiLocale.T(" pregătește întrebarea."));
                        break;
                    case "ANSWER":
                        if (primaryAction == "SUBMIT_ANSWER")
                        {
                            if (!keepEditor) terminal.EditAnswer(question);
                            else terminal.UpdateOnlineQuestion(question);
                        }
                        else terminal.Waiting(ImHuman.Localization.UiLocale.T("ÎNTREBARE") + Environment.NewLine + question + Environment.NewLine + Environment.NewLine +
                            (match.ownAnswerSubmitted ? ImHuman.Localization.UiLocale.T("Răspunsul tău a fost trimis.\n") : "") + ImHuman.Localization.UiLocale.T("Așteptăm răspunsurile…"));
                        break;
                    case "VOTE":
                        terminal.Waiting(ImHuman.Localization.UiLocale.T("Citește hologramele deasupra astronauților."));
                        break;
                    default:
                        if (verdictVisible) terminal.Result(ResultText(match));
                        else terminal.Waiting(ImHuman.Localization.UiLocale.T("Privește cei trei astronauți."));
                        break;
                }
                if (room.phase is "QUESTION" or "ANSWER" or "VOTE") terminal.SetOnlinePending(!session.Ready || session.Busy ||
                    (room.phase is "QUESTION" or "ANSWER" && !session.CanSubmitText));
            }
            if (room.phase == "VOTE")
            {
                foreach (var terminal in terminals) terminal.SetMonitorVisible(false);
                responseHolograms.Show(ship.previewCamera, match.turnId, question, responses, names,
                    id => seatsByActor.TryGetValue(id, out var seat) ? seat : null, match.ownVotes,
                    self?.team == match.askingTeam && self.identity == "HUMAN", match.earlyReveals);
                groupReveal.ShowEarly(ship, match.earlyReveals, id => seatsByActor.TryGetValue(id, out var seat) ? seat : null);
            }
            else responseHolograms.Hide();
            if (match.ownVotes?.Length > 0 && confirmedVoteTurn != match.turnId)
            {
                confirmedVoteTurn = match.turnId;
                shipAudio?.VoteLocked();
            }
            renderedTurn = match.turnId;
            renderedPhase = room.phase;
            if (newPhase) PresentPhase(room, ownTeam);
        }

        private IEnumerator Reshuffle()
        {
            reshuffling = true;
            if (cameraMove != null) StopCoroutine(cameraMove);
            cameraMove = null;
            groupReveal.Close();
            responseHolograms.Clear();
            foreach (var terminal in terminals) terminal?.LockInput();
            yield return ship.Reshuffle(() =>
            {
                LocalSeatVisibility.Apply(null, false);
                seatsByActor.Clear();
                renderedTurn = renderedPhase = null;
                Present(session?.Room);
            });
            reshuffling = false;
        }

        private void MapSeats(ShipMatch match)
        {
            seatsByActor.Clear();
            foreach (int team in new[] { 0, 1 })
            {
                var seats = ship.seats.Where(seat => seat != null && (seat.position.z < 0 ? 0 : 1) == team)
                    .OrderBy(seat => seat.position.x).ToArray();
                var actors = (match.participants ?? Array.Empty<CrewMember>())
                    .Where(person => TeamIndex(person.team) == team).ToArray();
                for (int i = 0; i < Math.Min(seats.Length, actors.Length); i++)
                    seatsByActor[actors[i].participantId] = seats[i];
            }
        }

        private string SeatName(ShipMatch match, string id)
        {
            string alias = match.participants?.FirstOrDefault(member => member.participantId == id)?.displayName ?? ImHuman.Localization.UiLocale.T("Astronaut");
            if (!seatsByActor.TryGetValue(id, out var seat)) return alias;
            var row = ship.seats.Where(s => s != null && (s.position.z < 0) == (seat.position.z < 0)).OrderBy(s => s.position.x).ToArray();
            return $"{Array.IndexOf(row, seat) + 1} · {alias}";
        }

        private void PresentPhase(WirePayload room, int ownTeam)
        {
            var match = room.match;
            bool revealPhase = room.phase is "REVEAL" or "FINISHED";
            if (revealPhase && reveals.Contains((room.matchId, match.turnId))) return;
            if (cameraMove != null) StopCoroutine(cameraMove);
            cameraMove = null;
            revealing = false;
            if (revealPhase)
            {
                StageCrew(null);
                if (match.result?.respondents?.Length > 0 && reveals.Add((room.matchId, match.turnId)))
                    cameraMove = StartCoroutine(Reveal(match));
                else verdictVisible = scoreVisible = true;
                return;
            }
            StageCrew(room.phase == "QUESTION" ? match.questionerId : null);
            if (room.phase == "VOTE") shipAudio?.MessageSent();
            if (room.phase == "VOTE") { ship.FrameCrewVotingRow(match.askingTeam == "BLUE" ? 1 : 0); return; }
            RestoreMonitors();
            ship.SetTableHologramVisible(true);
            if (ownTeam >= 0)
            {
                if (primaryTeam >= 0) shipAudio?.TerminalReady();
                ship.FrameCrewTerminal(terminals[ownTeam].Screen, primaryAction is "ASK_QUESTION" or "SUBMIT_ANSWER");
            }
            else ship.Overview();
        }

        private void StageCrew(string actorId)
        {
            Transform actor = null;
            if (!string.IsNullOrEmpty(actorId)) seatsByActor.TryGetValue(actorId, out actor);
            turnMarker.PointAt(actor, ship.previewCamera, false);
            var head = actor?.GetComponent<SpaceBuddySeatPreview>()?.Head;
            foreach (var seat in ship.seats)
            {
                var idle = seat?.GetComponent<SpaceBuddySeatPreview>()?.Idle;
                if (idle == null) continue;
                idle.Attention = seat == actor ? null : head;
                idle.SetActivity(actor == null ? CrewActivity.Idle : seat == actor ? CrewActivity.Thinking : CrewActivity.Listening);
            }
        }

        private bool roomAnnounced;
        private string selectedRoomId;
        private Vector2 roomScroll;

        // The room the player picked, or the first one that can be joined.
        private static RoomListing Joinable(string roomId) => session?.Ready != true ? null :
            session.Servers.FirstOrDefault(entry => entry.joinable && (roomId == null || entry.roomId == roomId));
        private RoomListing SelectedRoom() => (selectedRoomId == null ? null : Joinable(selectedRoomId)) ?? Joinable(null);

        private static string RoomLabel(RoomListing room) => room.name + "  ·  " + room.players + " / " + room.maxPlayers + "  ·  " +
            (room.joinable ? ImHuman.Localization.UiLocale.T("Disponibilă") :
             room.phase is "LOBBY" or "COUNTDOWN" ? ImHuman.Localization.UiLocale.T("Plină") : ImHuman.Localization.UiLocale.T("În meci"));

        private IEnumerator Reveal(ShipMatch match)
        {
            revealing = true;
            ship.StopSeatedLook();
            foreach (var terminal in terminals) terminal?.SetMonitorVisible(false);
            yield return groupReveal.Play(ship, shipAudio, match,
                id => seatsByActor.TryGetValue(id, out var seat) ? seat : null);
            verdictVisible = scoreVisible = true;
            shipAudio?.RevealComplete();
            revealing = false;
            cameraMove = null;
        }

        private void RestoreMonitors()
        {
            foreach (var terminal in terminals)
            {
                terminal?.SetMonitorVisible(true);
                terminal?.SetPresentationOpacity(1);
            }
        }

        private void ResetVisuals()
        {
            if (cameraMove != null) StopCoroutine(cameraMove);
            cameraMove = null;
            StageCrew(null);
            verdictVisible = scoreVisible = false;
            RestoreMonitors();
            groupReveal.Close();
            LocalSeatVisibility.Apply(null, false);
            responseHolograms.Clear();
            confirmedVoteTurn = null;
            reveals.Clear();
            seatsByActor.Clear();
            renderedPhase = renderedTurn = mappedMatch = null;
            revealing = false;
            shipAudio?.SetRevealFocus(false);
            ship.Overview();
        }

        private void Submit(int team)
        {
            if (team != primaryTeam || session.Busy || !session.Ready ||
                !session.CanSubmitText ||
                (primaryAction != "ASK_QUESTION" && primaryAction != "SUBMIT_ANSWER")) return;
            string text = terminals[team].Draft.Trim();
            if (text.Length == 0) return;
            session.TurnCommand(primaryAction, text);
            lastPending = true;
            terminals[team].SetOnlinePending(true);
        }

        private void Vote(int team, VoteChoice[] votes)
        {
            if (team != primaryTeam || primaryAction != "CAST_VOTE" || !session.CastBallot(votes)) return;
            lastPending = true;
            terminals[team].SetOnlinePending(true);
        }

        private static string CompactScore(Scoreboard board)
        {
            if (board?.rows == null) return "";
            float blue = board.rows.FirstOrDefault(row => row.team == "BLUE")?.points ?? 0;
            float red = board.rows.FirstOrDefault(row => row.team == "RED")?.points ?? 0;
            return ImHuman.Localization.UiLocale.F("Albastru {0} · Roșu {1}", MatchHologram.Points(blue), MatchHologram.Points(red));
        }

        private static string ResultText(ShipMatch match) => match.result == null ? ImHuman.Localization.UiLocale.T("Meci încheiat.") :
            match.result.outcome == "AI_TIMEOUT" ? ImHuman.Localization.UiLocale.T("Tura anulată din cauza unei probleme tehnice") :
            match.result.outcome == "QUESTION_TIMEOUT" ? ImHuman.Localization.UiLocale.T("Întrebarea nu a fost trimisă · −1 punct pentru echipă") :
            ImHuman.Localization.UiLocale.F("{0}  {1} puncte", MatchHologram.TeamName(match.askingTeam), MatchHologram.Points(match.result.teamPoints));

        private static bool IsValidDisplayName(string name) =>
            !string.IsNullOrWhiteSpace(name) && !name.Any(char.IsControl) && name.Trim().Length <= DisplayNameLimit;

        private void SaveSettings()
        {
            PlayerPrefs.SetString("ShipMenu.DisplayName", displayName);
            PlayerPrefs.SetString("ShipMenu.Address", address);
            PlayerPrefs.SetInt("ShipMenu.Language", language);
            PlayerPrefs.Save();
        }

        private void ReturnToMenu()
        {
            session?.Dispose();
            session = null;
            displayed = null;
            leavingLobby = false;
            primaryTeam = -1;
            primaryAction = null;
            lastPending = false;
            ResetVisuals();
            foreach (var terminal in terminals)
                if (terminal != null) terminal.Screen.parent.gameObject.SetActive(false);
            ship.OnlineMode = false;
            shipAudio?.SetMatchMusic(false);
            if (shipAudio != null) shipAudio.ShowQuickControls = false;
            communication.Bind(null);
            if (scenes.AtMenu) menuDance?.Show(ship);
        }

        private static void ExitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void OnGUI()
        {
            using var theme = CrewUiTheme.Use();
            if (offline) return;
            var room = session?.Room;
            bool inMatch = !string.IsNullOrEmpty(room?.matchId) && room.match != null;
            if (scenes.Loading || inMatch && (scenes.Error != null || room.phase == "LOADING"))
            {
                DrawSceneLoading(inMatch ? room : null);
                return;
            }
            if (room == null && !scenes.AtMenu) return;
            if (room == null)
            {
                DrawMainMenu();
                return;
            }
            if (string.IsNullOrEmpty(room.matchId) || room.match == null)
            {
                menu.Begin(ImHuman.Localization.UiLocale.T("Lobby"), ImHuman.Localization.UiLocale.T("CREW LINK / ECHIPAJ"));
                menu.Lobby(room, session.ParticipantId, session.CountdownEnd);
                menu.Label(session.Status);
                GUI.enabled = session.Ready && !session.Busy;
                if (menu.Button(ImHuman.Localization.UiLocale.T("Părăsește lobby-ul")))
                {
                    leavingLobby = true;
                    session.Leave();
                }
                GUI.enabled = true;
                menu.End();
                communication.Draw(room, menu);
                return;
            }

            DrawMatch(room);
            communication.Draw(room, menu);
            if (room.phase is "QUESTION" or "ANSWER")
                CrewPhaseTimer.Draw(room.phase, session.PhaseClock.Remaining(Time.realtimeSinceStartupAsDouble),
                    session.PhaseClock.Fraction(Time.realtimeSinceStartupAsDouble), session.PhaseClock.Active);
            string notice = session.PhaseNotice ?? (Time.realtimeSinceStartupAsDouble < halfNoticeUntil ? halfNotice : null);
            if (!string.IsNullOrEmpty(notice))
            {
                var style = new GUIStyle(GUI.skin.box) { fontSize = 17, wordWrap = true };
                GUI.Box(new Rect(Screen.width / 2f - 280, 118, 560, 48), notice, style);
            }
            if (room.phase == "FINISHED" && scoreVisible && room.match.scoreboard != null)
                hologram.Final(room.match.scoreboard, Self(room.match)?.team, session.Ready && !session.Busy,
                    () => session.TurnCommand("DEV_RESET_ROOM"));
        }

        private void DrawSceneLoading(WirePayload room)
        {
            var previous = GUI.color;
            GUI.color = new Color(.012f, .027f, .045f, 1);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = previous;
            menu.Begin(ImHuman.Localization.UiLocale.T(room == null ? "Revenim la bord" : "Pregătim locația"),
                ImHuman.Localization.UiLocale.T("ÎMBARCARE"), centered: true);
            var progress = room?.phase == "LOADING" ? room.match.loading : null;
            string error = scenes.Error ?? session?.SceneError;
            bool unsupported = room != null && room.match.mode != "THREE_RESPONDENTS";
            if (error != null)
                menu.Label(ImHuman.Localization.UiLocale.Error(error) + (string.IsNullOrEmpty(room?.match.sceneId) ? "" : " (" + room.match.sceneId + ")"));
            else if (unsupported) menu.Label(connectionError);
            else if (session != null && !session.Ready) menu.Label(ImHuman.Localization.UiLocale.Error(session.Status));
            else menu.Label(scenes.Loading ? ImHuman.Localization.UiLocale.F("Încărcăm locația… {0}%", Mathf.RoundToInt(scenes.Progress * 100)) :
                progress?.ownReady == true ? ImHuman.Localization.UiLocale.T("Așteptăm ceilalți jucători…") :
                ImHuman.Localization.UiLocale.T("Echipajul își ocupă locurile…"));
            if (progress != null && progress.totalPlayers > 0)
            {
                GUILayout.Space(8);
                menu.Label(ImHuman.Localization.UiLocale.F("{0} / {1} jucători pregătiți", progress.readyPlayers, progress.totalPlayers));
                CrewUiTheme.Progress(GUILayoutUtility.GetRect(10, 10, GUILayout.ExpandWidth(true)),
                    (float)progress.readyPlayers / progress.totalPlayers);
            }
            GUILayout.Space(14);
            if (!scenes.Loading)
            {
                if (error != null && menu.Button(ImHuman.Localization.UiLocale.T("Încearcă din nou"), true))
                {
                    scenes.Retry();
                    session?.RetryScene();
                }
                if (menu.Button(ImHuman.Localization.UiLocale.T("Părăsește meciul")))
                {
                    if (session?.Ready == true && !session.Busy) { leavingLobby = true; session.Leave(); }
                    else ReturnToMenu();
                }
            }
            menu.End();
        }

        private void DrawMainMenu()
        {
            if (wardrobe != null)
            {
                DrawCharacter();
                return;
            }
            if (menuCanvas != null) return;
            menuDance?.DrawFeed();
            bool searching = session != null;
            var candidate = SelectedRoom();
            if ((candidate != null) != roomAnnounced)
            {
                roomAnnounced = candidate != null;
                if (roomAnnounced) shipAudio?.MatchFound();
            }
            bool popup = candidate != null || settingsOpen;
            bool canCancel = searching && !session.JoiningRoom;
            string status = searching ? SearchStatus() : connectionError;
            var action = menu.Home(displayName.Trim(), searching, popup, canCancel, status);
            if (canCancel && Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Escape)
            {
                Event.current.Use();
                ReturnToMenu();
                return;
            }
            switch (action)
            {
                case ShipFrontMenu.Action.Play: Connect(); break;
                case ShipFrontMenu.Action.Exit: ExitGame(); break;
                case ShipFrontMenu.Action.Cancel: ReturnToMenu(); break;
                case ShipFrontMenu.Action.Settings:
                    menu.ResetSettingsPanel();
                    settingsOpen = true;
                    break;
                case ShipFrontMenu.Action.Character: OpenCharacter(); break;
                case ShipFrontMenu.Action.Offline:
                    offline = true;
                    menuDance?.Hide();
                    if (shipAudio != null) shipAudio.ShowQuickControls = true;
                    ship.StartOfflineDemo();
                    break;
            }

            if (settingsOpen) DrawSettings();
            else if (candidate != null) DrawMatchFound(candidate);
        }

        private int FaceChoice(string label, int value, ImHuman.Presentation.Faces.CuteFaceChoices.Options options)
        {
            if (options.values.Length <= 1) return 0;
            return options.values[menu.Choice(ImHuman.Localization.UiLocale.T(label), options.IndexOf(value), options.labels)];
        }

        private void OpenCharacter()
        {
            appearanceDraft = AvatarAppearance.Load();
            appearanceDraft.miniFace = 0;
            appearanceDraft.useSunbox = false;
            appearanceDraft.miniHat = AvatarAppearance.NormalizeMiniHat(appearanceDraft.miniHat);
            NormalizeMiniHair();
            menuDance?.Hide();
            wardrobe = new ShipWardrobeStage(ship);
            if (wardrobe.Helmet == null || !wardrobe.Helmet.ApplyAppearance(appearanceDraft))
            {
                connectionError = ImHuman.Localization.UiLocale.T("Vestiarul nu a putut încărca personajul.");
                CloseCharacter();
                return;
            }
            characterNameDraft = displayName;
            wardrobeScroll = Vector2.zero;
            characterError = null;
            wardrobe.Helmet.SetOpen(1, true);
        }

        private void DrawCharacter()
        {
            wardrobe.DrawPreview(ShipFrontMenu.WardrobePanelEdge);
            if (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Escape)
            {
                Event.current.Use();
                CloseCharacter();
                return;
            }

            menu.Begin(ImHuman.Localization.UiLocale.T("Personaj"), ImHuman.Localization.UiLocale.T("VESTIARUL ECHIPAJULUI"), showcase: true, wardrobe: true);
            characterNameDraft = menu.Field(ImHuman.Localization.UiLocale.T("Nume în meci"), characterNameDraft, DisplayNameLimit);
            GUILayout.Space(8);
            var previous = appearanceDraft;
            wardrobeScroll = GUILayout.BeginScrollView(wardrobeScroll, GUILayout.ExpandHeight(true));

            menu.WardrobeSection(ImHuman.Localization.UiLocale.T("FAȚĂ"));
            appearanceDraft.head = menu.Choice(ImHuman.Localization.UiLocale.T("Față"), appearanceDraft.head, HeadLabels);
            NormalizeMiniHair();
            appearanceDraft.miniSkin = menu.Choice(ImHuman.Localization.UiLocale.T("Piele"), appearanceDraft.miniSkin, MiniSkinLabels);
            bool femaleFace = appearanceDraft.head == 1;
            appearanceDraft.miniEyes = FaceChoice("Ochi", appearanceDraft.miniEyes, ImHuman.Presentation.Faces.CuteFaceChoices.Eyes());
            appearanceDraft.miniIris = FaceChoice("Culoare ochi", appearanceDraft.miniIris, ImHuman.Presentation.Faces.CuteFaceChoices.Iris());
            appearanceDraft.miniBrows = FaceChoice("Sprâncene", appearanceDraft.miniBrows, ImHuman.Presentation.Faces.CuteFaceChoices.Brows(femaleFace));
            if (femaleFace) appearanceDraft.miniLips = FaceChoice("Buze", appearanceDraft.miniLips, ImHuman.Presentation.Faces.CuteFaceChoices.Lips(true));
            else appearanceDraft.miniLips = 0;


            menu.WardrobeSection(ImHuman.Localization.UiLocale.T("PĂR"));
            bool feminine = appearanceDraft.head == 1;
            int[] hairIds = feminine ? FeminineHairIds : MasculineHairIds;
            string[] hairLabels = feminine ? FeminineHairLabels : MasculineHairLabels;
            int hairIndex = Array.IndexOf(hairIds, appearanceDraft.miniHair);
            bool previousEnabled = GUI.enabled;
            bool wearingHat = appearanceDraft.miniHat != 0;
            GUI.enabled = previousEnabled && !wearingHat;
            int selection = menu.Choice(ImHuman.Localization.UiLocale.T("Freză"), wearingHat ? 0 : hairIndex, wearingHat ? HiddenHairLabel : hairLabels);
            if (!wearingHat) appearanceDraft.miniHair = hairIds[selection];
            GUI.enabled = previousEnabled && !wearingHat && appearanceDraft.miniHair != 0;
            appearanceDraft.miniHairColor = menu.Choice(ImHuman.Localization.UiLocale.T("Culoare"), appearanceDraft.miniHairColor, MiniHairColorLabels);
            GUI.enabled = previousEnabled;

            menu.WardrobeSection(ImHuman.Localization.UiLocale.T("ACCESORII"));
            appearanceDraft.miniGlasses = menu.Choice(ImHuman.Localization.UiLocale.T("Ochelari"), appearanceDraft.miniGlasses, MiniGlassesLabels);
            int hatIndex = Array.IndexOf(MiniHatIds, appearanceDraft.miniHat);
            appearanceDraft.miniHat = MiniHatIds[menu.Choice(ImHuman.Localization.UiLocale.T("Pălărie"), hatIndex, MiniHatLabels)];
            appearanceDraft.miniMask = menu.Choice(ImHuman.Localization.UiLocale.T("Mască"), appearanceDraft.miniMask, MiniMaskLabels);
            GUILayout.EndScrollView();

            if (!appearanceDraft.Equals(previous))
                characterError = wardrobe.Helmet.ApplyAppearance(appearanceDraft) ? null : ImHuman.Localization.UiLocale.T("Opțiunea nu a putut fi afișată.");
            GUILayout.Space(10);
            menu.Label("Trage astronautul cu mouse-ul pentru a-l roti.");
            if (menu.Button(wardrobe.CloseUp ? ImHuman.Localization.UiLocale.T("Vedere completă") : ImHuman.Localization.UiLocale.T("Apropie fața")))
                wardrobe.SetCloseUp(!wardrobe.CloseUp);
            if (characterError != null) menu.Label(characterError);
            else if (!IsValidDisplayName(characterNameDraft)) menu.Label(ImHuman.Localization.UiLocale.T("Introdu un nume de 1–32 de caractere."));
            GUILayout.Space(10);
            GUILayout.BeginHorizontal();
            bool cancel = menu.Button(ImHuman.Localization.UiLocale.T("Înapoi"));
            GUI.enabled = previousEnabled && characterError == null && IsValidDisplayName(characterNameDraft);
            bool save = menu.Button(ImHuman.Localization.UiLocale.T("Salvează personajul"), true, playClick: false);
            GUI.enabled = previousEnabled;
            GUILayout.EndHorizontal();
            menu.End();
            if (save)
            {
                displayName = characterNameDraft.Trim();
                SaveSettings();
                appearanceDraft.Save();
                shipAudio?.ProfileSaved();
                CloseCharacter();
            }
            else if (cancel) CloseCharacter();
        }

        private void NormalizeMiniHair() =>
            appearanceDraft.miniHair = AvatarAppearance.NormalizeMiniHair(appearanceDraft.head, appearanceDraft.miniHair);

        private void CloseCharacter()
        {
            wardrobe?.Dispose();
            wardrobe = null;
            menuDance?.Show(ship);
        }

        private void DrawSettings()
        {
            if (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Escape)
            { Event.current.Use(); settingsOpen = false; return; }
            menu.Begin(ImHuman.Localization.UiLocale.T("Setări"), ImHuman.Localization.UiLocale.T("PREFERINȚELE TALE"), centered: true);
            settingsTab = menu.SettingsTabs(settingsTab);
            switch (settingsTab)
            {
                case 0:
                    menu.BeginSettingsSection(ImHuman.Localization.UiLocale.T("MIXAJ"), ImHuman.Localization.UiLocale.T("Modificările de volum se aud imediat."));
                    menu.Audio(shipAudio);
                    break;
                case 1:
                    menu.BeginSettingsSection(ImHuman.Localization.UiLocale.T("PROFIL"), ImHuman.Localization.UiLocale.T("Numele apare în lobby și la reveal."));
                    displayName = menu.Field(ImHuman.Localization.UiLocale.T("Numele jucătorului"), displayName, DisplayNameLimit);
                    GUILayout.Space(8);
                    language = menu.Dropdown(ImHuman.Localization.UiLocale.T("Limba întrebărilor și răspunsurilor"), language, LanguageLabels);
                    int uiLanguage = Array.IndexOf(new[] { "ro", "en", "ru" }, ImHuman.Localization.UiLocale.Language);
                    int nextUiLanguage = menu.Dropdown(ImHuman.Localization.UiLocale.T("Limba interfeței"), uiLanguage,
                        new[] { "Română", "English", "Русский" });
                    if (nextUiLanguage != uiLanguage) ImHuman.Localization.UiLocale.SetLanguage(new[] { "ro", "en", "ru" }[nextUiLanguage]);
                    break;
                default:
                    menu.BeginSettingsSection(ImHuman.Localization.UiLocale.T("SERVER"), ImHuman.Localization.UiLocale.T("Adresă pentru testarea conexiunii."));
                    menu.Label("Regiune   ·   Auto");
                    GUILayout.Space(8);
                    address = menu.Field(ImHuman.Localization.UiLocale.T("Adresă WebSocket"), address, 200);
                    GUILayout.Space(8);
                    playtestCredential = menu.PasswordField(ImHuman.Localization.UiLocale.T("Acces playtest (Nickname:cod)"), playtestCredential, DisplayNameLimit);
                    menu.Label("Codul rămâne în memorie până închizi jocul.");
                    break;
            }
            menu.EndSettingsSection();
            bool save = menu.Button(ImHuman.Localization.UiLocale.T("Salvează și revino"), true);
            menu.End();

            if (save)
            {
                SaveSettings();
                settingsOpen = false;
                connectionError = null;
            }
        }

        private void DrawMatchFound(RoomListing candidate)
        {
            menu.Begin(ImHuman.Localization.UiLocale.T("Echipaj găsit"), ImHuman.Localization.UiLocale.T("PREGĂTIT DE ÎMBARCARE?"), centered: true);
            roomScroll = GUILayout.BeginScrollView(roomScroll, GUILayout.Height(190));
            foreach (var entry in session.Servers)
            {
                GUI.enabled = entry.joinable && !session.JoiningRoom;
                if (menu.PanelButton(RoomLabel(entry), entry == candidate, GUILayout.Height(36))) selectedRoomId = entry.roomId;
            }
            GUI.enabled = true;
            GUILayout.EndScrollView();
            if (session.JoiningRoom) menu.Label("Se intră în lobby…");
            else if (session.Status != "Conectat") menu.Label(session.Status);
            GUI.enabled = !session.Busy && !session.JoiningRoom;
            if (menu.Button(ImHuman.Localization.UiLocale.T("Acceptă"), true))
            {
                session.Join(candidate.roomId);
            }
            GUI.enabled = !session.JoiningRoom;
            if (menu.Button(ImHuman.Localization.UiLocale.T("Refuză")))
            {
                ReturnToMenu();
            }
            GUI.enabled = true;
            menu.End();
        }

        private string SearchStatus()
        {
            if (session.JoiningRoom) return ImHuman.Localization.UiLocale.T("Se intră în lobby…");
            if (session.Stopped)
                return session.Status switch
                {
                    "UNAUTHENTICATED" => ImHuman.Localization.UiLocale.T("Acces refuzat. Anulează și verifică Nickname:cod în Setări → Conexiune."),
                    "UNKNOWN_COMMAND" => ImHuman.Localization.UiLocale.T("Serverul nu acceptă profiluri. Pornește backendul actualizat."),
                    "INVALID_PAYLOAD" => ImHuman.Localization.UiLocale.T("Serverul a respins numele profilului."),
                    "INVALID_APPEARANCE" or "UNSUPPORTED_APPEARANCE_VERSION" => ImHuman.Localization.UiLocale.T("Serverul a respins aspectul personajului."),
                    _ => ImHuman.Localization.UiLocale.Error(session.Status)
                };
            if (!session.Ready) return ImHuman.Localization.UiLocale.Error(session.Status);
            var unavailable = session.Servers.FirstOrDefault();
            if (unavailable == null) return ImHuman.Localization.UiLocale.T("Se caută o cameră disponibilă.");
            if (unavailable.joinable) return ImHuman.Localization.UiLocale.T("Cameră disponibilă.");
            bool inMatch = unavailable.phase != "LOBBY" && unavailable.phase != "COUNTDOWN";
            if (inMatch && unavailable.players == 0)
                return ImHuman.Localization.UiLocale.T("Camera ") + unavailable.roomId + ImHuman.Localization.UiLocale.T(" are un meci vechi fără jucători. Reia meciul din sesiunea browser sau repornește backendul de test.");
            return inMatch ? ImHuman.Localization.UiLocale.T("Camera ") + unavailable.roomId + ImHuman.Localization.UiLocale.T(" este în meci. Așteptăm lobby-ul.")
                : ImHuman.Localization.UiLocale.T("Camera ") + unavailable.roomId + ImHuman.Localization.UiLocale.T(" este plină.");
        }

        private void DrawMatch(WirePayload room)
        {
            var match = room.match;
            var self = Self(match);
            bool revealPhase = room.phase is "REVEAL" or "FINISHED";
            if (room.phase == "FINISHED" && scoreVisible) return;
            if (reshuffling) return;
            if (room.phase == "VOTE") return;
            if (revealPhase)
            {
                GUILayout.BeginArea(new Rect(Screen.width / 2f - 230, Screen.height - 124, 460, 115), GUI.skin.box);
                GUILayout.Label(verdictVisible ? ResultText(match) : ImHuman.Localization.UiLocale.T("Se deschid vizierele…"));
                if (scoreVisible) GUILayout.Label(CompactScore(match.scoreboard));
                bool enabled = GUI.enabled;
                GUI.enabled = enabled && session.Ready && !session.Busy && !revealing;
                if (room.phase == "REVEAL" && GameButton(ImHuman.Localization.UiLocale.T("Jumătatea următoare"))) session.TurnCommand("DEV_NEXT_TURN");
                GUI.enabled = enabled;
                GUILayout.EndArea();
                return;
            }
            string phase = room.phase switch
            {
                "QUESTION" => ImHuman.Localization.UiLocale.T("ÎNTREBARE"), "ANSWER" => ImHuman.Localization.UiLocale.T("TREI RĂSPUNSURI"), "VOTE" => ImHuman.Localization.UiLocale.T("VOTEAZĂ CEI TREI ASTRONAUȚI"),
                "REVEAL" => ImHuman.Localization.UiLocale.T("DEZVĂLUIRE"), "FINISHED" => ImHuman.Localization.UiLocale.T("FINAL"), _ => room.phase
            };
            string instruction = room.phase switch
            {
                "QUESTION" => primaryAction == "ASK_QUESTION" ? ImHuman.Localization.UiLocale.T("Pune o întrebare pentru toți cei trei adversari.")
                    : ImHuman.Localization.UiLocale.F("Echipa {0} pregătește întrebarea.", MatchHologram.TeamName(match.askingTeam)),
                "ANSWER" => match.ownAnswerSubmitted ? ImHuman.Localization.UiLocale.T("Răspuns trimis. Așteptăm răspunsurile…")
                    : primaryAction == "SUBMIT_ANSWER" ? ImHuman.Localization.UiLocale.T("Scrie răspunsul tău la terminal.")
                    : ImHuman.Localization.UiLocale.T("Așteptăm răspunsurile…"),
                "VOTE" => match.ownVotes?.Length > 0 ? ImHuman.Localization.UiLocale.T("Buletinul tău a fost înregistrat.")
                    : primaryAction == "CAST_VOTE" ? ImHuman.Localization.UiLocale.T("Alege OM sau AI pentru fiecare. Confirmă după toate cele trei alegeri.")
                    : ImHuman.Localization.UiLocale.T("Echipa adversă votează."),
                _ => verdictVisible ? ResultText(match) : ImHuman.Localization.UiLocale.T("Privește cei trei astronauți.")
            };
            if (room.phase == "QUESTION" && seatsByActor.TryGetValue(match.questionerId ?? "", out var questioner))
                hologram.Seat(ship.previewCamera, questioner, SeatName(match, match.questionerId), ImHuman.Localization.UiLocale.T("Întreabă"));
            if (room.phase is "ANSWER" or "VOTE")
                foreach (var respondent in match.respondents ?? Array.Empty<RespondentAnswer>())
                    if (seatsByActor.TryGetValue(respondent.respondentId, out var seat))
                        hologram.Seat(ship.previewCamera, seat, SeatName(match, respondent.respondentId),
                            room.phase == "ANSWER" ? ImHuman.Localization.UiLocale.T("Răspunde") : ImHuman.Localization.UiLocale.T("A răspuns"));

            hologram.Status(ImHuman.Localization.UiLocale.F("{0} · Runda {1}/{2} · Jumătatea {3}/2", phase, match.round, match.scoreboard?.totalRounds ?? 3, match.half),
                instruction, !revealPhase || scoreVisible ? CompactScore(match.scoreboard) : "", () =>
            {
                if (!session.Ready || session.Busy) GUILayout.Label(session.Status);
                if (self != null && !revealPhase) GUILayout.Label(ImHuman.Localization.UiLocale.F("Echipa ta · {0}", MatchHologram.TeamName(self.team)));
                bool enabled = GUI.enabled;
                GUI.enabled = enabled && session.Ready && !session.Busy && !revealing;
                if (room.phase == "REVEAL" && GameButton(ImHuman.Localization.UiLocale.T("Jumătatea următoare"))) session.TurnCommand("DEV_NEXT_TURN");
                if (room.phase == "ANSWER" && match.aiStatus == "UNAVAILABLE" &&
                    self != null && self.team != match.askingTeam && GameButton(ImHuman.Localization.UiLocale.T("Reîncearcă răspunsurile AI")))
                    session.TurnCommand("DEV_RETRY_AI");
                GUI.enabled = enabled;
            });
        }

        private bool GameButton(string label)
        {
            if (!GUILayout.Button(label)) return false;
            shipAudio?.GameClick();
            return true;
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused) communication?.StopCapture();
        }

        private void OnDestroy()
        {
            wardrobe?.Dispose();
            communication?.Dispose();
            if (scenes?.Loading != true)
            {
                session?.Dispose();
                session = null;
            }
            menu.Release();
            hologram.Release();
        }
    }
}





