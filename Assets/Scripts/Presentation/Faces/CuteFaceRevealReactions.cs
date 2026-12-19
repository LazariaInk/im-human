using System.Linq;

namespace ImHuman.Presentation.Faces
{
    /// <summary>
    /// Presentation-only choices for the reveal: which kit look a Cute Mini gets and which reaction plays.
    /// Nothing here is stored or sent; the look is derived from the appearance until the profile has face fields.
    /// </summary>
    public static class CuteFaceRevealReactions
    {
        private static readonly string[] Escaped = { "relieved", "evil_happy", "wink" };
        private static readonly string[] Busted = { "busted_angry", "busted_gloom" };

        /// <summary>escaped = the respondent was not identified. Stable per player and round.</summary>
        public static string EmotionFor(bool escaped, bool timedOut, string playerId, int round)
        {
            if (timedOut) return "busted_gloom";
            var pool = escaped ? Escaped : Busted;
            return pool[Hash(playerId, round) % pool.Length];
        }

        // Kit emotion for each stock Cute Mini expression index (CuteMiniPortrait.Faces), so code that still
        // sets appearance.miniFace (reveal, menu, previews) gets the matching kit face.
        private static readonly string[] MiniFaceEmotions =
        {
            "neutral", "happy", "surprised", "confused", "neutral", "neutral", "neutral",
            "happy", "shocked", "sad", "disappointed", "crying", "comic_angry", "busted_angry", "comic_angry",
            "evil_happy", "smug", "embarrassed", "panicked", "laugh"
        };

        public static string EmotionForMiniFace(int miniFace) =>
            MiniFaceEmotions[UnityEngine.Mathf.Clamp(miniFace, 0, MiniFaceEmotions.Length - 1)];

        public static CuteFaceLook LookFor(AvatarAppearance appearance, string playerId) => LookFor(appearance);

        /// <summary>
        /// The kit look of a character. Derived only from the saved appearance, so the creator, the menu and
        /// every client in a match show the same face; no new profile fields are needed.
        /// </summary>
        public static CuteFaceLook LookFor(AvatarAppearance appearance)
        {
            var catalog = CuteFaceCatalog.Load();
            if (catalog == null) return null;
            var look = catalog.FindPreset(appearance.head == 1 ? "sample_female" : "sample_male").Copy();
            int h = Hash($"{appearance.head}:{appearance.miniSkin}:{appearance.miniHair}:{appearance.miniHairColor}:{appearance.miniGlasses}:{appearance.miniHat}:{appearance.miniMask}", 0);
            look.iris = catalog.irisColors[h % catalog.irisColors.Length].id;
            if (appearance.head != 1) look.brows = new[] { "thick", "straight", "bold", "fluffy" }[(h / 7) % 4];
            // Explicit choices from the character creator override the automatic look.
            look.eyeShape = Pick(catalog.eyeShapes.Select(e => e.id).ToArray(), appearance.miniEyes, look.eyeShape);
            look.iris = Pick(catalog.irisColors.Select(e => e.id).ToArray(), appearance.miniIris, look.iris);
            look.brows = Pick(catalog.browStyles, appearance.miniBrows, look.brows);
            look.lips = Pick(catalog.lipSizes, appearance.miniLips, look.lips);
            return catalog.Enforce(look, appearance.head == 1);
        }

        private static string Pick(string[] options, int choice, string automatic) =>
            choice > 0 && options != null && choice <= options.Length ? options[choice - 1] : automatic;

        private static int Hash(string id, int salt)
        {
            unchecked
            {
                int h = 17 + salt * 31;
                foreach (char c in id ?? "") h = h * 31 + c;
                return h & 0x7fffffff;
            }
        }
    }
}
