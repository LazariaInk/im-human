#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
namespace ImHuman.Online
{
    internal static class MembershipRegression
    {
        [InitializeOnLoadMethod] static void Run()
        {
            if (!File.Exists("Temp/verify-membership.request")) return;
            EditorApplication.delayCall += Verify;
        }
        static void Verify()
        {
            string report = "";
            try
            {
                var payload = new WirePayload { roomId = "000001", members = new[] { new CrewMember { participantId = "session" } } };
                Check(ShipSession.ContainsLocalMembership(payload, "session"), "lobby membership", ref report);
                payload.members = null; payload.matchId = "match";
                payload.match = new ShipMatch { selfId = "rotated-public-id", participants = new[] { new CrewMember { participantId = "rotated-public-id", identity = "HUMAN", team = "BLUE" } } };
                Check(ShipSession.ContainsLocalMembership(payload, "session"), "active match without members, rotated selfId", ref report);
                Check(!ShipSession.ContainsLocalMembership(payload, null), "unauthenticated snapshot rejected", ref report);
                payload.match.selfId = "missing";
                Check(!ShipSession.ContainsLocalMembership(payload, "session"), "selfId missing from participants rejected", ref report);
                payload.match.selfId = "rotated-public-id"; payload.match.participants[0].identity = "AI";
                Check(!ShipSession.ContainsLocalMembership(payload, "session"), "AI self rejected", ref report);
            }
            catch (Exception e) { report += "FAIL " + e; UnityEngine.Debug.LogException(e); }
            Directory.CreateDirectory("AssetReview"); File.WriteAllText("AssetReview/membership-regression.txt", report);
            File.Delete("Temp/verify-membership.request"); UnityEngine.Debug.Log(report);
        }
        static void Check(bool success, string name, ref string report)
        { if (!success) throw new Exception(name); report += "PASS " + name + Environment.NewLine; }
    }
}
#endif
