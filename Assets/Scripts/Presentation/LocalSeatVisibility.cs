using UnityEngine;

namespace ImHuman.Presentation
{
    /// <summary>
    /// Hides the local player's own astronaut from their own camera while they work at the terminal
    /// (question, answer, vote), so the helmet does not cover the screen. Rendering only: other players
    /// still see the astronaut, and nothing about seats or identities changes.
    /// </summary>
    internal static class LocalSeatVisibility
    {
        private static Transform hiddenSeat;

        internal static void Apply(Transform seat, bool hide)
        {
            Transform target = hide ? seat : null;
            if (target == hiddenSeat) return;
            SetHidden(hiddenSeat, false);
            SetHidden(target, true);
            hiddenSeat = target;
        }

        private static void SetHidden(Transform seat, bool hidden)
        {
            if (seat == null) return;
            // forceRenderingOff leaves Renderer.enabled alone, so it does not fight code that toggles renderers.
            foreach (var renderer in seat.GetComponentsInChildren<Renderer>(true))
                renderer.forceRenderingOff = hidden;
        }
    }
}
