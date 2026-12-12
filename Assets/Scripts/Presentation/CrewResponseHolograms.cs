using System;
using System.Collections.Generic;
using System.Linq;
using ImHuman.Online;
using UnityEngine;

namespace ImHuman.Presentation
{
    // Screen-facing holograms projected from the actual respondent seats.
    internal sealed class CrewResponseHolograms : MonoBehaviour
    {
        private sealed class Card
        {
            internal RespondentAnswer Response;
            internal string Name, Choice;
            internal Transform Seat;
            internal Vector2 Scroll;
        }
        private readonly List<Card> cards = new();
        private string turn, question;
        private Camera camera;
        private bool eligible, submitted, pending, shown;
        private double previewVoteEnd;
        private float previewVoteDuration;
        internal void StartPreviewVoteTimer(float seconds)
        {
            previewVoteDuration = Mathf.Max(1, seconds);
            previewVoteEnd = Time.realtimeSinceStartupAsDouble + previewVoteDuration;
        }
        private GUIStyle panel, title, body, button, selectedButton, confirmButton, small;
        internal event Action<VoteChoice[]> Confirmed;
        internal bool HasCompleteBallot => eligible && !submitted && !pending && cards.Any(c => c.Response.voteEligible) &&
            cards.Where(c => c.Response.voteEligible).All(c => c.Choice is "HUMAN" or "AI");

        internal void Show(Camera camera, string turnId, string question, RespondentAnswer[] responses,
            string[] names, Func<string, Transform> findSeat, VoteChoice[] ownVotes, bool eligible, RespondentResult[] earlyReveals = null)
        {
            this.camera = camera;
            this.question = question;
            shown = true;
            this.eligible = eligible;
            submitted = ownVotes?.Length > 0;
            if (turn != turnId || cards.Count != responses.Length ||
                !cards.Select(c => c.Response.respondentId).SequenceEqual(responses.Select(r => r.respondentId)))
            { cards.Clear(); turn = turnId; }
            for (int i = 0; i < responses.Length; i++)
            {
                if (i >= cards.Count) cards.Add(new Card());
                var card = cards[i];
                card.Response = responses[i];
                var early = earlyReveals?.FirstOrDefault(r => r.respondentId == responses[i].respondentId && r.timedOut);
                card.Name = early?.nickname ?? names[i];
                card.Seat = findSeat(responses[i].respondentId);
                if (submitted) card.Choice = ownVotes.FirstOrDefault(v => v.respondentId == responses[i].respondentId)?.choice;
            }
        }

        internal void SetPending(bool value) => pending = value;
        internal void Hide() => shown = false;
        internal void Clear() { Hide(); cards.Clear(); turn = null; pending = submitted = eligible = false; previewVoteEnd = 0; }

        private Vector3 Anchor(Card card)
        {
            var head = card.Seat?.GetComponent<SpaceBuddySeatPreview>()?.Head;
            return camera.WorldToScreenPoint((head != null ? head.position : card.Seat.position + Vector3.up * 1.7f) + Vector3.up * .48f);
        }

        private void OnGUI()
        {
            using var theme = CrewUiTheme.Use();
            if (!shown || camera == null || cards.Count == 0) return;
            Styles();
            double previewRemaining = Math.Max(0, previewVoteEnd - Time.realtimeSinceStartupAsDouble);
            if (previewVoteEnd > 0 && eligible && !submitted && !pending && previewRemaining <= 5)
                CrewPhaseTimer.DrawScreenAlert();
            float scale = Mathf.Clamp(Screen.height / 900f, .75f, 1.25f);
            float width = Mathf.Min(278 * scale, (Screen.width - 64) / 3f);
            title.fontSize = Mathf.RoundToInt(17 * scale);
            body.fontSize = Mathf.RoundToInt(15 * scale);
            button.fontSize = selectedButton.fontSize = Mathf.RoundToInt(15 * scale);
            small.fontSize = Mathf.RoundToInt(12 * scale);
            var ordered = cards.Where(c => c.Seat != null).OrderBy(c => Anchor(c).x).ToArray();
            GUI.Label(new Rect(25, 18, Screen.width - 50, 54 * scale), question ?? "", title);
            foreach (var card in ordered)
            {
                Vector3 point = Anchor(card);
                if (point.z <= 0) continue;
                float padding = 14 * scale;
                float textWidth = width - padding * 2 - 10;
                string answer = card.Response.answer ?? ImHuman.Localization.UiLocale.T("Nu a răspuns");
                float textHeight = body.CalcHeight(new GUIContent(answer), textWidth);
                float answerHeight = Mathf.Clamp(textHeight, 24 * scale, 88 * scale);
                float height = answerHeight + 83 * scale;
                int lane = Array.IndexOf(ordered, card);
                float laneWidth = Screen.width / (float)ordered.Length;
                float x = Mathf.Clamp(point.x - width / 2, lane * laneWidth + 8, (lane + 1) * laneWidth - width - 8);
                float y = Mathf.Clamp(Screen.height - point.y - height - 100 * scale, 74 * scale, Screen.height - height - 125 * scale);
                var rect = new Rect(x, y, width, height);
                // A fine arrow connects the raised speech bubble to its astronaut.
                var previous = GUI.color;
                GUI.color = new Color(.46f, .77f, 1, .65f);
                float anchorY = Screen.height - point.y;
                var start = new Vector2(Mathf.Clamp(point.x, x + 18 * scale, rect.xMax - 18 * scale), rect.yMax - 2);
                var tip = new Vector2(point.x, anchorY - 5 * scale);
                Line(start, tip);
                var direction = (tip - start).normalized;
                var side = new Vector2(-direction.y, direction.x);
                Line(tip - direction * 8 * scale + side * 4 * scale, tip);
                Line(tip - direction * 8 * scale - side * 4 * scale, tip);
                GUI.color = previous;
                GUI.Box(rect, GUIContent.none, panel);
                GUI.Label(new Rect(x + padding, y + 8 * scale, width - padding * 2, 24 * scale), card.Name, title);
                var answerRect = new Rect(x + padding, y + 34 * scale, width - padding * 2, answerHeight);
                card.Scroll = GUI.BeginScrollView(answerRect, card.Scroll, new Rect(0, 0, textWidth, Mathf.Max(answerHeight, textHeight)));
                GUI.Label(new Rect(0, 0, textWidth, Mathf.Max(answerHeight, textHeight)), answer, body);
                GUI.EndScrollView();
                var controls = new Rect(x + padding, rect.yMax - 39 * scale, width - padding * 2, 29 * scale);
                if (!card.Response.voteEligible)
                    GUI.Label(controls, ImHuman.Localization.UiLocale.T("Timp expirat · −1 punct personal"), small);
                else
                {
                    bool enabled = GUI.enabled;
                    GUI.enabled = enabled && eligible && !submitted && !pending;
                    float half = (controls.width - 8 * scale) / 2;
                    if (ChoiceButton(new Rect(controls.x, controls.y, half, controls.height), ImHuman.Localization.UiLocale.T("OM"), card.Choice == "HUMAN")) card.Choice = "HUMAN";
                    if (ChoiceButton(new Rect(controls.xMax - half, controls.y, half, controls.height), ImHuman.Localization.UiLocale.T("AI"), card.Choice == "AI")) card.Choice = "AI";
                    GUI.enabled = enabled;
                }
            }
            int total = cards.Count(c => c.Response.voteEligible);
            int selected = cards.Count(c => c.Response.voteEligible && c.Choice != null);
            var confirm = new Rect(Screen.width / 2f - 180 * scale, Screen.height - 74 * scale, 360 * scale, 48 * scale);
            if (eligible && !submitted && total > 0)
                CrewUiTheme.Progress(new Rect(confirm.x + 12 * scale, confirm.y - 12 * scale, confirm.width - 24 * scale, 5 * scale), selected / (float)total);
            if (eligible || submitted)
            {
                bool enabled = GUI.enabled;
                GUI.enabled = enabled && HasCompleteBallot;
                bool previewTimed = previewVoteEnd > 0 && !submitted && !pending;
                string caption = submitted ? ImHuman.Localization.UiLocale.T("BULETIN ÎNREGISTRAT") : pending ? ImHuman.Localization.UiLocale.T("SE TRIMITE…") :
                    ImHuman.Localization.UiLocale.F("CONFIRMĂ · {0}/{1}", selected, total) + (previewTimed ? $" · {Math.Ceiling(previewRemaining):00}s" : "");
                if (GUI.Button(confirm, caption, confirmButton))
                {
                    pending = true;
                    Confirmed?.Invoke(cards.Where(c => c.Response.voteEligible).Select(c =>
                        new VoteChoice { respondentId = c.Response.respondentId, choice = c.Choice }).ToArray());
                }
                GUI.enabled = enabled;
                if (previewTimed)
                    CrewUiTheme.Progress(new Rect(confirm.x + 14 * scale, confirm.yMax - 9 * scale, confirm.width - 28 * scale, 4 * scale),
                        (float)(previewRemaining / previewVoteDuration), previewRemaining <= 5 ? new Color(1, .22f, .28f) : (Color?)null);
            }
            else GUI.Label(confirm, ImHuman.Localization.UiLocale.T("Echipa adversă votează…"), title);
        }

        private static void Line(Vector2 from, Vector2 to)
        {
            var matrix = GUI.matrix;
            var delta = to - from;
            GUIUtility.RotateAroundPivot(Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg, from);
            GUI.DrawTexture(new Rect(from.x, from.y, delta.magnitude, 1), Texture2D.whiteTexture);
            GUI.matrix = matrix;
        }

        private bool ChoiceButton(Rect rect, string text, bool selected)
        {
            bool clicked = GUI.Button(rect, (selected ? "✓ " : "") + text, selected ? selectedButton : button);
            return clicked;
        }

        private void Styles()
        {
            if (panel != null) return;
            panel = CrewUiTheme.Panel("card", 14);
            title = CrewUiTheme.Text(22, true, CrewUiTheme.Accent);
            title.alignment = TextAnchor.MiddleCenter;
            body = CrewUiTheme.Text(16);
            button = CrewUiTheme.Button();
            selectedButton = CrewUiTheme.Button(true);
            confirmButton = CrewUiTheme.Button(true, 20);
            small = new GUIStyle(body) { fontSize = 13, alignment = TextAnchor.MiddleCenter };
        }

    }
}

