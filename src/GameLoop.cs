using Raylib_cs;
using System.Numerics;
using static Raylib_cs.Raylib;
using static Raylib_cs.KeyboardKey;

enum LoopMode { Play, Benchmark, Tour, Smoke }

// One window, one run. Desktop calls Frame in a loop; the browser calls it once per animation frame.
sealed class GameLoop : IDisposable
{
    readonly LoopMode mode;
    readonly FrameMeter meter = new();
    readonly Input input = new();
    readonly View view = new();
    readonly GameAudio audio = new();
    readonly SaveFile? save;
    Run game;
    bool paused;
    double accumulator, previous;
    int frames;

    public GameLoop(LoopMode mode, SaveFile? save)
    {
        this.mode = mode;
        this.save = mode == LoopMode.Play ? save : null;
        game = this.save?.Load() ?? new();
        paused = game.Started && !game.Won;
        if (mode == LoopMode.Benchmark)
        {
            game.Level = Course.All.Length - 1;
            game.Restart();
        }
        previous = GetTime();
    }

    // Returns false when an automated mode has finished.
    public bool Frame()
    {
        bool benchmark = mode == LoopMode.Benchmark, tour = mode == LoopMode.Tour;
        if (tour && frames % 120 == 0)
        {
            if (frames / 120 > Course.All.Length) return false;
            game.Level = (frames / 120) % Course.All.Length;
            game.Restart();
        }
        double now = GetTime();
        double elapsed = Math.Min(now - previous, .1);
        previous = now;
        float scale = Math.Min(GetScreenWidth() / 1152f, GetScreenHeight() / 720f);
        Vector2 offset = new((GetScreenWidth() - 1152 * scale) / 2, (GetScreenHeight() - 720 * scale) / 2);
        var mouse = (GetMousePosition() - offset) / scale;
        bool hover = mouse.X is >= 24 and <= 168 && mouse.Y is >= 0 and <= 72;
        bool click = IsMouseButtonPressed(MouseButton.Left);
        if (IsKeyPressed(F11)) ToggleBorderlessWindowed();

        if (game.Won)
        {
            if (IsKeyPressed(Enter) || click)
            {
                game = new();
                save?.Save(game);
            }
        }
        else if (IsKeyPressed(Escape) || IsKeyPressed(P) || (click && (hover || paused))) paused = !paused;
        else if (IsKeyPressed(R) || (paused && IsKeyPressed(N)))
        {
            if (paused && IsKeyPressed(N)) game = new();
            else game.Restart();
            save?.Save(game);
            paused = false;
        }

        if (!paused && (benchmark || tour || IsWindowFocused()) && !game.Won)
        {
            input.Sample();
            accumulator += elapsed;
            Vector2 dir = accumulator >= Run.Step ? input.Consume() : Vector2.Zero;
            if (benchmark) dir = game.Player.X < 3.5f ? Vector2.UnitX : Vector2.Zero;
            while (accumulator >= Run.Step)
            {
                var cue = game.Tick(dir);
                if (cue != Cue.None) save?.Save(game);
                audio.Play(cue);
                accumulator -= Run.Step;
            }
        }
        else input.Consume();

        audio.Update(game.Level, IsKeyPressed(M), paused);
        view.Prepare(game);
        BeginDrawing();
        ClearBackground(View.Paper);
        BeginMode2D(new Camera2D(offset, Vector2.Zero, 0, scale));
        view.Draw(game, paused, hover, audio, save?.Failed == true);
        EndMode2D();
        EndDrawing();
        frames++;
        if (frames >= 60) meter.Record();
        if (benchmark && frames >= 18060) return false;
        if (tour && frames % 120 == 90)
        {
            if (audio.Beat <= 0) throw new InvalidOperationException($"No playback on {game.Map.Name}");
            Console.WriteLine($"Playing {game.Map.Name} at {game.Map.Bpm} BPM");
        }
        if (mode == LoopMode.Smoke && frames == 4) { TakeScreenshot("slipwire-test.png"); return false; }
        return true;
    }

    public void Dispose()
    {
        if (game.Started) save?.Save(game);
        view.Unload();
        audio.Dispose();
    }
}
