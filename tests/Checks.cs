using System.Numerics;

static class Checks
{
    public static void RunAll()
    {
        if (Course.All.Length != 30) throw new Exception("Expected 30 courses");
        CheckGreenPads();
        var game = new Run();
        game.Player = game.Map.Finish;
        if (game.Tick(Vector2.Zero) == Cue.Clear) throw new Exception("Early exit");
        game = new Run { Level = 3 };
        game.Restart();
        game.Player = game.Map.Bank!.Value;
        game.Collected = 1;
        if (game.Tick(Vector2.Zero) != Cue.Save) throw new Exception("Checkpoint");
        game.Player = game.Map.Patrols[0].Position(game.Clock + Run.Step);
        if (game.Tick(Vector2.Zero) != Cue.Hit || game.Player != game.Map.Bank || game.Collected != 1)
            throw new Exception("Respawn");

        game = new Run { Level = Course.All.Length - 1 };
        game.Restart();
        game.Clock = game.Time = 3600;
        for (int tick = 0; tick < 180 * 120; tick++)
            game.Tick(game.Player.X < 2.5f ? Vector2.UnitX : Vector2.Zero);
        if (game.Deaths < 100 || !game.Fits(game.Player) || Math.Abs(game.Time - 3780) > .01)
            throw new Exception("Late-stage respawn loop failed");

        int failures = 0;
        for (int level = 0; level < Course.All.Length; level++)
        {
            game = new Run { Level = level };
            game.Restart();
            var map = game.Map;
            try
            {
                if (map.Tile(map.Start) != 'S' || map.Tile(map.Finish) != 'F' || map.Coins.Length < 4)
                    throw new Exception("Invalid course objectives");
                foreach (var patrol in map.Patrols)
                    for (int step = 0; step < 240; step++)
                        if (map.Tile(patrol.Position(step * patrol.Period / 240)) is not ('.' or 'o'))
                            throw new Exception($"Patrol enters a wall or safe pad at {patrol.Position(step * patrol.Period / 240)}");
                for (int n = 0; n <= map.Coins.Length && !game.Won && game.Level == level; n++)
                    Cross(game);
                if ((game.PerfectStages & (1 << level)) == 0) throw new Exception("No perfect clear");
                Console.WriteLine($"Passed {map.Name} in {game.Time:F1}s");
            }
            catch (Exception e) { failures++; Console.WriteLine($"{map.Name}: {e.Message}"); }
        }
        if (failures > 0) throw new Exception($"{failures} courses failed");
    }

    static void CheckGreenPads()
    {
        for (int level = 0; level < Course.All.Length; level++)
        {
            var game = new Run { Level = level };
            var map = game.Map;
            for (int y = 0; y < Course.Height; y++)
                for (int x = 0; x < Course.Width; x++)
                {
                    if (map.Tile(x, y) is not ('S' or 'C' or 'F')) continue;
                    game.Restart();
                    if (game.Tick(Vector2.Zero) != Cue.None) throw new Exception("Empty spawn played save cue");
                    game.Collected = 5;
                    game.Player = Course.Center(x, y);
                    if (game.Tick(Vector2.Zero) != Cue.Save || game.Tick(Vector2.Zero) != Cue.None)
                        throw new Exception($"{map.Name}: expected one save at {x},{y}");
                    game.Collected |= 2;
                    game.Player = map.Patrols[0].Position(game.Clock + Run.Step);
                    var spawn = map.Tile(x, y) == 'C' ? map.Bank : map.Start;
                    if (game.Tick(Vector2.Zero) != Cue.Hit || game.Collected != 5 || game.Player != spawn)
                        throw new Exception($"{map.Name}: incorrect respawn after saving at {x},{y}");
                }
        }

        var run = new Run { Level = 3 };
        run.Restart();
        run.Player = run.Map.Bank!.Value;
        run.Tick(Vector2.Zero);
        run.Collected = 1;
        run.Player = run.Map.Start;
        run.Tick(Vector2.Zero);
        run.Collected |= 4;
        run.Player = run.Map.Finish;
        run.Tick(Vector2.Zero);
        run.Player = run.Map.Patrols[0].Position(run.Clock + Run.Step);
        if (run.Tick(Vector2.Zero) != Cue.Hit || run.Collected != 5 || run.Player != run.Map.Bank)
            throw new Exception("Saving more coins changed the checkpoint");
        run.Restart();
        if (run.Collected != 0 || run.Player != run.Map.Start) throw new Exception("Retry kept saved progress");
        run.Player = run.Map.Patrols[0].Position(Run.Step);
        if (run.Tick(Vector2.Zero) != Cue.Hit || run.Collected != 0) throw new Exception("Stale coins after retry");
    }

    record struct Node(Vector2 Position, int Tick);

    // Search over both space and time. Walk one tile in 20 ticks or wait five ticks.
    static void Cross(Run game)
    {
        var map = game.Map;
        var targets = game.Ready ? new[] { map.Finish } :
            map.Coins.Where((_, i) => (game.Collected & (1 << i)) == 0).ToArray();
        var start = new Node(game.Player, 0);
        var queue = new PriorityQueue<Node, float>();
        var from = new Dictionary<Node, Node> { [start] = start };
        queue.Enqueue(start, 0);
        Vector2[] directions = [Vector2.UnitX, -Vector2.UnitX, Vector2.UnitY, -Vector2.UnitY, Vector2.Zero];
        Dictionary<int, Vector2[]> hazards = [];
        bool Safe(Vector2 p, int tick)
        {
            if (!hazards.TryGetValue(tick, out var points))
                hazards[tick] = points = map.Patrols.Select(h => h.Position(game.Clock + tick * (double)Run.Step)).ToArray();
            foreach (var point in points)
            {
                var d = Vector2.Max(Vector2.Abs(point - p) - new Vector2(Run.Half), Vector2.Zero);
                if (d.LengthSquared() < .28f * .28f) return false;
            }
            return true;
        }
        while (queue.TryDequeue(out var current, out _))
        {
            if (targets.Any(t => Vector2.Distance(t, current.Position) < .1f))
            {
                Stack<Node> path = new();
                for (var n = current; n != start; n = from[n]) path.Push(n);
                var last = start;
                foreach (var n in path)
                {
                    for (int i = last.Tick; i < n.Tick; i++)
                    {
                        var cue = game.Tick(n.Position - last.Position);
                        if (cue == Cue.Hit) throw new Exception("Replay hit");
                        if (cue == Cue.Clear) return;
                    }
                    last = n;
                }
                return;
            }
            foreach (var dir in directions)
            {
                int ticks = dir == Vector2.Zero ? 5 : 20;
                var next = new Node(current.Position + dir, current.Tick + ticks);
                if (next.Tick > 1500 || from.ContainsKey(next) || !game.Fits(next.Position)) continue;
                bool ok = true;
                for (int i = 1; i <= ticks; i++)
                    if (!Safe(current.Position + dir * (i / 20f), current.Tick + i)) { ok = false; break; }
                if (!ok) continue;
                from[next] = current;
                float distance = targets.Min(t => Vector2.Distance(t, next.Position));
                queue.Enqueue(next, next.Tick + distance * 28);
            }
        }
        throw new Exception($"No route from {start} to {string.Join(' ', targets)}");
    }
}
