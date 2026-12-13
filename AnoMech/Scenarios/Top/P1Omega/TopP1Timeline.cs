using System;
using System.Numerics;

namespace AnoMech.Scenarios.Top.P1Omega;

// TOP P1 in fight time (from the pull), after FFLogs replays of clears.
public static class TopP1Timeline
{
    public const float ProgramLoopCast = 10.67f;
    public const float LoopNumbers = 15.39f;
    public const float FirstTethers = 20.70f;
    public const float BlasterCast = 20.79f;
    // Towers and tethers of round k resolve 9s apart; a new pair of tethers is handed out 2.6s
    // after each blast.
    public const float FirstResolve = 28.82f;
    public const float RoundGap = 9.0f;
    public const float BlastAfterTowers = 0.05f;
    public const float TethersAgain = 2.6f;
    public const float TowersAgain = 0.3f;

    public const float PantokratorCast = 64.0f;
    public const float PantokratorNumbers = 69.0f;
    public const float FirstFlame = 71.12f;
    public const float FlameGap = 2.0f;
    public const int FlamePairs = 14;
    public const float FlameResolve = 3.97f;
    public const float FirstBallistic = 78.65f;
    public const float BallisticGap = 2.0f;
    public const int BallisticWaves = 10;
    public const float FirstMissile = 81.10f;
    public const float MissileGap = 6.0f;
    public const float RunEnd = 103f;

    // Where the Pantokrator-only scenario starts.
    public const float PantokratorStart = 58f;

    public static float Resolve(int round) => FirstResolve + RoundGap * round;

    // Compass degrees (clockwise from north) and radius, to scenario-local x/z.
    public static Vector2 Compass(float degrees, float radius)
    {
        var a = float.DegreesToRadians(degrees);
        return new Vector2(radius * MathF.Sin(a), -radius * MathF.Cos(a));
    }

    public static float CompassOf(Vector2 p) => (float.RadiansToDegrees(MathF.Atan2(p.X, -p.Y)) + 360f) % 360f;
}
