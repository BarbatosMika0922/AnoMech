using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Top.TopConstants;
using static AnoMech.Scenarios.Top.P1Omega.TopP1Timeline;
using Actions = AnoMech.Scenarios.Top.TopActions;

namespace AnoMech.Scenarios.Top.P1Omega;

// TOP P1, Omega: Program Loop (towers 1234, tethers 3412) and Pantokrator (rotating Flame Throwers,
// Ballistic Impact puddles under everyone every 2s, Guided Missiles 1234 and Condensed Wave Cannon
// stacks 3412). Timeline, tower spots and Flame Thrower turns from FFLogs replays; IDs and shapes from
// BossMod Reborn's TOP module.
public sealed class TopP1FullScenario() : TopP1Scenario(fromPantokrator: false) { }
public sealed class TopP1PantokratorScenario() : TopP1Scenario(fromPantokrator: true) { }

// One class per start: the catalog and the tests find a scenario by its type.
public abstract class TopP1Scenario(bool fromPantokrator) : IScenario
{
    public string Name => fromPantokrator ? "Pantokrator" : "Program Loop + Pantokrator";
    public IPhase Phase => TopZone.P1;
    public IReadOnlyList<IScenarioAi> AiStrats => [new TopP1JpAi(fromPantokrator)];

    private float Offset => fromPantokrator ? PantokratorStart : 0f;

    private SimWorld world = null!;
    private SimParty party = null!;
    private TopP1State state = null!;
    private SimEnemy? omega;
    private readonly List<SimTether> tethers = [];
    private readonly SimTower?[] towers = new SimTower?[2];

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        party = world.Party;
        state = new TopP1State(world.Rng, party);
        tethers.Clear();
        Array.Clear(towers);
        DiagnosticLog.Info($"[TopP1] Loop {Numbers(state.LoopNumbers)}; Pantokrator {Numbers(state.PantokratorNumbers)}; "
                           + $"first flame {state.FirstFlame}° turning {(state.FlameTurn > 0 ? "cw" : "ccw")}; towers "
                           + string.Join(" | ", state.Towers.Select(t => string.Join(" ", t.Select(p => $"({p.X},{p.Y})")))));

        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<TopP1State>)AiStrats[idx]).Run(state, world);

        At(Offset, SpawnOmega);
        if (!fromPantokrator) ProgramLoop();
        Pantokrator();
        At(RunEnd, () => { });
    }

    public void Tick(float delta, float elapsed) { }

    private static string Numbers(IReadOnlyDictionary<PartyRole, int> numbers)
        => string.Join(" ", numbers.OrderBy(kv => kv.Value).Select(kv => $"{kv.Key}={kv.Value}"));

    private void At(float fightTime, Action action) => world.Events.Add(fightTime - Offset, action);

    private void SpawnOmega()
    {
        omega = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.OmegaP1, NameId: BNpcNameId.OmegaBeetle, Level: Level,
            Targetable: true, EnemyList: EnemyListMode.Always, Visibility: SpawnVisibility.Visible,
            Placement: new Placement(Vector3.Zero, MathF.PI)));
    }

    private IEnumerable<SimCharacter> Living(IEnumerable<PartyRole> roles)
        => roles.Select(party.Get).OfType<SimCharacter>().Where(m => m.IsAlive());

    private static Vector3 Flat(Vector2 p) => new(p.X, 0f, p.Y);

    // ---- Program Loop ----------------------------------------------------------------------------

    private void ProgramLoop()
    {
        At(ProgramLoopCast, () => omega?.Cast(ActionId.ProgramLoopP1));
        At(LoopNumbers, () => GiveNumbers(state.LoopNumbers, 60f));
        At(FirstTethers, HandOutTethers);
        At(BlasterCast, () => omega?.Cast(ActionId.BlasterP1));
        for (var r = 0; r < 4; r++)
        {
            var round = r;
            At(round == 0 ? BlasterCast : Resolve(round - 1) + TowersAgain, () => ShowTowers(round));
            At(Resolve(round), () => ResolveTowers(round));
            At(Resolve(round) + BlastAfterTowers, () => Blast(round));
            if (round < 3) At(Resolve(round) + TethersAgain, HandOutTethers);
        }
    }

    private void GiveNumbers(IReadOnlyDictionary<PartyRole, int> numbers, float duration)
    {
        foreach (var (role, number) in numbers)
            if (party.Get(role) is { } member && member.IsAlive())
                member.AddStatus(StatusId.InLine[number - 1], duration);
    }

    private void TakeNumber(IReadOnlyDictionary<PartyRole, int> numbers, int number)
    {
        foreach (var member in Living(state.HoldersOf(numbers, number))) member.RemoveStatus(StatusId.InLine[number - 1]);
    }

    // Each tether starts on one of the two closest to Omega and passes to whoever steps into it.
    private void HandOutTethers()
    {
        if (omega is not { } boss) return;
        foreach (var seed in party.Find.ClosestN(boss.Position, 2))
            tethers.Add(world.Tether(End.Passable(seed), boss, TetherId.PassableTether));
    }

    private void ShowTowers(int round)
    {
        for (var i = 0; i < 2; i++)
        {
            towers[i]?.Despawn();
            var config = new EventObjectSpawnConfig { EObjId = EObjId.TowerSolo, Placement = new Placement(Flat(state.Towers[round][i]), 0f) };
            towers[i] = world.SpawnTower(config, [0x8, 0x10], EObjId.TowerStateUnk, Geometry.TowerRadius);
        }
    }

    private void ResolveTowers(int round)
    {
        for (var i = 0; i < 2; i++)
        {
            var at = new Placement(Flat(state.Towers[round][i]), 0f);
            var empty = towers[i] is not { } tower || tower.Occupants == 0;
            omega?.CastFromHelper(empty ? Actions.StorageViolationObliteration : Actions.StorageViolationSolo, at: at);
            towers[i]?.Despawn();
            towers[i] = null;
        }
        TakeNumber(state.LoopNumbers, round + 1);
    }

    private void Blast(int round)
    {
        if (round > 0) omega?.Cast(round == 3 ? ActionId.BlasterP1Last : ActionId.BlasterP1Repeat);
        foreach (var tether in tethers)
        {
            if (tether.A is { } holder && holder.IsAlive())
                omega?.CastFromHelper(Actions.BlasterP1, holder, at: holder.Placement());
            tether.Despawn();
        }
        tethers.Clear();
    }

    // ---- Pantokrator -----------------------------------------------------------------------------

    private void Pantokrator()
    {
        At(PantokratorCast, () => omega?.Cast(ActionId.Pantokrator));
        At(PantokratorNumbers, () => GiveNumbers(state.PantokratorNumbers, 40f));
        for (var k = 0; k < FlamePairs; k++)
        {
            var pair = k;
            // The next pair starts casting as the last one hits.
            At(pair == 0 ? FirstFlame : FirstFlame + FlameResolve + FlameGap * (pair - 1), () => Flames(pair));
        }
        for (var w = 0; w < BallisticWaves; w++)
            At(FirstBallistic + BallisticGap * w, Puddles);
        for (var j = 0; j < 4; j++)
        {
            var round = j;
            At(FirstMissile + MissileGap * round, () => MissileAndBeam(round));
        }
    }

    public static float FlameAt(TopP1State state, int pair) => state.FirstFlame + state.FlameTurn * 30f * pair;

    private void Flames(int pair)
    {
        var compass = FlameAt(state, pair);
        foreach (var heading in (float[])[compass, compass + 180f])
            omega?.CastFromHelper(pair == 0 ? Actions.FlameThrowerFirst : Actions.FlameThrowerRest,
                at: new Placement(Vector3.Zero, MathF.PI - float.DegreesToRadians(heading)));
    }

    private void Puddles()
    {
        foreach (var member in party.ActiveMembers().Where(m => m.IsAlive()).ToList())
            omega?.CastFromHelper(Actions.BallisticImpact, member.Position, at: new Placement(member.Position, 0f));
    }

    // Missile on each 1/2/3/4 in turn; Omega's beam on each 3/4/1/2, shared by the rest of its group.
    public static readonly int[] StackOrder = [3, 4, 1, 2];

    private void MissileAndBeam(int round)
    {
        foreach (var member in Living(state.HoldersOf(state.PantokratorNumbers, round + 1)))
            omega?.CastFromHelper(Actions.GuidedMissileKyrios, member, at: member.Placement());
        foreach (var target in Living(state.HoldersOf(state.PantokratorNumbers, StackOrder[round])))
            omega?.CastFromHelper(Actions.CondensedWaveCannonKyrios, at: new Placement(Vector3.Zero, 0f).Face(target.Position));
        TakeNumber(state.PantokratorNumbers, round + 1);
    }
}
