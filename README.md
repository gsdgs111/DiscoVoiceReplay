# DiscoVoiceReplay

为《极乐迪斯科：最终剪辑版》（*Disco Elysium: The Final Cut*）添加原生对话框语音重播按钮（`↻`）与快捷键（`R`）的独立开源 MOD。

An independent BepInEx 6 (IL2CPP) mod for *Disco Elysium: The Final Cut* that adds a subtle replay icon button (`↻`) directly inside the native dialogue box (plus an optional `R` hotkey) to replay the current line's original game voiceover at any time.

---

## 核心特性 / Features

- **原生融入的圈圈重播按钮（`↻`）**：位于右侧胶片对话框右上角（滚动条左侧），点击或按快捷键时有微妙的朱红色视觉反馈。
- **不推进对话、零副作用**：只重新播放原始游戏配音，不推进剧情、不改变选项、不改动人物关系、技能检定或任何存档状态。
- **全语音支持**：支持人物对话、旁白、思维/24 项技能插嘴；切换新台词自动更新目标，主角无声选项回显自动跳过，无配音台词按钮自动变暗禁用；语音播到一半连点会自动打断并从头重播，绝不叠音。
- **完美兼容双语热切（`Q` / `L`）**：纯图形矢量贴图绘制，零字体依赖；对话中反复在中英文之间切换，按钮不乱码、不移位、语音照常重播——非常适合双语精听与英语学习。
- **全窗口自适应**：挂载于游戏原生响应式对话框容器内，无论全屏、无边框、窗口化、16:9 / 16:10 / 21:9 还是任意分辨率都能稳稳显示。
- **轻量、独立、安全**：单 DLL 插件，不修改任何游戏原版文件；内置启动期兼容自检，删除插件文件夹即 100% 还原。

---

## 安装方法 / Installation

仅需下载**一个 33MB 懒人包**：**[`DiscoVoiceReplay-v1.0.0.zip`](https://github.com/gsdgs111/DiscoVoiceReplay/releases/download/v1.0.0/DiscoVoiceReplay-v1.0.0.zip)**（已内置配置好的 `BepInEx 6.0.0-be.755`，默认关闭黑色控制台窗口，无额外启动脚本）。

> 零基础图文步骤也可直接查看：[安装教程-零基础懒人版.md](安装教程-零基础懒人版.md)

### 步骤（Windows）
1. 在 Steam 中右键《极乐迪斯科》→ **管理** → **浏览本地文件**（找到包含 `disco.exe` 的文件夹）。
2. 将 `DiscoVoiceReplay-v1.0.0.zip` **直接解压到该游戏根目录**（提示合并文件夹点「是」；解压后插件位于 `BepInEx\plugins\DiscoVoiceReplay\DiscoVoiceReplay.dll`）。
3. 正常启动游戏即可使用。
   > **提示**：首次启动请**保持联网**，等待约 30 秒～2 分钟让 BepInEx 一次性完成后台初始化，之后每次均可离线秒开。
   > *(如果你已装过其他 BepInEx 6 MOD，如 `Furious Tare` / `DiscoVoiceSpeed`，只需从压缩包中单独提取 `BepInEx\plugins\DiscoVoiceReplay` 文件夹放入游戏对应目录即可共存。)*

### Steam Deck / Linux (Proton)
在 Steam 中右键游戏 → **属性** → **启动选项** 填入：
```text
WINEDLLOVERRIDES="winhttp=n,b" %command%
```

---

## 使用与自定义配置 / Usage & Configuration

- **鼠标点击**：对话时点击对话框右上角的圈圈按钮（`↻`）即可重播当前句原声。
- **键盘快捷键**：对话中直接按 **`R`** 键即可重播（原版对话无占用；离开对话自动失效）。
- **配置文件**：首次运行后会生成 `BepInEx\config\com.discovoicereplay.cfg`，关闭游戏后可用记事本编辑：

```ini
[General]
Enabled = true

[Hotkeys]
EnableHotkey = true
Key = R
RequireAlt = false

[UI]
OffsetX = -68
OffsetY = -22
ButtonSize = 36

[Debug]
DebugLog = false
```

---

## 兼容性 / Compatibility

- 已在 **Steam Build 23980936** + **BepInEx 6.0.0-be.755 (IL2CPP x64)** 实机验证通过。
- 与 `Furious Tare`（非官方修复补丁）、`DiscoVoiceSpeed`（语音倍速 MOD）等 BepInEx 6 插件兼容。
- **注意**：BepInEx 6 与 MelonLoader 不可同时安装在同一游戏目录。

---

## 卸载方法 / Uninstall

- **仅卸载本 MOD**：删除 `BepInEx\plugins\DiscoVoiceReplay\` 文件夹（及可选删除 `BepInEx\config\com.discovoicereplay.cfg`）。
- **彻底移除 BepInEx**（仅当你没有装其他 BepInEx MOD 时）：删除游戏根目录下的 `BepInEx`、`dotnet`、`winhttp.dll`、`doorstop_config.ini`、`.doorstop_version`、`changelog.txt`。

---

## 开发者构建与打包 / Building from Source

1. 安装 [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)。
2. 在游戏目录安装 BepInEx 6 (IL2CPP x64) 并启动一次游戏生成 `BepInEx\interop\`。
3. 编译插件（通过 `-p:GameDir` 指定你的游戏路径）：
   ```powershell
   dotnet build -c Release -p:GameDir="D:\steam\steamapps\common\Disco Elysium"
   ```
4. 一键打包发布版（在 `dist\` 下生成 `plugin-only` 和 `with-BepInEx` 两个压缩包）：
   ```powershell
   .\package.ps1 -GameDir "D:\steam\steamapps\common\Disco Elysium"
   ```

---

## 开源协议 / License

本项目采用 [Apache License 2.0](LICENSE) 开源，不包含任何游戏原始资产。详见 [NOTICE](NOTICE)。
