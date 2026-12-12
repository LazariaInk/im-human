using System;
using System.Globalization;

namespace ImHuman.Online
{
    // Uses only server UTC differences and the client's monotonic time, never its wall clock.
    internal sealed class ShipPhaseClock
    {
        private string key;
        private double end, span;
        private DateTimeOffset lastServerTime;
        internal bool Active { get; private set; }
        internal double Remaining(double now) => Active ? Math.Max(0, end - now) : 0;
        internal float Fraction(double now) => Active && span > 0 ? (float)Math.Min(1, Remaining(now) / span) : 0;
        internal bool CanSubmit(double now) => Active && Remaining(now) > 0;

        internal void Apply(WirePayload snapshot, double now)
        {
            if (snapshot?.match == null || snapshot.phase is not ("QUESTION" or "ANSWER"))
            { Active = false; key = null; return; }
            string next = snapshot.matchId + "/" + snapshot.match.turnId + "/" + snapshot.phase + "/" + snapshot.match.phaseDeadline;
            if (!DateTimeOffset.TryParse(snapshot.match.phaseDeadline, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var deadline) ||
                !DateTimeOffset.TryParse(snapshot.serverTime, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var server))
            { Active = false; return; }
            if (key == next && Active && server <= lastServerTime) return;
            double remaining = Math.Max(0, (deadline - server).TotalSeconds);
            bool changed = key != next || !Active;
            end = changed ? now + remaining : Math.Min(end, now + remaining);
            span = changed ? remaining : Math.Max(span, remaining);
            key = next;
            lastServerTime = server;
            Active = true;
        }
    }
}
