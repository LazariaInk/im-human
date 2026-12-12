#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using ImHuman.Localization;
using ImHuman.Presentation;
using UnityEditor;
using UnityEngine;
namespace ImHuman.Online
{
    public static class LocalizationRegression
    {
        [InitializeOnLoadMethod] static void Init()
        { if(File.Exists("Temp/verify-localization.request")) EditorApplication.delayCall += Run; }
        [MenuItem("I'm Human/Tests/Localization RO EN RU")]
        public static void Run()
        {
            string previous = UiLocale.Language, report = "";
            GameObject root = null;
            try
            {
                foreach(var entry in UiLocale.CatalogEntries())
                {
                    var expected = Regex.Matches(entry.ro, @"\{\d+(?:[^}]*)\}").Cast<System.Text.RegularExpressions.Match>().Select(m=>m.Value).OrderBy(x=>x).ToArray();
                    foreach(var text in new[]{entry.en,entry.ru})
                    {
                        if(string.IsNullOrWhiteSpace(text)) throw new Exception("Empty translation: "+entry.ro);
                        var actual = Regex.Matches(text, @"\{\d+(?:[^}]*)\}").Cast<System.Text.RegularExpressions.Match>().Select(m=>m.Value).OrderBy(x=>x).ToArray();
                        if(!expected.SequenceEqual(actual)) throw new Exception("Placeholder mismatch: "+entry.ro);
                    }
                }
                report += "PASS catalog nonempty translations and matching placeholders\n";
                root = PrefabUtility.LoadPrefabContents("Assets/Resources/UI/MainMenuCanvas.prefab");
                var view = root.GetComponent<ShipMenuCanvasView>();
                var locale = root.AddComponent<MenuLocaleView>(); locale.Build(view);
                view.nickname.text = "Înapoi"; // A player name that is also a UI translation key must remain intact.
                foreach(var code in new[]{"ro","en","ru"})
                {
                    UiLocale.SetLanguage(code,false);
                    if(view.playCaption.text != UiLocale.T("JOACĂ")) throw new Exception("Play caption: "+code);
                    if(view.nickname.text != "Înapoi") throw new Exception("Player input translated: "+code);
                    if(UiLocale.F("CONFIRMĂ · {0}/{1}",2,3).Contains("{0}")) throw new Exception("Formatting failed");
                    report += "PASS "+code+" menu refresh, player input unchanged and formatted ballot\n";
                }
                var font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                font.RequestCharactersInTexture("АБВГДЕЁЖЗИЙКЛМНОПРСТУФХЦЧШЩЪЫЬЭЮЯабвгдеёжзийклмнопрстуфхцчшщъыьэюя",20);
                if(!font.HasCharacter('Я') || !font.HasCharacter('ж')) throw new Exception("Cyrillic font missing");
                report += "PASS Cyrillic glyphs\n";
                var votes = new[]{new VoteChoice{respondentId="a",choice="HUMAN"},new VoteChoice{respondentId="b",choice="AI"}};
                var targets = new[]{new RespondentAnswer{respondentId="a",voteEligible=true},new RespondentAnswer{respondentId="b",voteEligible=true}};
                if(!ShipBallotRules.Complete(targets,votes)) throw new Exception("Wire ballot invalid");
                report += "PASS HUMAN/AI protocol choices unchanged under Russian UI\n";
            }
            catch(Exception e) { report+="FAIL "+e; Debug.LogException(e); }
            finally
            {
                if(root!=null) { root.GetComponent<MenuLocaleView>()?.Release(); PrefabUtility.UnloadPrefabContents(root); }
                UiLocale.SetLanguage(previous,false);
                Directory.CreateDirectory("AssetReview"); File.WriteAllText("AssetReview/localization-regression.txt",report);
                if(File.Exists("Temp/verify-localization.request")) File.Delete("Temp/verify-localization.request");
                Debug.Log(report);
            }
        }
    }
}
#endif


