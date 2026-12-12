using UnityEngine;

namespace ImHuman.Presentation
{
    public static class CrewBluePalette
    {
        public static readonly Color Ink = new(.94f, .97f, 1);
        public static readonly Color Muted = new(.60f, .71f, .86f);
        public static readonly Color Accent = new(.46f, .77f, 1);
        public static readonly Color DeepInk = new(.035f, .13f, .29f);

        public static string Shape(string name) => name switch
        {
            "panel" or "panel-header" or "panel-light" or "card" => "panel",
            "surface" or "row" or "banner" => "surface",
            "row-hover" => "surface-hover",
            "button-primary" => "primary",
            "button-primary-hover" => "primary-hover",
            "button-primary-active" => "primary-pressed",
            "button" or "close" => "secondary",
            "button-hover" or "close-hover" => "secondary-hover",
            "button-active" => "secondary-pressed",
            "button-disabled" or "toggle-disabled" => "disabled",
            "toggle-on" => "checked",
            "toggle-off" => "input",
            "input" or "input-focused" or "progress-track" or "progress-fill" or "slider-thumb" => name,
            _ => null
        };
    }
}
