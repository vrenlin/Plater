# Plater

A Dalamud plugin for customizing FFXIV's built-in nameplates.

## This draft

First working iteration: overriding the nameplate text font.

Native nameplate text is drawn by `AtkTextNode`s, which can only render glyphs
from the font tables baked into the game client — there's no way to point them
at an arbitrary TTF like Arial without replacing the game's font atlas
entirely. So instead of Arial, this draft lets you pick among the game's own
native UI fonts and applies that choice to the nameplate name (and optionally
title / FC tag) text:

- Axis (default)
- Miedinger Mid
- Miedinger
- Trump Gothic
- Jupiter
- Jupiter Large
- Jupiter Old Style

### How it works

- `Services/NameplateFontManager.cs` hooks the `NamePlate` addon via
  `IAddonLifecycle` (`PostSetup` + `PostRequestedUpdate`) and walks its node
  tree, setting `FontType` on every `AtkTextNode` it finds, then calling
  `ResizeNodeForCurrentFontType()` so text re-wraps cleanly under the new
  glyph metrics.
- `Windows/ConfigWindow.cs` is the ImGui settings panel (`/plater`) for
  picking a font and toggling the override on/off.
- `Configuration.cs` persists the selection between sessions.

### Known caveats / TODOs for the next iteration

- The node-walking in `NameplateFontManager` is written generically (walk all
  `AtkTextNode`s under the addon) rather than against hardcoded node IDs,
  since exact `AddonNamePlate` layout has shifted across expansions (notably
  the Dawntrail nameplate rework) and will likely shift again. **Before
  merging, diff the struct layout against the `FFXIVClientStructs` version
  pinned by your `DalamudLibPath` / API level**, and replace the
  primary-vs-secondary text heuristic with real node IDs once confirmed
  (e.g. via Dalamud's node inspector or `/xldata`).
- No per-nameplate-kind logic yet (player vs. enemy vs. NPC vs. minion) —
  right now the same font choice applies everywhere the plugin can reach.
- Arial/custom-font support would require shipping a custom font atlas and
  drawing nameplates via an ImGui overlay instead of the native nodes — a
  much bigger lift, intentionally out of scope for this iteration per your
  note.

### Building

Requires a local Dalamud dev environment (`DALAMUD_HOME` env var pointing at
`%AppData%\XIVLauncher\addon\Hooks\dev\`, or the default path is assumed if
unset). Standard Dalamud plugin build:

```
dotnet build Plater/Plater.csproj -c Release
```
