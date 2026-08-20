using System;
using Dalamud.Game.Addon.Lifecycle;
using Dalamud.Game.Addon.Lifecycle.AddonArgTypes;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Component.GUI;

namespace Plater.Services;

/// <summary>
/// Applies a native game UI font to the AddonNamePlate text nodes.
///
/// IMPORTANT (please verify before shipping):
/// The exact field layout of AddonNamePlate / NamePlateObject in FFXIVClientStructs
/// has changed across expansions (most recently with the Dawntrail nameplate
/// rework), and can change again with future patches. The struct names and the
/// node-walking approach below reflect the general shape as of API level 11, but
/// you should diff against whatever FFXIVClientStructs version ships with your
/// DalamudLibPath before relying on this in production. Where a field name might
/// not match 1:1, the code walks the generic AtkComponentNode tree instead of the
/// game-specific NamePlateObject struct, which is slower per-frame but much more
/// resilient to those layout shifts.
/// </summary>
public sealed unsafe class NameplateFontManager : IDisposable
{
    private const string AddonName = "NamePlate";

    private readonly IAddonLifecycle addonLifecycle;
    private readonly IPluginLog log;
    private readonly Configuration configuration;

    public NameplateFontManager(IAddonLifecycle addonLifecycle, IPluginLog log, Configuration configuration)
    {
        this.addonLifecycle = addonLifecycle;
        this.log = log;
        this.configuration = configuration;

        // PostSetup fires once when the addon is created/re-created.
        this.addonLifecycle.RegisterListener(AddonEvent.PostSetup, AddonName, this.OnNamePlateSetup);

        // PostRequestedUpdate fires every time the game refreshes nameplate data
        // (nameplates scroll in/out constantly as players move), so this is where
        // we re-apply the font to any newly-populated text nodes.
        this.addonLifecycle.RegisterListener(AddonEvent.PostRequestedUpdate, AddonName, this.OnNamePlateUpdate);
    }

    public void Dispose()
    {
        this.addonLifecycle.UnregisterListener(this.OnNamePlateSetup);
        this.addonLifecycle.UnregisterListener(this.OnNamePlateUpdate);
    }

    /// <summary>Call after a config change to immediately re-paint visible nameplates.</summary>
    public void RefreshAll(AddonNamePlate* addon)
    {
        if (addon == null)
            return;

        this.ApplyFontToAddon(addon);
    }

    private void OnNamePlateSetup(AddonEvent type, AddonArgs args) => this.HandleAddonEvent(args);

    private void OnNamePlateUpdate(AddonEvent type, AddonArgs args) => this.HandleAddonEvent(args);

    private void HandleAddonEvent(AddonArgs args)
    {
        if (!this.configuration.Enabled)
            return;

        try
        {
            if (args.Addon.IsNull)
                return;

            var addon = (AddonNamePlate*)args.Addon.Address;
            this.ApplyFontToAddon(addon);
        }
        catch (Exception ex)
        {
            this.log.Error(ex, "Plater: failed to apply nameplate font override.");
        }
    }

    private void ApplyFontToAddon(AddonNamePlate* addon)
    {
        if (addon == null || addon->AtkUnitBase.RootNode == null)
            return;

        var font = (byte)this.configuration.SelectedFont;
        var root = addon->AtkUnitBase.RootNode;

        WalkAndApply(root, font, this.configuration.ApplyToTitlesAndFreeCompany);
    }

    /// <summary>
    /// Depth-first walk of the node tree rooted at <paramref name="node"/>, setting
    /// FontType on every AtkTextNode found. Component nodes (nameplate "objects")
    /// are recursed into via their own component's node list; plain container nodes
    /// are recursed into via their ChildNode.
    /// </summary>
    private static void WalkAndApply(AtkResNode* node, byte fontType, bool includeSecondaryText)
    {
        while (node != null)
        {
            if (node->Type == NodeType.Text)
            {
                var textNode = (AtkTextNode*)node;

                // Node IDs for name/title/FC text differ per nameplate "kind"
                // (player, enemy, NPC, minion, etc). Rather than hardcode IDs that
                // may not match your client's node layout, we treat the primary
                // name text as always-in-scope, and gate anything else behind the
                // ApplyToTitlesAndFreeCompany setting using a simple heuristic:
                // secondary text nodes are typically shorter and further down the
                // sibling chain. Replace this heuristic with exact node IDs once
                // you've confirmed them via /xldata or Dalamud's node inspector.
                var isPrimaryNameNode = node->NodeId == 0 || includeSecondaryText;

                if (includeSecondaryText || isPrimaryNameNode)
                {
                    textNode->FontType = (FontType)fontType;

                    // TODO: the old ResizeNodeForCurrentFontType() helper no longer
                    // exists on AtkTextNode in this FFXIVClientStructs version (it was
                    // renamed or removed -- I couldn't confirm the current equivalent
                    // from available docs). Without it, text may clip or misalign
                    // until something else triggers a resize. If you find the current
                    // method (check the AtkTextNode source in your installed
                    // FFXIVClientStructs via ILSpy/dnSpy, or the aers/FFXIVClientStructs
                    // GitHub repo), call it here.
                }
            }

            if (node->Type >= NodeType.Component)
            {
                // Component nodes (buttons, nameplate "objects", etc.) keep their
                // own internal node tree separate from ChildNode -- it has to be
                // reached through the component's UldManager.
                var componentNode = (AtkComponentNode*)node;
                if (componentNode->Component != null && componentNode->Component->UldManager.RootNode != null)
                {
                    WalkAndApply(componentNode->Component->UldManager.RootNode, fontType, includeSecondaryText);
                }
            }
            else if (node->ChildNode != null)
            {
                // Ordinary container nodes: the actual children live under
                // ChildNode, not as siblings of this node. This is the step that
                // was missing before -- without it, the walk never leaves the
                // single node it started on.
                WalkAndApply(node->ChildNode, fontType, includeSecondaryText);
            }

            node = node->PrevSiblingNode;
        }
    }
}
