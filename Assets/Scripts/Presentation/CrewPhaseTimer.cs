using System;
using UnityEngine;

namespace ImHuman.Presentation
{
    internal static class CrewPhaseTimer
    {
        internal static void DrawScreenAlert()
        {
            var previous = GUI.color;
            float pulse = .5f + .5f * Mathf.Sin(Time.unscaledTime * 5);
            GUI.color = new Color(1, .06f, .10f, .035f + .10f * pulse);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = previous;
        }
        internal static void Draw(string phase, double seconds, float fraction, bool available)
        {
            string action = phase == "QUESTION" ? ImHuman.Localization.UiLocale.T("Pune întrebarea") : ImHuman.Localization.UiLocale.T("Răspunde");
            float width = Mathf.Min(520, Screen.width - 36);
            var rect = new Rect((Screen.width - width) / 2, 22, width, 88);
            var old = GUI.color;
            CrewUiTheme.DrawPanel(rect, "banner");
            var accent = seconds <= 5 && available ? CrewUiTheme.Warning : CrewUiTheme.Accent;
            var label = CrewUiTheme.Text(26, true, accent);
            label.alignment = TextAnchor.MiddleCenter;
            GUI.color = Color.white;
            GUI.Label(new Rect(rect.x + 8, rect.y + 8, width - 16, 40), available && seconds > 0
                ? $"{action}  ·  {Math.Ceiling(seconds):00}s" : ImHuman.Localization.UiLocale.T("Așteptăm confirmarea serverului…"), label);
            CrewUiTheme.Progress(new Rect(rect.x + 24, rect.yMax - 23, width - 48, 9), fraction, seconds <= 5 ? accent : (Color?)null);
            GUI.color = accent;
            float dot = Mathf.Repeat(Time.unscaledTime * .6f, 1);
            GUI.DrawTexture(new Rect(rect.x + 15 + (width - 34) * dot, rect.yMax - 29, 4, 4), Texture2D.whiteTexture);
            GUI.color = old;
        }
    }
}
