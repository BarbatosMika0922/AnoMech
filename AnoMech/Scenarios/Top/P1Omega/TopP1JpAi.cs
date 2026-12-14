using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Top.P1Omega.TopP1Timeline;

namespace AnoMech.Scenarios.Top.P1Omega;

// Lily Doll's TOP macro, P1:
//   【サークルプログラム】(南集合) 塔踏み 1234 / 線取り 3412、北(11.5時)から時計 H1 MT ST D1 D2 D3 D4 H2
//   【パンクラ】北(東) > H1 MT ST D1 D2 D3 D4 H2 > 南(西)  ※東西はACが綺麗に潰れたときのみ
//     ミサイル:前方 頭割:後方
// Program Loop: everyone gathers on C and waits for the first tethers. When they show, the tether
// takers walk into Omega's hitbox and pick them up on the way; once they hold them the rest leave
// C (the north tower soakers round Omega's side rather than through him), and only then do the
// takers carry the tethers out to the cardinals the towers leave free. From then on whoever has
// nothing to do waits just outside Omega's hitbox, well round from both tether drops, and the next
// takers step onto the centre to be the two closest when the next tethers come. Of each pair the one
// first clockwise from 11:30 takes the first tower or cardinal clockwise from 11:30.
// Pantokrator: the first of each number by priority goes north, the second south; each group takes
// the middle of the safe sector nearer its side (east and west when the first Flame Thrower runs
// north-south) and turns with the flames. Three run in a line for the beam behind, the missile a step
// in front; every round the line moves up to the missile's spot, so nobody ever walks back over a
// puddle. Lanes 7.5/12.5/17.5y keep each trail of puddles clear of the others.
public sealed class TopP1JpAi(bool fromPantokrator) : IScenarioAi<TopP1State>
{
    public string Name => "JP · Lily Doll";
    public string? Group => "JP";

    private const float Exact = 0f;
    private const float DropRadius = 18f;
    // Just outside Omega's hitbox (UNVERIFIED: taken as ~5y), and at least 70° round from either
    // tether drop, so the 15y Blasters miss and nobody stands between a tether and Omega.
    private const float IdleRadius = 6f;
    private const float IdleClearOfDrop = 70f;
    private const float CMark = 13.63f;
    // North tower soakers leave C round Omega's side, crossing his east-west line out here before
    // the takers set off along it.
    private const float SideWaypoint = 9f;
    private const float OthersLeaveC = 2.3f;   // after the first tethers: the takers hold them by now
    private const float SoakersOffSide = 2.4f;
    private const float FirstTakersOut = 4.3f;
    private static readonly Vector2[] Centre = [new(-0.35f, 0.2f), new(0.35f, 0.2f)];
    private static readonly int[] TowerNumber = [1, 2, 3, 4];
    private static readonly int[] TetherNumber = [3, 4, 1, 2];

    private static readonly float[] Lanes = [7.5f, 12.5f, 17.5f];
    private const float OuterLane = 17.5f;
    private const float Step = 24f;
    private const float FirstLine = -48f;
    private const float Lookahead = 0.3f;

    private TopP1State state = null!;
    private AiManager ai = null!;
    private SimWorld world = null!;
    private float offset;

    public void Run(TopP1State stateParam, SimWorld world)
    {
        state = stateParam;
        this.world = world;
        ai = new AiManager(world);
        offset = fromPantokrator ? PantokratorStart : 0f;

        if (!fromPantokrator)
        {
            Move(0.5f, GatherOnC);
            Move(FirstTethers + 0.1f, () => TakersIn(0));
            Move(FirstTethers + OthersLeaveC, () => LeaveC(viaSide: true));
            Move(FirstTethers + OthersLeaveC + SoakersOffSide, () => LeaveC(viaSide: false));
            Move(FirstTethers + FirstTakersOut, () => TakersOut(0));
            for (var r = 1; r < 4; r++)
            {
                var round = r;
                Move(Resolve(round - 1) + TowersAgain + 0.1f, () => LoopRound(round));
                Move(Resolve(round - 1) + 3.2f, () => TakersOut(round));
            }
            Move(Resolve(3) + 0.3f, SouthGather);
        }
        else Move(0.5f, SouthGather);

        for (var t = FirstFlame + 0.1f; t < RunEnd - 1f; t += 0.25f)
        {
            var now = t;
            Move(now, () => Pantokrator(now + Lookahead));
        }
    }

    private void Move(float fightTime, Func<IAiMove> move) => ai.Move(fightTime - offset, move, Exact);

    private static IAiMove SouthGather() => AiMove.Create(
            new Vector2(-0.6f, 5.4f), new Vector2(0.6f, 5.4f), new Vector2(-0.6f, 6.4f), new Vector2(0.6f, 6.4f),
            new Vector2(-0.6f, 7.4f), new Vector2(0.6f, 7.4f), new Vector2(-0.6f, 8.4f), new Vector2(0.6f, 8.4f))
        .Assignments(TopP1State.Priority);

    // Two files on C, priority order front to back.
    private static IAiMove GatherOnC() => AiMove.Create(Enumerable.Range(0, 8)
            .Select(i => (Vector2?)new Vector2(i % 2 == 0 ? -0.6f : 0.6f, CMark - 1.5f + i / 2)).ToArray())
        .Assignments(TopP1State.Priority);

    private static IAiMove Place(Dictionary<PartyRole, Vector2> spots)
    {
        var roles = spots.Keys.ToList();
        return AiMove.Create(roles.Select(r => (Vector2?)spots[r]).ToArray()).Assignments(roles.Concat(PerRole.All.Except(roles)).ToList());
    }

    // ---- Program Loop ----------------------------------------------------------------------------

    private static float Clockwise(Vector2 p) => (CompassOf(p) - 345f + 360f) % 360f;

    private Vector2[] OrderedTowers(int round) => state.Towers[round].OrderBy(Clockwise).ToArray();

    private static int Cardinal(Vector2 p) => MathF.Abs(p.Y) > MathF.Abs(p.X) ? (p.Y < 0 ? 0 : 2) : (p.X > 0 ? 1 : 3);

    // The cardinals the round's towers leave free, clockwise from 11:30.
    private Vector2[] Drops(int round)
    {
        var taken = state.Towers[round].Select(Cardinal).ToHashSet();
        return Enumerable.Range(0, 4).Where(c => !taken.Contains(c))
            .Select(c => Compass(90f * c, DropRadius)).OrderBy(Clockwise).ToArray();
    }

    private IAiMove TakersIn(int round)
    {
        var takers = state.HoldersOf(state.LoopNumbers, TetherNumber[round]);
        return Place(new Dictionary<PartyRole, Vector2> { [takers[0]] = Centre[0], [takers[1]] = Centre[1] });
    }

    // Round one: everyone but the takers leaves C for their tower or idle spot.
    private IAiMove LeaveC(bool viaSide)
    {
        var spots = new Dictionary<PartyRole, Vector2>();
        var soakers = state.HoldersOf(state.LoopNumbers, TowerNumber[0]);
        var orderedTowers = OrderedTowers(0);
        for (var i = 0; i < 2; i++)
        {
            var tower = orderedTowers[i];
            spots[soakers[i]] = viaSide && tower.Y < 0 ? new Vector2(MathF.CopySign(SideWaypoint, tower.X), 0f) : tower;
        }
        foreach (var role in Idlers(0)) spots[role] = IdleSpot(0, PositionOf(role));
        return Place(spots);
    }

    private IAiMove LoopRound(int round)
    {
        var spots = new Dictionary<PartyRole, Vector2>();
        var soakers = state.HoldersOf(state.LoopNumbers, TowerNumber[round]);
        var takers = state.HoldersOf(state.LoopNumbers, TetherNumber[round]);
        var orderedTowers = OrderedTowers(round);
        for (var i = 0; i < 2; i++)
        {
            spots[takers[i]] = Centre[i];
            spots[soakers[i]] = orderedTowers[i];
        }
        foreach (var role in Idlers(round)) spots[role] = IdleSpot(round, PositionOf(role));
        return Place(spots);
    }

    private IEnumerable<PartyRole> Idlers(int round)
        => new[] { 1, 2, 3, 4 }.Except([TowerNumber[round], TetherNumber[round]])
            .SelectMany(number => state.HoldersOf(state.LoopNumbers, number));

    private Vector2 PositionOf(PartyRole role)
        => world.Party.Get(role) is { } member ? new Vector2(member.Position.X, member.Position.Z) : Vector2.Zero;

    // The spot just outside Omega's hitbox nearest the member's own bearing that stays clear of
    // both of the round's tether drops.
    private Vector2 IdleSpot(int round, Vector2 from)
    {
        var drops = Drops(round).Select(CompassOf).ToArray();
        var bearing = CompassOf(from);
        var best = Enumerable.Range(0, 360).Select(d => (float)d)
            .Where(d => drops.All(drop => MathF.Abs(Wrap(d - drop)) >= IdleClearOfDrop))
            .MinBy(d => MathF.Abs(Wrap(d - bearing)));
        return Compass(best, IdleRadius);
    }

    private IAiMove TakersOut(int round)
    {
        var takers = state.HoldersOf(state.LoopNumbers, TetherNumber[round]);
        var drops = Drops(round);
        return AiMove.Create(drops.Select(d => (Vector2?)d).ToArray())
            .Assignments(takers.Concat(PerRole.All.Except(takers)).ToList());
    }

    // ---- Pantokrator -----------------------------------------------------------------------------

    private IReadOnlyList<PartyRole> Members(bool north)
        => [.. new[] { 1, 2, 3, 4 }.Select(n => state.HoldersOf(state.PantokratorNumbers, n)[north ? 0 : 1])];

    // +1: the north group takes the sector at first flame + 90°, -1: at first flame - 90°.
    private int NorthSide()
    {
        var plus = Wrap(state.FirstFlame + 90f);
        var minus = Wrap(state.FirstFlame - 90f);
        if (MathF.Abs(MathF.Abs(plus) - MathF.Abs(minus)) < 0.01f) return MathF.Abs(Wrap(plus - 90f)) < 0.01f ? 1 : -1;
        return MathF.Abs(plus) < MathF.Abs(minus) ? 1 : -1;
    }

    private static float Wrap(float degrees) => ((degrees + 180f) % 360f + 360f) % 360f - 180f;

    private float Middle(int side, float t)
        => state.FirstFlame + 90f * side + state.FlameTurn * 15f * MathF.Max(0f, t - (FirstFlame + FlameResolve));

    private IAiMove Pantokrator(float t)
    {
        var spots = new Dictionary<PartyRole, Vector2>();
        var northSide = NorthSide();
        foreach (var north in new[] { true, false })
        {
            var members = Members(north);
            var side = north ? northSide : -northSide;
            var middle = Middle(side, t);
            for (var i = 0; i < members.Count; i++)
                spots[members[i]] = GroupSpot(i + 1, middle, t, i);
        }
        return Place(spots);
    }

    // `number` is the member's Pantokrator number, 1..4.
    private Vector2 GroupSpot(int number, float middle, float t, int index)
    {
        // Until the second pair shows which way they turn, spread across the middle.
        if (t < FirstFlame + FlameGap + 0.2f) return Compass(middle + (index - 1.5f) * 6f, 12.5f);
        var turn = state.FlameTurn;
        var round = Enumerable.Range(0, 4).Count(k => t > FirstMissile + MissileGap * k + 0.5f);
        if (round >= 4)
        {
            var lane = number switch { 1 => OuterLane, 2 => Lanes[1], 3 => Lanes[0], _ => OuterLane };
            return Compass(middle + turn * (FirstLine + Step * 4), lane);
        }
        var missile = round + 1;
        var line = FirstLine + Step * round;
        if (number == missile) return Compass(middle + turn * (line + Step), OuterLane);
        var others = new[] { 1, 2, 3, 4 }.Where(k => k != missile).OrderBy(k => ((k - missile) % 4 + 4) % 4).ToList();
        return Compass(middle + turn * line, Lanes[others.IndexOf(number)]);
    }
}
