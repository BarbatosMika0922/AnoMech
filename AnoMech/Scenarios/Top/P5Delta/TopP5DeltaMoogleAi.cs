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
    // For the fists 短線內側 go either side of B, 5y apart so their tether holds, and 短線外側 out past
    // them, 12y apart, so their tether breaks the moment it goes live (①→すぐに切れる), as YS's (10, ±7) did.
    private const float BSide = 2.5f;
    private const float ShortOuter = 16f;
    private const float ShortOuterSide = 6f;
    // The setup (德尔塔运动会), with the eye at 12 o'clock: the near (local) tethers at 9 o'clock, either
    // side of the two numbers and a little outside them; the far (remote) tethers at 3 o'clock, the
    // outer pair just above and below B, the inner pair on the inside of the two numbers.
    private const float NumberFlank = 3.2f;
    private const float NumberOutside = 0.8f;
    private const float BFlank = 3f;
    private const float NumberInside = 7.3f;
    // For the fists the short pairs close up inside B on YS's spots.
    private const float FistPairs = 10f;
    // For the fists both long pairs take YS's spots by their number.
    private bool OuterFistsSwap => state.FistColors[4] == state.FistColors[6];

    protected override IAiMove TetherPrePosition() => AiMove.Create(
        new(Waymark, -BFlank), new(Waymark, BFlank), new(Number, -NumberInside), new(Number, NumberInside),
        new(-Number + NumberFlank, -Number - NumberOutside), new(-Number + NumberFlank, Number + NumberOutside),
        new(-Number - NumberFlank, -Number - NumberOutside), new(-Number - NumberFlank, Number + NumberOutside))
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
        new(Waymark, -BSide), new(Waymark, BSide), new(ShortOuter, -ShortOuterSide), new(ShortOuter, ShortOuterSide),
        new(-8.5f, -10), new(-8.5f, 10), new(-9.5f, -10), new(-9.5f, 10))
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
    // below it on the wall. The one on the number stands on its outer edge: on the number itself it
    // is all but as close to Hello, Near World (0, 6) as the rescued long tether (-9.5, 3.5), and when
    // the near chain picks it instead, its second hop lands on the long tether at (16, 10), whom the
    // distant chain's last hop then kills.
    private const float SwivelNumber = 10.6f;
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
                points[i] = onTheNumber ? new(SwivelNumber, SwivelNumber * SafeSouth) : new(9.5f, 17 * SafeSouth);
                onTheNumber = false;
            }
        }
        for (var i = 4; i < 6; i++)
            points[i] = (i % 2 == 0 ? -1 : 1) == SafeSouth ? new(16, 10 * SafeSouth) : new(-19, SafeSouth);
        points[6] = new(-9.5f, OuterFistsSwap ? 9.5f : -9.5f);
        points[7] = new(-9.5f, OuterFistsSwap ? -9.5f : 9.5f);
        return AiMove.Create(points).Assignments(state.TetherOrder).ApplyPositions(AdjustEyePosition);
    }

    // After the monitors, before Swivel Cannon shows its side (the moogle guide's 侧边波动炮 diagram): the
    // long tethers drawn north-south, one pair down the middle and one a little inside the west
    // numbers, each keeping its monitor side; the Hello World pair and the wall dodger bunched just
    // north of Omega on the middle pair's line, the number dodger out east.
    private const float SwivelWaitAt = 41.6f;

    protected override void ScheduleTetherBreak(AiManager ai)
    {
        ai.Move(SwivelWaitAt, SwivelWait);
        base.ScheduleTetherBreak(ai);
    }

    private IAiMove SwivelWait()
    {
        var points = new Vector2?[8];
        Vector2[] bunch = [new(-0.7f, -3f), new(0f, -3.4f), new(0.7f, -3f)];
        var inBunch = 0;
        var onTheNumber = true;
        for (var i = 0; i < 4; i++)
        {
            var role = state.TetherOrder[i];
            if (role != state.FarWorldRole && role != state.NearWorldRole && onTheNumber)
            {
                points[i] = new(12f, -6.2f);
                onTheNumber = false;
            }
            else points[i] = bunch[inBunch++];
        }
        points[4] = new(-0.7f, -13.9f);
        points[5] = new(-0.5f, 12.8f);
        points[6] = new(-9f, -10.5f);
        points[7] = new(-9f, 10.5f);
        return AiMove.Create(points).Assignments(state.TetherOrder).ApplySwaps(Swap45).ApplyPositions(AdjustEyePosition);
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
