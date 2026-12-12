using System;
using System.Collections.Generic;
using ImHuman.Presentation;
using UnityEngine;
using UnityEngine.UI;
namespace ImHuman.Localization
{
    // Localizes only authored Canvas labels. Typed text and player identity fields are excluded.
    public sealed class MenuLocaleView : MonoBehaviour
    {
        private sealed class Binding { public Text text; public string source, rendered; }
        private readonly List<Binding> labels = new();
        private ShipMenuCanvasView view;
        private Dropdown selector;
        private static readonly string[] Codes = { "ro", "en", "ru" };
        public void Build(ShipMenuCanvasView menu)
        {
            view = menu;
            var original = view.language;
            selector = Instantiate(original, original.transform.parent);
            selector.name = "Interface language - RO EN RU";
            selector.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -250);
            selector.ClearOptions(); selector.AddOptions(new List<string> { "Română", "English", "Русский" });
            selector.SetValueWithoutNotify(Array.IndexOf(Codes, UiLocale.Language));
            selector.onValueChanged.RemoveAllListeners();
            selector.onValueChanged.AddListener(index => UiLocale.SetLanguage(Codes[index]));
            var label = new GameObject("Interface language label", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            label.transform.SetParent(original.transform.parent, false);
            var rect = label.rectTransform; rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(0, -216); rect.sizeDelta = new Vector2(566, 32);
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); label.fontSize = 19; label.color = CrewBluePalette.Ink;
            label.text = "Limba interfeței"; label.raycastTarget = false;
            foreach (var text in menu.GetComponentsInChildren<Text>(true))
            {
                var input = text.GetComponentInParent<InputField>(true);
                if (input != null && input.textComponent == text) continue;
                if (text.GetComponentInParent<Dropdown>(true) != null) continue;
                if (text == view.profileName || text == view.welcome || text == view.partyHistory || text == view.partyRoster ||
                    text == view.roomCaption || Array.IndexOf(view.memberNames, text) >= 0 || text.name is "Nickname" or "Avatar initials") continue;
                if (UiLocale.Has(text.text)) labels.Add(new Binding { text = text, source = text.text });
            }
            UiLocale.Changed += Refresh;
            Refresh();
        }
        private void LateUpdate()
        {
            foreach (var item in labels)
            {
                if (item.text == null) continue;
                if (item.rendered != null && item.text.text != item.rendered)
                {
                    // Runtime owns this label now. Never overwrite new player-authored content.
                    if (!UiLocale.Has(item.text.text)) continue;
                    item.source = item.text.text;
                }
                item.rendered = UiLocale.T(item.source);
                if (item.text.text != item.rendered) item.text.text = item.rendered;
            }
        }
        private void Refresh()
        {
            if (view == null || selector == null) return;
            foreach (var item in labels)
            {
                if (item.text == null) continue;
                item.rendered = UiLocale.T(item.source); item.text.text = item.rendered;
                if (item.text.fontSize >= 12 && item.text.GetComponentInParent<InputField>(true) == null)
                {
                    item.text.resizeTextForBestFit = true;
                    item.text.resizeTextMaxSize = item.text.fontSize;
                    item.text.resizeTextMinSize = Mathf.Max(11, Mathf.FloorToInt(item.text.fontSize * .75f));
                }
            }
            selector.SetValueWithoutNotify(Array.IndexOf(Codes, UiLocale.Language)); selector.RefreshShownValue();
            if (view.language.options.Count > 0) view.language.options[0].text = UiLocale.T("Text original");
            view.language.RefreshShownValue();
            view.RefreshLocalizedCopy();
        }
        private void OnDestroy() { UiLocale.Changed -= Refresh; }
        public void Release() { UiLocale.Changed -= Refresh; }
    }
}
