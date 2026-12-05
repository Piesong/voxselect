# 将 VoxSelect 上传到 GitHub 的完整流程

本文面向第一次发布 Windows 开源项目的维护者，使用你已经安装好的 **GitHub Desktop**。
也附带了命令行方式。按顺序做完即可把源码、文档、安装包和便携版发布到 GitHub。

---

## 0. 发布前必须替换的占位符

仓库中故意保留了以下占位符，避免替你编造账号或收款链接：

| 文件 | 需要替换的内容 |
|---|---|
| `src/VoxSelect/Core/Branding.cs` | `GitHubOwner = "YOUR_GITHUB_USERNAME"`、`GitHubRepo = "voxselect"`、`DonateUrl` |
| `README.md` | 所有 `YOUR_GITHUB_USERNAME` 和打赏链接 |
| `README.zh-CN.md` | 同上 |
| `docs/GITHUB_ABOUT.md` | 同上 |
| `installer/VoxSelect.iss` | `MyAppURL` 中的 `YOUR_GITHUB_USERNAME` |
| `.github/ISSUE_TEMPLATE/config.yml` | 安全报告、故障排查链接中的用户名 |

在 PowerShell 中检查是否还有遗漏：

```powershell
rg "YOUR_GITHUB_USERNAME|YOUR_" -g '!dist/**' -g '!.tools/**' -g '!bin/**' -g '!obj/**'
```

如果没有 `rg`，用：

```powershell
Get-ChildItem -Recurse -File | Select-String "YOUR_GITHUB_USERNAME|YOUR_"
```

替换后重新构建一次，确认“更新”页面不再显示“尚未配置”。

> 打赏链接必须是真实可访问的地址。GitHub Sponsors 需要先在
> <https://github.com/sponsors> 开通；也可以使用 Ko-fi、爱发电等平台，
> 但请同步修改 `Branding.DonateUrl` 和 README。

---

## 1. 确认许可证和隐私文件

仓库已经包含：

- `LICENSE`：MIT，允许他人自由使用、修改、分发，但必须保留版权声明。
- `THIRD-PARTY-NOTICES.md`：说明运行时只依赖 Windows/.NET 组件，没有第三方运行时库。
- `SECURITY.md`：安全问题私下报告流程。
- `docs/PRIVACY.md`：无遥测、不记录朗读内容。

发布前请确认这些文件中的年份、维护者信息和仓库链接正确。

---

## 2. 在本地检查并初始化 Git 仓库

1. 打开包含 `README.md` 的 VoxSelect 项目文件夹。
2. 在地址栏输入 `powershell` 回车，或从开始菜单打开 PowerShell 并 `cd` 到该目录。
3. 运行：

```powershell
git status
```

如果提示 `not a git repository`，运行：

```powershell
git init
git branch -M main
```

4. 检查 `.gitignore` 是否生效。**不要提交**以下内容：

```text
.tools/
dist/
bin/
obj/
data/
.vs/
*.user
*.pfx
*.snk
settings.json
*.log
```

5. 查看将要提交的文件：

```powershell
git status --short
```

应该只看到源码、文档、脚本、安装器脚本和小体积图片。确认没有：

- `YOUR_` 占位符；
- 个人路径（例如 `C:\Users\你的用户名\...`）；
- 证书、密码、Token；
- `dist` 里的安装包；
- `settings.json` 或日志。

6. 提交：

```powershell
git add .
git commit -m "Initial release: VoxSelect 1.0.0"
```

---

## 3. 用 GitHub Desktop 发布

1. 打开 **GitHub Desktop**。
2. 菜单 **File → Add local repository…**。
3. 选择 VoxSelect 项目文件夹，点击 **Add repository**。
4. 如果 GitHub Desktop 提示 “This directory does not appear to be a Git repository”，
   先在 PowerShell 执行第 2 节的 `git init`，再重试。
5. 左侧应显示 `Initial release` 提交。点击右上角 **Publish repository**。
6. 填写：
   - **Name**: `voxselect`
   - **Description**: 从 `docs/GITHUB_ABOUT.md` 的 Short description 复制。
   - **Keep this code private**: 取消勾选（开源项目应为 Public）。
7. 点击 **Publish repository**。
8. 发布后点击 **View on GitHub** 打开网页。

### 如果 GitHub Desktop 提示仓库已存在

在 GitHub 网页先创建空仓库 `voxselect`（不要勾选 README、.gitignore、license），
然后在 GitHub Desktop 的 **Repository → Repository settings → Remote** 中把远程地址设为：

```text
https://github.com/你的用户名/voxselect.git
```

再点击 **Push origin**。

---

## 4. 命令行方式（可选）

如果你更喜欢命令行：

```powershell
git remote add origin https://github.com/你的用户名/voxselect.git
git push -u origin main
```

如果使用 GitHub CLI：

```powershell
gh repo create voxselect --public --source=. --remote=origin --push
```

---

## 5. 配置仓库主页

在 GitHub 仓库页面右侧点击齿轮 **About**：

- **Description**：使用 `docs/GITHUB_ABOUT.md` 的 Short description。
- **Website**：可留空，或填写你的项目主页。
- **Topics**：复制 `docs/GITHUB_ABOUT.md` 中的 topics。
- 勾选 **Releases**、**Issues** 等需要的功能。

README 是仓库主页的主要内容，已经包含功能、安装、隐私、构建和打赏说明。
在 README 最后确认打赏区块存在，这是你的第 9 条需求。

---

## 6. 构建发布文件

在 PowerShell 中运行：

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\build.ps1
```

产物位于 `dist/`：

```text
VoxSelect-Setup-1.0.0.exe
VoxSelect-Portable-1.0.0.zip
SHA256SUMS.txt
VoxSelect-install/        （安装包源文件，不需上传）
VoxSelect-portable/       （ZIP 解压后的目录，不需上传）
```

构建脚本会先运行测试，必须看到：

```text
Passed: 10; Failed: 0
```

如果 Inno Setup 未安装，脚本会只生成便携 ZIP；安装 Inno Setup 6.7+ 后再执行一次
即可生成 `Setup.exe`。

### 安装包检查（重要）

1. 双击 `VoxSelect-Setup-1.0.0.exe`。
2. 应该**不会弹出 UAC 提权窗口**。
3. 安装路径应为 `C:\Users\<你>\AppData\Local\Programs\VoxSelect`。
4. 安装后从开始菜单运行，确认能朗读。
5. 在“应用和功能”中卸载，确认可以正常卸载。

### 便携版检查

1. 把 `VoxSelect-Portable-1.0.0.zip` 解压到一个可写文件夹。
2. 确认 `portable.marker` 存在。
3. 运行 `VoxSelect.exe`，修改一个设置，退出。
4. 确认同目录出现 `data\settings.json` 和 `data\logs`。

---

## 7. 创建 GitHub Release

### 网页方式（推荐）

1. 打开仓库页面，点击右侧 **Releases → Create a new release**。
2. **Choose a tag** 输入 `v1.0.0`，选择 **Create new tag**。
3. **Release title** 填 `VoxSelect 1.0.0`。
4. **Describe this release** 可以复制 `CHANGELOG.md` 的 1.0.0 内容，并补充：
   - 无需 UAC 的安装版；
   - 免安装便携版；
   - SHA-256 校验；
   - 已知限制（未签名、不能读取管理员窗口）。
5. 上传三个文件：
   - `VoxSelect-Setup-1.0.0.exe`
   - `VoxSelect-Portable-1.0.0.zip`
   - `SHA256SUMS.txt`
6. 点击 **Publish release**。

### GitHub CLI 方式

```powershell
gh release create v1.0.0 `
  "dist/VoxSelect-Setup-1.0.0.exe" `
  "dist/VoxSelect-Portable-1.0.0.zip" `
  "dist/SHA256SUMS.txt" `
  --title "VoxSelect 1.0.0" `
  --notes-file CHANGELOG.md
```

---

## 8. 验证发布结果

从**未登录 GitHub 的浏览器**或另一台电脑：

1. 打开 Release 页面；
2. 下载两个安装包；
3. 核对 SHA-256：

```powershell
Get-FileHash .\VoxSelect-Setup-1.0.0.exe -Algorithm SHA256
Get-FileHash .\VoxSelect-Portable-1.0.0.zip -Algorithm SHA256
```

与 `SHA256SUMS.txt` 对比。

4. 运行便携版；
5. 运行安装包并确认无 UAC；
6. 测试默认快捷键 Ctrl+Alt+S / Ctrl+Alt+X；
7. 打开“关于 → 诊断”，确认日志可打开；
8. 确认“更新”页面显示“尚未配置”是正常的，除非你已替换 `Branding.cs` 中的仓库信息。

---

## 9. 更新检查和自动更新的说明

VoxSelect 的更新功能只做两件事：

1. 请求 GitHub Releases API；
2. 如果发现新版本，打开 Release 页面让用户手动下载。

它**不会自动下载或执行安装包**。这是出于安全考虑，也是当前版本的明确限制。
如果你未来加入自动更新，必须先实现代码签名校验和 SHA-256 校验，并在
`SECURITY.md` 中更新威胁模型。

发布新版本时：

1. 修改 `VoxSelect.csproj`、`Branding.cs`、`CHANGELOG.md` 的版本号；
2. 重新运行构建脚本；
3. 创建新 tag（如 `v1.0.1`）；
4. 上传新的安装包、便携 ZIP 和校验文件。

---

## 10. 配置打赏

1. 开通 GitHub Sponsors 或选择 Ko-fi/爱发电等平台；
2. 把真实链接写入：
   - `src/VoxSelect/Core/Branding.cs` 的 `DonateUrl`
   - `README.md` 和 `README.zh-CN.md` 的“支持 VoxSelect”段落
   - `docs/GITHUB_ABOUT.md`
3. 重新构建并发布，否则 About 页面仍显示旧链接；
4. 点击“关于 → 打赏”测试能打开浏览器。

GitHub 仓库简介（About）是纯文本，建议在 Description 末尾加一句：

```text
Support: https://github.com/sponsors/你的用户名
```

完整打赏区块放在 README 末尾即可。

---

## 11. 代码签名（强烈建议，但可选）

未签名的 exe 会触发 SmartScreen“未知发布者”。要消除它，需要购买代码签名证书
（OV/EV），然后：

```powershell
signtool sign /fd SHA256 /tr http://timestamp.digicert.com /td SHA256 `
  /f your-cert.pfx /p $env:CERT_PASSWORD `
  dist\VoxSelect-install\VoxSelect.exe
```

先签名 exe，再编译安装包，这样安装包里的 exe 也是签名的。然后签安装包：

```powershell
signtool sign /fd SHA256 /tr http://timestamp.digicert.com /td SHA256 `
  /f your-cert.pfx /p $env:CERT_PASSWORD `
  dist\VoxSelect-Setup-1.0.0.exe
```

**不要把 `.pfx` 或密码提交到仓库。** CI 中使用 GitHub Actions Secrets。

---

## 12. 常见问题

### Q: GitHub Desktop 看不到我的文件

确认你在正确的项目根目录，且文件没有被 `.gitignore` 排除。运行
`git status --short` 检查。

### Q: 上传后仓库很大

说明误提交了 `.tools`、`bin`、`obj` 或 `dist`。从提交中移除：

```powershell
git rm -r --cached .tools dist bin obj
git commit -m "Remove build artifacts"
```

如果已经推送且包含敏感信息，使用 `git filter-repo` 清理历史，并立即更换泄露的
Token/密码。

### Q: 构建时提示脚本被禁止运行

PowerShell 默认执行策略可能禁止未签名脚本。使用：

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\build.ps1
```

这只对当前进程生效，不修改系统设置。

### Q: 安装包仍然弹 UAC

确认 `installer/VoxSelect.iss` 中：

```ini
PrivilegesRequired=lowest
```

且没有 `PrivilegesRequiredOverridesAllowed=dialog`。重新编译安装包。

### Q: 更新页面显示“尚未配置”

这是正常的占位状态。替换 `Branding.cs` 中的 `GitHubOwner` 和 `GitHubRepo`，重新构建。

### Q: 朗读没有声音

安装 Windows 语音和音频输出设备；在“朗读 → 试听”中测试；查看“关于 → 诊断”的日志。
管理员窗口中的选中内容无法读取，这是 Windows 的安全限制。

---

## 13. 发布后的维护

- 开启 GitHub **Private vulnerability reporting**；
- 给 `main` 分支加保护，要求 PR 审核和 CI 通过；
- 定期检查 Issues；
- 每次发版前执行 `docs/RELEASE_CHECKLIST.md`；
- 不要删除旧 Release，用户可能仍在使用旧版本；
- 如果更换仓库名或用户名，更新 `Branding.cs` 和所有文档链接。

---

## 14. 一页速查

```powershell
# 1. 替换占位符并检查
rg "YOUR_GITHUB_USERNAME|YOUR_" -g '!dist/**' -g '!.tools/**'

# 2. 构建和测试
powershell -ExecutionPolicy Bypass -File .\scripts\build.ps1

# 3. 提交
git add .
git commit -m "Release 1.0.0"
git push

# 4. 创建 Release 并上传 dist 中的 exe/zip/SHA256SUMS.txt
```

完成以上步骤后，你的 GitHub 仓库就具备了源码、文档、两种安装形式、CI 模板和打赏入口。
