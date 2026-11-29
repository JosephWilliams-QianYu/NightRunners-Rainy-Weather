# Night Runners 雨天模组 · Rainy Weather Mod

**v1.0.0** · BepInEx 6（IL2CPP）· [English](README.md)

为 **Night Runners** 提供运行时雨天体验的模组。不修改任何游戏本体文件，全部效果由 BepInEx 插件在运行时生成。

## 功能

- **雨丝**：世界空间细长条雨丝（固定尺寸，最多 4000 条），带风力与雾
- **地面水花**：镜头前方碎裂水花 + 小水珠，徒步时更大更多
- **湿滑路面与反射**：附近路面材质提升光滑度 + 实时 cubemap 反射
- **阴天云层**：12 km 高空云层平面，浓度与颜色随雨量变化，随风漂移
- **雨量压暗**：雨越大、云越厚，环境光与太阳光越暗
- **雨声与雷电**：使用游戏自带雨声循环；封闭空间自动变闷；随机雷暴
- **轮胎卷水**：后轮贴地雾带 + 碎水滴，车速越快越明显
- **车身雨痕**：第三人称湿漆高光 + 车顶/引擎盖/后备箱碎水花，高速时车前部更密
- **雨天抓地**：下雨时降低前后轮抓地（Harmony 挂钩游戏每步的轮胎摩擦重算），面板可开关
- **PHOTOMODE 支持**：拍照模式下雨丝、水花、云层照常工作
- **纯键盘 UI**：不需要鼠标

## 依赖

| 项目 | 版本 |
|---|---|
| Night Runners | 在 **3.2.8**（Private Alpha）测试通过，其他版本可能可用 |
| BepInEx | **6.x IL2CPP（x64）** |

## 安装

1. 在游戏目录安装 **BepInEx 6（IL2CPP）**；
2. 把 `ChenQianyu.NRWeather.dll` 放进 `BepInEx/plugins/`；
3. 启动游戏，配置自动生成在 `BepInEx/config/ronin.nrrain.cfg`。

> 如果之前装过旧版，请先删除 `Nathan.NRRain.dll` / `Nathan.NRWeather.dll`，只保留 `ChenQianyu.NRWeather.dll`。

## 快捷键

| 按键 | 功能 |
|---|---|
| `F8` | 雨天场景 开 / 关 |
| `F9` | 雷电 开 / 关 |
| `F10` | 雨量循环：0.30 → 0.55 → 0.80 → 1.00 |
| `F6` | 调参面板 |
| `` ` `` | 调试信息 |

## F6 面板（8 行）

| 行 | 项目 | 操作 |
|---|---|---|
| 1 | 雨天场景 | 开 / 关 |
| 2 | 雨量（小雨 / 中雨 / 大雨 / 暴雨） | ← → |
| 3 | 雨丝粗细 | ← → |
| 4 | 路面湿度 | ← → |
| 5 | 雨声音量 | ← → |
| 6 | 雷电 | 开 / 关 |
| 7 | 雨丝亮度 | ← → |
| 8 | 雨天抓地 | 开 / 关 |

`↑/↓` 选行，`←/→` 调整，**小键盘 Enter** 切换布尔项，`F6` 关闭。

**自动联动**（无需手动开关）：雨天开启时阴天云层、湿滑反光、地面水花、环境反射常开；雾浓度 0.02 / 0.03 / 0.04 / 0.05 随四档雨量；风力小雨/中雨=雨量、大雨/暴雨=0.70；贴地雨雾仅大雨/暴雨。

## 配置项（`BepInEx/config/ronin.nrrain.cfg`）

| 键 | 默认 | 说明 |
|---|---|---|
| `Enabled` | true | 启动即下雨 |
| `Intensity` | 0.55 | 雨量（0.3 / 0.55 / 0.8 / 1.0 预设） |
| `DropSize` | 1.0 | 雨丝粗细 0.2–3.0 |
| `DropOpacity` | 0.2 | 雨丝亮度 0.02–0.6 |
| `Wetness` | 0.75 | 路面湿度 0–1 |
| `LightDarkening` | 0.65 | 雨量对光照的压暗强度 0–1 |
| `CarWetStrength` | 0.8 | 车身雨痕强度 0–1（0 = 关） |
| `WetGrip` | 0.01 | 后轮湿地抓地预设 |
| `WetGripFront` | 0.14 | 前轮湿地抓地预设 |
| `WetGripOn` | true | 雨天抓地 开/关 |
| `Volume` | 0.55 | 雨声音量 0–1 |
| `Thunder` | true | 雷电开关 |
| `ThunderIntervalSeconds` | 42 | 平均雷暴间隔 |
| `UseMeshRain` | true | 网格雨（保持 true） |
| `ToggleKey` / `PanelKey` / `ThunderKey` / `IntensityKey` / `ScanKey` | F8 / F6 / F9 / F10 / BackQuote | 热键 |

## 说明

- 湿地抓地作用于物理轮胎层（玩家车与 AI 车都会变滑），预设按玩家车手感设定。
- 雨停、回车库、停在加油站雨棚下时自动恢复原厂抓地。
- 环境反射是每 3.5 秒的近似 cubemap，不是屏幕空间反射。
- 第一人称挡风玻璃水珠保持停用。

## 作者与许可

- 作者：**ChenQianyu**
- 基于 [BepInEx](https://github.com/BepInEx/BepInEx) 6 与 HarmonyX 构建。
- Night Runners 及其素材版权归各自所有者；本仓库不包含任何游戏文件。
- 代码采用 **MIT 许可**，详见 [LICENSE](LICENSE)。
