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

    // The waymark ring's numbers (1-4 intercardinal), by which the long tethers stand.
    private const float Number = 9.64f;
    // The short (remote) tethers, from the moogle guide's diagrams with the eye at 12 o'clock: at 3
    // o'clock, the outer pair (TetherOrder 2/3, "far outer") out by the wall either side of the
    // middle, the inner pair (0/1, "far inner") in by the east numbers. Once the fists show, the
    // outer pair steps in level with the inner one, all four in a north-south line: the outer pair
    // 4.6y apart so its tether holds, the inner pair 12.4y apart so its tether breaks the moment it
    // goes live (①→すぐに切れる).
    private static readonly Vector2 ShortOuterSetup = new(12.2f, 2.4f);
    private static readonly Vector2 ShortInnerSetup = new(8.3f, 6.3f);
    private static readonly Vector2 ShortOuterFists = new(7.6f, 2.3f);
    private static readonly Vector2 ShortInnerFists = new(7.7f, 6.2f);
    // The long (local) tethers at 9 o'clock, either side of the two numbers and a little outside them.
    private const float NumberFlank = 3.2f;
    private const float NumberOutside = 0.8f;
    // For the fists the short pairs close up inside B on YS's spots.
    private const float FistPairs = 10f;
    // For the fists both long pairs take YS's spots by their number.
    private bool OuterFistsSwap => state.FistColors[4] == state.FistColors[6];

    protected override IAiMove TetherPrePosition() => AiMove.Create(
        ShortInnerSetup * new Vector2(1, -1), ShortInnerSetup, ShortOuterSetup * new Vector2(1, -1), ShortOuterSetup,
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
        ShortInnerFists * new Vector2(1, -1), ShortInnerFists, ShortOuterFists * new Vector2(1, -1), ShortOuterFists,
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

    // As the standard dodge, with the last two mirrored across, and the inner close (local) pair, done
    // with the north and south arms, on the letter waymarks at 3 and 9 o'clock with the beetle at 12
    // (the waymark ring's north and south).
    private const float WaymarkRing = 13.63f;

    protected override IAiMove HyperPulseDodge()
    {
        var move = base.HyperPulseDodge();
        return AiMove.Create(Enumerable.Range(0, 8).Select(i =>
            (PartyRole)i == state.TetherOrder[4] ? new Vector2(0, -WaymarkRing)
            : (PartyRole)i == state.TetherOrder[5] ? new Vector2(0, WaymarkRing)
            : state.TetherOrder.Skip(6).Contains((PartyRole)i) ? move[i] * new Vector2(-1, 1) : move[i]).ToArray()).NaturalOrder();
    }

    protected override IAiMove MonitorPositions() => AiMove.Create(
        null, null, null, null, new(10, -12), new(10, 12), new(-10, -12), new(-10, 12))
        .Assignments(state.TetherOrder).ApplySwaps(Swap45).ApplyPositions(AdjustEyePosition);

    // Swivel Cannon, as the moogle guide's diagram has it once the side shows (all south of Omega
    // when the south is safe): Distant World well south, Near World just south of Omega, the two
    // short tethers without a Hello World together south-east under the number, the long pair on
    // Omega's line out west by the beetle and out east. Of the other long pair the safe side's one
    // stands inside the south-west number on the beetle's side, out of Near World's big circle
    // though its first hop lands there; the other is rescued to the wall beyond it, 6y off, where
    // the second hop follows. The near chain thus takes Near World, the inside one and the rescued
    // one; the distant chain Distant World, the west long tether and the east one; nobody twice.
    // Swivel Cannon is a 105° half-cone each side of north or south from the beetle at (-20, 0), so
    // its edge on the safe side runs from the beetle 15° off east: y = tan 15° (x + 20). The diagram
    // has Near World and the long pair right on it; they stand 1.3y or more inside.
    private static readonly Vector2 DistantWorldSpot = new(-1.2f, 17.5f);
    private static readonly Vector2 NearWorldSpot = new(-1f, 6.5f);
    private static readonly Vector2[] NoWorldSpots = [new(8.3f, 13.2f), new(7.6f, 13.8f)];
    private static readonly Vector2 LongEast = new(14.1f, 10.5f);
    private static readonly Vector2 LongWest = new(-17.5f, 2f);
    private static readonly Vector2 LongInside = new(-10.1f, 7f);
    private static readonly Vector2 LongRescued = new(-14.5f, 11.5f);

    private static Vector2 OnSafeSide(Vector2 p, int safeSouth) => new(p.X, p.Y * safeSouth);

    protected override IAiMove SwivelDodge()
    {
        var points = new Vector2?[8];
        var noWorld = 0;
        for (var i = 0; i < 4; i++)
        {
            var role = state.TetherOrder[i];
            points[i] = OnSafeSide(role == state.FarWorldRole ? DistantWorldSpot
                : role == state.NearWorldRole ? NearWorldSpot : NoWorldSpots[noWorld++], SafeSouth);
        }
        for (var i = 4; i < 6; i++)
            points[i] = OnSafeSide((i % 2 == 0 ? -1 : 1) == SafeSouth ? LongEast : LongWest, SafeSouth);
        // The unsafe side's one waits where it is until the rescue.
        for (var i = 6; i < 8; i++)
        {
            var north = (i == 6) ^ OuterFistsSwap ? -1 : 1;
            points[i] = north == SafeSouth ? OnSafeSide(LongInside, SafeSouth) : new(-9.5f, 9.5f * north);
        }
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
        state.TetherOrder[(SafeSouth > 0) ^ OuterFistsSwap ? 6 : 7], OnSafeSide(LongRescued, SafeSouth))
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
