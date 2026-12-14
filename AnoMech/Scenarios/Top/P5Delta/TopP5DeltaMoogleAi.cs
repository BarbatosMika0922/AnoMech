using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using static AnoMech.Scenarios.Top.TopConstants.Geometry;

namespace AnoMech.Scenarios.Top.P5Delta;

// B站莫古力 (the Bilibili moogle strat, CN PF), ported from YS6720/AnoMechTL's "打法 莫古力".
public sealed class TopP5DeltaMoogleAi : TopP5DeltaAi
{
    public override string Name => "B站莫古力";
    public override string? Group => "CN";

    private int SafeSouth => state.SwivelCannonSide.Mul * (int)state.EyeSpawn.Mul;

    // The waymark ring (A-D cardinal, 1-4 intercardinal) on the side each group takes: the short
    // tethers by B, the long ones by D and its two numbers.
    private const float Waymark = 13.63f;
    private const float Number = 9.64f;
    // 短線內側 either side of B, 短線外側 straight out from them; each pair 5y apart, inside 10.
    private const float BSide = 2.5f;
    private const float ShortOuter = 17f;
    // For the fists the short pairs close up inside B, as YS's layout has them: the remote tethers then
    // stretch past 10y and break before the fists' explosions leave everyone vulnerable.
    private const float FistPairs = 10f;
    // 長線外側 a Lalafell north or south of D before the fists; then beside their number.
    private const float Lalafell = 1f;
    private const float BesideNumber = 10.6f;
    private bool OuterFistsSwap => state.FistColors[4] == state.FistColors[6];

    protected override IAiMove TetherPrePosition() => AiMove.Create(
        new(Waymark, -BSide), new(Waymark, BSide), new(ShortOuter, -BSide), new(ShortOuter, BSide),
        new(-Number, -Number), new(-Number, Number), new(-Waymark, -Lalafell), new(-Waymark, Lalafell))
        .Assignments(state.TetherOrder).ApplyPositions(AdjustEyePosition);

    protected override void Swap01(IAiRoles roles)
    {
        if (state.FistColors[0] == state.FistColors[2]) roles.ByPosition(2, 3);
    }

    protected override void Swap45(IAiRoles roles)
    {
        if (state.FistColors[4] == state.FistColors[6]) roles.ByPosition(6, 7);
    }

    protected override IAiMove FistResolveSlots() => AiMove.Create(
        new(Waymark, -BSide), new(Waymark, BSide), new(ShortOuter, -BSide), new(ShortOuter, BSide),
        new(-Number, -Number), new(-Number, Number), new(-BesideNumber, -BesideNumber), new(-BesideNumber, BesideNumber))
        .Assignments(state.TetherOrder).ApplySwaps(Swap01, Swap45).ApplyPositions(AdjustEyePosition);

    protected override IAiMove TetherResolveStep() => AiMove.Create(
        new(FistPairs, -3), new(FistPairs, 3), new(FistPairs, -3), new(FistPairs, 3), null, null, null, null)
        .Assignments(state.TetherOrder).ApplySwaps(Swap01).ApplyPositions(AdjustEyePosition);

    protected override IAiMove HyperPulseBaitArms() => AiMove.Create(
        new[] { 4, 5, 2, 3, 0, 1 }.Select(i => ArmUnitPlacements[i].MoveForward(.5f)
            .RotateAroundOrigin(.15f * state.ArmRotations[i].Mul * state.EyeSpawn.Mul).Position2)
            .Prepend(new Vector2(0, 6)).Prepend(new Vector2(0, -6)).Cast<Vector2?>().ToArray())
        .Assignments(state.TetherOrder).ApplySwaps(Swap01, Swap45).ApplyPositions(AdjustEyePosition);

    // As the standard dodge, with the last two mirrored across.
    protected override IAiMove HyperPulseDodge()
    {
        var move = base.HyperPulseDodge();
        return AiMove.Create(Enumerable.Range(0, 8).Select(i =>
            state.TetherOrder.Skip(6).Contains((PartyRole)i) ? move[i] * new Vector2(-1, 1) : move[i]).ToArray()).NaturalOrder();
    }

    protected override IAiMove MonitorPositions() => AiMove.Create(
        null, null, null, null, new(10, -12), new(10, 12), new(-10, -12), new(-10, 12))
        .Assignments(state.TetherOrder).ApplySwaps(Swap45).ApplyPositions(AdjustEyePosition);

    // The two short tethers without a Hello World: one on the safe side's number, one straight
    // below it on the wall.
    protected override IAiMove SwivelDodge()
    {
        var points = new Vector2?[8];
        var onTheNumber = true;
        for (var i = 0; i < 4; i++)
        {
            if (state.TetherOrder[i] == state.FarWorldRole) points[i] = new(0, 19 * SafeSouth);
            else if (state.TetherOrder[i] == state.NearWorldRole) points[i] = new(0, 6 * SafeSouth);
            else
            {
                points[i] = onTheNumber ? new(Number, Number * SafeSouth) : new(9.5f, 17 * SafeSouth);
                onTheNumber = false;
            }
        }
        for (var i = 4; i < 6; i++)
            points[i] = (i % 2 == 0 ? -1 : 1) == SafeSouth ? new(16, 10 * SafeSouth) : new(-19, SafeSouth);
        points[6] = new(-9.5f, OuterFistsSwap ? 9.5f : -9.5f);
        points[7] = new(-9.5f, OuterFistsSwap ? -9.5f : 9.5f);
        return AiMove.Create(points).Assignments(state.TetherOrder).ApplyPositions(AdjustEyePosition);
    }

    protected override IAiMove RescueUnsafe() => AiMove.Single(
        state.TetherOrder[(SafeSouth > 0) ^ OuterFistsSwap ? 6 : 7], new(-9.5f, 3.5f * SafeSouth))
        .ApplyPositions(AdjustEyePosition);

    protected override IAiMove ReturnToMiddle()
    {
        var points = new Vector2?[8];
        var free = 0;
        for (var i = 0; i < 8; i++)
            points[i] = i is 4 or 5 ? ((i % 2 == 0 ? -1 : 1) == SafeSouth ? new(8, 4 * SafeSouth) : new(-9, SafeSouth))
                : new((free < 3 ? -.7f : .7f), (5.7f + .8f * (free++ % 3)) * SafeSouth);
        return AiMove.Create(points).Assignments(state.TetherOrder).ApplyPositions(AdjustEyePosition);
    }

    protected override IAiMove BreakLastTether() => AiMove.Create(
        null, null, null, null,
        SafeSouth < 0 ? new(4, -2.7f) : new(-4, 2.5f),
        SafeSouth > 0 ? new(4, 2.7f) : new(-4, -2.5f), null, null)
        .Assignments(state.TetherOrder).ApplyPositions(AdjustEyePosition);
}
