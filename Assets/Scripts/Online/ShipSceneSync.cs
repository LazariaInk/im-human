using System;
using ImHuman.Presentation;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ImHuman.Online
{
    // Brings the client to the scene required by the latest snapshot. Each scene has its own
    // controller, so the connection lives here and is adopted by the controller of the new scene.
    internal sealed class ShipSceneSync
    {
        private const double CrewTimeout = 15;
        internal static ShipSession Session;
        internal static string Credential = "";
        private static string menuScene;

        private readonly ShipPreviewController ship;
        private readonly string current;
        private AsyncOperation loading;
        private string failedTarget;
        private double crewDeadline;
        private bool crewFailed;

        internal ShipSceneSync(ShipPreviewController ship)
        {
            this.ship = ship;
            current = ship.gameObject.scene.name;
        }

        internal string Error { get; private set; }
        internal bool Loading => loading != null;
        internal float Progress => loading == null ? 1 : Mathf.Clamp01(loading.progress / .9f);
        internal bool AtMenu => menuScene == null || menuScene == current;

        // Play Mode keeps static state between runs because domain reload is disabled.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            Close();
            Credential = "";
            menuScene = null;
            Application.quitting -= Close;
            Application.quitting += Close;
        }

        private static void Close()
        {
            Session?.Dispose();
            Session = null;
        }

        // True when the snapshot can be presented here. Evaluated from current state on every frame,
        // so a load finishing after a reset or exit is simply re-evaluated by the next controller.
        internal bool Prepare(WirePayload room)
        {
            if (loading != null) return false;
            if (!Target(room, out string target)) return false;
            if (target == current)
            {
                failedTarget = null;
                if (!crewFailed) Error = null;
                return true;
            }
            if (target != failedTarget) Load(target, room?.match?.sceneId);
            return false;
        }

        internal void Retry()
        {
            Error = failedTarget = null;
            if (!crewFailed) return;
            crewFailed = false;
            crewDeadline = 0;
            foreach (var seat in ship.seats)
                if (seat != null && seat.TryGetComponent(out SpaceBuddySeatPreview buddy)) buddy.Apply();
        }

        // Seats build their characters in Start; confirming earlier would report an empty room.
        internal bool CrewReady(double now)
        {
            foreach (var seat in ship.seats)
            {
                if (seat == null) continue;
                if (seat.TryGetComponent(out SpaceBuddySeatPreview buddy) && buddy.PreviewActive &&
                    buddy.Head != null && buddy.Helmet != null) continue;
                if (crewDeadline == 0) crewDeadline = now + CrewTimeout;
                if (now >= crewDeadline && !crewFailed)
                {
                    crewFailed = true;
                    Fail("SCENE_INIT_FAILED", current);
                }
                return false;
            }
            return true;
        }

        private bool Target(WirePayload room, out string target)
        {
            target = room == null ? menuScene ?? current : current;
            if (string.IsNullOrEmpty(room?.matchId) || room.match == null) return true;
            string id = room.match.sceneId;
            // Servers without scene support never enter LOADING and do not send an ID.
            if (string.IsNullOrEmpty(id) && room.phase != "LOADING") return true;
            if (ShipSceneCatalog.TryGet(id, out target)) return true;
            if (Error == null) Fail("SCENE_UNKNOWN", id);
            return false;
        }

        private void Load(string target, string sceneId)
        {
            failedTarget = target;
            if (!Application.CanStreamedLevelBeLoaded(target))
            {
                Fail("SCENE_NOT_IN_BUILD", sceneId ?? target);
                return;
            }
            menuScene ??= current;
            Error = null;
            loading = SceneManager.LoadSceneAsync(target, LoadSceneMode.Single);
            if (loading == null) Fail("SCENE_LOAD_FAILED", sceneId ?? target);
            else Debug.Log("Loading match scene: " + (sceneId ?? "menu") + " -> " + target);
        }

        private void Fail(string code, string sceneId)
        {
            Error = code;
            Debug.LogError("Match scene " + code + ": " + (string.IsNullOrEmpty(sceneId) ? "<missing>" : sceneId));
        }
    }
}
