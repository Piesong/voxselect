# GitHub 发布指南

本仓库已经完成个性化，发布账号是 **Piesong**，仓库是
`https://github.com/Piesong/voxselect`，打赏链接是
`https://ko-fi.com/piesong`。不要再把下列文件替换成占位符：

- `src/VoxSelect/Core/Branding.cs`
- `README.md` / `README.zh-CN.md`
- `docs/GITHUB_ABOUT.md`
- `installer/VoxSelect.iss`
- `.github/FUNDING.yml`

完整的构建、测试、GitHub Release、Microsoft Store/MSIX、代码签名和后续改进流程，请看：

**[VoxSelect 1.1 发布与后续改进说明书](V1.1_RELEASE_AND_IMPROVEMENT_GUIDE.md)**

## 最短发布流程

```powershell
# 1. 构建和测试
powershell -ExecutionPolicy Bypass -File .\scripts\build.ps1

# 2. 检查版本、测试结果、SHA256SUMS
Get-Content .\dist\SHA256SUMS.txt

# 3. 提交并打标签
git status --short
git add .
git commit -m "Release VoxSelect 1.1.0"
git tag -a v1.1.0 -m "VoxSelect 1.1.0"
git push origin main
git push origin v1.1.0

# 4. 创建 Release（或使用 GitHub Desktop / 网页）
gh release create v1.1.0 `
  .\dist\VoxSelect-Portable-1.1.0.zip `
  .\dist\VoxSelect-Setup-1.1.0.exe `
  .\dist\SHA256SUMS.txt `
  --title "VoxSelect 1.1.0" --notes-file .\CHANGELOG.md
```

## 重要边界

- Microsoft Store 在入库时签名 MSIX；上传的是**未签名**商店包。
- 商店签名包由 Store 交付，不能作为普通 GitHub 安装包重新分发。
- GitHub 的 MSIX 应使用**单独的 sideload 身份**和公共代码签名证书。
- 更新清单只校验 SHA-256 和签名，仍然只打开 Release 页面，不自动执行。
- 不提交 `dist/`、`.tools/`、`*.pfx`、私钥、`settings.json`、日志。

详细步骤、身份参数、签名命令和常见问题以
[V1.1_RELEASE_AND_IMPROVEMENT_GUIDE.md](V1.1_RELEASE_AND_IMPROVEMENT_GUIDE.md) 为准。
