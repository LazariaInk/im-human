using System;
using System.Collections.Generic;
using System.Linq;

namespace ImHuman.Presentation.Faces
{
    /// <summary>
    /// Character-creator options for the face kit. Values are the AvatarAppearance face fields:
    /// 0 = automatic, k = catalog entry k - 1. Lists follow the catalog exported from the blend.
    /// </summary>
    public static class CuteFaceChoices
    {
        public readonly struct Options
        {
            public readonly string[] labels;
            public readonly int[] values;
            public Options(string[] labels, int[] values) { this.labels = labels; this.values = values; }
            public int IndexOf(int value) => Math.Max(0, Array.IndexOf(values, value));
        }

        private static readonly Dictionary<string, string> Names = new()
        {
            ["round"] = "Rotunzi", ["oval"] = "Ovali", ["sleepy"] = "Somnoroși",
            ["blue"] = "Albaștri", ["green"] = "Verzi", ["brown"] = "Căprui", ["amber"] = "Chihlimbar",
            ["gray"] = "Gri", ["violet"] = "Violet",
            ["thin"] = "Subțiri", ["thick"] = "Groase", ["arched"] = "Arcuite", ["straight"] = "Drepte",
            ["short"] = "Scurte", ["fluffy"] = "Pufoase", ["quirky"] = "Jucăușe", ["bold"] = "Accentuate",
            ["none"] = "Fără", ["medium"] = "Medii", ["full"] = "Pline",
        };

        public static Options Eyes() => Build(CuteFaceCatalog.Load()?.eyeShapes?.Select(e => e.id), _ => true);
        public static Options Iris() => Build(CuteFaceCatalog.Load()?.irisColors?.Select(e => e.id), _ => true);

        public static Options Brows(bool female)
        {
            var catalog = CuteFaceCatalog.Load();
            var allowed = catalog == null ? null : new HashSet<string>(catalog.BrowStylesFor(female));
            return Build(catalog?.browStyles, id => allowed != null && allowed.Contains(id));
        }

        public static Options Lips(bool female)
        {
            var catalog = CuteFaceCatalog.Load();
            var allowed = catalog == null ? null : new HashSet<string>(catalog.LipSizesFor(female));
            return Build(catalog?.lipSizes, id => allowed != null && allowed.Contains(id));
        }

        private static Options Build(IEnumerable<string> ids, Func<string, bool> allowed)
        {
            var labels = new List<string> { "Automat" };
            var values = new List<int> { 0 };
            int index = 0;
            foreach (var id in ids ?? Enumerable.Empty<string>())
            {
                index++;
                if (!allowed(id)) continue;
                labels.Add(Names.TryGetValue(id, out var name) ? name : id);
                values.Add(index);
            }
            return new Options(labels.ToArray(), values.ToArray());
        }
    }
}
