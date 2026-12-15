using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Top.P3HelloWorld;

public sealed class TopP3HelloWorldSettingsWindow
{
    private static readonly string[] Labels = ["先分攤（紅毒）", "先大圈（藍毒）", "先遠距連線", "先近距連線"];

    public TopP3HelloWorldStateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (ImGui.Button("自動")) Overrides.PlayerPair = null;
        if (SettingsGrid.Begin("##topp3helloworld"))
        {
            SettingsGrid.PlayerRow("第一個機制");
            if (ImGui.RadioButton("自動##hwpair", Overrides.PlayerPair == null)) Overrides.PlayerPair = null;
            for (var i = 0; i < Labels.Length; i++)
            {
                ImGui.SameLine();
                if (ImGui.RadioButton($"{Labels[i]}##hwpair{i}", Overrides.PlayerPair == i)) Overrides.PlayerPair = i;
            }
            SettingsGrid.End();
        }
    }
}
