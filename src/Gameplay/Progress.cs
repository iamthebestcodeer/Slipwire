// Pending coins survive quitting. Only banked coins survive a collision.
readonly record struct Progress(int Version, int Level, int Collected, int BankedCoins,
    bool Checkpoint, int Deaths, int StageDeaths, int PerfectStages, double Time,
    double Clock, float X, float Y, bool Won)
{
    public bool IsValid()
    {
        if (Version != 1 || Level < 0 || Level >= Course.All.Length) return false;
        var map = Course.All[Level];
        int allCoins = (1 << map.Coins.Length) - 1;
        int completed = Level + (Won ? 1 : 0);
        return (Collected & ~allCoins) == 0 && (BankedCoins & ~Collected) == 0
            && (!Checkpoint || map.Bank.HasValue)
            && (!Won || (Level == Course.All.Length - 1 && Collected == allCoins))
            && Deaths >= StageDeaths && StageDeaths >= 0
            && (PerfectStages & ~((1 << completed) - 1)) == 0
            && double.IsFinite(Time) && Time >= 0 && double.IsFinite(Clock) && Clock >= 0
            && X is >= 0 and < Course.Width && Y is >= 0 and < Course.Height;
    }
}
