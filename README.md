# Extra Landscaping Tools (NaturalResourcesBrush) — 1.17.1-f4 build

Cities: Skylines mod that adds landscaping tools to the base game: **Ditch** and **Sand**
tools, a natural-resource brush, a configurable **tree brush & tree pencil**, an extended
**terrain tool** (Shift / Level / Soften / Slope, brush or single-point mode, undo) and a
**water tool** — all with configurable brush size, strength and shape.

This is a community build updated to work with **Cities: Skylines 1.17.1-f4**.
It is based on the original [Extra Landscaping Tools](https://steamcommunity.com/sharedfiles/filedetails/?id=502750307)
mod by **BloodyPenguin** ([source](https://github.com/bloodypenguin/Skylines-ExtraLandscapingTools)),
GPL-3.0 licensed.

## Install (players)

1. Download `NaturalResourcesBrush-1.17.1-f4.zip` from the [Releases](../../releases) page.
2. Extract the `NaturalResourcesBrush` folder into your local mods folder:
   - `%LOCALAPPDATA%\Colossal Order\Cities_Skylines\Addons\Mods\`
   - or the game's `Files\Mods\` folder if your installation uses one.
3. Start the game and enable **Extra Landscaping Tools** in the Content Manager.

## Features

- **Landscaping tab**: Ditch and Sand buttons next to the vanilla Shift / Level / Soften / Slope tools,
  plus the 1.17 brush size/strength presets panel.
- **Terrain tool**: single-point or brush mode, free and unlimited terraforming (no cost, no dirt limit),
  own undo history, level height slider.
- **Tree brush & pencil**: configurable brush for trees and props with minimum placement distance.
- **Water tool**: place water sources and move the sea level.
- **Resource tool**: paint Ore / Oil / Fertility / Sand in game.
- Every feature can be toggled in **Options → Extra Landscaping Tools**.

## Build (from source)

Requirements: a recent .NET SDK and the managed DLLs of a Cities: Skylines 1.17.x installation
(`Assembly-CSharp.dll`, `ColossalManaged.dll`, `ICities.dll`, `UnityEngine.dll`).

```
git clone --recurse-submodules https://github.com/<your-user>/<your-repo>.git
cd <your-repo>/NaturalResourcesBrush
dotnet build -c Release
```

`GameDir` in `NaturalResourcesBrush.csproj` points to the game folder; change it if yours differs.
The build deploys `NaturalResourcesBrush.dll` and `Locale\` to `$(GameDir)\Files\Mods\NaturalResourcesBrush`.

`OptionsFramework` and `RedirectionFramework` are git submodules pinned to earalov's
`customization/Skylines-NaturalResourcesBrush` branches.

## Changes vs. the original 1.16.1-f2 build

- Rebuilt against 1.17.1-f4: `TerrainTool.ApplyBrush` ported from 1.17, new 1.17
  `LandscapingOptionPanel` presets shown, `TransportInfo` branch in the beautification panel,
  `BrushOptionPanel` 1.17 semantics, null-guards and a few bug fixes.
- See `ANALYSIS.md` for the architecture and the full 1.17 update notes.

## License

GPL-3.0 — see `LICENSE`. Original mod © BloodyPenguin; this build keeps the same license.
