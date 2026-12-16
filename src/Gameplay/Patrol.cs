using System.Numerics;

readonly record struct Patrol(Vector2 Origin, Vector2 Offset, float Period, float Phase, bool Circular)
{
    public Vector2 Position(double time)
    {
        double cycle = time / Period + Phase;
        cycle -= Math.Floor(cycle);
        if (!Circular) return Origin + Offset * (float)(1 - Math.Abs(cycle * 2 - 1));
        var (sin, cos) = MathF.SinCos((float)cycle * MathF.Tau);
        return Origin + new Vector2(cos, sin) * Offset.X;
    }
}

// A sweep uses the entire open segment containing its anchor. Walls and safe pads stop it.
readonly record struct Motion(int X, int Y, int Count, float Speed, float Phase, Vector2 Axis, int Radius)
{
    public IEnumerable<Patrol> Build(Course course)
    {
        var center = Course.Center(X, Y);
        if (Radius > 0)
        {
            yield return new(center, Vector2.Zero, 1, 0, false);
            for (int i = 0; i < Count; i++)
                for (int r = 1; r <= Radius; r++)
                    yield return new(center, new Vector2(r * .92f), Speed, Phase + (float)i / Count, true);
            yield break;
        }
        bool Open(Vector2 point) => course.Tile(point) is '.' or 'o';
        if (!Open(center)) throw new InvalidOperationException($"{course.Name} blocked track {X},{Y}");
        Vector2 start = center, end = center;
        while (Open(start - Axis)) start -= Axis;
        while (Open(end + Axis)) end += Axis;
        start -= Axis * .21f;
        end += Axis * .21f;
        float period = 2 * Vector2.Distance(start, end) / Speed;
        for (int i = 0; i < Count; i++)
            yield return new(start, end - start, period, Phase + (float)i / Count, false);
    }
}
