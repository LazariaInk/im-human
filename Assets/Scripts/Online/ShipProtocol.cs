using ImHuman.Presentation;
using System;
using UnityEngine;

namespace ImHuman.Online
{
    // Per-recipient projection. Session tokens are handled only by the connection controller.
    [Serializable] internal sealed class WireMessage
    {
        public int v;
        public string type, requestId;
        public WirePayload payload;
    }

    [Serializable] internal sealed class WirePayload
    {
        public string token, participantId, code, roomId, phase, matchId, serverTime, startsAt;
        public string channel, messageId, senderId, senderName, text;
        public bool enabled;
        public long revision;
        public int maxPlayers;
        public RoomListing[] servers;
        public CrewMember[] members;
        public ShipMatch match;
        public Translation translation;
    }

    [Serializable] internal sealed class RoomListing
    {
        public string roomId, name, phase;
        public int players, maxPlayers;
        public bool joinable;
    }

    [Serializable] internal sealed class CrewMember
    {
        public string participantId, displayName, team, identity;
        public bool connected;
    }

    [Serializable] internal sealed class ShipMatch
    {
        public string mode, turnId, askingTeam, questionerId, question, selfId, aiStatus, sceneId;
        public string phaseDeadline;
        public int round, half;
        public bool ownAnswerSubmitted;
        public CrewMember[] participants;
        public RespondentAnswer[] respondents;
        public VoteChoice[] ownVotes;
        public TurnResult result;
        public LastHalf lastHalf;
        public RespondentResult[] earlyReveals;
        public Scoreboard scoreboard;
        public SceneLoading loading;
    }

    // Aggregate progress only; the server never says which player is still loading.
    [Serializable] internal sealed class SceneLoading
    {
        public bool required, ownReady;
        public int readyPlayers, totalPlayers;
    }

    [Serializable] internal sealed class RespondentAnswer
    {
        public string respondentId, answer;
        public bool voteEligible;
    }

    [Serializable] internal sealed class VoteChoice
    {
        public string respondentId, choice;
    }

    [Serializable] internal sealed class RespondentResult
    {
        public string respondentId, identity, nickname;
        public bool identified, timedOut;
        public WireAppearance appearance;
    }

    [Serializable] internal sealed class TurnResult
    {
        public string outcome;
        public float teamPoints;
        public RespondentResult[] respondents;
    }

    [Serializable] internal sealed class LastHalf
    {
        public string turnId, askingTeam, outcome;
        public float teamPoints;
    }

    [Serializable] internal sealed class ShipProfile
    {
        public string nickname;
        public WireAppearance appearance;
    }

    [Serializable] internal sealed class WireAppearance
    {
        public int version, head, miniSkin, miniHair, miniFace, miniGlasses, miniHat, miniMask, miniHairColor;
        // Version 2: face kit choices (0 = automatic). Version 1 payloads leave them at 0.
        public int miniEyes, miniIris, miniBrows, miniLips;
        internal const int FaceChoiceMax = 16;

        internal static WireAppearance FromLocal(AvatarAppearance appearance)
        {
            int head = Mathf.Clamp(appearance.head, 0, 1);
            return new WireAppearance
            {
                version = 2, head = head, miniSkin = Mathf.Clamp(appearance.miniSkin, 0, 4),
                miniHair = AvatarAppearance.NormalizeMiniHair(head, appearance.miniHair),
                miniFace = Mathf.Clamp(appearance.miniFace, 0, 19),
                miniGlasses = Mathf.Clamp(appearance.miniGlasses, 0, 3),
                miniHat = AvatarAppearance.NormalizeMiniHat(appearance.miniHat), miniMask = Mathf.Clamp(appearance.miniMask, 0, 1),
                miniHairColor = Mathf.Clamp(appearance.miniHairColor, 0, 7),
                miniEyes = Mathf.Clamp(appearance.miniEyes, 0, FaceChoiceMax), miniIris = Mathf.Clamp(appearance.miniIris, 0, FaceChoiceMax),
                miniBrows = Mathf.Clamp(appearance.miniBrows, 0, FaceChoiceMax),
                miniLips = head == 1 ? Mathf.Clamp(appearance.miniLips, 0, FaceChoiceMax) : 0
            };
        }

        internal AvatarAppearance ForReveal() => version is not (1 or 2) ? AvatarAppearance.DefaultMini : new AvatarAppearance
        {
            head = head, miniSkin = miniSkin, miniHair = miniHair, miniFace = miniFace, miniGlasses = miniGlasses,
            miniHat = miniHat, miniMask = miniMask, miniHairColor = miniHairColor,
            miniEyes = miniEyes, miniIris = miniIris, miniBrows = miniBrows, miniLips = miniLips
        };
    }

    [Serializable] internal sealed class Scoreboard
    {
        public string winnerTeam, finishReason;
        public WinnerRow[] winners;
        public PlayerScoreRow[] players;
        public int totalRounds, completedHalves;
        public ScoreRow[] rows;
    }

    [Serializable] internal sealed class PlayerScoreRow
    {
        public string nickname, team;
        public int points, correctGuesses, incorrectGuesses, timeoutPenalties;
    }

    [Serializable] internal sealed class WinnerRow
    {
        public string nickname;
        public int wins;
    }

    [Serializable] internal sealed class ScoreRow
    {
        public string team;
        public float points;
    }
    [Serializable] internal sealed class Translation
    {
        public string language;
        public TranslatedText text;
    }

    [Serializable] internal sealed class TranslatedText
    {
        public string question;
        [NonSerialized] internal System.Collections.Generic.Dictionary<string, string> answers;
        internal string Answer(string id, string fallback) => answers != null && answers.TryGetValue(id, out var value) ? value : fallback;
    }
}
