using Raylib_cs;
using System.Numerics;
using static Raylib_cs.Raylib;

class View
{
    public readonly Font Font = LoadFontEx(Path.Combine(AppContext.BaseDirectory, "assets/SpaceGrotesk.ttf"), 80, null, 0);
    static Color Hex(int n) => new((byte)(n >> 16), (byte)(n >> 8), (byte)n, (byte)255);
    public static readonly Color Paper = Hex(0xbcbdf5);
    static readonly Color Ink = Hex(0x101023), Blue = Hex(0x2042fa), Mint = Hex(0x9bf2ab),
        Red = Hex(0xff3035), Gold = Hex(0xffe121), Muted = Hex(0x383968), White = Hex(0xffffff);
    const int X = 96, Y = 166, T = 48;
    static Vector2 At(Vector2 p) => new(X + p.X * T, Y + p.Y * T);
    readonly RenderTexture2D background = LoadRenderTexture(1152, 720);
    readonly Texture2D orb;
    int cachedLevel = -1;

    public View()
    {
        // Antialias the moving circles once instead of multisampling the entire window.
        var image = GenImageColor(128, 128, Color.Blank);
        ImageDrawCircle(ref image, 64, 64, 60, Ink);
        ImageDrawCircle(ref image, 64, 64, 47, Blue);
        orb = LoadTextureFromImage(image);
        UnloadImage(image);
        GenTextureMipmaps(ref orb);
        SetTextureFilter(orb, TextureFilter.Trilinear);
        SetTextureFilter(Font.Texture, TextureFilter.Bilinear);
        SetTextureFilter(background.Texture, TextureFilter.Bilinear);
    }

    public void Unload()
    {
        UnloadTexture(orb);
        UnloadRenderTexture(background);
        UnloadFont(Font);
    }
    unsafe void Text(ReadOnlySpan<char> s, float x, float y, float size, Color color, float align = 0, float spacing = 0)
    {
        // Use Raylib's UTF-8 API without allocating a string or native buffer per label.
        byte* buffer = stackalloc byte[256];
        int length = System.Text.Encoding.UTF8.GetBytes(s, new Span<byte>(buffer, 255));
        buffer[length] = 0;
        float w = align == 0 ? 0 : MeasureTextEx(Font, (sbyte*)buffer, size, spacing).X;
        DrawTextEx(Font, (sbyte*)buffer, new(MathF.Round(x - w * align), y), size, spacing, color);
    }
    static void Box(int x, int y, int w, int h, Color c) => DrawRectangle(x, y, w, h, c);
    static void Coin(Vector2 p, float r)
    {
        DrawCircleV(p, r + 3, Ink);
        DrawCircleV(p, r, Gold);
    }
    static void Flag(int x, int y, Color c)
    {
        Box(x - 13, y - 17, 4, 36, c);
        for (int i = 0; i < 3; i++) for (int j = 0; j < 2; j++)
            if ((i + j) % 2 == 0) Box(x - 9 + i * 8, y - 17 + j * 8, 8, 8, c);
    }
    // The board and labels only change when entering a new stage.
    public void Prepare(Run g)
    {
        if (cachedLevel == g.Level) return;
        cachedLevel = g.Level;
        var m = g.Map;
        BeginTextureMode(background);
        ClearBackground(Paper);
        Box(0, 0, 1152, 72, Ink);
        Box(0, 654, 1152, 66, Ink);
        Text($"LEVEL  {g.Level + 1} / {Course.All.Length}", 576, 14, 38, White, .5f);
        Text(m.Name.ToUpperInvariant(), 576, 92, 35, Ink, .5f, 2);
        for (int i = 0; i < Course.All.Length; i++)
            Box(367 + 14 * i, 136, 11, 5, i == g.Level ? Red : (g.PerfectStages & (1 << i)) != 0 ? Gold : i < g.Level ? Ink : Hex(0x9394ce));
        Coin(new(48, 687), 10);
        Text("WASD / ARROWS    MOVE        R    RETRY", 576, 674, 22, White, .5f);
        for (int pass = 0; pass < 2; pass++)
            for (int i = 0; i < Course.Width; i++)
                for (int j = 0; j < Course.Height; j++)
                {
                    char tile = m.Tile(i, j);
                    if (tile == '#') continue;
                    int x = X + i * T, y = Y + j * T;
                    if (pass == 0) Box(x - 6, y - 6, T + 12, T + 12, Ink);
                    else Box(x, y, T, T, Course.IsGreen(tile) ? Mint : (i + j) % 2 == 0 ? White : Hex(0xe6e6ff));
                }
        EndTextureMode();
    }

    public void Draw(Run g, bool paused, bool hover, GameAudio audio, bool saveFailed)
    {
        var m = g.Map;
        DrawTextureRec(background.Texture, new(0, 0, 1152, -720), Vector2.Zero, Color.White);
        Span<char> label = stackalloc char[24];
        Text("MENU", 36, 15, 36, hover ? Gold : White);
        if (hover) Box(37, 55, 94, 3, Gold);
        label.TryWrite($"DEATHS  {g.Deaths}", out int written);
        Text(label[..written], 1116, 15, 36, White, 1);
        label.TryWrite($"{BitOperations.PopCount((uint)g.Collected)} / {m.Coins.Length}", out written);
        Text(label[..written], 74, 668, 32, White);
        Text(!audio.Available ? "NO AUDIO" : audio.Muted ? "M   SOUND OFF" : "M   SOUND ON", 1116, 674, 22, White, 1);
        double beat = audio.Available ? audio.Beat : g.Clock * m.Bpm / 60;
        float pulse = 1.6f * MathF.Exp(-5 * (float)(beat % 1));
        for (int i = 0; i < m.Coins.Length; i++)
            if ((g.Collected & (1 << i)) == 0) Coin(At(m.Coins[i]), 10 + pulse);
        foreach (var patrol in m.Patrols)
        {
            var p = At(patrol.Position(g.Clock));
            DrawTextureEx(orb, p - new Vector2(15), 0, 30f / 128, White);
        }
        float age = (float)(g.Clock - g.PickupTime);
        if (age < .26f)
        {
            var center = At(g.PickupPosition);
            for (int i = 0; i < 8; i++)
            {
                float angle = i * MathF.Tau / 8;
                var point = center + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * (12 + age * 95);
                DrawCircleV(point, 4 * (1 - age / .26f), Gold);
            }
        }
        Flag((int)At(m.Finish).X, (int)At(m.Finish).Y, Ink);
        if (m.Bank is Vector2 bank) Flag((int)At(bank).X, (int)At(bank).Y, g.CheckpointActive ? Blue : Muted);
        if (g.Respawn > 0)
        {
            float f = 1 - g.Respawn / .24f;
            for (int i = 0; i < 10; i++)
            {
                var pos = At(g.Hit) + new Vector2(MathF.Cos(i * MathF.Tau / 10), MathF.Sin(i * MathF.Tau / 10)) * (10 + f * 34);
                DrawCircleV(pos, 5 * (1 - f), Red);
            }
        }
        else
        {
            var p = At(g.Player);
            int x = (int)p.X - 13, y = (int)p.Y - 13;
            Box(x, y, 26, 26, Ink); Box(x + 3, y + 3, 20, 20, Red);
        }
        string hint = saveFailed ? "SAVE FILE UNAVAILABLE" :
            g.Clock - g.LastCoinSave < 1 ? "COINS SAVED!" :
            g.Ready ? "GO FOR THE FLAG!" :
            g.HasUnsavedCoins ? "TOUCH GREEN TO SAVE YOUR COINS." :
            g.Collected != 0 ? "COINS SAVED. GRAB THE REST!" : "GRAB THE GOLD. DODGE THE BLUE.";
        Text(hint, 576, 588, 30, Ink, .5f, 1);
        if (paused || g.Won)
        {
            Box(0, 0, 1152, 720, new Color(20, 21, 48, 190));
            Box(264, 246, 624, 228, Ink); Box(264, 246, 624, 7, Mint);
            Text(g.Won ? "RUN COMPLETE" : "PAUSED", 576, 264, 44, White, .5f);
            if (!g.Won)
            {
                label.TryWrite($"TIME  {g.Time:0.00} s", out written);
                Text(label[..written], 576, 311, 22, White, .5f);
            }
            if (g.Won) Text($"PERFECT STAGES  {BitOperations.PopCount((uint)g.PerfectStages)} / {Course.All.Length}", 576, 311, 22, Gold, .5f);
            Text(g.Won ? $"{g.Deaths} deaths   /   {g.Time:0.00} seconds" : "ESC   Resume       R   Retry stage", 576, 350, 25, Mint, .5f);
            Text(g.Won ? "ENTER   Play again" : "N   New run       F11   Fullscreen", 576, 402, 22, White, .5f);
        }
    }
}
