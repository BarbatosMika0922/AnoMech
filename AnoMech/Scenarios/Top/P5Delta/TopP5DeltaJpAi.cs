using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using static AnoMech.Scenarios.Top.TopConstants.Geometry;

namespace AnoMech.Scenarios.Top.P5Delta;

public sealed class TopP5DeltaJpAi : TopP5DeltaAi
{
    public override string Name => "JP · Lily Doll (Hamukatsu)";
    public override string? Group => "JP";

    private float SwivelSafeMul => state.SwivelCannonSide.Mul * state.EyeSpawn.Mul;

    // Spots read off Lily Doll's Delta diagrams, turned so the eye is north and the beetle west.
    // Setup, as in-game footage has it: the far (remote) tethers by the beetle, the outer pair (far
    // outer, TetherOrder 2/3) either side of the waymark in front of the beetle, the inner pair (far
    // inner, 0/1) at the corners by the two numbers either side of it; they keep these spots until
    // the punches. The near (local) tethers by Final Omega, one pair on the east numbers' line, the
    // other further out.
    private static readonly Vector2 FarInnerSpot = new(-9f, -7.1f);
    private static readonly Vector2 FarOuterSpot = new(-11.8f, -2.6f);

    private static Vector2 Mirrored(Vector2 p) => new(p.X, -p.Y);

    protected override IAiMove TetherPrePosition() => AiMove.Create(
            FarInnerSpot, Mirrored(FarInnerSpot), FarOuterSpot, Mirrored(FarOuterSpot),
            new(10.8f, -10.7f), new(10.8f, 10.7f), new(15.7f, -10.7f), new(15.7f, 10.7f))
        .Assignments(state.TetherOrder)
        .ApplyPositions(AdjustEyePosition);

    // The fists: when a pair's fists match, the inner pair of each side swaps (her diagrams: D4/H1 of
    // the far tethers, D3/H2 of the near), the edge and outer pairs stay. The inner far pair still
    // ends 14y apart, so its tether breaks as it goes live.
    protected override void Swap01(IAiRoles s)
    {
        if (state.FistColors[0] == state.FistColors[2]) s.ByPosition(0, 1);
    }

    protected override IAiMove FistResolveSlots() => AiMove.Create(
            FarInnerSpot, Mirrored(FarInnerSpot), FarOuterSpot, Mirrored(FarOuterSpot),
            new(10.8f, -10.7f), new(10.8f, 10.7f), new(11.7f, -10.7f), new(11.7f, 10.7f))
        .Assignments(state.TetherOrder)
        .ApplySwaps(Swap01, Swap45)
        .ApplyPositions(AdjustEyePosition);

    // For the punches the inner far pair joins the outer pair by the beetle's waymark. The outer near
    // pair has joined the inner one on the east numbers' line as soon as the fists showed, 21y apart
    // so its tether holds.
    protected override IAiMove TetherResolveStep() => AiMove.Create(
            new(-11f, -3.4f), new(-11f, 3.4f), null, null,
            null, null, new(11.7f, -10.7f), new(11.7f, 10.7f))
        .Assignments(state.TetherOrder)
        .ApplySwaps(Swap01)
        .ApplyPositions(AdjustEyePosition);

    // The monitors: the near tethers out by the north and south walls.
    protected override IAiMove MonitorPositions() => AiMove.Create(
            null, null, null, null,
            new(-4.8f, -17.9f), new(-4.8f, 17.9f), new(8.6f, -16.6f), new(8.6f, 16.6f))
        .Assignments(state.TetherOrder)
        .ApplySwaps(Swap45)
        .ApplyPositions(AdjustEyePosition);

    protected override IAiMove HyperPulseBaitArms()
    {
        var arms = ArmUnitPlacements
                   .Select((placement, i) => (Vector2?)placement.MoveForward(0.5f)
                                                                .RotateAroundOrigin(
                                                                    0.15f * state.ArmRotations[i].Mul * state.EyeSpawn.Mul)
                                                                .Position2)
                   .ToArray();
        return AiMove.Create(
            new Vector2(0f, -5f),
            new Vector2(0f, 5f),
            arms[0],
            arms[1],
            arms[2],
            arms[3],
            arms[4],
            arms[5]
        )
        .Assignments(state.TetherOrder)
        .ApplySwaps(Swap01, Swap45)
        .ApplyPositions(AdjustEyePosition);
    }

    protected override IAiMove SwivelDodge()
    {
        // Lily Doll's Swivel Cannon diagram, south safe. Hello World hops: near (-1.6, 6.5) ->
        // (-4.5, 15.5) -> (0.8, 19); distant (-15.6, 11.6) -> (15.1, 11.2) -> (-18.7, 1.3).
        // The first Near World hit is a big circle (it took a player 7.7y off), so the next one in
        // the chain stands 9.5y off; each jump's smaller circle keeps 6y or more clear.
        return AiMove.Create(
            new(-15.6f, 11.6f),
            new(-1.6f, 6.5f),
            new(0.8f, 19f),
            new(-4.5f, 15.5f),
            new(15.1f, 11.2f),
            new(-18.7f, 1.3f),
            new(10f, -1f),
            new(9.2f, 17f)
        )
        .Assignments(state.TetherOrder)
        .ApplySwaps(HelloWorldSeats, Swap45, DangerInnerNearToBeetle, SafeOuterNearStays)
        .ApplyPositions(SwivelSafeSide, AdjustEyePosition);
    }

    protected override void ScheduleTetherBreak(AiManager ai)
    {
        ai.Move(49.5f, OuterNearJoinsPartner);
    }

    protected override void ScheduleEnding(AiManager ai)
    {
        ai.Move(57f, GatherAfterHelloWorld);
        ai.Move(57.2f, TankForward);
        ai.Move(61f, InnerNearBreakLast);
    }

    private IAiMove OuterNearJoinsPartner()
    {
        return AiMove.Create(
            null, null, null, null, null, null,
            new(7f, 17f),
            null
        )
        .Assignments(state.TetherOrder)
        .ApplySwaps(HelloWorldSeats, Swap45, DangerInnerNearToBeetle, SafeOuterNearStays)
        .ApplyPositions(SwivelSafeSide, AdjustEyePosition);
    }

    private IAiMove GatherAfterHelloWorld()
    {
        return AiMove.Create(
            new(-0.7f, 5.7f),
            new(-0.7f, 6.5f),
            new(-0.7f, 7.3f),
            new(0.7f, 5.7f),
            new(7f, 1.2f),
            new(-7f, 0.5f),
            new(0.7f, 6.5f),
            new(0.7f, 7.3f)
        )
        .Assignments(state.TetherOrder)
        .ApplySwaps(HelloWorldSeats, Swap45, DangerInnerNearToBeetle, SafeOuterNearStays)
        .ApplyPositions(SwivelSafeSide, AdjustEyePosition);
    }

    private IAiMove InnerNearBreakLast()
    {
        return AiMove.Create(
            null, null, null, null,
            new(3.5f, 2.7f),
            new(-3.5f, 2.5f),
            null, null
        )
        .Assignments(state.TetherOrder)
        .ApplySwaps(HelloWorldSeats, Swap45, DangerInnerNearToBeetle, SafeOuterNearStays)
        .ApplyPositions(SwivelSafeSide, AdjustEyePosition);
    }

    private void HelloWorldSeats(IAiRoles s)
    {
        s.ByRole(state.TetherOrder[0], state.FarWorldRole);
        s.ByRole(state.FarWorldTetherIndex == 1 ? state.TetherOrder[0] : state.TetherOrder[1], state.NearWorldRole);
    }

    // Of the inner near pair, the one Swivel Cannon's side leaves in danger (it waited on that side
    // for the monitors, slot 4 north, slot 5 south) runs to the beetle's feet, the safe one away from
    // the beetle towards Final Omega: slot 4 of the dodge is the far spot, slot 5 the beetle's feet.
    private void DangerInnerNearToBeetle(IAiRoles s)
    {
        if (SwivelSafeMul > 0)
            s.ByPosition(4, 5);
    }

    private void SafeOuterNearStays(IAiRoles s)
    {
        if (SwivelSafeMul < 0)
            s.ByPosition(6, 7);
    }
}
