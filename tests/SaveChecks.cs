using System.Numerics;

static class SaveChecks
{
    public static void Verify()
    {
        var folder = Directory.CreateTempSubdirectory("slipwire-tests-");
        try
        {
            var save = new SaveFile(folder.FullName);
            var game = save.Load();
            if (game.Started || save.Failed) throw new Exception("Missing save should start a new run");

            void Reopen()
            {
                var expected = game.Snapshot();
                save.Save(game);
                if (save.Failed) throw new Exception("Could not save progress");
                game = new SaveFile(folder.FullName).Load();
                if (game.Snapshot() != expected) throw new Exception("Progress changed on reload");
            }

            game.Player = game.Map.Coins[0];
            if (game.Tick(Vector2.UnitX) != Cue.Pickup) throw new Exception("Missing pickup");
            Reopen();
            if (!game.HasUnsavedCoins) throw new Exception("Loading banked a pending coin");

            game = new Run { Level = 3, Deaths = 7, StageDeaths = 2, PerfectStages = 5, Time = 92 };
            game.Restart();
            game.Collected = 5;
            game.Player = game.Map.Bank!.Value;
            if (game.Tick(Vector2.Zero) != Cue.Save) throw new Exception("Missing checkpoint");
            Reopen();
            game.Collected |= 2;
            Reopen();
            game.Player = game.Map.Patrols[0].Position(game.Clock + Run.Step);
            if (game.Tick(Vector2.Zero) != Cue.Hit || game.Collected != 5 || game.Player != game.Map.Bank)
                throw new Exception("Pending coins survived death or checkpoint lost");
            Reopen();
            game.Collected = (1 << game.Map.Coins.Length) - 1;
            game.Player = game.Map.Finish;
            if (game.Tick(Vector2.Zero) != Cue.Clear || game.Level != 4) throw new Exception("Missing level clear");
            Reopen();
            game.Level = Course.All.Length - 1;
            game.Restart();
            game.Collected = (1 << game.Map.Coins.Length) - 1;
            game.Player = game.Map.Finish;
            game.Tick(Vector2.Zero);
            Reopen();
            if (!game.Won) throw new Exception("Victory lost");
            game = new Run();
            Reopen();
            if (game.Started) throw new Exception("Fresh run restored previous progress");
            if (Run.Restore(game.Snapshot() with { Level = 30 }) != null)
                throw new Exception("Accepted invalid level");
            File.WriteAllText(Path.Combine(folder.FullName, "progress.json"), "{}");
            if (save.Load().Started || !save.Failed) throw new Exception("Invalid save was not detected");
            Console.WriteLine("Passed save and resume checks");
        }
        finally
        {
            folder.Delete(true);
        }
    }
}
