using Raylib_cs;
using System.Numerics;
using static Raylib_cs.Raylib;
using static Raylib_cs.KeyboardKey;

if (args is ["--verify", var report]) { RuntimeChecks.Verify(report); return; }
bool benchmark = args.Contains("--benchmark");
bool tour = args.Contains("--tour");
bool smoke = args.Contains("--smoke");
bool large = args.Contains("--1080p");
var meter = new FrameMeter();
var input = new Input();
SetConfigFlags(ConfigFlags.ResizableWindow);
InitWindow(large ? 1920 : 1152, large ? 1080 : 720, "Slipwire");
SetWindowMinSize(640, 400);
SetExitKey(KeyboardKey.Null);
SetTargetFPS(120);
var view = new View();
using var audio = new GameAudio();
SaveFile? save = benchmark || tour || smoke ? null : SaveFile.ForCurrentUser();
Run game = save?.Load() ?? new();
bool paused = game.Started && !game.Won;
double accumulator = 0;
int frames = 0;
if (benchmark)
{
    game.Level = Course.All.Length - 1;
    game.Restart();
}
double previous = GetTime();
while (!WindowShouldClose())
{
    if (tour && frames % 120 == 0)
    {
        if (frames / 120 > Course.All.Length) break;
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
    if (benchmark && frames >= 18060) break;
    if (tour && frames % 120 == 90)
    {
        if (audio.Beat <= 0) throw new InvalidOperationException($"No playback on {game.Map.Name}");
        Console.WriteLine($"Playing {game.Map.Name} at {game.Map.Bpm} BPM");
    }
    if (smoke && frames == 4) { TakeScreenshot("slipwire-test.png"); break; }
}
if (game.Started) save?.Save(game);
view.Unload();
CloseWindow();
