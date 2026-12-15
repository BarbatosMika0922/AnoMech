using System;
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
    protected override float TetherPrePositionAt => 10.2f;

    private const float WaymarkRadius = 13.63f;
    private const float NumberWaymarkOffset = WaymarkRadius * 0.70710678f;
    private const float OuterBlueHalfSpacing = 2.8f;
    private const float FirstRingRadius = 6f;
    private const float SecondRingRadius = 10f;
    private Vector2 ShieldIsolationSpot => new(13f * state.EyeSpawn.Mul, 7.5f * MonitorSafeSouth);

    private int SafeSouth => state.SwivelCannonSide.Mul * (int)state.EyeSpawn.Mul;
    private float MonitorSafeSouth => -state.OmegaMonitorSide.Mul * state.EyeSpawn.Mul;
    private bool OuterFistsSwap => state.FistColors[4] == state.FistColors[6];

    protected override IAiMove TetherPrePosition() => AiMove.Create(
        // Relative to the eye: blue on the right, green on the left.
        new(9.3f, -7.2f), new(9.3f, 7.2f),
        new(13.8f, -OuterBlueHalfSpacing), new(13.8f, OuterBlueHalfSpacing),
        new(-6.7f, -10.4f), new(-6.7f, 10.4f),
        new(-13f, -10.4f), new(-13f, 10.4f))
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
        null, null,
        new(13.8f, -OuterBlueHalfSpacing), new(13.8f, OuterBlueHalfSpacing),
        new(-8.5f, -10), new(-8.5f, 10), new(-9.5f, -10), new(-9.5f, 10))
        .Assignments(state.TetherOrder).ApplySwaps(Swap01, Swap45).ApplyPositions(AdjustEyePosition);

    protected override void ScheduleBlueTethers(AiManager ai)
    {
        // Only the outer pair moves before the tethers activate.
        ai.Move(27f, BlueTetherBreakPositions, jitter: 0);
        // The inner tether breaks at activation (28.1s). Pair the fists before the 30.1s snapshot.
        ai.Move(28.8f, TetherResolveStep, jitter: 0);
    }

    private IAiMove BlueTetherBreakPositions() => AiMove.Create(
        null, null,
        new(10, -OuterBlueHalfSpacing), new(10, OuterBlueHalfSpacing), null, null, null, null)
        .Assignments(state.TetherOrder).ApplySwaps(Swap01).ApplyPositions(AdjustEyePosition);

    protected override IAiMove TetherResolveStep() => AiMove.Create(
        new(10, -3), new(10, 3), null, null, null, null, null, null)
        .Assignments(state.TetherOrder).ApplyPositions(AdjustEyePosition);

    protected override IAiMove HyperPulseBaitArms() => AiMove.Create(
        new[] { 4, 5, 2, 3, 0, 1 }.Select(i => ArmUnitPlacements[i].MoveForward(.5f)
            .RotateAroundOrigin(.15f * state.ArmRotations[i].Mul * state.EyeSpawn.Mul).Position2)
            .Prepend(new Vector2(0, 6)).Prepend(new Vector2(0, -6)).Cast<Vector2?>().ToArray())
        .Assignments(state.TetherOrder).ApplySwaps(Swap01, Swap45).ApplyPositions(AdjustEyePosition);

    protected override void ScheduleHyperPulseDodge(AiManager ai)
    {
        base.ScheduleHyperPulseDodge(ai);
        // Beyond Defense is cast at 35.7s and lands 0.76s later.
        ai.Move(36.6f, InnerBlueWaymarks, jitter: 0, sprint: true);
    }

    private IAiMove InnerBlueWaymarks() => AiMove.Create(
        new(0, -WaymarkRadius * state.EyeSpawn.Mul),
        new(0, WaymarkRadius * state.EyeSpawn.Mul),
        null, null, null, null, null, null)
        .Assignments(state.TetherOrder);

    protected override IAiMove HyperPulseDodge()
    {
        var move = base.HyperPulseDodge();
        return AiMove.Create(Enumerable.Range(0, 8).Select(i =>
        {
            var role = (PartyRole)i;
            if (role == state.TetherOrder[0] || role == state.TetherOrder[1]) return null;
            return state.TetherOrder.Skip(6).Contains(role) ? move[i] * new Vector2(-1, 1) : move[i];
        }).ToArray()).NaturalOrder();
    }

    protected override IAiMove MonitorPositions() => AiMove.Create(
        null, null, null, null,
        new(0, -WaymarkRadius * state.EyeSpawn.Mul),
        new(0, WaymarkRadius * state.EyeSpawn.Mul),
        new(-10, -12), new(-10, 12))
        .Assignments(state.TetherOrder).ApplySwaps(Swap45).ApplyPositions(AdjustEyePosition);

    protected override void ScheduleMonitorPositions(AiManager ai)
    {
        ai.Move(38.4f, MonitorPositions);
        var facing = -MathF.PI / 2f * MonitorSafeSouth * state.PlayerMonitorSide.Mul;
        ai.Move(37.45f, PlayerMonitorPosition, jitter: 0, sprint: true, facing: facing);
        ai.Move(37.6f, SeparateShieldTarget, jitter: 0, sprint: true);
        ai.Move(38f, PilePitchStack, jitter: 0, sprint: true);
    }

    private IAiMove PlayerMonitorPosition() => AiMove.Single(state.PlayerMonitorRole,
        state.BeyondDefenseTarget == state.PlayerMonitorRole
            ? ShieldIsolationSpot
            : new(0, SecondRingRadius * MonitorSafeSouth));

    private IAiMove SeparateShieldTarget() =>
        state.BeyondDefenseTarget is { } target && target != state.PlayerMonitorRole
            ? AiMove.Single(target, ShieldIsolationSpot)
            : AiMove.Create().NaturalOrder();

    private IAiMove PilePitchStack()
    {
        var spot = new Vector2(0, FirstRingRadius * MonitorSafeSouth);
        return AiMove.Create(state.TetherOrder.Select((role, slot) =>
                slot < 4 && role != state.PlayerMonitorRole && role != state.BeyondDefenseTarget
                    ? (Vector2?)spot : null).ToArray())
            .Assignments(state.TetherOrder);
    }

    protected override IAiMove SwivelDodge()
    {
        var points = new Vector2?[8];
        // Keep both unmarked blue-line players together at the safe rim.
        var blueRim = Vector2.Normalize(new Vector2(10.25f, 13.4f * SafeSouth)) * (ArenaRadius - 0.5f);
        for (var i = 0; i < 4; i++)
            points[i] = state.TetherOrder[i] == state.FarWorldRole ? new(0, 17.5f * SafeSouth)
                : state.TetherOrder[i] == state.NearWorldRole ? new(0, 6.5f * SafeSouth)
                : blueRim;
        for (var i = 4; i < 6; i++)
            points[i] = LongGreenPosition(i);
        points[6] = new(-NumberWaymarkOffset, OuterFistsSwap ? NumberWaymarkOffset : -NumberWaymarkOffset);
        points[7] = new(-NumberWaymarkOffset, OuterFistsSwap ? -NumberWaymarkOffset : NumberWaymarkOffset);
        return AiMove.Create(points).Assignments(state.TetherOrder).ApplyPositions(AdjustEyePosition);
    }

    protected override IAiMove RescueUnsafe() => AiMove.Single(
        state.TetherOrder[(SafeSouth > 0) ^ OuterFistsSwap ? 6 : 7],
        Vector2.Normalize(new Vector2(-1, SafeSouth)) * (ArenaRadius - 0.75f))
        .ApplyPositions(AdjustEyePosition);

    private Vector2 LongGreenPosition(int slot) => (slot == 4 ? -1 : 1) == SafeSouth
        ? new(15, 10.5f * SafeSouth)
        : new(-16.5f, 2 * SafeSouth);

    protected override void ScheduleEnding(AiManager ai)
    {
        // Swivel Cannon damage lands around 54.2s; move only after the impact.
        ai.Move(54.5f, StepIntoFormerCannonArea, jitter: 0);
        base.ScheduleEnding(ai);
    }

    private IAiMove StepIntoFormerCannonArea()
    {
        var step = new Vector2(0, -SafeSouth);
        return AiMove.Create(null, null, null, null,
                LongGreenPosition(4) + step, LongGreenPosition(5) + step, null, null)
            .Assignments(state.TetherOrder).ApplyPositions(AdjustEyePosition);
    }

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
