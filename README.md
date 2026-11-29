# Night Runners 雨天模组 · Rainy Weather Mod

**v1.0.0** · BepInEx 6 (IL2CPP) · [中文说明](README.zh-CN.md)

A runtime rainy-weather mod for **Night Runners**. No game files are modified — all effects are generated at runtime through a BepInEx plugin.

## Features

- **Rain** — world-space rain streaks (fixed size, up to 4000 drops), wind, fog
- **Ground splashes** — shatter ripples + droplets in front of the camera, stronger on foot
- **Wet surfaces & reflections** — smoothness boost on nearby road materials + live cubemap reflection
- **Overcast cloud layer** — 12 km high cloud plane, density and colour follow rain intensity, drifts with wind
- **Rain dimming** — ambient/sun light darkens as the rain gets heavier
- **Rain audio & thunder** — uses the game's own rain loops; muffled indoors; random thunder calls
- **Wheel spray** — grounded mist strips + shattered droplets behind the rear wheels at speed
- **Car body rain** — third-person wet paint highlight plus shatter droplets on roof / hood / trunk; more at speed ("rain impact")
- **Wet-road grip** — front/rear tyre grip is lowered while it rains (Harmony hook on the game's per-step tyre friction update), with an on/off switch
- **PHOTOMODE support** — rain, splashes and clouds keep working in photo mode
- **Keyboard-only UI** — no mouse needed

## Requirements

| Item | Version |
|---|---|
| Night Runners | tested on **3.2.8** (Private Alpha) — other builds may work |
| BepInEx | **6.x IL2CPP (x64)** |

## Installation

1. Install **BepInEx 6 (IL2CPP)** into your Night Runners folder.
2. Copy `ChenQianyu.NRWeather.dll` into `BepInEx/plugins/`.
3. Launch the game. The config file is created at `BepInEx/config/ronin.nrrain.cfg`.

> If you used an older build, delete `Nathan.NRRain.dll` / `Nathan.NRWeather.dll` first — only keep `ChenQianyu.NRWeather.dll`.

## Hotkeys

| Key | Action |
|---|---|
| `F8` | Toggle the rainy scene |
| `F9` | Toggle thunder |
| `F10` | Cycle rain intensity: 0.30 → 0.55 → 0.80 → 1.00 |
| `F6` | Tuning panel |
| `` ` `` | Debug HUD |

## F6 panel (8 rows)

| Row | Item | Control |
|---|---|---|
| 1 | Rain scene | on / off |
| 2 | Rain intensity (light / medium / heavy / storm) | ← → |
| 3 | Rain streak thickness | ← → |
| 4 | Road wetness | ← → |
| 5 | Rain volume | ← → |
| 6 | Thunder | on / off |
| 7 | Rain streak brightness | ← → |
| 8 | Wet-road grip | on / off |

`↑/↓` selects a row, `←/→` adjusts, **numpad Enter** toggles booleans, `F6` closes.

**Automatic linkage** (no manual switches): overcast sky, wet surfaces, ground splashes and reflections stay on while raining; fog = 0.02 / 0.03 / 0.04 / 0.05 by level; wind = intensity for light/medium rain and 0.70 for heavy/storm; ground mist only in heavy rain and storms.

## Configuration (`BepInEx/config/ronin.nrrain.cfg`)

| Key | Default | Notes |
|---|---|---|
| `Enabled` | true | Rain on at startup |
| `Intensity` | 0.55 | Rain level (0.3 / 0.55 / 0.8 / 1.0 presets) |
| `DropSize` | 1.0 | Streak thickness 0.2–3.0 |
| `DropOpacity` | 0.2 | Streak opacity 0.02–0.6 |
| `Wetness` | 0.75 | Road wetness 0–1 |
| `LightDarkening` | 0.65 | How strongly rain dims the light 0–1 |
| `CarWetStrength` | 0.8 | Car body rain effect 0–1 (0 = off) |
| `WetGrip` | 0.01 | Rear-wheel grip preset (rain) |
| `WetGripFront` | 0.14 | Front-wheel grip preset (rain) |
| `WetGripOn` | true | Wet-road grip on/off |
| `Volume` | 0.55 | Rain audio volume 0–1 |
| `Thunder` | true | Thunder on/off |
| `ThunderIntervalSeconds` | 42 | Average seconds between thunder |
| `UseMeshRain` | true | Mesh rain (keep true) |
| `ToggleKey` / `PanelKey` / `ThunderKey` / `IntensityKey` / `ScanKey` | F8 / F6 / F9 / F10 / BackQuote | Hotkeys |

## Notes

- Wet grip works on the physics tyres of all cars (player and AI); the presets are tuned for the player car.
- Grip restores automatically when the rain stops, in the garage, or under the gas-station canopy.
- Wet reflections are an approximate cubemap taken every 3.5 s, not screen-space reflections.
- First-person windshield droplets are disabled.

## Credits & License

- Author: **ChenQianyu**
- Built with [BepInEx](https://github.com/BepInEx/BepInEx) 6 and HarmonyX.
- Night Runners and its assets belong to their respective owners. This repository contains **no game files**.
- Code licensed under the **MIT License** — see [LICENSE](LICENSE).

## Building from source (optional)

The `src/` folder contains the plugin source. Building requires the game's BepInEx interop assemblies (`BepInEx/interop/*.dll`) and a C# compiler (Roslyn `csc`), which are **not** included here.

```text
src/                 plugin source (C#)
dist/                release package (DLL + manual)
docs/                install / publishing notes
```
