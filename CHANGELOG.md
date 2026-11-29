# Changelog

## [1.0.0] — 2026-11-29

Official release of the **Rainy Weather Mod** (renamed from 雨景模组; version reset to 1.0.0).
Compared with the last development build (v2.51, before the wet-grip work):

### Added
- **Wet-road grip**: a Harmony postfix on the game's per-step tyre friction update scales the front/rear friction curves (stiffness, peak and asymptote) before physics, and lowers the car's tyre grip calibration accordingly.
  - Applies to all cars (player + AI); preset tuned for the player car.
  - Presets: front `WetGripFront = 0.14`, rear `WetGrip = 0.01`.
  - F6 panel switch `WetGripOn`; restores the stock grip when off, when the rain stops, in the garage and under the canopy.
- **F6 panel**: new row "Wet-road grip" (on/off).
- New config keys: `WetGrip`, `WetGripFront`, `WetGripOn`.

### Restored
- **Car body rain effect**: wet paint highlight plus shatter droplets on roof / hood / trunk, third-person only, scaled by rain and speed. (`CarWetStrength`, default 0.8.)

### Changed
- **Renamed**: 雨景模组 → 雨天模组; author Nathan → **ChenQianyu**; DLL `Nathan.NRRain.dll` → `ChenQianyu.NRWeather.dll`.
- **F6 panel slimmed** from 14 to 8 rows: rain scene / rain intensity (4 presets) / streak thickness / road wetness / rain volume / thunder / streak brightness / wet grip.
- **Rain intensity** is now 4 presets: 0.30 light / 0.55 medium / 0.80 heavy / 1.00 storm (F10 or panel row 2).
- **Automatic linkage** while raining:
  - Overcast sky, wet surfaces, ground splashes and reflections are always on.
  - Fog 0.02 / 0.03 / 0.04 / 0.05 by level.
  - Wind = intensity for light/medium, 0.70 for heavy/storm.
  - Ground mist only in heavy rain and storms.

### Notes
- No game files are modified or redistributed.
- Earlier development builds (v2.x) are not published.
