using System;
using System.Collections.Generic;
using System.Linq;

namespace ImHuman.Online
{
    // Maps the visual location chosen by the server to a Unity scene included in the build.
    // The server picks the location; the client never substitutes another one.
    public static class ShipSceneCatalog
    {
        private static readonly Dictionary<string, string> Scenes = new(StringComparer.Ordinal)
        {
            ["ship_main"] = "ShipPreview",
            ["cabin_ward"] = "CabinWard",
            ["crew_quarters"] = "CrewQuarters",
            ["night_arcade"] = "NightArcade",
            ["laboratory"] = "Laboratory"
        };

        public static IEnumerable<string> SceneNames => Scenes.Values;
        public static bool TryGet(string sceneId, out string scene) => Scenes.TryGetValue(sceneId ?? "", out scene);
        // ship_main first: it also holds the main menu, so it must stay the startup scene.
        public static string[] BuildPaths() => Scenes.Values.Select(scene => "Assets/Scenes/" + scene + ".unity").ToArray();
    }
}
