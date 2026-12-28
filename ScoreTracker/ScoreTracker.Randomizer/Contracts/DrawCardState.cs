namespace ScoreTracker.Randomizer.Contracts
{
    public enum DrawCardState
    {
        None,
        Protected,
        Vetoed,
        Cleared
    }

    public static class DrawCardStates
    {
        public static bool IsVetoed(this DrawCardState state)
        {
            return state is DrawCardState.Vetoed or DrawCardState.Cleared;
        }
    }
}
