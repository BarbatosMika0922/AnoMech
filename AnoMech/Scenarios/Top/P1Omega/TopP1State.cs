using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Top.P1Omega;

// Per-run randomization for TOP P1: who is which number in Program Loop and in Pantokrator, the
// towers of each Program Loop round, and the first Flame Thrower's line and which way they turn.
public sealed class TopP1State
{
    // The two halves of the pinwheel each round's towers come from: every cardinal turned 14°
    // clockwise or anticlockwise, 12.37y out. A round's two towers share a half and never repeat the
    // round before's spots. From FFLogs replays.
    public static readonly Vector2[][] TowerSets =
    [
        [new(3f, -12f), new(12f, 3f), new(-3f, 12f), new(-12f, -3f)],
        [new(-3f, -12f), new(12f, -3f), new(3f, 12f), new(-12f, 3f)],
    ];

    // The Lily Doll priority, clockwise from north (11:30): H1 MT ST D1 D2 D3 D4 H2.
    public static readonly PartyRole[] Priority =
    [
        PartyRole.RegenHealer, PartyRole.MainTank, PartyRole.OffTank, PartyRole.MeleeDpsA,
        PartyRole.MeleeDpsB, PartyRole.PhysRangedDps, PartyRole.CasterDps, PartyRole.ShieldHealer,
    ];

    public static int PriorityOf(PartyRole role) => Array.IndexOf(Priority, role);

    // 1..4 for each seat.
    public IReadOnlyDictionary<PartyRole, int> LoopNumbers { get; }
    public IReadOnlyDictionary<PartyRole, int> PantokratorNumbers { get; }
    // Two towers per round, four rounds.
    public IReadOnlyList<Vector2[]> Towers { get; }
    // Compass degrees of the first Flame Thrower pair (0..150, the pair is symmetric), and +1 when
    // they turn clockwise, -1 anticlockwise.
    public float FirstFlame { get; }
    public int FlameTurn { get; }

    public TopP1State(Rng rng, SimParty party)
    {
        LoopNumbers = DealNumbers(rng);
        PantokratorNumbers = DealNumbers(rng);
        FirstFlame = 30f * rng.Next(6);
        FlameTurn = rng.NextBool() ? 1 : -1;
        var towers = new List<Vector2[]>();
        Vector2[] previous = [];
        for (var round = 0; round < 4; round++)
        {
            var set = TowerSets[rng.Next(2)].Where(p => !previous.Contains(p)).ToList();
            var pair = rng.Shuffle(set).Take(2).ToArray();
            towers.Add(pair);
            previous = pair;
        }
        Towers = towers;
    }

    private static Dictionary<PartyRole, int> DealNumbers(Rng rng)
    {
        var roles = rng.Shuffle(PerRole.All).ToList();
        var numbers = new Dictionary<PartyRole, int>();
        for (var i = 0; i < roles.Count; i++) numbers[roles[i]] = i / 2 + 1;
        return numbers;
    }

    public IReadOnlyList<PartyRole> HoldersOf(IReadOnlyDictionary<PartyRole, int> numbers, int number)
        => numbers.Where(kv => kv.Value == number).Select(kv => kv.Key).OrderBy(PriorityOf).ToList();
}
