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

## 待办

以下修复已进入 `main`，但**尚未发布**；Microsoft Store 仍为 1.0.3.0。等后续积累更多更新内容后，再统一准备维护版本（版本号待定，原计划为 1.0.4）。详见 [PowerToys 0.103 评估报告](docs/research/powertoys-0.103-assessment.md)。

- **回退行独立 ID 修复（已完成，未发布）**：跨 COM 边界暴露每个主页回退行自己的 `IFallbackCommandItem2.Id`，让逐行开关、「包含在全局结果中」和回退排序使用稳定 ID。升级后用户可能需要检查原有回退行设置。
- **冷启动首页刷新修复（已完成，未发布）**：同步写入 pending 标题，让冷启动后首次零匹配查询也能显示状态行；多行模式下移除多余占位行。
- **「在资源管理器中显示」修复（已完成，未发布）**：以原始参数 `/select,"路径"` 调用 Explorer，修复文件夹名含空格时误打开「文档」而不是定位到真实位置的问题。
- **发版前验证**：用 Store 身份打包后，验证逐行开关、全局显示、排序、旧设置衔接与重载持久化，以及冷启动零匹配/有匹配、快速删改和 1/3/5 行主页显示。
- **评估 fallback v2（官方 SDK 发布后）**：考虑把主页结果迁移到 `FallbackResultsItem`；需权衡独立分区位于全局结果之后带来的排名变化、旧宿主兼容和设置迁移。
- **可选、低优先级**：等 SDK 支持后评估用 Adaptive Cards / `IDetails2` 展示更丰富详情，以及跟进其他宿主新能力。

## 开发

需要 .NET 10 SDK、Windows SDK 10.0.26100 和开发者模式。

```powershell
dotnet test tests\EverythingPal.Core.Tests\EverythingPal.Core.Tests.csproj -c Release -p:Platform=x64
pwsh -File scripts\deploy.ps1 -Configuration Release -RestartCmdPal
```

[反馈问题](https://github.com/czz404/EverythingPal/issues) · [打包指南](docs/store/packaging.md) · [MIT 许可证](LICENSE) · [第三方声明](THIRD-PARTY-NOTICES.md)
