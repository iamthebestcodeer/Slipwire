using Raylib_cs;
using static Raylib_cs.Raylib;

if (args is ["--verify", var report]) { RuntimeChecks.Verify(report); return; }
var mode = args.Contains("--benchmark") ? LoopMode.Benchmark
    : args.Contains("--tour") ? LoopMode.Tour
    : args.Contains("--smoke") ? LoopMode.Smoke
    : LoopMode.Play;
bool large = args.Contains("--1080p");
SetConfigFlags(ConfigFlags.ResizableWindow);
InitWindow(large ? 1920 : 1152, large ? 1080 : 720, "Slipwire");
SetWindowMinSize(640, 400);
SetExitKey(KeyboardKey.Null);
SetTargetFPS(120);
using (var loop = new GameLoop(mode, SaveFile.ForCurrentUser()))
    while (!WindowShouldClose() && loop.Frame()) { }
CloseWindow();
