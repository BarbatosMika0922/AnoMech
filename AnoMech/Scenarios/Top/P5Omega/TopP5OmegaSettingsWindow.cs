using System;
using AnoMech.Core.Game.Party;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Top.P5Omega;

public sealed class TopP5OmegaSettingsWindow
{
    public TopP5OmegaStateOverrides Overrides { get; } = new();

    // Which seat the per-player rows are showing. UI state only; never broadcast.
    private PartyRole editingSeat = PartyRole.MainTank;

    // Solo, the player's own picks sit in this panel; a host assigns seats from the Multiplayer
    // window.
    public void Draw()
    {
        var solo = !PerRole.SeatsActive;
        if (ImGui.Button("自動"))
        {
            ResetFight();
            if (solo) ResetMine();
        }
        if (SettingsGrid.Begin("##p5omega"))
        {
            DrawAttack("歐米茄 F 第一次攻擊",  "1f", OmegaAttack.Legs,   "腿刃",   OmegaAttack.Staff,  "法杖",
                       () => Overrides.FirstFAttack,  v => Overrides.FirstFAttack  = v);
            DrawAttack("歐米茄 M 第一次攻擊",  "1m", OmegaAttack.Sword,  "劍",  OmegaAttack.Shield, "盾",
                       () => Overrides.FirstMAttack,  v => Overrides.FirstMAttack  = v);
            DrawAttack("歐米茄 F 第二次攻擊", "2f", OmegaAttack.Legs,   "腿刃",   OmegaAttack.Staff,  "法杖",
                       () => Overrides.SecondFAttack, v => Overrides.SecondFAttack = v);
            DrawAttack("歐米茄 M 第二次攻擊", "2m", OmegaAttack.Sword,  "劍",  OmegaAttack.Shield, "盾",
                       () => Overrides.SecondMAttack, v => Overrides.SecondMAttack = v);
            DrawWaveCannon();
            DrawMonitorSide();
            DrawBeetleSpawn();
            if (solo)
            {
                DrawExtraDynamis();
                DrawHelloWorldOrder();
                DrawHelloWorldType();
            }
            SettingsGrid.End();
        }
        if (solo) DrawForceButtons();
    }

    public void DrawPerPlayer()
    {
        if (ImGui.Button("自動")) ResetPerPlayer();
        if (SettingsGrid.Begin("##p5omegaplayers"))
        {
            editingSeat = SettingsGrid.SeatRow("##omegaseat", editingSeat);
            DrawExtraDynamis();
            DrawHelloWorldOrder();
            DrawHelloWorldType();
            SettingsGrid.ForcedRecapRow("已指定遠近傳遞", Overrides.HelloWorldOrder);
            SettingsGrid.ForcedRecapRow("已指定額外潛能量", Overrides.ExtraDynamis);
            SettingsGrid.End();
        }
        SettingsGrid.ConflictRows(Overrides.Validate());
        DrawForceButtons();
    }

    private void ResetFight()
    {
        Overrides.FirstFAttack = null;
        Overrides.FirstMAttack = null;
        Overrides.SecondFAttack = null;
        Overrides.SecondMAttack = null;
        Overrides.FirstWaveCannonFront = null;
        Overrides.MonitorSide = null;
        Overrides.BettleSpawnDirection = null;
    }

    private void ResetPerPlayer()
    {
        Overrides.ExtraDynamis.Clear();
        Overrides.HelloWorldOrder.Clear();
        Overrides.HelloWorldType.Clear();
    }

    // Solo's own picks only: a host's seat assignments are kept apart.
    private void ResetMine()
    {
        Overrides.ExtraDynamis.Mine = null;
        Overrides.HelloWorldOrder.Mine = null;
        Overrides.HelloWorldType.Mine = null;
    }

    private static void DrawAttack(string label, string suffix,
                                   OmegaAttack optionA, string nameA,
                                   OmegaAttack optionB, string nameB,
                                   Func<OmegaAttack?> get, Action<OmegaAttack?> set)
    {
        var v = get();
        SettingsGrid.Row(label);
        if (ImGui.RadioButton($"自動##{suffix}",    v == null))     set(null);
        ImGui.SameLine();
        if (ImGui.RadioButton($"{nameA}##{suffix}", v == optionA))  set(optionA);
        ImGui.SameLine();
        if (ImGui.RadioButton($"{nameB}##{suffix}", v == optionB))  set(optionB);
    }

    private void DrawWaveCannon()
    {
        var v = Overrides.FirstWaveCannonFront;
        SettingsGrid.Row("擴散波動砲");
        if (ImGui.RadioButton("自動##wc",       v == null))  Overrides.FirstWaveCannonFront = null;
        ImGui.SameLine();
        if (ImGui.RadioButton("橫向##wc", v == false)) Overrides.FirstWaveCannonFront = false;
        ImGui.SameLine();
        if (ImGui.RadioButton("縱向##wc",   v == true))  Overrides.FirstWaveCannonFront = true;
    }

    private void DrawMonitorSide()
    {
        var v = Overrides.MonitorSide;
        SettingsGrid.Row("小電視方向");
        if (ImGui.RadioButton("自動##mon",  v == null))               Overrides.MonitorSide = null;
        ImGui.SameLine();
        if (ImGui.RadioButton("左##mon",  v == MonitorSide.Left))   Overrides.MonitorSide = MonitorSide.Left;
        ImGui.SameLine();
        if (ImGui.RadioButton("右##mon", v == MonitorSide.Right))  Overrides.MonitorSide = MonitorSide.Right;
    }

    private void DrawBeetleSpawn()
    {
        SettingsGrid.Row("甲蟲歐米茄出現方位");
        if (ImGui.RadioButton("自動##beetle", Overrides.BettleSpawnDirection == null)) Overrides.BettleSpawnDirection = null;
        foreach (var d in Direction.Cardinal)
        {
            ImGui.SameLine();
            if (ImGui.RadioButton($"{TopZone.DirectionLabels[d.Index()]}##beetle", Overrides.BettleSpawnDirection == d)) Overrides.BettleSpawnDirection = d;
        }
    }

    private void DrawExtraDynamis()
    {
        var v = Overrides.ExtraDynamis.Effective(editingSeat);
        SettingsGrid.PlayerRow("額外潛能量層數");
        if (ImGui.RadioButton("自動##dyn", v == null))  Overrides.ExtraDynamis.Set(editingSeat, null);
        ImGui.SameLine();
        if (ImGui.RadioButton("否##dyn",   v == false)) Overrides.ExtraDynamis.Set(editingSeat, false);
        ImGui.SameLine();
        if (ImGui.RadioButton("是##dyn",  v == true))  Overrides.ExtraDynamis.Set(editingSeat, true);
    }

    private void DrawHelloWorldOrder()
    {
        var v = Overrides.HelloWorldOrder.Effective(editingSeat);
        SettingsGrid.PlayerRow("你好世界順序");
        if (ImGui.RadioButton("自動##hwo",   v == null))                          SetOrder(null);
        ImGui.SameLine();
        if (ImGui.RadioButton("任意##hwo",    v == HelloWorldOrderOption.Any))     SetOrder(HelloWorldOrderOption.Any);
        ImGui.SameLine();
        if (ImGui.RadioButton("第一輪##hwo",  v == HelloWorldOrderOption.First))   SetOrder(HelloWorldOrderOption.First);
        ImGui.SameLine();
        if (ImGui.RadioButton("第二輪##hwo", v == HelloWorldOrderOption.Second))  SetOrder(HelloWorldOrderOption.Second);
        ImGui.SameLine();
        if (ImGui.RadioButton("無##hwo",   v == HelloWorldOrderOption.None))    SetOrder(HelloWorldOrderOption.None);
    }

    private void DrawHelloWorldType()
    {
        var v = Overrides.HelloWorldType.Effective(editingSeat);
        SettingsGrid.PlayerRow("你好世界類型");
        if (ImGui.RadioButton("自動##hwt", v == null))                        Overrides.HelloWorldType.Set(editingSeat, null);
        ImGui.SameLine();
        if (ImGui.RadioButton("近傳##hwt", v == HelloWorldTypeOption.Near))   Overrides.HelloWorldType.Set(editingSeat, HelloWorldTypeOption.Near);
        ImGui.SameLine();
        if (ImGui.RadioButton("遠傳##hwt",  v == HelloWorldTypeOption.Far))    Overrides.HelloWorldType.Set(editingSeat, HelloWorldTypeOption.Far);
    }

    private void SetOrder(HelloWorldOrderOption? option) => Overrides.HelloWorldOrder.Set(editingSeat, option);

    private void DrawForceButtons()
    {
        var who = PerRole.SeatsActive ? $" ({SettingsGrid.RoleLabel(editingSeat)})" : "";
        if (ImGui.Button($"指定接小電視{who}"))
        {
            Overrides.ExtraDynamis.Set(editingSeat, true);
            SetOrder(HelloWorldOrderOption.Second);
        }
        ImGui.SameLine();
        if (ImGui.Button($"指定接線{who}"))
        {
            Overrides.ExtraDynamis.Set(editingSeat, true);
            SetOrder(HelloWorldOrderOption.First);
        }
    }
}
