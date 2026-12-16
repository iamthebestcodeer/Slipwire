using System.Numerics;

enum Cue { None, Pickup, Save, Hit, Clear }

class Run
{
    public const float Half = .23f, Radius = .255f, Step = 1f / 120;
    public int Level, Deaths, Collected;
    int bankedCoins;
    public double LastCoinSave { get; private set; }
    public double Time, Clock;
    public float Respawn;
    public int PerfectStages, StageDeaths;
    public double PickupTime = -1;
    public Vector2 PickupPosition;
    public bool Won, Started, CheckpointActive;
    public Course Map => Course.All[Level];
    public Vector2 Player, Hit;
    public bool HasUnsavedCoins => bankedCoins != Collected;
    public bool Ready => Collected == (1 << Map.Coins.Length) - 1;

    public Run() => Restart();
    public Progress Snapshot() => new(1, Level, Collected, bankedCoins, CheckpointActive,
        Deaths, StageDeaths, PerfectStages, Time, Clock, Player.X, Player.Y, Won);

    public static Run? Restore(Progress data)
    {
        if (!data.IsValid()) return null;
        var run = new Run
        {
            Level = data.Level,
            Collected = data.Collected,
            bankedCoins = data.BankedCoins,
            CheckpointActive = data.Checkpoint,
            Deaths = data.Deaths,
            StageDeaths = data.StageDeaths,
            PerfectStages = data.PerfectStages,
            Time = data.Time,
            Clock = data.Clock,
            Player = new(data.X, data.Y),
            Won = data.Won,
            Started = data.Time > 0 || data.Level > 0 || data.Collected != 0 || data.Deaths > 0
        };
        return run.Fits(run.Player) ? run : null;
    }

    public void Restart()
    {
        PickupTime = -1;
        CheckpointActive = false;
        Collected = bankedCoins = 0;
        LastCoinSave = -1;
        Clock = Respawn = 0;
        Player = Map.Start;
    }
    public bool Fits(Vector2 p)
    {
        int left = (int)MathF.Floor(p.X - Half), right = (int)MathF.Floor(p.X + Half);
        int top = (int)MathF.Floor(p.Y - Half), bottom = (int)MathF.Floor(p.Y + Half);
        for (int x = left; x <= right; x++)
            for (int y = top; y <= bottom; y++)
                if (Map.Tile(x, y) == '#') return false;
        return true;
    }
    public bool TouchesPatrol(Vector2 position, double time)
    {
        foreach (var patrol in Map.Patrols)
        {

            var diff = Vector2.Max(Vector2.Abs(position - patrol.Position(time)) - new Vector2(Half), Vector2.Zero);
            if (diff.LengthSquared() <= Radius * Radius) return true;
        }
        return false;
    }

    public Cue Tick(Vector2 move)
    {
        if (Won) return Cue.None;
        Clock += Step;
        Started |= move != Vector2.Zero;
        if (Started) Time += Step;
        if (Respawn > 0) { Respawn -= Step; return Cue.None; }
        if (move != Vector2.Zero)
        {
            var d = Vector2.Normalize(move) * (6f * Step);
            var next = Player + new Vector2(d.X, 0);
            if (Fits(next)) Player = next;
            next = Player + new Vector2(0, d.Y);
            if (Fits(next)) Player = next;
        }
        char tile = Map.Tile(Player);
        if (TouchesPatrol(Player, Clock))
        {
            StageDeaths++;
            Deaths++;
            Hit = Player;
            Player = CheckpointActive ? Map.Bank!.Value : Map.Start;
            Collected = bankedCoins;
            Respawn = .24f;
            return Cue.Hit;
        }
        Cue cue = Cue.None;
        for (int i = 0; i < Map.Coins.Length; i++)
        {
            if ((Collected & (1 << i)) != 0) continue;
            var coin = Map.Coins[i];
            if (Vector2.DistanceSquared(Player, coin) >= .25f) continue;
            Collected |= 1 << i;
            PickupTime = Clock;
            PickupPosition = coin;
            cue = Cue.Pickup;
        }
        if (Course.IsGreen(tile) && HasUnsavedCoins)
        {
            bankedCoins = Collected;
            LastCoinSave = Clock;
            cue = Cue.Save;
        }
        if (tile == 'C' && !CheckpointActive)
        {
            CheckpointActive = true;
            cue = Cue.Save;
        }
        if (tile == 'F' && Ready)
        {
            if (StageDeaths == 0) PerfectStages |= 1 << Level;
            StageDeaths = 0;
            if (Level == Course.All.Length - 1) Won = true;
            else { Level++; Restart(); }
            return Cue.Clear;
        }
        return cue;
    }
}
