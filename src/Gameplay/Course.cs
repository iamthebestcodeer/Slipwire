using System.Numerics;

sealed partial class Course
{
    public const int Width = 20, Height = 8;
    public string Name { get; }
    public int Bpm { get; }
    public Vector2 Start { get; }
    public Vector2 Finish { get; }
    public Vector2? Bank { get; }
    public Vector2[] Coins { get; }
    public Patrol[] Patrols { get; }
    readonly string[] rows;

    public static bool IsGreen(char tile) => tile is 'S' or 'F' or 'C';
    public char Tile(int x, int y) => x is >= 0 and < Width && y is >= 0 and < Height ? rows[y][x] : '#';
    public char Tile(Vector2 p) => Tile((int)MathF.Floor(p.X), (int)MathF.Floor(p.Y));
    public static Vector2 Center(int x, int y) => new(x + .5f, y + .5f);

    Course(string name, int bpm, string[] tiles, params Motion[] motions)
    {
        Name = name;
        Bpm = bpm;
        if (tiles.Length != Height || tiles.Any(row => row.Length != Width))
            throw new InvalidOperationException($"Invalid grid for {name}");
        rows = tiles;
        List<Vector2> coins = [];
        for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
            {
                var point = Center(x, y);
                switch (Tile(x, y))
                {
                    case 'S': Start = point; break;
                    case 'F': Finish = point; break;
                    case 'C': Bank = point; break;
                    case 'o': coins.Add(point); break;
                }
            }
        Coins = coins.ToArray();
        Patrols = motions.SelectMany(m => m.Build(this)).ToArray();
    }
}
