# VoxSelect

**选中文字，按下快捷键，开始朗读。**

VoxSelect 是一款轻量、开源的 Windows 10/11 选中文本朗读工具。它常驻通知区域，
使用你设置的全局快捷键朗读当前选中的内容，并直接调用 Windows 已安装的本地语音。
无遥测、无账号、不保存朗读历史。

[![Windows 10/11](https://img.shields.io/badge/Windows-10%20%7C%2011-0078D4)](https://www.microsoft.com/windows)
[![.NET Framework 4.8](https://img.shields.io/badge/.NET%20Framework-4.8-512BD4)](https://dotnet.microsoft.com/download/dotnet-framework)
[![License: MIT](https://img.shields.io/badge/license-MIT-green)](LICENSE)
[![No telemetry](https://img.shields.io/badge/telemetry-none-success)](docs/PRIVACY.md)

[English](README.md)

![VoxSelect 常规设置](docs/assets/ui-general-1440.png)

<details>
<summary>更多截图</summary>

| 朗读 | 快捷键 |
|---|---|
| ![朗读](docs/assets/ui-reading-1440.png) | ![快捷键](docs/assets/ui-shortcuts-1440.png) |

| 更新 | 关于 |
|---|---|
| ![更新](docs/assets/ui-updates-1440.png) | ![关于](docs/assets/ui-about-1440.png) |

浅色主题：![浅色主题](docs/assets/ui-general-light-1400.png)

</details>

## 为什么做 VoxSelect？

Windows 自带的“讲述人”并不适合作为随手可用的选中文本朗读器；eSpeak-ng 没有好用的
桌面图形界面；不少闭源朗读软件对剪贴板这种高度隐私的数据没有清晰的隐私说明。
VoxSelect 用一个专注、可审计的原生 Windows 小工具解决这个问题，并提供无需安装、
无需管理员权限的便携版。

## 功能

- **全局朗读/停止快捷键**，点击输入框即可重新录制组合键。
- **Windows 本地语音**：选择已安装语音的语言和声音。
- **按语言保存朗读参数**：每种语音语言分别保存语速、音调、音量。
- **剪贴板回退**：优先使用 UI Automation；必要时短暂复制选中内容，然后恢复剪贴板。
- **原生 Fluent 界面**：Segoe UI Variable、圆角卡片、跟随 Windows 深浅色主题，
  并提供高对比度资源。
- **系统托盘菜单**：开关朗读、立即朗读、停止、设置、检查更新、关于、打赏、退出。
- **当前用户开机启动**：只写入 `HKCU`，不请求管理员权限。
- **关闭行为可选**：最小化到通知区域或直接退出。
- **手动/自动检查更新**：只检查 GitHub Releases，绝不自动下载或执行更新。
- **本地优先的隐私**：无遥测，不记录选中文本，默认不使用云端语音。
- **两种发布形式**：无 UAC 的当前用户安装包，以及免安装便携 ZIP。

## 安装

### 便携版（免安装、无 UAC）

1. 从 Releases 下载 `VoxSelect-Portable-<版本>.zip`。
2. 解压到你有写入权限的文件夹（例如 `Documents\VoxSelect`）。
3. 运行 `VoxSelect.exe`。设置和日志保存在同目录的 `data` 文件夹。

ZIP 内包含 `portable.marker`；请保留它，便携模式才会生效。

### 当前用户安装版（无 UAC）

1. 从 Releases 下载 `VoxSelect-Setup-<版本>.exe`。
2. 直接运行。安装到 `%LOCALAPPDATA%\Programs\VoxSelect`，不会请求管理员权限。
3. 安装程序会创建开始菜单快捷方式和可选的桌面快捷方式。

> 当前构建尚未代码签名。在配置签名证书前，SmartScreen 可能提示“未知发布者”。
> 每次 Release 都会提供 SHA-256 校验值。
>
> 安装向导目前只有英文；安装后的软件界面支持英文和简体中文。

### 系统要求

- Windows 10 1903 或更高版本，或 Windows 11（x64 / ARM64）。
- .NET Framework 4.8（Windows 10 1903+ 与 Windows 11 已内置）。
- 至少一个 Windows 语音。可在 **设置 → 时间和语言 → 语音** 中安装更多语音。
- 网络可选，仅用于检查更新和打开链接。

## 使用

1. 在任意应用中选中文字。
2. 按 **Ctrl+Alt+S**（默认）朗读。
3. 按 **Ctrl+Alt+X**（默认）停止。
4. 在设置窗口中修改快捷键、语音、语速、音调、音量、界面语言、启动和关闭行为、更新选项。
5. 右键通知区域的 VoxSelect 图标可以使用快捷菜单。

启用“启动时最小化”后，随 Windows 启动时会直接在通知区域运行；启用“关闭窗口时最小化到
通知区域”后，关闭按钮只隐藏窗口。

## 隐私与安全

- 无遥测、无账号、无分析、无朗读历史。
- 选中文本不会写入磁盘，也不会发送到网络。
- 剪贴板回退会备份并恢复原剪贴板，可在设置中关闭。
- 日志只记录软件事件和错误，不记录选中内容或剪贴板内容。
- 更新器只检查 GitHub Releases 并打开发布页面，不会自动下载或运行安装包。
- 以普通用户权限运行，绝不请求提权。

详见 [隐私政策](docs/PRIVACY.md) 和 [安全策略](SECURITY.md)。

## 从源码构建

需要 Windows 10/11、[.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)；
只有编译安装包时才需要 [Inno Setup 6.7+](https://jrsoftware.org/isdl.php)。

```powershell
# 检查环境
powershell -ExecutionPolicy Bypass -File .\scripts\bootstrap.ps1

# 构建、运行测试、生成便携 ZIP 和安装包
powershell -ExecutionPolicy Bypass -File .\scripts\build.ps1

# 只运行测试
powershell -ExecutionPolicy Bypass -File .\scripts\test.ps1
```

构建产物位于 `dist/`。程序目标框架为 .NET Framework 4.8，不捆绑运行时，因此体积很小
（打包前约 250 KB）。更多说明见 [docs/BUILDING.md](docs/BUILDING.md) 和
[docs/ARCHITECTURE.md](docs/ARCHITECTURE.md)。

## 项目文档

- [架构与扩展点](docs/ARCHITECTURE.md)
- [构建与打包](docs/BUILDING.md)
- [测试](docs/TESTING.md)
- [维护与依赖策略](docs/MAINTENANCE.md)
- [兼容性](docs/COMPATIBILITY.md)
- [路线图](docs/ROADMAP.md)
- [故障排查](docs/TROUBLESHOOTING.md)
- [第三方许可说明](THIRD-PARTY-NOTICES.md)
- [AI Agent / 节省 Token 指南](AGENTS.md)
- [上传到 GitHub 的完整流程](docs/GITHUB_UPLOAD_GUIDE.md)

## 设计目标

- **高内聚、低耦合**：平台能力隐藏在 `ITtsService`、`IStartupService`、
  `SelectionService`、`UpdateService` 等小接口后面；视图模型只负责展示状态，
  XAML 只负责样式。
- **未来支持 Linux**：语音、选中文本捕获、平台集成边界清晰；未来可以用 Avalonia
  或 GTK 宿主复用设置、朗读档案、SSML 和更新逻辑。
- **未来接入云端或本地 GPU 语音**：`ITtsService` 是 Azure、AWS、sovits 等后端的扩展点。
- **便于 AI 维护**：不使用代码生成器、不引入 UI 框架依赖；仓库有紧凑的地图和统一测试入口。

## 参与贡献

欢迎提交 Issue 和 Pull Request。请先阅读 [CONTRIBUTING.md](CONTRIBUTING.md)，保持改动小而聚焦，
并注意隐私与安全。

## 支持 VoxSelect

VoxSelect 完全免费，使用 MIT 许可证。如果它为你节省了时间，欢迎支持开发：

- **GitHub Sponsors：** https://github.com/sponsors/YOUR_GITHUB_USERNAME
- **项目仓库：** https://github.com/YOUR_GITHUB_USERNAME/voxselect

> 发布你自己的版本前，请把 `Branding.cs`、`README.md`、`README.zh-CN.md`、
> `docs/GITHUB_ABOUT.md`、`.github/ISSUE_TEMPLATE/config.yml` 和
> `installer/VoxSelect.iss` 中的 `YOUR_GITHUB_USERNAME` 替换为你的 GitHub 用户名。详细步骤见
> [GitHub 发布流程](docs/GITHUB_UPLOAD_GUIDE.md)。

## 许可证

MIT，详见 [LICENSE](LICENSE)。VoxSelect 与微软无隶属关系。
