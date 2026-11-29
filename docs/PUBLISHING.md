# 发布指南：GitHub + Nexus Mods

本模组已按「可直接发布」的结构整理好，按下面步骤操作即可。

---

## 一、准备发布包

发布包是**按安装目录结构**打好的 zip（Nexus 要求，GitHub 也推荐）：

```
ChenQianyu.NRWeather-v1.0.0.zip
├─ BepInEx/
│  └─ plugins/
│     └─ ChenQianyu.NRWeather.dll
├─ README.md
├─ ChenQianyu.NRWeather-使用说明.txt
└─ CHANGELOG.md
```

在本仓库根目录执行（需要 PowerShell）：

```powershell
pwsh -File tools/package-release.ps1 `
  -Dll "D:\Video Games\night-runners-private-alpha\Night Runners 雨天模组 V1.0.0\ChenQianyu.NRWeather.dll" `
  -Manual "D:\Video Games\night-runners-private-alpha\Night Runners 雨天模组 V1.0.0\ChenQianyu.NRWeather-使用说明.txt" `
  -Version "1.0.0"
```

生成 `dist/ChenQianyu.NRWeather-v1.0.0.zip`。

---

## 二、GitHub

### 1. 创建仓库

1. 登录 GitHub → **New repository**；
2. 名称建议：`nightrunners-rainy-weather`；
3. 可见性 **Public**；
4. 不要勾选 README（本仓库已有），直接 Create。

### 2. 上传内容

网页上传（简单）：仓库页 → **Add file → Upload files**，把这个文件夹里的内容拖进去（`dist/` 里的 zip 不要传，zip 走 Release 附件）。

或命令行（推荐，后续更新方便）：

```bash
git init
git add .
git commit -m "v1.0.0"
git branch -M main
git remote add origin https://github.com/<你的用户名>/nightrunners-rainy-weather.git
git push -u origin main
```

### 3. 创建 Release（发布版）

1. 仓库页右侧 **Releases → Create a new release**；
2. Tag：`v1.0.0`，标题：`V1.0.0 正式版`；
3. 说明：把 `docs/UPDATE-NOTES-V1.0.0.md` 的内容粘进去；
4. **Attach binaries**：上传 `ChenQianyu.NRWeather-v1.0.0.zip`；
5. Publish release。

### 4. 仓库设置（建议）

- Description：`Runtime rainy weather mod for Night Runners (BepInEx 6 / IL2CPP)`
- Topics：`night-runners`、`bepinex`、`il2cpp`、`unity`、`mod`
- 确认 README 里的安装说明在仓库首页能正常显示（中英双 README 已提供）。

---

## 三、Nexus Mods（N网）

Night Runners 的 N 网页面已存在：<https://www.nexusmods.com/nightrunners>

### 1. 账号准备

1. 注册并**验证邮箱**（未验证不能上传）；
2. 首次上传可能需要等待文件安全扫描（通常几分钟）。

### 2. 创建 Mod 页面

1. 进入 <https://www.nexusmods.com/nightrunners>；
2. 点击 **Add mod**；
3. 依次填写：
   - **Title**：`Rainy Weather Mod (雨天模组)`
   - **Summary**：`Rain, wet grip, car body rain and thunder for Night Runners. BepInEx 6 (IL2CPP). No game files modified.`
   - **Description**：把 `README.md` 的功能/安装/按键部分粘进去（Nexus 支持 BBCode；表格可改列表）
   - **Category**：选 **Miscellaneous**（或 Immersion，按当前分类列表选最接近的）
   - **Permissions**：建议允许「修改/整合」，禁止「二次上传原文件」——按你自己意愿
   - **Adult content**：No
   - **AI generated content**：本模组无 AI 生成素材（贴图/文字均为代码生成），如实选 No
4. 保存 Mod 页面。

### 3. 上传文件

1. 在 Mod 页面点 **Manage files → Upload file**；
2. 上传 `ChenQianyu.NRWeather-v1.0.0.zip`；
3. 文件版本填 `1.0.0`，文件说明写安装方法（复制 DLL 到 `BepInEx/plugins/`）；
4. 设置 **Requirements**：添加 BepInEx 6（如 N 网有对应页面，直接搜 `BepInEx` 关联；没有则在描述里写明需要 BepInEx 6 IL2CPP）。

### 4. 发布与维护

- 提交后文件进入扫描/审核，通过后 Mod 页面公开；
- 之后每次更新：**Manage files → Upload new file**（版本号递增），并更新 Mod 页面的 changelog；
- GitHub 与 Nexus 的版本号、changelog、文件名保持完全一致。

---

## 四、常见坑

| 问题 | 处理 |
|---|---|
| N 网提示文件被隔离/扫描中 | 正常，等待扫描完成即可 |
| 新账号上传被限制 | 部分游戏/新账号有上传等待期，先传 GitHub 再补 N 网 |
| zip 结构不对（Nexus 打不开） | 必须按 `BepInEx/plugins/...` 的安装结构打包 |
| 文件名带中文 | 发布包内的文件名保留中文没问题，但 zip 名建议纯英文 `ChenQianyu.NRWeather-v1.0.0.zip` |
| 旧版冲突 | 安装说明中已注明：删除 `Nathan.NRRain.dll` / `Nathan.NRWeather.dll` |
| 版权问题 | 不要上传游戏本体文件或反编译产物；只发 DLL + 文档 |
