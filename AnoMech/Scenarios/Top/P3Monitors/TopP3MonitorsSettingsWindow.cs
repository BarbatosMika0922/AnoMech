using System;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Top.P3Monitors;

public sealed class TopP3MonitorsSettingsWindow
{
    public TopP3MonitorsStateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (ImGui.Button("自動"))
        {
            Overrides.BossRight = null;
            Overrides.Monitor.Clear();
        }
        if (SettingsGrid.Begin("##topp3monitors"))
        {
            SettingsGrid.Row("歐米茄小電視方向");
            DrawChoices("boss", ["右（東）", "左（西）"], [true, false], Overrides.BossRight, v => Overrides.BossRight = v);
            SettingsGrid.PlayerRow("小電視");
            DrawChoices("mine", ["有小電視", "無"], [true, false], Overrides.Monitor.Mine, v => Overrides.Monitor.Mine = v);
            SettingsGrid.End();
        }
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
