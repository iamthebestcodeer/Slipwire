using System.Runtime.InteropServices.JavaScript;
using Raylib_cs;
using static Raylib_cs.Raylib;

[assembly: System.Runtime.Versioning.SupportedOSPlatform("browser")]

// Browser entry point. main.js calls Frame from requestAnimationFrame, so nothing here blocks.
static partial class WebProgram
{
    static GameLoop? loop;

    static void Main()
    {
        SetConfigFlags(ConfigFlags.ResizableWindow);
        InitWindow(1152, 720, "Slipwire");
        SetExitKey(KeyboardKey.Null);
        loop = new GameLoop(LoopMode.Play, new SaveFile(new TextStore(LoadProgress, StoreProgress)));
    }

    [JSExport]
    public static void Frame() => loop?.Frame();

    static string? LoadProgress()
    {
        try { return Load(); }
        catch (JSException ex) { throw new IOException(ex.Message); }
    }

    static void StoreProgress(string json)
    {
        try { Store(json); }
        catch (JSException ex) { throw new IOException(ex.Message); }
    }

    [JSImport("loadProgress", "main.js")]
    private static partial string? Load();

    [JSImport("storeProgress", "main.js")]
    private static partial void Store(string json);
}
