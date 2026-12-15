using System;
using AnoMech.Core.Game.Party;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Top.P2PartySynergy;

public sealed class TopP2PartySynergySettingsWindow
{
    public TopP2PartySynergyStateOverrides Overrides { get; } = new();

    // Which seat the per-player rows are showing. UI state only; never broadcast.
    private PartyRole editingSeat = PartyRole.MainTank;

    public void Draw()
    {
        var solo = !PerRole.SeatsActive;
        if (ImGui.Button("自動"))
        {
            ResetAll();
            if (solo) ResetMine();
        }
        if (SettingsGrid.Begin("##partysynergy"))
        {
#if DEBUG
            DrawNewNorthA();
            DrawNewNorthB();
#endif
            DrawGlitch();
            DrawAttackM();
            DrawAttackF();
            if (solo) DrawPlayerRows();
            SettingsGrid.End();
        }
    }

    public void DrawPerPlayer()
    {
        if (ImGui.Button("自動")) ResetPerPlayer();
        if (SettingsGrid.Begin("##partysynergyplayers"))
        {
            editingSeat = SettingsGrid.SeatRow("##partysynergyseat", editingSeat);
            DrawPlayerRows();
            SettingsGrid.ForcedRecapRow("已指定圖形", Overrides.Symbol);
            SettingsGrid.ForcedRecapRow("已指定分攤", Overrides.Stack);
            SettingsGrid.End();
        }
        SettingsGrid.ConflictRows(Overrides.Validate());
    }

    private void DrawPlayerRows()
    {
        DrawSymbol();
        DrawStack();
    }

    private void ResetAll()
    {
#if DEBUG
        Overrides.NewNorthA = null;
        Overrides.NewNorthB = null;
#endif
        Overrides.Glitch    = null;
        Overrides.AttackM   = null;
        Overrides.AttackF   = null;
    }

    private void ResetPerPlayer()
    {
        Overrides.Symbol.Clear();
        Overrides.Stack.Clear();
    }

    // Solo's own picks only: a host's seat assignments are kept apart.
    private void ResetMine()
    {
        Overrides.Symbol.Mine = null;
        Overrides.Stack.Mine = null;
    }

    private void DrawSymbol()
    {
        var s = Overrides.Symbol.Effective(editingSeat);
        SettingsGrid.PlayerRow("圖形");
        if (ImGui.RadioButton("自動##symbol", s == null)) Overrides.Symbol.Set(editingSeat, null);
        foreach (var symbol in Enum.GetValues<PlaystationSymbol>())
        {
            ImGui.SameLine();
            if (ImGui.RadioButton($"{symbol}##symbol", s == symbol)) Overrides.Symbol.Set(editingSeat, symbol);
        }
    }

    private void DrawStack()
    {
        var s = Overrides.Stack.Effective(editingSeat);
        SettingsGrid.PlayerRow("分攤");
        if (ImGui.RadioButton("自動##stack", s == null))  Overrides.Stack.Set(editingSeat, null);
        ImGui.SameLine();
        if (ImGui.RadioButton("是##stack",  s == true))  Overrides.Stack.Set(editingSeat, true);
        ImGui.SameLine();
        if (ImGui.RadioButton("否##stack",   s == false)) Overrides.Stack.Set(editingSeat, false);
    }

#if DEBUG
    private void DrawNewNorthA()
    {
        SettingsGrid.Row("相對北 A");
        if (ImGui.RadioButton("自動##northA", Overrides.NewNorthA == null)) Overrides.NewNorthA = null;
        foreach (var d in Direction.All)
        {
            ImGui.SameLine();
            if (ImGui.RadioButton($"{TopZone.DirectionLabels[d.Index()]}##northA", Overrides.NewNorthA == d)) Overrides.NewNorthA = d;
        }
    }

    private void DrawNewNorthB()
    {
        SettingsGrid.Row("相對北 B");
        if (ImGui.RadioButton("自動##northB", Overrides.NewNorthB == null)) Overrides.NewNorthB = null;
        foreach (var d in Direction.All)
        {
            ImGui.SameLine();
            if (ImGui.RadioButton($"{TopZone.DirectionLabels[d.Index()]}##northB", Overrides.NewNorthB == d)) Overrides.NewNorthB = d;
        }
    }
#endif

    private void DrawGlitch()
    {
        var v = Overrides.Glitch;
        SettingsGrid.Row("故障類型");
        if (ImGui.RadioButton("自動##glitch", v == null))           Overrides.Glitch = null;
        ImGui.SameLine();
        if (ImGui.RadioButton("中距故障##glitch",  v == GlitchType.Mid)) Overrides.Glitch = GlitchType.Mid;
        ImGui.SameLine();
        if (ImGui.RadioButton("遠距故障##glitch",  v == GlitchType.Far)) Overrides.Glitch = GlitchType.Far;
    }

    private void DrawAttackM()
    {
        var v = Overrides.AttackM;
        SettingsGrid.Row("歐米茄 M 型態");
        if (ImGui.RadioButton("自動##atkM",   v == null))               Overrides.AttackM = null;
        ImGui.SameLine();
        if (ImGui.RadioButton("劍##atkM",  v == OmegaAttack.Sword))  Overrides.AttackM = OmegaAttack.Sword;
        ImGui.SameLine();
        if (ImGui.RadioButton("盾##atkM", v == OmegaAttack.Shield)) Overrides.AttackM = OmegaAttack.Shield;
    }

    private void DrawAttackF()
    {
        var v = Overrides.AttackF;
        SettingsGrid.Row("歐米茄 F 型態");
        if (ImGui.RadioButton("自動##atkF",  v == null))              Overrides.AttackF = null;
        ImGui.SameLine();
        if (ImGui.RadioButton("法杖##atkF", v == OmegaAttack.Staff)) Overrides.AttackF = OmegaAttack.Staff;
        ImGui.SameLine();
        if (ImGui.RadioButton("腿刃##atkF",  v == OmegaAttack.Legs))  Overrides.AttackF = OmegaAttack.Legs;
    }
}
