# BounceMeter

适用于 Windows 11 的悬浮节拍器。小球落在底板上时响一拍，接着跳向下一拍。每一列代表一拍，柱高表示音量，底板颜色表示音色。把窗口置顶，就能一边看谱一边跟拍。

**[下载安装版](https://github.com/LisianLily/BounceMeter/releases/download/1.0.5/BounceMeter-Setup.exe)** · **[下载免安装版](https://github.com/LisianLily/BounceMeter/releases/download/1.0.5/BounceMeter-Win11.zip)** · [1.0.5 发布说明与校验值](https://github.com/LisianLily/BounceMeter/releases/tag/1.0.5)

| 五拍练习 | 深色模式 |
| --- | --- |
| ![五拍，第三拍音量最高](docs/images/multi.png) | ![深色模式下的三种底板](docs/images/dark.png) |

| 迷你窗口 | 设置菜单 |
| --- | --- |
| ![迷你窗口](docs/images/mini.png) | ![设置菜单](docs/images/menu.png) |

## 界面语言 · Language

默认跟随 Windows 显示语言。中文系统使用简体中文，其他语言的系统使用英文。打开右上角菜单，在第三行选择「跟随系统」「简体中文」或「English」。切换立即生效，退出后会记住选择。默认预设名随界面语言切换，自定义名称保持原样。

BounceMeter follows the Windows display language by default. It uses Simplified Chinese for Chinese display languages and English for all others. Open the top-right menu and choose **System**, **简体中文** or **English** in the third row. Your choice takes effect immediately and is remembered across restarts.

## 系统托盘 · System tray

右上角菜单中的「关闭时保留到托盘」默认关闭。开启后，BounceMeter 图标立即出现在系统托盘，启动应用或恢复窗口时也会保留。点击 **×** 或按 **Alt+F4** 会隐藏窗口，播放继续，动画暂停。单击托盘图标可恢复窗口，右键可控制播放或选择「退出」。关闭选项或退出程序会移除图标。如果图标被折叠，点任务栏右侧的 **∧** 展开。更新或卸载前，请先彻底退出程序。

托盘右键菜单跟随 Windows 系统的深浅配色。即使主窗口手动指定了主题，托盘菜单也与系统保持一致。

**Keep in tray on close** is off by default. When enabled, the tray icon stays available whenever BounceMeter is running, even with the window open. Closing the window keeps playback running. Click the tray icon to restore the window, or right-click to play, stop or exit. The tray menu follows the Windows system theme independently of the main window.

## 安装与卸载

两个版本使用同一份程序，共享当前 Windows 用户的设置和预设。程序使用 Windows 11 自带的 .NET Framework 和默认音频输出设备。

- **安装版**。运行 `BounceMeter-Setup.exe`，按向导安装到 `%LOCALAPPDATA%\Programs\BounceMeter`。仅为当前用户安装，无需管理员权限。安装后从开始菜单启动，也可以在安装时勾选桌面快捷方式。
- **免安装版**。解压 `BounceMeter-Win11.zip`，双击 `BounceMeter.exe`。声音和图标已嵌入程序，可单独复制 EXE。
- **更新与卸载**。先退出程序，再运行新版安装包覆盖安装。要卸载安装版，在 Windows「设置 → 应用 → 已安装的应用」中找到 BounceMeter 并选择卸载。设置和预设会保留。

安装包未使用代码签名证书。可在 PowerShell 中运行 `Get-FileHash .\BounceMeter-Setup.exe -Algorithm SHA256`，将结果与发布页的校验值核对。

## 开始练习

1. 上下拖动「拍数」（BEATS）选择每小节 1–16 拍。用 **BPM** 调整到每分钟 20–300 拍，也可以用「速度标记」（TEMPO）选择速度术语。三个滚轮都支持鼠标滚轮和触控。
2. 按空格或按下左下角播放键即可开始，再按一次停止。鼠标和触屏均在按下时响应。要跟随一段音乐，按节奏连续点击「敲击测速」（TAP），程序会根据最近最多六次点击估算速度。停顿超过 3.1 秒会重新计数。
3. 按住任意一列上下拖动调节该拍音量。拖到 0% 即可静音，拍位仍然保留。双击或双轻触该列切换音色。浅色模式下三种底板为灰、白、黑，深色模式下依次为棕色、深灰橙边和亮橙色。
4. 打开左上角文件夹，点击「保存」。输入名称，例如“副歌练习”，或保留默认名称“4 拍 120 BPM”。名称留空时自动使用默认名称。若拍数和速度与已有预设相同，点击「更新」可修改原预设。程序保留最近九组预设。

预设列表用小柱图显示每拍音量，勾选标记表示与当前节拍匹配。滚动鼠标滚轮或上下滑动可浏览列表。点选一行即可调用。点击「编辑」后，点铅笔图标重命名，点垃圾桶图标再确认即可删除。

例如，练习四拍时可以把第一拍调到 100%，第二、四拍调到 45%，第三拍调到 70%。再将第四拍静音，听听下一小节的第一拍能否和自己的节奏对齐。

| 节拍预设 | 保存名称 |
| --- | --- |
| ![带有名称和逐拍缩略图的节拍预设](docs/images/presets-dark.png) | ![预填拍数和速度的保存弹窗](docs/images/name-dark.png) |

## TEMPO 和 BPM

Tempo 指音乐进行的快慢，BPM 是每分钟的拍数。比如谱上写着 ♩ = 120，就以四分音符为一拍，每半秒打一拍。BEATS 决定每小节有几拍，不会改变两拍之间的时间。

TEMPO 滚轮用意大利语速度术语快速选速。下表是参考 iOS 录屏整理的预设值。不同作品和节拍器对这些术语的速度划分可能不同，乐谱有明确数字时可以直接调 BPM。

| TEMPO | BPM | TEMPO | BPM |
| --- | ---: | --- | ---: |
| Larghissimo | 24 | Moderato | 97 |
| Grave | 40 | Allegretto | 109 |
| Lento | 45 | Allegro | 132 |
| Largo | 50 | Vivace | 140 |
| Larghetto | 55 | Vivacissimo | 150 |
| Adagio | 65 | Allegrissimo | 167 |
| Adagietto | 69 | Presto | 177 |
| Andante | 77 | Prestissimo | 190 |
| Andantino | 83 | | |

手动调速和 TAP 测速保留实际 BPM，TEMPO 显示最接近的预设，距离相同时取较快的一档。例如选中 Prestissimo 会调到 190 BPM，继续滚动 BPM 列可以加速到 300 BPM。

## 窗口与快捷键

拖动顶栏的六个点移动窗口，迷你模式下拖动 BPM 数字。双箭头切换窗口大小，实心图钉表示已置顶，空心图钉表示未置顶，横线最小化。菜单中可以选择木鱼（Woodblocks）、滴答（Click）或鼓棒（Sticks）音效组。外观可跟随 Windows 应用模式，也可固定为浅色或深色。

| 快捷键 | 窗口获得焦点时的操作 |
| --- | --- |
| 空格 | 开始或停止 |
| T | 敲击测速 |
| ↑ / ↓ | 调节 BPM |
| ← / → | 改变每小节拍数 |
| B / S | 切换音效组 / 切换所选拍的音色 |
| M / Esc | 切换迷你窗口 / 收起菜单 |

打开程序时，节拍器会在后台准备音频设备，停止时保留设备连接以便快速再次播放。刚打开窗口就按下播放键时，首声可能仍需等待设备就绪。若提示音频不可用，视觉节拍仍会继续。请检查默认输出设备，再停止并重新播放。

退出时，程序将设置与预设写入 `%LOCALAPPDATA%\BounceMeter\settings.txt`。迁移至其他电脑时可在程序关闭后复制此文件。

## 从源码构建

在 Windows 11 上使用 Windows PowerShell 5.1 或 PowerShell 7。在项目根目录执行以下任一命令。脚本直接调用 64 位 .NET Framework 4.x 的 C# 编译器，无需下载 NuGet 包。

```powershell
.\build.ps1           # 在根目录生成 BounceMeter.exe
.\build.ps1 -Test     # 编译并运行静音自测
.\build.ps1 -Package  # 编译、自测并打包，输出 ZIP 的 SHA-256
.\build.ps1 -Installer  # 编译、自测并生成 BounceMeter-Setup.exe
```

生成安装版需要 [Inno Setup](https://jrsoftware.org/isinfo.php)（已验证 6.7.3）。将 `ISCC.exe` 加入 PATH，或把环境变量 `ISCC_PATH` 设为其完整路径。运行 `.\build.ps1 -Package -Installer` 可用同一份 EXE 生成两种发布包。已有编译好的程序时，运行 `.\scripts\build-installer.ps1` 可直接打包，版本号自动读取自根目录中的 EXE。

自测通过 `--test` 运行，跳过用户设置读写，向音频设备提交静音数据。自测另外检查生成的 PCM 波形，覆盖逐拍增益、静音、音色以及 137 BPM 下一分钟的拍点数量与位置、300 BPM 下的拍点间隔和 17 个速度预设。日志和预览图位于 `artifacts/test/`。触控手感和实际音频延迟需要在目标硬件上检查。

| 路径 | 内容 |
| --- | --- |
| `src/Program.cs`、`src/Properties/` | WPF 入口、版本信息 |
| `src/Core/` | 逐拍数据和 TAP 测速 |
| `src/Audio/` | 采样计时、音色读取、Windows waveOut 播放 |
| `src/UI/` | 窗口、弹跳绘制、主题、输入、播放与设置 |
| `tests/` | 内置自测和离屏预览 |
| `installer/` | Inno Setup 安装定义和简体中文向导文案 |
| `assets/`、`scripts/` | 音频、图标及安装包和图标构建脚本 |

## 素材说明

本项目是独立开发的 Windows 实现，界面与交互参考 iOS BounceMeter。图标由提供的原图调整圆角，九段单拍采样取自提供的 iOS 录屏。音频资源为 24 kHz、16 位小端单声道 PCM，按 Woodblocks、Click、Sticks 分组，每组三种音色在浅色模式下分别用灰、白、黑三种底板表示。项目未附带原始录屏。
