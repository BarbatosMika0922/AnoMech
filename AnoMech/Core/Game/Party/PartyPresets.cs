using System.Collections.Generic;
using AnoMech.Core.UserActions;

namespace AnoMech.Core.Game.Party;

// Hardcoded preset for the standard 8-job party of male Lalafell stand-ins
// dressed in their respective level-90 Endwalker artifact (AF5) gear.
//
// Standard is laid out in PartyRole order — index N == (PartyRole)N.
public static class PartyPresets
{
    // Tanks default to skipping Warrior (PLD player swaps to skipping Paladin).
    // Melee defaults to skipping Monk (MNK player skips Dragoon instead).
    // Casters and unknown jobs fall through to skipping Black Mage.
    public static PartyRole SkipRoleForJob(uint job) => (JobId)job switch
    {
        JobId.Paladin => PartyRole.OffTank,
        JobId.Warrior or JobId.DarkKnight or JobId.Gunbreaker => PartyRole.MainTank,
        JobId.WhiteMage or JobId.Astrologian => PartyRole.RegenHealer,
        JobId.Scholar or JobId.Sage => PartyRole.ShieldHealer,
        JobId.Monk => PartyRole.MeleeDpsA,
        JobId.Dragoon or JobId.Ninja or JobId.Samurai or JobId.Reaper or JobId.Viper => PartyRole.MeleeDpsB,
        JobId.Bard or JobId.Machinist or JobId.Dancer => PartyRole.PhysRangedDps,
        _ => PartyRole.CasterDps,
    };

    public static readonly PartyMemberPreset[] Standard =
    [
        new("Warrior", ClassJob: (byte)JobId.Warrior,
            Head: 33957, Body: 33958, Hands: 33959, Legs: 33960, Feet: 33961), // Fighter's
        new("Paladin", ClassJob: (byte)JobId.Paladin,
            Head: 33947, Body: 33948, Hands: 33949, Legs: 33950, Feet: 33951), // Gallant
        new("White Mage", ClassJob: (byte)JobId.WhiteMage,
            Head: 33972, Body: 33973, Hands: 33974, Legs: 33975, Feet: 33976), // Healer's
        new("Scholar", ClassJob: (byte)JobId.Scholar,
            Head: 33987, Body: 33988, Hands: 33989, Legs: 33990, Feet: 33991), // Scholar's
        new("Dragoon", ClassJob: (byte)JobId.Dragoon,
            Head: 33962, Body: 33963, Hands: 33964, Legs: 33965, Feet: 33966), // Drachen
        new("Monk", ClassJob: (byte)JobId.Monk,
            Head: 33952, Body: 33953, Hands: 33954, Legs: 33955, Feet: 33956), // Temple
        new("Bard", ClassJob: (byte)JobId.Bard,
            Head: 33967, Body: 33968, Hands: 33969, Legs: 33970, Feet: 33971), // Choral
        new("Black Mage", ClassJob: (byte)JobId.BlackMage,
            Head: 33977, Body: 33978, Hands: 33979, Legs: 33980, Feet: 33981), // Wizard's
    ];
}

// A seat a real player holds over the network; both override the role preset's, and ClassJob 0
// leaves the preset's job.
public sealed record NetworkSeat(string Name, byte ClassJob)
{
    public PartyMemberPreset Dress(PartyMemberPreset preset) => preset with
    {
        Name = Name.Length > 0 ? Name : preset.Name,
        ClassJob = ClassJob != 0 ? ClassJob : preset.ClassJob,
    };
}

public sealed record PartyMemberPreset(
    string Name,
    byte ClassJob,
    uint Head,
    uint Body,
    uint Hands,
    uint Legs,
    uint Feet);
