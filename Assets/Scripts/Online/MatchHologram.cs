using System;
using System.Linq;
using System.Globalization;
using UnityEngine;

namespace ImHuman.Online
{
    internal sealed class MatchHologram
    {
        private static readonly Color Cyan = new(.35f, .88f, 1f);
        private GUIStyle title, caption, body, seatLabel, panelStyle;
        private Vector2 resultScroll;

        internal void Status(string phase, string instruction, string score, Action controls)
        {
            EnsureStyles();
            float width = Mathf.Min(365, Screen.width * .44f);
            GUILayout.BeginArea(new Rect(16, 90, width, Screen.height - 100));
            GUILayout.BeginVertical(panelStyle);
            GUILayout.Label(phase, caption);
            GUILayout.Label(instruction, title);
            if (!string.IsNullOrEmpty(score)) GUILayout.Label(score, body);
            controls();
            GUILayout.EndVertical();
            GUILayout.EndArea();
        }

        internal void Seat(Camera camera, Transform seat, string actor, string action)
        {
            if (camera == null || seat == null) return;
            EnsureStyles();
            var head = seat.GetComponent<Presentation.SpaceBuddySeatPreview>()?.Head;
            Vector3 anchor = (head != null ? head.position : seat.position + Vector3.up * 1.7f) + Vector3.up * .74f;
            Vector3 point = camera.WorldToScreenPoint(anchor);
            if (point.z <= 0 || point.x < 0 || point.x > Screen.width || point.y < 0 || point.y > Screen.height) return;
            const float width = 174;
            var rect = new Rect(Mathf.Clamp(point.x - width * .5f, 4, Screen.width - width - 4), Screen.height - point.y - 32, width, 26);
            Paint(rect);
            GUI.Label(rect, actor + " · " + action, seatLabel);
        }

        internal void Final(Scoreboard board, string ownTeam, bool canReplay, Action replay, string replayLabel = "Revanșă")
        {
            EnsureStyles();
            bool hasWinner = board.winnerTeam is "BLUE" or "RED";
            string heading = hasWinner && !string.IsNullOrEmpty(ownTeam)
                ? board.winnerTeam == ownTeam ? ImHuman.Localization.UiLocale.T("YOU WIN") : ImHuman.Localization.UiLocale.T("YOU LOSE")
                : board.finishReason == "DRAW" ? ImHuman.Localization.UiLocale.T("EGALITATE") : ImHuman.Localization.UiLocale.T("Meci încheiat");
            float width = Mathf.Min(680, Screen.width - 32);
            float height = Mathf.Min(410, Screen.height - 26);
            var rect = new Rect((Screen.width - width) / 2, (Screen.height - height) * .46f, width, height);
            Paint(rect);
            GUILayout.BeginArea(new Rect(rect.x + 34, rect.y + 24, rect.width - 68, rect.height - 48));
            GUILayout.Label(ImHuman.Localization.UiLocale.T("REZULTAT FINAL"), caption);
            var previousHeadingColor = GUI.contentColor;
            GUI.contentColor = hasWinner && !string.IsNullOrEmpty(ownTeam)
                ? board.winnerTeam == ownTeam ? new Color(.35f, 1f, .60f) : new Color(1f, .35f, .38f)
                : Cyan;
            var resultTitle = new GUIStyle(title);
            resultTitle.fontSize = 34;
            resultTitle.normal.textColor = GUI.contentColor;
            GUILayout.Label(heading, resultTitle);
            GUI.contentColor = previousHeadingColor;
            if (hasWinner)
                GUILayout.Label(ImHuman.Localization.UiLocale.F("Echipa {0} câștigă", TeamName(board.winnerTeam).ToLowerInvariant()) +
                    (board.finishReason == "ABANDONMENT" ? ImHuman.Localization.UiLocale.T(" prin abandon.") : "."), body);
            else if (board.finishReason == "ABANDONMENT") GUILayout.Label(ImHuman.Localization.UiLocale.T("Meci abandonat."), body);
            GUILayout.Label(ImHuman.Localization.UiLocale.F("{0}/{1} jumătăți · {2} runde", board.completedHalves, board.totalRounds * 2, board.totalRounds), body);
            GUILayout.Space(10);
            resultScroll = GUILayout.BeginScrollView(resultScroll);
            GUILayout.BeginHorizontal();
            DrawTeam(board, "BLUE", new Color(.35f, .82f, 1f));
            DrawTeam(board, "RED", new Color(1f, .56f, .59f));
            GUILayout.EndHorizontal();
            GUILayout.EndScrollView();
            bool enabled = GUI.enabled;
            GUI.enabled = enabled && canReplay;
            if (GUILayout.Button(ImHuman.Localization.UiLocale.T(replayLabel), GUILayout.Height(32))) replay();
            GUI.enabled = enabled;
            GUILayout.EndArea();
        }

        private void DrawTeam(Scoreboard board, string team, Color color)
        {
            var score = (board.rows ?? Array.Empty<ScoreRow>()).FirstOrDefault(row => row.team == team);
            GUILayout.BeginVertical(panelStyle, GUILayout.ExpandWidth(true));
            var previous = GUI.contentColor;
            GUI.contentColor = color;
            GUILayout.Label($"{TeamName(team)}   {Points(score?.points ?? 0)}", title);
            GUI.contentColor = previous;
            if (board.players != null && board.players.Length > 0)
            {
                GUILayout.Label(ImHuman.Localization.UiLocale.T("Puncte · corecte / greșite · expirări"), caption);
                foreach (var player in board.players.Where(player => player.team == team).OrderByDescending(player => player.points))
                {
                    GUILayout.BeginHorizontal();
                    GUILayout.Label(player.nickname, body, GUILayout.ExpandWidth(true));
                    GUILayout.Label($"{Points(player.points)} · {player.correctGuesses}/{player.incorrectGuesses} · {player.timeoutPenalties}", body, GUILayout.Width(132));
                    GUILayout.EndHorizontal();
                }
            }
            else if (board.winnerTeam == team)
                foreach (var player in board.winners ?? Array.Empty<WinnerRow>())
                    GUILayout.Label(player.nickname, body);
            GUILayout.EndVertical();
        }

        internal static string Points(float value) => value.ToString("+0.##;-0.##;0", CultureInfo.InvariantCulture);

        internal static string TeamName(string team) => team == "BLUE" ? ImHuman.Localization.UiLocale.T("Albastru") : team == "RED" ? ImHuman.Localization.UiLocale.T("Roșu") : ImHuman.Localization.UiLocale.T("Echipă");

        private static void Paint(Rect rect)
        {
            if (rect.width < 1 || rect.height < 1) return;
            Presentation.CrewUiTheme.DrawPanel(rect);
        }

        internal void Release() { }

        private void EnsureStyles()
        {
            if (title != null) return;
            panelStyle = Presentation.CrewUiTheme.Panel("surface", 14);
            title = Presentation.CrewUiTheme.Text(23, true);
            caption = Presentation.CrewUiTheme.Text(12, true, Presentation.CrewUiTheme.Accent);
            body = Presentation.CrewUiTheme.Text(15);
            seatLabel = new GUIStyle(caption) { alignment = TextAnchor.MiddleCenter, wordWrap = false, clipping = TextClipping.Clip };
        }
    }
}

