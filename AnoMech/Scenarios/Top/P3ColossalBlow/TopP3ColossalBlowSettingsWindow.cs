using System;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Top.P3ColossalBlow;

public sealed class TopP3ColossalBlowSettingsWindow
{
    public TopP3ColossalBlowStateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (ImGui.Button("自動")) ResetAll();
        if (SettingsGrid.Begin("##topp3colossal"))
        {
            SettingsGrid.Row("第一批手臂");
            DrawChoices("arms", ["北／西南／東南", "南／西北／東北"], [true, false], Overrides.NorthFirst, v => Overrides.NorthFirst = v);
            SettingsGrid.PlayerRow("狙擊砲");
            DrawChoices("sniper", ["分散", "分攤", "無"], [SniperFodder.Spread, SniperFodder.Stack, SniperFodder.None], Overrides.Fodder.Mine, v => Overrides.Fodder.Mine = v);
            SettingsGrid.End();
        }
    }

    private void ResetAll()
    {
        Overrides.NorthFirst = null;
        Overrides.Fodder.Clear();
    }

    private static void DrawChoices<T>(string id, string[] labels, T[] values, T? current, Action<T?> set) where T : struct
    {
        if (ImGui.RadioButton($"自動##{id}", current == null)) set(null);
        for (var i = 0; i < labels.Length; i++)
        {
            ImGui.SameLine();
            if (ImGui.RadioButton($"{labels[i]}##{id}{i}", current is { } c && c.Equals(values[i]))) set(values[i]);
        }
    }
}
