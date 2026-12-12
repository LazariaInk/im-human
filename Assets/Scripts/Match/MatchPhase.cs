namespace ImHuman.Match
{
    // Shared phase names only. No player identities or votes belong in this model.
    public enum MatchPhase
    {
        Lobby,
        TeamSetup,
        Question,
        RespondentSelection,
        Answer,
        Voting,
        Reveal,
        Results,
        Blackout,
        Reshuffle,
        Finished
    }
}
