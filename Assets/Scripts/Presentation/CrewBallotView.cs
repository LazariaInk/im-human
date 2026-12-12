using System;
using System.Linq;
using ImHuman.Online;
using UnityEngine;
using UnityEngine.UI;

namespace ImHuman.Presentation
{
    internal sealed class CrewBallotView : MonoBehaviour
    {
        private sealed class Card
        {
            internal string Id;
            internal Text Answer, Name, HumanLabel, AiLabel;
            internal Button Human, Ai;
        }
        private readonly Card[] cards = new Card[3];
        private VoteChoice[] choices;
        private bool canVote, pending, submittedBallot;
        private string turn;
        private Font font;
        private RectTransform content;
        private Text prompt;
        internal event Action Changed;
        internal bool Complete => canVote && !pending && choices?.Length > 0 &&
            choices.All(vote => vote.choice is "HUMAN" or "AI");
        internal VoteChoice[] Choices => choices?.Select(vote =>
            new VoteChoice { respondentId = vote.respondentId, choice = vote.choice }).ToArray();
        internal string Progress => canVote ? ImHuman.Localization.UiLocale.F("CONFIRMĂ ({0}/{1})", choices.Count(v => v.choice != null), choices.Length) : submittedBallot ? ImHuman.Localization.UiLocale.T("VOT ÎNREGISTRAT") : ImHuman.Localization.UiLocale.T("RĂSPUNSURILE ECHIPEI");

        internal void Build(RectTransform parent, Font font)
        {
            this.font = font;
            var root = gameObject.GetComponent<RectTransform>();
            root.SetParent(parent, false);
            root.anchorMin = root.anchorMax = new Vector2(0, 1);
            root.pivot = new Vector2(0, 1);
            root.anchoredPosition = new Vector2(30, -116);
            root.sizeDelta = new Vector2(840, 300);
            CrewUiTheme.Image(gameObject.AddComponent<Image>(), "surface");
            gameObject.AddComponent<RectMask2D>();
            content = new GameObject("Three responses", typeof(RectTransform)).GetComponent<RectTransform>();
            content.SetParent(root, false);
            content.anchorMin = content.anchorMax = content.pivot = new Vector2(0, 1);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = new Vector2(810, 300);
            var scroll = gameObject.AddComponent<ScrollRect>();
            scroll.viewport = root;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 40;
            prompt = Label("Question", 23, new Color(.72f, .88f, .95f));
            for (int i = 0; i < cards.Length; i++)
            {
                int index = i;
                var card = cards[i] = new Card();
                card.Name = Label("Respondent", 26, new Color(.37f, .9f, 1));
                card.Answer = Label("Answer", 24, Color.white);
                card.Human = Button(ImHuman.Localization.UiLocale.T("OM"), out card.HumanLabel, () => Select(index, "HUMAN"));
                card.Ai = Button(ImHuman.Localization.UiLocale.T("AI"), out card.AiLabel, () => Select(index, "AI"));
            }
        }

        internal void Show(string turnId, string question, RespondentAnswer[] responses, string[] names, VoteChoice[] submitted, bool eligible)
        {
            if (responses?.Length != 3) return;
            var targets = ShipBallotRules.Targets(responses);
            bool reset = turn != turnId || choices == null ||
                !targets.Select(r => r.respondentId).SequenceEqual(choices.Select(v => v.respondentId));
            if (reset)
            {
                turn = turnId;
                choices = targets.Select(r => new VoteChoice { respondentId = r.respondentId }).ToArray();
                GetComponent<ScrollRect>().verticalNormalizedPosition = 1;
            }
            submittedBallot = submitted?.Length > 0;
            canVote = eligible && !submittedBallot;
            if (submittedBallot)
                foreach (var vote in choices)
                    vote.choice = submitted.FirstOrDefault(v => v.respondentId == vote.respondentId)?.choice;
            prompt.text = question ?? "";
            prompt.rectTransform.sizeDelta = new Vector2(770, 0);
            float promptHeight = Mathf.Max(30, prompt.preferredHeight + 14);
            Position(prompt.rectTransform, 16, 8, 770, promptHeight);
            float y = promptHeight + 22;
            for (int i = 0; i < 3; i++)
            {
                var card = cards[i];
                card.Id = responses[i].respondentId;
                card.Name.text = names[i];
                Position(card.Name.rectTransform, 16, y, 770, 34);
                y += 38;
                card.Answer.text = responses[i].answer ?? ImHuman.Localization.UiLocale.T("Nu a răspuns");
                card.Human.gameObject.SetActive(responses[i].voteEligible);
                card.Ai.gameObject.SetActive(responses[i].voteEligible);
                card.Answer.rectTransform.sizeDelta = new Vector2(770, 0);
                float height = Mathf.Max(40, card.Answer.preferredHeight + 8);
                Position(card.Answer.rectTransform, 16, y, 770, height);
                y += height + 8;
                Position(card.Human.GetComponent<RectTransform>(), 16, y, 368, 48);
                Position(card.Ai.GetComponent<RectTransform>(), 402, y, 368, 48);
                y += 70;
            }
            content.sizeDelta = new Vector2(810, y);
            RefreshButtons();
            gameObject.SetActive(true);
        }

        internal void SetPending(bool value) { pending = value; RefreshButtons(); }

        private void Select(int index, string choice)
        {
            if (!canVote || pending) return;
            var vote = choices.FirstOrDefault(v => v.respondentId == cards[index].Id);
            if (vote == null) return;
            vote.choice = choice;
            RefreshButtons();
            Changed?.Invoke();
        }

        private void RefreshButtons()
        {
            if (choices == null) return;
            for (int i = 0; i < cards.Length; i++)
            {
                var card = cards[i];
                var choice = choices.FirstOrDefault(v => v.respondentId == card.Id)?.choice;
                card.Human.interactable = card.Ai.interactable = canVote && !pending;
                card.HumanLabel.text = choice == "HUMAN" ? ImHuman.Localization.UiLocale.T("✓ OM") : ImHuman.Localization.UiLocale.T("OM");
                card.AiLabel.text = choice == "AI" ? ImHuman.Localization.UiLocale.T("✓ AI") : ImHuman.Localization.UiLocale.T("AI");
                CrewUiTheme.ApplyButton(card.Human, choice == "HUMAN");
                CrewUiTheme.ApplyButton(card.Ai, choice == "AI");
                card.HumanLabel.color = choice == "HUMAN" ? CrewBluePalette.DeepInk : CrewUiTheme.Ink;
                card.AiLabel.color = choice == "AI" ? CrewBluePalette.DeepInk : CrewUiTheme.Ink;
            }
        }

        private Text Label(string name, int size, Color color)
        {
            var label = new GameObject(name, typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            label.transform.SetParent(content, false);
            label.font = font;
            label.fontSize = size;
            label.color = color;
            label.supportRichText = false;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            return label;
        }

        private Button Button(string name, out Text caption, Action action)
        {
            var button = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button)).GetComponent<Button>();
            button.transform.SetParent(content, false);
            button.targetGraphic = button.GetComponent<Image>();
            CrewUiTheme.ApplyButton(button);
            caption = Label(name, 24, Color.white);
            caption.font = CrewUiTheme.HeadingFont;
            caption.fontStyle = FontStyle.Bold;
            caption.transform.SetParent(button.transform, false);
            caption.alignment = TextAnchor.MiddleCenter;
            caption.rectTransform.anchorMin = Vector2.zero;
            caption.rectTransform.anchorMax = Vector2.one;
            caption.rectTransform.offsetMin = caption.rectTransform.offsetMax = Vector2.zero;
            button.onClick.AddListener(() => action());
            return button;
        }

        private static void Position(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
        }
    }
}

