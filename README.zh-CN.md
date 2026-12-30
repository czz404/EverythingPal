# EverythingPal

[English](README.md) · **简体中文**

在 PowerToys 命令面板里用 Everything 搜索本机文件和文件夹。按回车打开选中的结果，右键可以复制路径，或在文件资源管理器中定位文件。

## 快速开始

1. 在 PowerToys 设置中启用「命令面板」，并确认 [Everything](https://www.voidtools.com/zh-cn/downloads/) 1.4 或 1.5 正在运行。
2. [从 Microsoft Store 安装 EverythingPal](https://apps.microsoft.com/detail/9NFD76MCDRJZ)。支持 Windows 10（2004 及以上版本）和 Windows 11，适用于 x64 和 ARM64。
3. 按 **Win + Alt + 空格**，输入并选择「Everything 搜索」，再输入文件名即可看到结果。例如，用 `ext:pdf "Annual Report"` 可以找到文件名中含有「Annual Report」的 PDF。

## 直接在主页搜索

打开「命令面板设置 → 扩展 → Everything 搜索 → 回退命令」，启用结果并勾选「包含在全局结果中」。之后就可以直接在主页输入文件名。

主页默认显示一行。在这一行按回车，只有一个匹配时会打开文件或文件夹，有多个匹配时会打开完整列表。右键「Everything 搜索」并打开设置，可以调整排序、结果上限和主页行数。修改行数后，重新加载扩展即可生效。

## 拼音搜索

在 Everything 1.5 中，用首字母 `pinyin-jian:nhsj` 或全拼 `pinyin-quan:nihaoshijie` 都能找到「你好世界测试.txt」。全局设置和 Everything 1.4 的适用条件见[拼音搜索说明](docs/research/notes/pinyin-search.md)。

## 发布状态

**1.0.5.0 已于 2026-12-30 通过认证并在 Microsoft Store 上架**。本次更新包含：

- **并发回退搜索安全**：每次搜索都有独立版本并按顺序发布，旧查询不能再覆盖新结果的标题、主命令、右键菜单、图标或共享页面，避免快速切换查询后打开旧文件。
- **相同查询刷新**：清空搜索框后再次粘贴同一个关键词会重新搜索，新建或重命名的文件可以正确反映，不再沿用旧结果。
- **文件夹资源管理器修复**：文件夹路径也始终显式加引号，修复名称含英文逗号且无空格时「在资源管理器中显示」误开「文档」。
- 无能力变更：仍只声明 `runFullTrust`，无网络能力，不收集数据。

1.0.5.0 验证：Core 测试 **184/184**，x64 与 ARM64 Release 构建 0 警告 0 错误；隔离并发/同词复测通过，并完成了 Store 1.0.5.0 真实界面回归。回归中还发现盘符根目录的「在资源管理器中显示」边界问题，已在 `main` 修复，将随下一次维护版本发布。

详见 [PowerToys 0.103 评估报告](docs/research/powertoys-0.103-assessment.md)。

## 待办

- **在下一维护版本发布盘符根目录修复（当前计划 1.0.6.0）**：Store **1.0.5.0** 对盘符根目录（如 `E:\`）执行「在资源管理器中显示」时仍会打开「文档」。修复已在 `main`（`ExplorerArguments.OpenFolder` 现在只保留一个末尾分隔符，不再双写），但尚未包含在 Store 1.0.5.0 包中；需要在下一版本重新打包并提交。
- **评估 fallback v2（官方 SDK 发布后）**：考虑把主页结果迁移到 `FallbackResultsItem`；需权衡独立分区位于全局结果之后带来的排名变化、旧宿主兼容和设置迁移。
- **可选、低优先级**：等 SDK 支持后评估用 Adaptive Cards / `IDetails2` 展示更丰富详情，以及跟进其他宿主新能力。

## 开发

需要 .NET 10 SDK、Windows SDK 10.0.26100 和开发者模式。

```powershell
dotnet test tests\EverythingPal.Core.Tests\EverythingPal.Core.Tests.csproj -c Release -p:Platform=x64
pwsh -File scripts\deploy.ps1 -Configuration Release -RestartCmdPal
```

[反馈问题](https://github.com/czz404/EverythingPal/issues) · [打包指南](docs/store/packaging.md) · [MIT 许可证](LICENSE) · [第三方声明](THIRD-PARTY-NOTICES.md)
