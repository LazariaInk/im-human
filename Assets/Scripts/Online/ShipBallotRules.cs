using System;
using System.Linq;

namespace ImHuman.Online
{
    internal static class ShipBallotRules
    {
        internal static RespondentAnswer[] Targets(RespondentAnswer[] respondents) =>
            (respondents ?? Array.Empty<RespondentAnswer>()).Where(r => r != null && r.voteEligible).ToArray();

        internal static bool Complete(RespondentAnswer[] respondents, VoteChoice[] votes)
        {
            var targets = Targets(respondents);
            if (targets.Length < 1 || targets.Length > 3 || votes?.Length != targets.Length) return false;
            var ids = new System.Collections.Generic.HashSet<string>(StringComparer.Ordinal);
            return votes.All(v => v != null && v.choice is "HUMAN" or "AI" &&
                ids.Add(v.respondentId) && targets.Any(t => t.respondentId == v.respondentId));
        }
    }
}
