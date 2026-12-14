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
    // Setup: the far (remote) tethers just in front of Omega-M on the beetle's side, as in a clear's
    // footage: the edge pair (close outer, TetherOrder 2/3) either side of the middle line, the inner
    // pair (close inner, 0/1) a little further round either side; the near (local) tethers by Final
    // Omega, one pair on the east numbers' line, the other further out.
    protected override IAiMove TetherPrePosition() => AiMove.Create(
            new(-2.3f, -5.2f), new(-2.3f, 5.2f), new(-4.3f, -1.5f), new(-4.3f, 1.5f),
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
            new(-11.2f, -7f), new(-11.2f, 7f), new(-16.7f, -3.4f), new(-16.7f, 3.4f),
            new(10.8f, -10.7f), new(10.8f, 10.7f), null, null)
        .Assignments(state.TetherOrder)
        .ApplySwaps(Swap01, Swap45)
        .ApplyPositions(AdjustEyePosition);

    // For the punches the inner far pair joins the edge pair on the beetle's edge, and the outer near
    // pair joins the inner one on the east numbers' line.
    protected override IAiMove TetherResolveStep() => AiMove.Create(
            new(-15.8f, -3.6f), new(-15.8f, 3.6f), null, null,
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
        .ApplySwaps(HelloWorldSeats, Swap45, EyeSideInnerNearToFinalOmega, SafeOuterNearStays)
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
        .ApplySwaps(HelloWorldSeats, Swap45, EyeSideInnerNearToFinalOmega, SafeOuterNearStays)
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
        .ApplySwaps(HelloWorldSeats, Swap45, EyeSideInnerNearToFinalOmega, SafeOuterNearStays)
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
        .ApplySwaps(HelloWorldSeats, Swap45, EyeSideInnerNearToFinalOmega, SafeOuterNearStays)
        .ApplyPositions(SwivelSafeSide, AdjustEyePosition);
    }

    private void HelloWorldSeats(IAiRoles s)
    {
        s.ByRole(state.TetherOrder[0], state.FarWorldRole);
        s.ByRole(state.FarWorldTetherIndex == 1 ? state.TetherOrder[0] : state.TetherOrder[1], state.NearWorldRole);
    }

    private void EyeSideInnerNearToFinalOmega(IAiRoles s)
    {
        if (state.EyeSpawn.Mul < 0)
            s.ByPosition(4, 5);
    }

    private void SafeOuterNearStays(IAiRoles s)
    {
        if (SwivelSafeMul < 0)
            s.ByPosition(6, 7);
    }
}
