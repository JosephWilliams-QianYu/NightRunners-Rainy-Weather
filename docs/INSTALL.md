# 安装说明 / Installation

## 中文

1. 确认游戏目录已安装 **BepInEx 6（IL2CPP，x64）**：游戏目录下应有 `BepInEx\core\BepInEx.Unity.IL2CPP.dll`。
2. 把 `ChenQianyu.NRWeather.dll` 复制到 `BepInEx\plugins\`。
3. 启动游戏。首次启动会在 `BepInEx\config\ronin.nrrain.cfg` 生成配置。
4. 进游戏后按 `F8` 开雨、`F6` 打开面板、`` ` `` 打开调试信息。

卸载：
1. 删除 `BepInEx\plugins\ChenQianyu.NRWeather.dll`；
2. （可选）删除 `BepInEx\config\ronin.nrrain.cfg`。

> 从旧版升级：请先删除 `Nathan.NRRain.dll` / `Nathan.NRWeather.dll`，避免重复加载。

## English

1. Make sure **BepInEx 6 (IL2CPP, x64)** is installed in the game folder (`BepInEx\core\BepInEx.Unity.IL2CPP.dll` should exist).
2. Copy `ChenQianyu.NRWeather.dll` into `BepInEx\plugins\`.
3. Launch the game — `BepInEx\config\ronin.nrrain.cfg` is created on first run.
4. In game: `F8` rain, `F6` panel, `` ` `` debug HUD.

Uninstall: delete `BepInEx\plugins\ChenQianyu.NRWeather.dll` (and optionally the config).

> Upgrading from an old build: delete `Nathan.NRRain.dll` / `Nathan.NRWeather.dll` first.
