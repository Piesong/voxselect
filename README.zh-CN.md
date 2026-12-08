# VoxSelect

**选中文字，按下快捷键，开始朗读。**

VoxSelect 是一款轻量、开源的 Windows 10/11 文字朗读工具。它常驻通知区域，用你设置的全局快捷键朗读当前选中的文字，并直接使用 Windows 已安装的语音。无遥测、无账号、不保存朗读历史。

[![Windows 10/11](https://img.shields.io/badge/Windows-10%20%7C%2011-0078D4)](https://www.microsoft.com/windows)
[![.NET Framework 4.8](https://img.shields.io/badge/.NET%20Framework-4.8-512BD4)](https://dotnet.microsoft.com/download/dotnet-framework)
[![License: MIT](https://img.shields.io/badge/license-MIT-green)](LICENSE)
[![No telemetry](https://img.shields.io/badge/telemetry-none-success)](docs/PRIVACY.md)
[![MSIX ready](https://img.shields.io/badge/MSIX-Store%20%2B%20sideload-0078D4)](docs/MSIX_AND_STORE.md)

[English](README.md)

![VoxSelect 常规设置](docs/assets/v11-general-1400.png)

<details>
<summary>更多截图</summary>

| 朗读 | 快捷键 |
|---|---|
| ![朗读](docs/assets/v11-reading-1400.png) | ![快捷键](docs/assets/v11-shortcuts-1400.png) |

| 更新 | 致谢 |
|---|---|
| ![更新](docs/assets/v11-updates-1400.png) | ![致谢](docs/assets/v11-credits-1400.png) |

阿拉伯语 RTL：![阿拉伯语界面](docs/assets/v11-ar.png)

</details>

## 1.3 新功能

- **降低空闲内存**：启动稳定后、最小化/隐藏时以及每 10 分钟空闲时自动收缩工作集；朗读中或设置窗口可见时不执行。权衡见[内存说明](docs/MEMORY.md)。
- **原生窗口动画**：自定义标题栏不再关闭 Windows 的最小化/恢复/关闭过渡；关闭到托盘使用短暂淡出。
- **商店版开机启动**：打包版改用 `windows.startupTask`，不再依赖被 MSIX 忽略的 `HKCU\Run`；用户启用后会出现在任务管理器“启动应用”中。
- **迁移清理**：仓库已迁移到 `I:\deepseek-harness\windows_app_dev`，见[迁移说明](docs/MIGRATION_I_DRIVE.md)。

## 1.2 新功能

- **九种界面语言 + 阿拉伯语 RTL**：English、简体中文、繁體中文、日本語、Deutsch、Español、Français、Polski、Čeština、العربية。
- **安装程序同步支持这些语言**，不再只有英文向导。
- **切换朗读语言**：新增第三个全局快捷键，在已安装语音的语言之间循环；每种语言记住自己的语音、语速和音调。
- **语音管理**：朗读页的“管理语音”可打开 Windows 语音/语言和区域设置，安装语言包或删除语音，并刷新已安装 SAPI 语音列表；也可打开讲述人语音设置。VoxSelect 不会自行安装或删除系统组件。
- **手动外观**：设置和托盘菜单都可选择跟随 Windows、浅色、深色；高对比度始终优先。

## 1.1 新功能
- **立即朗读剪贴板**：托盘菜单新增动作，适合不向 UI Automation 暴露选区的 PDF/Electron 应用。
- **致谢页面**：列出代码贡献者、赞助者和支持入口。
- **MSIX 打包**：支持 Microsoft Store 提交和签名的侧载安装包。
- **签名更新清单**：可选的 RSA-SHA256 清单和 SHA-256 资源校验，仍然只打开 GitHub Release 页面，绝不自动下载或执行更新。
- **中文高分屏字体优化**：Microsoft YaHei UI + ClearType；托盘菜单也完整跟随界面语言。

## 为什么选择 VoxSelect？

Windows 自带的讲述人也能朗读，但作为“选中即读”的工具并不顺手；eSpeak-ng 没有好用的桌面界面；不少闭源朗读工具会处理高度私密的剪贴板内容，却没有清楚的隐私说明。VoxSelect 是一个小而原生的 Windows 应用：专注的 Fluent 界面、可审计的代码、无需安装和管理员权限的便携版。

## 功能

- **全局朗读/停止快捷键**，点击输入框即可重新录制。
- **切换语言快捷键**：循环已安装语音的语言，并恢复该语言上次使用的语音。
- **语音管理器**：通过 Windows 官方设置安装/删除语音；下拉框只列出已安装的 SAPI 语音。讲述人自然语音不通过 SAPI 暴露（见[语音说明](docs/NARRATOR_AND_VOICES.md)）。
- **Windows SAPI 语音**：使用系统已安装的任何语音和发音人。
- **按语言保存朗读配置**：每种语言的语速、音调、音量独立保存。
- **优先 UI Automation**，失败时使用带备份/恢复的剪贴板回退；托盘提供“立即朗读剪贴板”。
- **原生 Fluent 设计**：Segoe UI Variable / Microsoft YaHei UI、圆角、浅色/深色/高对比度主题、阿拉伯语 RTL。
- **通知区域控制**：启用/暂停、朗读、朗读剪贴板、切换语音、停止、设置、更新、关于、打赏、退出。
- **当前用户开机启动**：仅写入 `HKCU`，不请求管理员权限。
- **关闭到托盘或直接退出**，由你决定。
- **自动或手动检查更新**：只查询 GitHub Releases，绝不自动下载或执行。
- **签名更新清单**：可选校验资源 SHA-256。
- **本地优先隐私**：无遥测、不记录选中文字、默认不使用云语音。
- **三种分发形式**：便携 ZIP、无 UAC 安装程序、MSIX。

## 安装

### 微软商店

商店版本由 MSIX 提交构建，Microsoft 在入库时签名并交付给用户。身份和提交流程见 [MSIX 与商店](docs/MSIX_AND_STORE.md)。不要直接安装未签名的商店提交包。

### 便携版（无需安装、无 UAC）

1. 从 Releases 下载 `VoxSelect-Portable-<版本>.zip`。
2. 解压到你有写权限的文件夹（例如 `Documents\VoxSelect`）。
3. 运行 `VoxSelect.exe`；设置和日志保存在旁边的 `data` 文件夹。

ZIP 内含 `portable.marker`。保留它才能继续使用便携模式。

### 当前用户安装程序（无 UAC）

1. 从 Releases 下载 `VoxSelect-Setup-<版本>.exe`。
2. 运行后安装到 `%LOCALAPPDATA%\Programs\VoxSelect`，不会请求管理员权限。
3. 安装程序会创建开始菜单快捷方式和可选的桌面快捷方式。

> 当前 EXE 安装程序未做代码签名。配置公共签名证书前，SmartScreen 可能提示“未知发布者”。请用每次 Release 附带的 SHA-256 校验值核对文件。
>
> 安装向导已本地化；安装后的应用使用同一组语言。

### 侧载 MSIX

签名的侧载 MSIX 可以附在 GitHub Release 中。它使用与商店版**不同的包标识**，并且必须用主题与清单 Publisher 匹配的证书签名。详见 [MSIX 与商店](docs/MSIX_AND_STORE.md)。

### 系统要求

- Windows 10 1903 或更高版本，或 Windows 11（x64 / ARM64）。
- .NET Framework 4.8（Windows 10 1903+ 和 Windows 11 已内置）。
- 至少一个 Windows 语音。可在 **设置 → 时间和语言 → 语音** 中安装更多。
- 网络可选，仅用于检查更新和打开链接。

## 使用

1. 在任意应用中选中文字。
2. 按 **Ctrl+Alt+S**（默认）朗读。
3. 按 **Ctrl+Alt+X**（默认）停止。
4. 按 **Ctrl+Alt+L**（默认）切换到下一种朗读语言。
5. 在设置窗口中修改快捷键、语音、语速、音调、音量、界面语言、开机启动、关闭行为和更新。
6. 右键通知区域的 VoxSelect 图标可使用快捷操作，包括 **立即朗读剪贴板**。

启用“启动时最小化”后，随 Windows 启动会直接进入通知区域；启用“关闭到通知区域”后，关闭窗口不会退出应用。

## 语言

界面和安装程序：English、简体中文、繁體中文、日本語、Deutsch、Español、Français、Polski、Čeština、العربية。

朗读页只列出已安装的 Windows SAPI 语音。用“管理语音”打开 Windows 语音/语言设置安装或删除语音；VoxSelect 不会静默安装或删除系统组件。讲述人自然语音使用独立 API，VoxSelect 无法直接调用。

## 隐私与安全

- 无遥测、账号、分析或朗读历史。
- 选中的文字不会写入磁盘，也不会通过网络发送。
- 剪贴板回退会先备份并最终恢复剪贴板；可关闭。
- 日志只包含应用事件和错误，不包含选中文字或剪贴板内容。
- 更新器只查询 GitHub Releases 并打开 Release 页面，不会下载或运行安装程序。
- 以普通用户权限运行，绝不请求提权。
- 可选的签名更新清单用于校验 SHA-256 资源哈希，见 [更新清单指南](docs/UPDATE_MANIFEST.md)。

请阅读 [隐私政策](docs/PRIVACY.md) 和 [安全策略](SECURITY.md)。

## 从源码构建

需要 Windows 10/11、[.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)；只有构建安装程序时需要 [Inno Setup 6.7+](https://jrsoftware.org/isdl.php)。

```powershell
# 检查依赖
powershell -ExecutionPolicy Bypass -File .\scripts\bootstrap.ps1

# 构建、测试、生成便携 ZIP + 安装程序
powershell -ExecutionPolicy Bypass -File .\scripts\build.ps1

# 只跑测试
powershell -ExecutionPolicy Bypass -File .\scripts\test.ps1

# 可选：先从 Partner Center 填好 packaging/store-identity.json，再构建商店 MSIX
powershell -ExecutionPolicy Bypass -File .\packaging\make-msix.ps1 `
  -Mode Store -IdentityConfig .\packaging\store-identity.json

# 可选：用公共代码签名证书签署侧载 MSIX
powershell -ExecutionPolicy Bypass -File .\packaging\make-msix.ps1 `
  -Mode Sideload -IdentityName "VoxSelect.Sideload" -Publisher "CN=<证书主题>" `
  -CertificatePath .\codesign.pfx
```

输出在 `dist/`。应用目标为 .NET Framework 4.8，不捆绑运行时，打包前约 250 KB。详见 [构建文档](docs/BUILDING.md)、[MSIX 与商店](docs/MSIX_AND_STORE.md) 和 [架构说明](docs/ARCHITECTURE.md)。

测试不依赖第三方框架：

```powershell
dotnet build VoxSelect.sln -c Release -m:1
tests\VoxSelect.Tests\bin\Release\net48\VoxSelect.Tests.exe
```

## 项目文档

- [架构与扩展点](docs/ARCHITECTURE.md)
- [构建与打包](docs/BUILDING.md)
- [MSIX 与 Microsoft Store](docs/MSIX_AND_STORE.md)
- [签名更新清单](docs/UPDATE_MANIFEST.md)
- [测试](docs/TESTING.md)
- [UI 冒烟测试](scripts/ui-smoke.ps1) 与 [无障碍审计](docs/ACCESSIBILITY.md)
- [Windows 语音、讲述人与删除](docs/NARRATOR_AND_VOICES.md)
- [ROADMAP 未完成项解释](docs/ROADMAP_EXPLAINED.md)
- [维护与依赖策略](docs/MAINTENANCE.md)
- [兼容性](docs/COMPATIBILITY.md)
- [路线图](docs/ROADMAP.md)
- [内存与空闲收缩](docs/MEMORY.md)
- [商店版开机启动](docs/PACKAGED_STARTUP.md)
- [I: 盘迁移说明](docs/MIGRATION_I_DRIVE.md)
- [故障排查](docs/TROUBLESHOOTING.md)
- [第三方声明](THIRD-PARTY-NOTICES.md)
- [贡献者](CONTRIBUTORS.md) 与 [赞助者](SPONSORS.md)
- [GitHub 发布指南](docs/GITHUB_UPLOAD_GUIDE.md)
- [Microsoft Store 商店一览素材包](store/README.md)（十种语言、截图、图像）
- [VoxSelect 1.3 发布与后续改进说明书](docs/V1.3_RELEASE_AND_IMPROVEMENT_GUIDE.md)
- [VoxSelect 1.2 发布说明书（历史）](docs/V1.2_RELEASE_AND_IMPROVEMENT_GUIDE.md)
- [VoxSelect 1.1 发布说明书（历史）](docs/V1.1_RELEASE_AND_IMPROVEMENT_GUIDE.md)

## 设计目标

- **高内聚、低耦合**：平台服务通过小接口隔离（`ITtsService`、`IStartupService`、`UpdateService`、`SelectionService`），视图模型只负责展示状态，XAML 只负责样式。
- **未来 Linux 支持**：语音、选区、平台边界明确，未来的 Avalonia/GTK 前端可以复用设置、配置、SSML 和更新逻辑。
- **未来云语音/本地 GPU 语音**：`ITtsService` 是 Azure、AWS 或本地模型的扩展点。
- **AI 友好维护**：无生成代码、无 NuGet UI 框架、仓库地图紧凑、构建确定性、单一测试入口。

## 参与贡献

欢迎提交 Issue 和 Pull Request。请先阅读 [CONTRIBUTING.md](CONTRIBUTING.md)，保持改动小、有测试、尊重隐私。应用内“致谢”页由 [`Credits.cs`](src/VoxSelect/Core/Credits.cs) 生成；提交 PR 时请同步更新 [CONTRIBUTORS.md](CONTRIBUTORS.md)。

## 支持 VoxSelect

VoxSelect 免费且使用 MIT 许可证。如果它为你节省了时间，可以支持开发：

- **Ko-fi：** https://ko-fi.com/piesong
- **GitHub Sponsors：** https://github.com/sponsors/Piesong
- **仓库：** https://github.com/Piesong/voxselect

赞助者会出现在 [SPONSORS.md](SPONSORS.md) 和应用内“致谢”页。

## 许可证

MIT，见 [LICENSE](LICENSE)。VoxSelect 与 Microsoft 无隶属关系。
