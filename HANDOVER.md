# HANDOVER — EverythingPal（已上架 Microsoft Store）

> 给下一个 session 的交接。工作区：`C:\src\EverythingPal`
> 先读本文件 + `README.md`；`git status` 当前应干净（本 session 末尾会提交）。
>
> **状态：已发布到 Microsoft Store；Store live 1.0.3.0（2026-11-20 发布）**
> - Store 页面：<https://apps.microsoft.com/detail/9NFD76MCDRJZ>
> - 产品名 / Store ID：`EverythingPal` / `9NFD76MCDRJZ`
> - 已上架版本 **`1.0.3.0`**（多匹配回车、引号短语、设置恢复、显式排序、详情面板、取消旧搜索）
> - Gallery PR **#207 已于 2026-10-21 合并**：<https://github.com/microsoft/CmdPal-Extensions/pull/207>；等待维护者重新生成 `extensions.json` 后出现在 CmdPal Gallery（WinGet 的 msstore 源已可直接安装）。
> - 上架材料入口：`docs/store/README.md`（提交清单）、`docs/store/packaging.md`（打包/身份）、
>   `docs/store/listing.md`（商店文案）、`docs/store/certification-notes.md`（审核备注）、
>   `docs/research/platform-and-store-research.md`（CmdPal API + Store 规则的实证研究）。

## 2026-12-28 最新状态（PowerToys 0.103 兼容性复核）

- **本机 PowerToys 0.103.3551.0 / CmdPal 0.14.13551.0（host ABI 0.14.261221001）**：
  Store 版 **1.0.3.0** 在新宿主上正常加载（宿主日志 `Started extension EverythingPal…1.0.3.0… in 440 ms` /
  `Loaded 2 command(s) and 0 band(s) … in 104 ms`，无 EverythingPal 相关 Error/Exception）；
  直接运行已安装 Store 包的 `EverythingPal.exe --search-test readme` 返回 `status: Ok`。
- **0.14 宿主 ABI 相对 0.12 SDK 纯增量**：新增 `IFallbackQueryArgs` / `IFallbackCommandInvocationArgs` /
  `IFallbackCommandResult` / `IFallbackQueryHandler` / `IFallbackCommandItem3` / `HostMatchKind`
  （以及 0.102 已有的 `IDetails2` / `IFormContent2`），无删除/改名；NuGet SDK 最新仍为
  **0.12.260812002**（无 0.13/0.14 包）→ **无需更新插件、无需重编译/重打包、无需重新提交 Store**。
- **值得跟进的增强（非 0.103 强制、当前被 SDK 阻塞）**：0.103 新增并在宿主启用了 **fallback v2**
  （#51786 API、#52092 宿主分区渲染、#52096/#52097 内置文件搜索等已使用）：结果型 fallback
  作为首页独立分区，支持异步进度/取消/`LoadMore`、按 fallback 配置单次显示数量。
  本插件目前仍是 v1“N 行 FallbackCommandItem + UpdateQuery + 50ms/200ms 预算 + 状态行 Title=query”模型，
  在 0.103 上仍受支持；等 NuGet 发布 0.14 SDK 后，建议评估迁移为单个 `FallbackResultsItem` 分区。
  需同时设计旧宿主（PowerToys 0.102 / CmdPal 0.13）兼容与 fallback 设置 Id 迁移。
- 评估报告：`docs/research/powertoys-0.103-assessment.md`（含 ABI 差异、逐 PR 影响、fallback v2 价值/阻塞、
  本机验证与未做 GUI 实测的说明）；`Directory.Packages.props` 的宿主 ABI 注释已同步为 `0.14.261221001`。

## 2026-11-20 最新状态（覆盖下方旧记录）

- **1.0.3.0 已发布并校验**：
  `artifacts/store-identity-1.0.3/EverythingPal_1.0.3.0_x64_arm64.msixbundle`
  （22,390,300 B，SHA256 `C4E71F8853BB1A7569CB5631FC16A3842FF53FF78B243AEFB97749D0EA29571D`，未签名；
  Identity `EverythingPal.EverythingPal` / `CN=A00B5A3A-58E9-4107-9446-154AD6F2B65F`；x64+ARM64，
  两份 `Tools\es.exe` 哈希分别为 `23DCD715…A3BA8ADE` / `1F4F79B6…3BA3CF6`）。
- **本轮 1.0.3.0 内容**：首页 1 行也能区分单/多匹配；`ext:pdf "Annual Report"` 等引号/组合查询改为
  ES `-search*` 原始尾部；设置重启恢复；显式排序保留 ES 顺序；详情面板 `ShowDetails=true`；
  连续输入取消旧 ES 进程且读取管道受同一 deadline 约束。
- **测试/构建**：Core **163/163**（提权）；x64 Release 构建 0 警告 0 错误；Windows harness 覆盖
  cancel / timeout / 1.4 retry / 父进程先退出但子进程占管道；已重新部署本机 dev 包做 CmdPal 实测。
- **提交材料**：`docs/store/listing.md` §13 的 1.0.3.0 中英文 What's new；
  `docs/store/certification-notes.md` §1 的 1.0.3.0 英文认证备注；`docs/store/README.md` 状态已更新。
- **已完成的发布动作**：Partner Center 更新已提交并通过认证，Store 已可升级到 **1.0.3.0**（2026-11-20）。
- **发布后待办**：设置页“保存→重启→再打开”和首页其余矩阵的 UI 点击可留作下次人工冒烟；
  可选更新 CmdPal Gallery/WinGet 的版本信息。

## 当前状态（2026-10-22 复核；下方“发布前打磨”为 2026-10-20 记录）

- **2026-10-22 PowerToys 0.102 兼容性复核**：本机 PowerToys **0.102.2933.0** / CmdPal **0.13.12934.0**（host ABI **0.13.261020004**，旧值 0.13.261013002）下，现有 Store **1.0.2.0** 实测正常加载与工作（宿主日志 `Started extension EverythingPal…` / `Loaded 2 command(s)`；扩展日志 fallback `Ok`）。0.13 宿主 ABI 相对 0.12 SDK **纯增量**（只新增 `IDetails2`/`IFormContent2`，无删除/改名），且 NuGet 上仍无 0.13 SDK 包 → **无需更新插件、无需重编译/重打包、无需重新提交 Store**。评估报告：`docs/research/powertoys-0.102-assessment.md`；证据笔记：`docs/research/notes/powertoys-0.102-cmdpal.md`、`docs/research/notes/everythingpal-api-audit.md`、`docs/qa/notes/powertoys-0.102-runtime.md`。

- **2026-11-02 文档补充（未改代码、未重打包、未改 Store 文案）**：新增「拼音搜索」说明——扩展本身不含
  拼音引擎，查询由 Everything 求值：**Everything 1.5 其实内置拼音**（默认关闭；*选项 → 高级* 的
  `pinyin`/`pinyin_type`，或查询级 `pinyin:`/`pinyin-quan:`/`pinyin-jian:` 修饰符），Everything 1.4
  则建议用户自行搭配 [IbEverythingExt（EvEx）](https://github.com/Chaoses-Ib/IbEverythingExt)（x64、
  1.4≤1.4.1.1026 或 1.5 插件模式；1.5.0.1423b 上 EvEx 未验证）。本机实测 Everything **1.5.0.1423b** + ES 1.1.1.39：
  `pinyin-quan:nihaoshijie`/`pinyin-jian:nhsj` 命中 `你好世界测试.txt`；`pinyin=true` 时普通
  `nihaoshijie` 也命中（扩展的 `nocase:ignorews:` 会先得到空结果，再由 `SearchRetryPolicy` 用原查询重试）。
  详见 `README.md` 的 *Pinyin search* 段、`docs/store/support.md` Q16、`docs/research/notes/pinyin-search.md`。

- 源码/dev 版本 **0.2.0.0**；Store 已上架 **1.0.3.0**（2026-11-20 更新上线；Store 页面 <https://apps.microsoft.com/detail/9NFD76MCDRJZ>）。`main` 干净、CI 全绿；单元测试 **163/163**（提权跑；最后一次全绿记录 2026-11-20）。
- 已完成一轮“发布前打磨”（用户明确要求不要急着上架）：
  - **真实文件类型图标**（SHGetFileInfo + 每扩展名缓存 PNG；页面与主页 fallback 行都有），
    不再用笼统的文件夹/文件字形。图标类：`src/EverythingPal/Services/ShellIconProvider.cs`。
  - **中英双语**（跟随系统 UI 语言，`EVERYTHINGPAL_LANG` 可强制）：`Resources/Strings*.resx` +
    `Localization/Strings.cs`，95 个键，en/zh 键集一致（有测试）。
  - **About 页不再出现 GitHub 用户名**：`Package.appxmanifest` 的
    `<Properties><PublisherDisplayName>` 改为 `EverythingPal`（CmdPal 的 About 卡只读这个字段；
    `Identity/@Publisher` 不显示）。
  - **回退命令三行可辨认**：每行 `DisplayTitle` 为「Everything 搜索（第 N 行）」；三行=三个
    `FallbackCommandItem`（CmdPal 的 fallback 模型就是一行一个命令，没有多行 API）。主页 fallback
    延迟改为 50 ms（宿主对 inline fallback 有约 200 ms 预算），并先写 Title 再异步升级图标。
  - **无参启动诊断对话框**（`Ui/LaunchDialog.cs`，Win32 MessageBox）：开始菜单点开不再“死掉”，
    显示 PowerToys/Everything/es.exe 检测结果、版本、日志路径，可一键打开 Command Palette。
  - **智能匹配（1.0.1.0）**：单 token 查询自动加 `nocase:ignorews:`，`term1` 可匹配 `Term 1`；失败回退原查询；排序忽略空白；高级 Everything 语法原样传递。\n  - **Core 正确性**：空结果不再显示空白列表（`SearchOutcomeMapper`）；盘符根 `D:` 有标题；
    Everything.exe 发现支持自定义安装目录（注册表 App Paths/Uninstall、运行中进程、PATH——本机
    `C:\Apps\Everything` 已验证）；es.exe 路径按配置缓存。
  - **自包含打包**：`scripts/pack-store.ps1` 用 `dotnet publish --self-contained -p:PublishTrimmed=true`
    产 x64+ARM64 未签名 `.msixbundle`（干净 Store 机器无需装 .NET）。`deploy.ps1` 也改为自包含，
    用于本地签名安装/E2E。
  - 图标资源重做为多 scale（`scripts/generate-icons.py`，37 个 PNG，含 300×300 商店图标）。

## 产物 / 已核实

- **Partner Center 已注册（2026-10-20）**，产品名 **EverythingPal**，Product identity：
  - `Package/Identity/Name` = `EverythingPal.EverythingPal`
  - `Package/Identity/Publisher` = `CN=A00B5A3A-58E9-4107-9446-154AD6F2B65F`
  - `Package/Properties/PublisherDisplayName` = `EverythingPal`
  - Store ID = `9NFD76MCDRJZ`；商店链接 `https://apps.microsoft.com/detail/9NFD76MCDRJZ`
  - PFN = `EverythingPal.EverythingPal_33w78pmn50ga4`（换到 Store 身份后 CmdPal 的旧 dev PFN 设置会重置）
- **已发布的 Store 更新包（未签名，Store 身份）**：
  `artifacts/store-identity-1.0.3/EverythingPal_1.0.3.0_x64_arm64.msixbundle`
  size 22,390,300 B，SHA256 `C4E71F8853BB1A7569CB5631FC16A3842FF53FF78B243AEFB97749D0EA29571D`
  （x64/ARM64 各 ~10.8/10.5 MB；`manifests/` 为解包证据）。
  前一版 1.0.2.0 为 `artifacts/store-identity-1.0.2/EverythingPal_1.0.2.0_x64_arm64.msixbundle`
  （22,351,336 B，SHA256 `DC5D9530B1051303D63FE89823CA343500FA0226E5F41653C471E2A3D7AE378F`）。
  生成命令（版本号按需改）：
  ```powershell
  pwsh -File scripts/pack-store.ps1 -Version 1.0.3.0 `
    -IdentityName "EverythingPal.EverythingPal" `
    -Publisher "CN=A00B5A3A-58E9-4107-9446-154AD6F2B65F" `
    -PublisherDisplayName "EverythingPal" -DisplayName "EverythingPal" `
    -OutputDir "artifacts\store-identity-1.0.3"
  ```
  注意 `-DisplayName EverythingPal` 是必须的：Store 会拒绝“未预留的 Properties/DisplayName”，
  所以 Store 包内显示名用预留产品名 EverythingPal（dev 包仍是 Everything Search）。
- **1.0.3.0 的新内容**：多匹配回车、引号短语、设置恢复、显式排序、详情面板、取消旧搜索。
- **1.0.2.0 的历史内容**：主页 fallback 行对应多条结果时，回车打开完整结果页（单条仍直接打开，右键可「查看全部结果」）。
- 另有 **dev 包**（`EverythingPal_0.2.0.0_x64__b32a3jmekh2ja`，`CN=czz404`）用于本机 CmdPal 验证，
  不要上传；Store 身份包不要在本机签名安装（Publisher 不匹配 dev 证书）。
- 本机已安装验证：`EverythingPal_0.2.0.0_x64__b32a3jmekh2ja`（Developer 签名，自包含）。
  CmdPal 中：命令页、主页 fallback 均可见，真实图标（.lnk 箭头、文件夹、zip 图标）已确认。
  **主页 fallback 默认 1 行**（可 0–5）：为了和旧的两个 Everything 插件（lin-ycv ECP、goucey
  EverythingExtension 都只注册一个 fallback item）一致，设置页默认只出现一个开关；多行是可选设置。
- 打包校验（脚本自动）：自包含 runtime、PE arch、zh-Hans satellite、GDI/System.Drawing、
  Tools\es.exe、LICENSE + THIRD-PARTY-NOTICES、无 PDB、无 AppxSignature（unsigned）、
  bundle 两架构同 identity、Windows.Desktop-only、`en-US`+`zh-Hans` 资源语言。
- `docs/store/screenshots/` 下为最终商店截图（QA 采集，≥1366×768；提交前按 listing.md 复核）。

## 上架还差什么（按顺序）

1. **Partner Center 注册 + 预留应用名**（个人开发者注册费已取消、免费；仍需 Microsoft 账户/身份验证）：拿到 `Package/Identity/Name`、
   `Package/Identity/Publisher`（`CN=<GUID>`）、`Package/Properties/PublisherDisplayName`、Store ID。
   当前源码里的 `Identity Name=EverythingPal / Publisher=CN=czz404` 只是 dev 身份，**不要**直接提交。
2. **用 Store 身份重打**（不改进源码 manifest）：
   ```powershell
   pwsh -File scripts/pack-store.ps1 -Version 1.0.0.0 `
     -IdentityName "<PartnerCenter Name>" -Publisher "CN=<GUID>" `
     -PublisherDisplayName "<Partner Center 的 PublisherDisplayName>"
   ```
   注意 Partner Center 版本规则：**第一段不能为 0**（Store 提交用 1.0.0.0；之后每次递增第三段），
   第四段必须 0。脚本对 major=0 + Store 身份会硬报错。
3. **公开支持/隐私 URL**：✅ 已解决——仓库已转 public：
   - 隐私政策：https://github.com/czz404/EverythingPal/blob/main/docs/store/privacy-policy.md
   - 支持：https://github.com/czz404/EverythingPal/issues
4. **`unvirtualizedResources`：✅ 已移除并实测通过**。manifest 现在只有 `runFullTrust`；两条
   `desktop6:*WriteVirtualization` 也已删除。删除后已装包实测：命令页搜索（es.exe 的 `%TEMP%`
   JSON 导出）、主页 fallback、图标、日志写入 `%LOCALAPPDATA%\EverythingPal\Logs` 全部正常。
   认证时只需解释 `runFullTrust`（打包 COM server 必需）。
5. **提交认证**：上传未签名 bundle（Store 重签）；Submission options 解释 `runFullTrust`；
   列表按 `docs/store/listing.md`；Notes for certification 用
   `docs/store/certification-notes.md` 的英文短版（PowerToys + Everything 前提、Win+Alt+Space 测试步骤、
   fallback 开启方法、无网络）。审核通常 1–3 个工作日。
6. **发布后**：PFN 会从 `EverythingPal_b32a3jmekh2ja` 变 Partner Center 的 PFN → CmdPal 里该扩展的
   per-fallback 开关/pin/alias 等设置会丢（settings 以 ProviderId=PFN!ExtensionId 为键），发版说明里写清。
7. **让扩展可被发现**：CmdPal 0.13 设置里有内置 **Gallery/库**（Settings → Extensions → Gallery，
   由 `microsoft/CmdPal-Extensions` 社区目录 + WinGet 提供），可以浏览/安装 WinGet 或 Microsoft Store
   上架的扩展。因此**Store 上架后**把本扩展提交到 <https://github.com/microsoft/CmdPal-Extensions>
   （Profile/提交 PR）即可出现在库里；WinGet 发布可选但推荐（库的安装走 WinGet）。

## 重跑验证

```powershell
$env:PATH = "C:\Program Files\dotnet;C:\Program Files\GitHub CLI;" + $env:PATH
cd C:\src\EverythingPal

# 单测（必须提权；非提权 testhost 会 Win32Exception(5)）
#   Start-Process -Verb RunAs cmd /c "dotnet test ... > log 2>&1"
dotnet test tests\EverythingPal.Core.Tests\EverythingPal.Core.Tests.csproj

pwsh -File scripts\pack-store.ps1                    # ~20s（冷）/ 8s（热），产 artifacts/store/*.msixbundle
pwsh -File scripts\verify-build.ps1                  # 独立校验（测试/包/无头搜索），报告 docs/qa/verification.md
pwsh -File scripts\deploy.ps1 -Configuration Release -RestartCmdPal   # 本机自包含签名安装 + 重启 CmdPal
pwsh -File scripts\capture-screenshots.ps1 -Mode page -Queries Sample -SelectFirst -Backdrop -Names 01-search-page
pwsh -File scripts\capture-screenshots.ps1 -Mode home -Queries Sample -SelectFirst -Backdrop -Names 02-home-inline
```

## 环境 / 沙箱怪癖（本机）

- Windows 11 26H1 build 28000.3231 (x64)；PowerToys 0.103.3551.0 / CmdPal 0.14.13551.0（host ABI 0.14.261221001）；
  SDK 引用 `Microsoft.CommandPalette.Extensions` 0.12.260812002（NuGet 最新稳定，和 host ABI 兼容）。
- PATH 里要手动前置 `C:\Program Files\dotnet`、`C:\Program Files\GitHub CLI`（DSH 继承的是安装前 PATH）。
- DSH 沙箱：**从 workspace 路径直接跑发布产物时 es.exe 会 `Error 5: Failed to create output file`**
  （临时文件写不进去的沙箱怪癖）；把 self-contained publish 复制到 workspace 之外
  （例如 `C:\src\EverythingPal-publish`）再跑 `dotnet EverythingPal.dll --search-test readme`
  就正常（本 session 已验证 status Ok）。CmdPal 拉起的已安装扩展不受影响。
- 非提权 `dotnet test` 的 testhost 会 `Win32Exception(5)`；用
  `Start-Process -Verb RunAs cmd /c "dotnet test ... > log 2>&1"`。
- 有火绒，可能拦截隐藏窗口的 powershell/cmd；被拦时交给用户手动执行。
- 2026-11-02 观察：从 workspace 路径直接运行 `artifacts\es\{x64,arm64}\es.exe` 查询本机 Everything 会
  `Error 7: Unable to send IPC message or bad IPC reply`（`-debug` 显示 `CreateFile failed 5`）；把同一
  `es.exe` 复制到 `%TEMP%` 再运行即可正常查询（JSON 仍可导出到 workspace）。疑似沙箱/安全软件对
  workspace 路径进程的 IPC 限制，**与产品无关**（Store 包内 es.exe 由 CmdPal 拉起，不受影响）；
  做无头验证时按此方式绕开即可。
- `dotnet publish` 必须加 `-p:EnableMsixTooling=false`（否则 MSB3030 缺 EverythingPal.pri）和
  `-p:PublishProfile=`（否则 NETSDK1198）；脚本已处理。
- 安装/本地签名：dev 证书 `CN=czz404` 在 `Cert:\LocalMachine\TrustedPeople`；Store 版不需要。
  仍是 `Add-AppxPackage` 安装（不要用 `-Register` 松目录，COM server 会 CO_E_WRONG_SERVER_IDENTITY）。

## 用户偏好 / 决策

- **不要署名**：CmdPal 设置页 About 不显示个人 GitHub 用户名；发布者显示名 = `EverythingPal`。
- 界面中英双语、跟随系统；商店列表中文为主 + 英文。
- 上架前先把本体打磨好（本 session 的主线）；Store 身份/隐私 URL 等留到 Partner Center 阶段。
- 扩展名界面用中文；包名 `EverythingPal`；`es.exe` 由构建自动从 voidtools/ES 下载并打包。
- 之前已卸载 VictorLin ECP 插件，只保留本插件。

## 代码结构

```
src/EverythingPal/                 扩展（MSIX、COM server、页面/命令/设置、图标、i18n、启动对话框）
src/EverythingPal.Core/            纯逻辑（无 WinRT，单测覆盖）：ES 参数、JSON 解析、排序、
                                   查询规范化、es.exe/Everything 发现、退出码映射
tests/EverythingPal.Core.Tests/    67 xUnit 测试
scripts/deploy.ps1                 自包含 publish -> layout -> makeappx -> signtool -> 安装
scripts/pack-store.ps1             自包含 x64+ARM64 -> MSIX -> 未签名 Store bundle（身份参数化）
scripts/verify-build.ps1           QA 独立验证（含从 workspace 外跑无头搜索）
scripts/capture-screenshots.ps1    自动截 CmdPal 窗口（商店截图，≥1366×768）
scripts/generate-icons.py          多 scale 图标生成（Pillow）
docs/store/                        商店材料；docs/qa/ QA 报告；docs/research/ 平台研究
```






