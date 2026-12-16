using Raylib_cs;
using System.Numerics;
using static Raylib_cs.Raylib;
using static Raylib_cs.KeyboardKey;

sealed class Input
{
    Vector2 pending;

    // Retain a brief tap across render frames that contain no simulation step.
    public void Sample()
    {
        var direction = new Vector2(Axis(D, Right, A, Left), Axis(S, Down, W, Up));
        if (direction != Vector2.Zero) pending = direction;
    }

    public Vector2 Consume()
    {
        var direction = pending;
        pending = Vector2.Zero;
        return direction;
    }

    static int Axis(KeyboardKey a, KeyboardKey b, KeyboardKey c, KeyboardKey d) =>
        (IsKeyDown(a) || IsKeyDown(b) ? 1 : 0) - (IsKeyDown(c) || IsKeyDown(d) ? 1 : 0);
}
