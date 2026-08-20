using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;
using FFXIVClientStructs.FFXIV.Component.GUI;

namespace Plater.Windows;

public class ConfigWindow : Window, IDisposable
{
    private readonly Configuration configuration;
    private readonly Action requestRefresh;

    private static readonly string[] FontNames =
    {
        "Axis (default)",
        "Miedinger Mid",
        "Miedinger",
        "Trump Gothic",
        "Jupiter",
        "Jupiter Large",
        "Jupiter Old Style",
    };

    public ConfigWindow(Configuration configuration, Action requestRefresh)
        : base("Plater - Settings###PlaterConfig")
    {
        this.configuration = configuration;
        this.requestRefresh = requestRefresh;

        this.Size = new Vector2(360, 220);
        this.SizeCondition = ImGuiCond.FirstUseEver;
    }

    public void Dispose() { }

    public override void Draw()
    {
        var enabled = this.configuration.Enabled;
        if (ImGui.Checkbox("Enable nameplate font override", ref enabled))
        {
            this.configuration.Enabled = enabled;
            this.configuration.Save();
            this.requestRefresh();
        }

        ImGui.Spacing();
        ImGui.TextDisabled("Nameplates render with the game's built-in fonts only.");
        ImGui.TextDisabled("Arial / custom TTFs aren't supported by native nameplate text nodes.");
        ImGui.Spacing();

        var currentIndex = (int)this.configuration.SelectedFont;
        ImGui.SetNextItemWidth(220);
        if (ImGui.Combo("Nameplate font", ref currentIndex, FontNames, FontNames.Length))
        {
            this.configuration.SelectedFont = (NamePlateFont)currentIndex;
            this.configuration.Save();
            this.requestRefresh();
        }

        ImGui.Spacing();

        var applyToTitles = this.configuration.ApplyToTitlesAndFreeCompany;
        if (ImGui.Checkbox("Also apply to titles / FC tags", ref applyToTitles))
        {
            this.configuration.ApplyToTitlesAndFreeCompany = applyToTitles;
            this.configuration.Save();
            this.requestRefresh();
        }

        ImGui.Spacing();
        ImGui.Separator();
        ImGui.TextWrapped(
            "Tip: Miedinger and Trump Gothic tend to read well at nameplate sizes; " +
            "Jupiter variants are more stylized and can be harder to read at a distance.");
    }
}
