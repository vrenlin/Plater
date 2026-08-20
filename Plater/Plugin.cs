using Dalamud.Game.Addon.Lifecycle;
using Dalamud.Game.Command;
using Dalamud.Interface.Windowing;
using Dalamud.IoC;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.UI;
using Plater.Services;
using Plater.Windows;

namespace Plater;

public sealed unsafe class Plugin : IDalamudPlugin
{
    private const string CommandName = "/plater";

    [PluginService] internal static IDalamudPluginInterface PluginInterface { get; private set; } = null!;
    [PluginService] internal static ICommandManager CommandManager { get; private set; } = null!;
    [PluginService] internal static IAddonLifecycle AddonLifecycle { get; private set; } = null!;
    [PluginService] internal static IGameGui GameGui { get; private set; } = null!;
    [PluginService] internal static IPluginLog Log { get; private set; } = null!;

    public Configuration Configuration { get; }

    private readonly WindowSystem windowSystem = new("Plater");
    private readonly ConfigWindow configWindow;
    private readonly NameplateFontManager nameplateFontManager;

    public Plugin()
    {
        this.Configuration = PluginInterface.GetPluginConfig() as Configuration ?? new Configuration();
        this.Configuration.Initialize(PluginInterface);

        this.nameplateFontManager = new NameplateFontManager(AddonLifecycle, Log, this.Configuration);

        this.configWindow = new ConfigWindow(this.Configuration, this.RefreshNameplatesNow);
        this.windowSystem.AddWindow(this.configWindow);

        PluginInterface.UiBuilder.Draw += this.windowSystem.Draw;
        PluginInterface.UiBuilder.OpenConfigUi += () => this.configWindow.IsOpen = true;
        PluginInterface.UiBuilder.OpenMainUi += () => this.configWindow.IsOpen = true;

        CommandManager.AddHandler(CommandName, new CommandInfo(this.OnCommand)
        {
            HelpMessage = "Opens the Plater nameplate settings window.",
        });
    }

    public void Dispose()
    {
        CommandManager.RemoveHandler(CommandName);

        PluginInterface.UiBuilder.Draw -= this.windowSystem.Draw;
        this.windowSystem.RemoveAllWindows();
        this.configWindow.Dispose();

        this.nameplateFontManager.Dispose();
    }

    private void OnCommand(string command, string args)
    {
        this.configWindow.IsOpen = true;
    }

    /// <summary>
    /// Forces an immediate re-application of the selected font to whatever
    /// nameplates are currently on screen, so settings changes are visible
    /// right away instead of waiting for the next natural addon update.
    /// </summary>
    private void RefreshNameplatesNow()
    {
        var addonPtr = GameGui.GetAddonByName("NamePlate");
        if (addonPtr.IsNull)
            return;

        var addon = (AddonNamePlate*)addonPtr.Address;
        this.nameplateFontManager.RefreshAll(addon);
    }
}
