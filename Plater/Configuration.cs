using Dalamud.Configuration;
using Dalamud.Plugin;

namespace Plater;

/// <summary>
/// Which of the game's built-in AtkFontType values to render nameplate text with.
/// Arial (or any arbitrary TTF) isn't an option here on purpose for this iteration:
/// native nameplate text nodes (AtkTextNode) only draw glyphs from the font tables
/// baked into the game client, so we're limited to picking among those rather than
/// loading an external font family.
/// </summary>
public enum NamePlateFont : byte
{
    Axis = 0,           // Default nameplate / most UI text font.
    MiedingerMid = 1,
    Miedinger = 2,
    TrumpGothic = 3,
    Jupiter = 4,
    JupiterLarge = 5,
    JupiterOldStyle = 6,
}

[Serializable]
public class Configuration : IPluginConfiguration
{
    public int Version { get; set; } = 1;

    /// <summary>Master on/off switch for Plater's font override.</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>Native font applied to nameplate name text.</summary>
    public NamePlateFont SelectedFont { get; set; } = NamePlateFont.Miedinger;

    /// <summary>Also apply the font override to FC tags / titles, not just names.</summary>
    public bool ApplyToTitlesAndFreeCompany { get; set; } = true;

    [NonSerialized]
    private IDalamudPluginInterface? pluginInterface;

    public void Initialize(IDalamudPluginInterface pi)
    {
        this.pluginInterface = pi;
    }

    public void Save()
    {
        this.pluginInterface?.SavePluginConfig(this);
    }
}
