# Partner Center restricted-capability justification

Use this text in **Submission options → Notes for certification** and in a
restricted-capability support request for `runFullTrust`.

---

## English

VoxSelect is a local, open-source Windows accessibility and reading utility. It is
a WPF desktop application packaged as MSIX, so it requires the `runFullTrust`
restricted capability to run as a normal medium-integrity desktop process.

The capability is used only for the following user-visible features:

- **Read the current text selection** through Windows UI Automation. The app does
  not capture the keyboard and does not use a low-level keyboard hook.
- **Speak the selection locally** through Windows SAPI/System.Speech. Audio is
  generated on the device; there is no cloud speech service.
- **Optional per-user startup** through `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`,
  which the user can enable or disable in Settings.
- **An optional clipboard fallback** that backs up and restores the clipboard when
  an application does not expose its selection to UI Automation.

VoxSelect does not install a service, driver, or scheduled task. It does not
request administrator rights, does not bypass UIPI, and does not download or
execute updates automatically. It has no telemetry and does not log selected
text. The app is MIT-licensed and the source is public at
https://github.com/Piesong/voxselect.

The Store package is intentionally unsigned; Microsoft signs it during ingestion.
No additional restricted capabilities are requested.

---

## 中文

VoxSelect 是一个本地、开源的 Windows 辅助阅读工具。它是使用 WPF 的桌面应用，
以 MSIX 打包，因此需要 `runFullTrust` 受限能力，才能作为普通中等完整性桌面进程
运行。

该能力仅用于以下用户可见功能：

- 通过 Windows UI Automation **读取当前选中的文字**。应用不捕获键盘，不使用
  低级键盘钩子。
- 通过 Windows SAPI/System.Speech **在本机朗读**。语音在设备上生成，不使用云端
  语音服务。
- **可选的当前用户开机启动**，写入
  `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`，用户可在设置中关闭。
- **可选的剪贴板回退**：当目标应用不向 UI Automation 暴露选区时，备份并恢复
  剪贴板。

VoxSelect 不安装服务、驱动或计划任务，不请求管理员权限，不绕过 UIPI，也不会
自动下载或执行更新。应用没有遥测，不记录选中文字。代码使用 MIT 许可证，源码
公开在 https://github.com/Piesong/voxselect。

商店包故意保持未签名，由 Microsoft 在入库时签名。应用不申请其他受限能力。
