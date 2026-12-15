using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Top.P4BlueScreen;

public sealed class TopP4BlueScreenSettingsWindow
{
    public TopP4BlueScreenStateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (ImGui.Button("自動")) Overrides.StackTarget.Clear();
        if (SettingsGrid.Begin("##topp4bluescreen"))
        {
            SettingsGrid.PlayerRow("分攤標記");
            var mine = Overrides.StackTarget.Mine;
            if (ImGui.RadioButton("自動##p4stack", mine == null)) Overrides.StackTarget.Mine = null;
            ImGui.SameLine();
            if (ImGui.RadioButton("每輪##p4stack", mine == true)) Overrides.StackTarget.Mine = true;
            ImGui.SameLine();
            if (ImGui.RadioButton("從不##p4stack", mine == false)) Overrides.StackTarget.Mine = false;
            SettingsGrid.End();
        }
    }
}
