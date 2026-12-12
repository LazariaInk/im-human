using System;

namespace ImHuman.Match
{
    /// <summary>
    /// Phase sequencing primitive for future authoritative orchestration.
    /// This class does not authorize client commands or implement match rules.
    /// </summary>
    public sealed class MatchFlow
    {
        public MatchPhase Phase { get; private set; } = MatchPhase.Lobby;

        public bool CanTransitionTo(MatchPhase next)
        {
            switch (Phase)
            {
                case MatchPhase.Lobby: return next == MatchPhase.TeamSetup;
                case MatchPhase.TeamSetup: return next == MatchPhase.Question;
                case MatchPhase.Question: return next == MatchPhase.RespondentSelection;
                case MatchPhase.RespondentSelection: return next == MatchPhase.Answer;
                case MatchPhase.Answer: return next == MatchPhase.Voting;
                case MatchPhase.Voting: return next == MatchPhase.Reveal;
                case MatchPhase.Reveal: return next == MatchPhase.Results;
                // The future rules layer chooses blackout frequency and match end.
                case MatchPhase.Results:
                    return next == MatchPhase.Question || next == MatchPhase.Blackout
                        || next == MatchPhase.Finished;
                case MatchPhase.Blackout: return next == MatchPhase.Reshuffle;
                case MatchPhase.Reshuffle: return next == MatchPhase.Question;
                default: return false;
            }
        }

        public void TransitionTo(MatchPhase next)
        {
            if (!CanTransitionTo(next))
                throw new InvalidOperationException($"Invalid match transition: {Phase} -> {next}.");

            Phase = next;
        }
    }
}
