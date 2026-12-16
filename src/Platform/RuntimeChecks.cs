using System.Diagnostics;
using System.Numerics;
using static Raylib_cs.Raylib;

static class RuntimeChecks
{
    // Exercise the installed binary on build machines without a graphics display.
    public static void Verify(string report)
    {
        if (Course.All.Length != 30) throw new Exception("Incomplete course list");
        string assets = Path.Combine(AppContext.BaseDirectory, "assets");
        for (int i = 1; i <= Course.All.Length; i++)
            if (!FileExists(Path.Combine(assets, "music", $"{i:00}.ogg"))) throw new Exception("Missing audio");
        var folder = Directory.CreateTempSubdirectory("slipwire-verify-");
        try
        {
            var sample = new Run { Level = 3, Deaths = 4, Collected = 3 };
            sample.Player = sample.Map.Bank!.Value;
            sample.Tick(Vector2.Zero);
            new SaveFile(folder.FullName).Save(sample);
            if (new SaveFile(folder.FullName).Load().Snapshot() != sample.Snapshot())
                throw new Exception("Save verification failed");
        }
        finally
        {
            folder.Delete(true);
        }

        var game = new Run();
        game.Tick(Vector2.Zero);
        var timer = Stopwatch.StartNew();
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int index = 0; index < Course.All.Length; index++)
        {
            game.Level = index;
            game.Restart();
            for (int i = 0; i < 12000; i++)
                game.Tick(i % 480 < 240 ? Vector2.UnitX : -Vector2.UnitX);
        }
        long bytes = GC.GetAllocatedBytesForCurrentThread() - before;
        timer.Stop();
        File.WriteAllText(report, $"360000 simulation ticks in {timer.Elapsed.TotalMilliseconds:F1} ms, {bytes} managed bytes. Available CPUs: {Environment.ProcessorCount}.");
        if (bytes != 0 || timer.Elapsed.TotalSeconds > 30) throw new Exception("Simulation regression");
    }
}
