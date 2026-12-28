# PowerToys 0.103 更新评估 — EverythingPal 是否需要更新

> 评估日期：2026-12-28（Asia/Shanghai）
> 结论：**PowerToys 0.103.3551.0（CmdPal 0.14.13551.0）没有破坏本插件；现有 Store 版 1.0.3.0 不需要更新、重编译、重打包或重新提交 Store。**
> 本机新宿主已正常加载 Store 1.0.3.0；已安装包的无头搜索返回 `status: Ok`。
> 但 0.103 新增并启用了 **fallback v2（结果型 fallback）**，这是与本插件核心体验最相关的一次 API 演进：**现在因 NuGet SDK 未发布而无法采用，等 SDK 发布后值得评估迁移**，它可把首页“多行 v1 fallback”改为由宿主单独分区的异步结果列表。

## 1. 事实核对（本机实测 + 官方发布）

| 项 | 0.102 时（项目记录） | 本次实测（2026-12-28） |
|---|---|---|
| PowerToys | 0.102.2933.0 | **0.103.3551.0**（`%LOCALAPPDATA%\PowerToys\PowerToys.exe` ProductVersion；官方 release `v0.103.3551`） |
| CmdPal 宿主包 | `Microsoft.CommandPalette_0.13.12934.0_x64__8wekyb3d8bbwe` | **`Microsoft.CommandPalette_0.14.13551.0_x64__8wekyb3d8bbwe`** |
| host ABI | `0.13.261020004` | **`0.14.261221001`**（`BuildInfo.xml` 的 `SemanticVersion`；`Microsoft.CommandPalette.Extensions.dll` ProductVersion 一致） |
| 宿主 winmd | 14,848 B | **26,424 B**（SHA256 `20052C7F…C11D314`） |
| 扩展 SDK（NuGet） | `Microsoft.CommandPalette.Extensions` 0.12.260812002 | **不变；仍是 NuGet 最新（含预发布）**，无 0.13/0.14 包 |
| EverythingPal Store | 1.0.3.0 | 不变（PFN `EverythingPal.EverythingPal_33w78pmn50ga4`） |

官方发布：<https://github.com/microsoft/PowerToys/releases/tag/v0.103.3551>。

## 2. 结论先行：需要改什么？

| 类别 | 结论 |
|---|---|
| 兼容性 | **无需改代码**。宿主 ABI 从 0.13 到 0.14 只新增 fallback v2 的 6 个类型/枚举（相对 0.12 SDK 累计新增 8 个，另 2 个 0.102 已有），无删除/改名；本插件只使用 0.12 SDK 已有的稳定子集。 |
| 必须升级 SDK？ | **否，而且目前也升不了**。0.103 新增接口只存在于宿主 winmd 与 PowerToys 源码；NuGet 最新仍为 0.12.260812002。 |
| 必须重打包/重新上架？ | **否**。宿主与扩展是两个独立 MSIX 包；0.103 没有要求扩展重新提交，也没有改变激活方式或权限要求。 |
| 自动受益 | 搜索稳定性、fallback 刷新/排序、图标/菜单/详情渲染等宿主修复对现有插件自动生效。 |
| 需要跟进的增强 | **fallback v2**：0.103 已实现并在内置“文件搜索”中启用；与本插件首页结果高度匹配，但需等 SDK 发布后再评估迁移。 |

## 3. ABI 差异：严格超集

对 `C:\Program Files\WindowsApps\Microsoft.CommandPalette_0.14.13551.0_x64__8wekyb3d8bbwe\Microsoft.CommandPalette.Extensions.winmd` 与 NuGet 0.12.260812002 的 `winmd` 按类型/成员逐一比对：

- 宿主相对 SDK **只增不删**：新增条目全部是新增类型及其成员，原有接口/属性/方法无一删除或改名。
- 新增类型（均在 `Microsoft.CommandPalette.Extensions` 命名空间）：
  - `HostMatchKind`（枚举：`None`、`Regex`）
  - `IFallbackQueryArgs`（`Query`、`QueryId`、`RequestedItemCount`、`LanguageTags`）
  - `IFallbackCommandInvocationArgs`
  - `IFallbackCommandResult`（`Query`、`QueryId`、`Items`、`HasMoreItems`、`LoadMoreItemsAsync`）
  - `IFallbackQueryHandler`（`QueryAsync`）
  - `IFallbackCommandItem3`（`Name`、`TitleTemplate`、`SubtitleTemplate`、`MatchKind`、`MatchValue`、`QueryHandler`、`CreateCommand`）
  - `IDetails2`（`GetContent`，0.102 已出现）
  - `IFormContent2`（`SubmitAction`，0.102 已出现）
- 结论：0.14 宿主继续完整提供 0.12 SDK 的所有旧接口；按 0.12 SDK 编译的扩展二进制可直接加载。

PowerToys 0.103 把整套 PowerToys 迁到了 .NET 11，但 **CmdPal 扩展是独立进程、由本插件自包含发布 .NET 10 运行时**，两者只通过 COM/WinRT 通信，宿主运行时升级不影响本插件；本机加载日志已印证。

## 4. 0.103 的 CmdPal 更新逐项影响

### 4.1 与新功能/新 API 有关的

| 0.103 更新 | PR | 与本插件的关系 / 需要改吗 |
|---|---|---|
| fallback v2 API（结果型 + 被动型 fallback） | #51786 | **仅 API/Toolkit**：新增 `IFallbackCommandItem3` / `IFallbackQueryHandler` / `IFallbackCommandResult` / `FallbackResultsItem` / `FallbackPassiveItem` / `FallbackQueryResult`。本插件未使用（SDK 0.12 也没有）。属于**可选升级机会**，见第 5 节。 |
| 宿主渲染 v2 fallback：每个结果型 fallback 独立分区 | #52092 | 0.103 起首页可用“提供者分区”展示异步结果（分隔符标题取 fallback 的 `DisplayTitle`/扩展名），支持进度快照、取消、`LoadMore`。本插件仍是 v1 fallback，不走这条路径，**无需改**。 |
| Windows 索引“文件搜索”改用 v2 fallback；PowerToys 模块命令也改用 | #52096、#52097 | 首页现在会直接出现 Windows 索引文件、设置、PowerToys 命令分组（release highlights 的 “Improved file search”）。这是宿主内置能力；本插件 v1 fallback 仍可使用，但首页会多出内置文件来源，**属产品竞争/定位考虑，不是兼容问题**。 |
| Fluent 风格 Adaptive Cards（图表、仪表、进度条、徽章、图标） | #51205、#51208–#51210、#51219、#51222 | 宿主/Adaptive Cards 渲染新增；本插件不使用 Adaptive Cards / `IContent` 详情，**无需改**（将来若用 `IDetails2` 展示富媒体，可等 SDK 发布后另做）。 |
| Tray menu（托盘菜单可固定命令/页面） | #51689、#51690 | 宿主新增托盘浮窗与设置，没有扩展 SDK 变更；扩展命令/页面由宿主通用 pin 机制管理，**无需改**。 |
| Dock 页面独立 flyout、Mica 背景、多行搜索框 | #51092、#51470、#52128 | 纯宿主 UI/设置；本插件不实现 dock band、不自定义搜索框，**无需改**。 |
| 返回首页时保留搜索文本 | #52090 | 宿主行为；本插件 fallback 对相同 query 幂等（`_query` 去重），返回首页不会重复开搜，**无需改**。 |

### 4.2 搜索稳定性/排序修复（宿主侧净收益）

| 更新 | PR | 与本插件的关系 |
|---|---|---|
| 修复顶层查询卡死/快速输入时结果丢失或卡住、后台更新丢结果 | #51599、#51944、#51945、#52445 | 宿主查询/刷新管线修复。本插件搜索页与 fallback 都是异步更新 + `RaiseItemsChanged`，直接受益；兼容性无变化。 |
| fallback 刷新不再推迟用户输入的结果发布（优先级刷新） | #51945 | 本插件 fallback 每键最多一次 ES 查询并异步填标题；此前依赖约 200 ms 预算，宿主修复减少了“fallback 晚到拖慢首页结果”的可能；**无需改**。注意 0.103 的 `FallbackItemSlowTimeout` 仍是 **200 ms**（v1 fallback 仍走该模型），所以源码注释继续成立。 |
| 不再因结果为空的标题过滤而丢掉本轮已选中的 fallback 行 | #51944 | 宿主渲染修复，**净收益**。 |
| fallback 身份与排序按 provider 限定，修复不同提供者 Id 冲突 | #51625 | 0.103 新增 provider 限定的 `FallbackKey` 并**兼容迁移**旧的按 Id 保存的 fallback 排序/开关设置。本插件每行 Id 本来就唯一（`czz404.everythingpal.fallback.{index}`），既有开关与 pin/alias 保留；**无需改**。 |
| 排序：扩展名权重不再无条件叠加到已匹配标题/副标题的命令 | #51588 | 顶层命令排序微调；本插件首页 fallback 仍按标题/副标题匹配 + 排名得分，状态行把 query 写进 Title 的变通仍有效；**无需改**。 |
| 页面操作/状态消息/空嵌套页/命令栏刷新 | #51998、#52250、#52457、#52482 | 宿主页面框架修复；本插件 `DynamicListPage` 的加载/状态列表自动受益，**无需改**。 |
| Awake 等内置命令执行后关闭面板（`CommandResult.Dismiss`） | #52310 | 本插件 `OpenItemCommand` / `RevealInExplorerCommand` 等本来就返回 `CommandResult.Dismiss()`，无需跟随。 |

### 4.3 为什么现有 v1 fallback 仍正常工作

对照 `v0.103.3551` 的 CmdPal 源码（`src/modules/cmdpal/Microsoft.CmdPal.UI.ViewModels/`）：

- `TopLevelFallbackViewModel`：只有当对象实现 `IFallbackCommandItem3` 时才标为 v2；否则 `IsFallbackV2 == false`，仍按 v1 调用 `FallbackHandler.UpdateQuery(newQuery)`。
- `MainListPage`：v1 fallback 仍分入 `activeFallbacks`（由 `FallbackUpdateManager` 调度）并参与 `_fallbackItems` / `_globalFallbackSources` 的原有展示路径；v2 结果型 fallback 才另走 `FallbackResultQueryManager` 与独立分区。
- `FallbackUpdateManager`：`FallbackItemSlowTimeout` 仍为 200 ms；`#51945` 只是让普通刷新不再推迟用户输入的优先级刷新。
- `ProviderSettings.WithConnection`：v1 扩展 fallback 的 `IncludeInGlobalResults` 默认仍为 `false`，行为与 0.102 一致。

因此 1.0.3.0 的 N 行 `FallbackCommandItem` + `UpdateQuery` 模型在 0.103 仍受支持，只是停留在旧路径。

## 5. 值得跟进的升级：fallback v2（非 0.103 强制、当前被 SDK 阻塞）

### 5.1 0.103 提供的能力

PowerToys 0.103 的宿主源码已经完整实现 v2 fallback：

- 扩展侧（源码 0.103 的 Toolkit，**NuGet 0.12 包内不存在**）：
  - `FallbackResultsItem`：继承 `FallbackCommandItem` 并实现 `IFallbackCommandItem3`/`IFallbackQueryHandler`，子类重写 `QueryAsync(FallbackQueryArgs, CancellationToken, IProgress<IFallbackCommandResult>)`；
  - `FallbackQueryResult`：一次结果快照，包含 `Query`、`QueryId`、`Items`、`HasMoreItems` 与 `LoadMoreItemsAsync` 回调；
  - `FallbackPassiveItem`：模板型被动 fallback（`{query}` 插值、`HostMatchKind.Regex` 匹配），由宿主本地格式化，适合固定动作；本插件的文件搜索结果**不适合**被动型。
- 宿主侧（#52092，`v0.103.3551` 源码）：
  - 每个结果型 fallback 作为**独立分区**显示（`Separator(sourceTitle)` + 该来源的 `IListItem[]`），不再和 Apps/普通命令抢同一个排序列表；
  - `FallbackResultQueryManager` 在独立线程池异步调用 `QueryAsync`，同时最多 8 个并发查询；带 `queryId` 与 `CancellationToken`，过期快照会丢弃；
  - 默认首次请求 `InitialRequestedItemCount = 5` 项，用户可在 CmdPal 设置中调整该 fallback 的单次显示数量（1–100）、最小查询长度与查询延迟；
  - 通过 `IProgress<IFallbackCommandResult>` 可先给部分结果再给最终结果；`HasMoreItems` 为真时宿主显示“加载更多”并调用 `LoadMoreItemsAsync`；
  - 结果项校验：标题非空且命令为 `IInvokableCommand` 或 `IPage`；同一结果集中重复的 `command.Id` 会被跳过（分页/增量时需保证每项命令 Id 稳定唯一）。
- 内置“文件搜索”已使用该 API（#52096），说明这是 0.103 起宿主实际走的首页文件搜索路径，而非未启用的草案 API。

### 5.2 对本插件的价值

当前实现（`EverythingFallbackItem.cs`）为 v1 模型做了不少变通：

- 用 N 个 `FallbackCommandItem` 才能显示 N 行，每行一个持久化 Id；
- 依赖“50 ms 去抖 + 约 200 ms 宿主预算”的时序假设，慢机器/冷图标时可能错过首轮刷新；
- 搜索结果为空/出错时要把 query 写进 `Title` 才能通过宿主的 fallback 匹配；
- 多匹配时第一行 Enter 需要跳到完整结果页，因为 fallback 行是“一个命令一行”。

v2 结果型 fallback 可以逐一消除这些问题：

- 单个 `FallbackResultsItem` 返回一组结果，由宿主按 fallback 的 `DisplayTitle` 显示为独立分区（可设为 “EverythingPal”），多个结果天然是多个可选列表项；
- 宿主直接传 query / queryId / 期望数量 / 取消令牌，异步增量返回，不需要自己维护“每键 N 行 + 预算”的同步刷新；
- 每项可直接带自己的 `OpenItemCommand`、详情（`Details`）与 `MoreCommands`；多匹配时不必用第一行代表全部结果；
- `LoadMoreItemsAsync` 可映射到 es.exe 的 `-viewport-offset` / `-viewport-count` 分批查询（当前 Core 参数尚未使用这两个选项，迁移时需补），默认显示 5 项，用户可在 CmdPal 的 fallback 设置里调整；
- 分区展示与内置文件搜索一致，不会在 0.103 的首页新排序/分组里被挤压成普通 fallback 行。

### 5.3 为什么现在不做

1. **没有可引用的 SDK/Toolkit 包**：NuGet `Microsoft.CommandPalette.Extensions` 最新只有 `0.12.260812002`（查询日 2026-12-28）；`IFallbackCommandItem3`、`FallbackQueryResult`、`FallbackResultsItem` 均不在其中。用宿主 winmd 手写投影或内置 0.14 Toolkit 源码不适合直接进 Store 包。
2. **旧宿主兼容需要设计**：采用 v2 后代码引用 0.14 API，需决定是否继续支持 PowerToys 0.102（CmdPal 0.13）。可考虑同一对象同时实现 v1 的 `UpdateQuery` 与 v2 的 `QueryAsync` 做双路径，或明确把最低宿主版本提到 0.103；前者需要在旧宿主上实测，后者会丢失自动更新用户里的旧 PowerToys 用户。
3. **设置迁移**：目前用户可单独开关 `czz404.everythingpal.fallback.0..4` 并设置 FallbackRows。迁移为单个分区后，需要保留 `.0` 的可用开关（或新增稳定 Id 并说明），并处理旧的 `.1..4` 残留设置；`FallbackRows` 设置可由宿主的单次显示数量替代。
4. **这不是 0.103 的兼容要求**，不影响当前上架版本；可作为 0.103+ 的下一功能版本主线。

**建议**：先记录为“待 SDK 发布后评估”的增强项（优先级高于其他可选美化项）；等 NuGet 出现 0.14.x/0.13.x SDK 包，在分支中做 v2 fallback 原型与本机/旧宿主验证，再决定是否发版。

## 6. 本机验证记录

| 验证 | 结果 |
|---|---|
| 已安装 PowerToys | `%LOCALAPPDATA%\PowerToys\PowerToys.exe` FileVersion/ProductVersion `0.103.3551.0` |
| 已安装 CmdPal | `Microsoft.CommandPalette` **0.14.13551.0** x64，Publisher Microsoft Corporation |
| host ABI | `BuildInfo.xml`: `BuildVersion 0.14.2612.21001` / `SemanticVersion 0.14.261221001` / `StoreVersion 0.14.13551.0` |
| 已安装 EverythingPal | `EverythingPal.EverythingPal` **1.0.3.0** x64（Store PFN） |
| 新宿主日志（`%LOCALAPPDATA%\Microsoft\PowerToys\CmdPal\Logs\0.103.3551.0\Log_2026-12-28.log`） | `Started extension EverythingPal.EverythingPal_1.0.3.0_x64__33w78pmn50ga4 in 440 ms`；`Loaded 2 command(s) and 0 band(s) from EverythingPal... in 104 ms`；日志中无提及 EverythingPal 的 Error/Exception |
| 扩展日志（`%LOCALAPPDATA%\EverythingPal\Logs\extension.log`） | 2026-12-28 08:16 新宿主启动时 `COM server started` / `GetProvider requested: Commands`，无异常 |
| 无头搜索（直接运行已安装 Store 包 `EverythingPal.exe --search-test readme`） | `status: Ok`，返回真实 FILE/DIR 结果，exit 0 |
| GUI 实测（首页 fallback / 搜索页点击） | **未完成**：本次 CUA 对 Command Palette 的访问请求超时（未获授权），未做界面自动化；因此本轮没有截图级 UI 回归证据。宿主加载与搜索核心路径已有上述日志/无头证据。 |

## 7. 建议的后续动作

1. **当前不发版**：无需为 0.103 改代码/重打包/重新提交 Store；现有 1.0.3.0 继续使用。
2. **已顺手同步**：`Directory.Packages.props` 的宿主 ABI 注释更新为 `0.14.261221001`（仅注释，不改包版本）；`HANDOVER.md` 环境记录更新为 PowerToys 0.103.3551.0 / CmdPal 0.14.13551.0 / ABI 0.14.261221001。
3. **观察 NuGet**：`https://api.nuget.org/v3-flatcontainer/microsoft.commandpalette.extensions/index.json`；出现 0.14.x 后评估 fallback v2 原型。
4. **可选**：下次用真实界面做一次人工冒烟——在首页输入查询确认 EverythingPal v1 fallback 仍显示，并按 Enter 打开结果页；本机现有日志已证明扩展被加载，但未覆盖交互。
5. **文档定位**：0.103 首页内置文件搜索变强后，可在商店文案中继续强调 EverythingPal 的差异点（Everything 索引、高级语法、无索引限制/自定义排序/定位到 Everything 等），无需改功能代码。

## 8. 来源

- PowerToys 0.103.3551 release：<https://github.com/microsoft/PowerToys/releases/tag/v0.103.3551>
- PowerToys 源码 tag `v0.103.3551`（本机浅克隆对照）：
  - `src/modules/cmdpal/extensionsdk/Microsoft.CommandPalette.Extensions/Microsoft.CommandPalette.Extensions.idl`
  - `src/modules/cmdpal/extensionsdk/Microsoft.CommandPalette.Extensions.Toolkit/{FallbackResultsItem.cs,FallbackQueryResult.cs,FallbackPassiveItem.cs,FallbackCommandInvocationArgs.cs,FallbackQueryArgs.cs,CommandProvider.cs}`
  - `src/modules/cmdpal/Microsoft.CmdPal.UI.ViewModels/{TopLevelFallbackViewModel.cs,FallbackResultQueryManager.cs,FallbackUpdateManager.cs,FallbackSettings.cs,ProviderSettings.cs,Commands/MainListPage.cs}`
  - `src/modules/cmdpal/custom.props`（VersionMinor 13 → 14）
- 关键 PR：<https://github.com/microsoft/PowerToys/pull/51786>（fallbacks v2 API）、<https://github.com/microsoft/PowerToys/pull/52092>（宿主显示 v2 fallback）、<https://github.com/microsoft/PowerToys/pull/52096>（Indexer 使用 v2）、<https://github.com/microsoft/PowerToys/pull/52097>、<https://github.com/microsoft/PowerToys/pull/51625>、<https://github.com/microsoft/PowerToys/pull/51588>、<https://github.com/microsoft/PowerToys/pull/51944>、<https://github.com/microsoft/PowerToys/pull/51945>、<https://github.com/microsoft/PowerToys/pull/52090>、<https://github.com/microsoft/PowerToys/pull/51690>、<https://github.com/microsoft/PowerToys/pull/52128>、<https://github.com/microsoft/PowerToys/pull/52310>
- NuGet SDK 版本索引：<https://api.nuget.org/v3-flatcontainer/microsoft.commandpalette.extensions/index.json>
- 本机宿主路径：`C:\Program Files\WindowsApps\Microsoft.CommandPalette_0.14.13551.0_x64__8wekyb3d8bbwe\`（`BuildInfo.xml`、`Microsoft.CommandPalette.Extensions.{dll,winmd}`）
- 项目内对照：`src/EverythingPal/Commands/EverythingFallbackItem.cs`、`EverythingPalCommandsProvider.cs`、`Pages/EverythingPalPage.cs`、`Directory.Packages.props`

> 说明：`docs/research/platform-and-store-research.md`（2026-10-20）中“没有 API 让一个 fallback 返回多行”的结论在 0.103 之前成立；自 0.103 / CmdPal 0.14 起被 fallback v2 取代，本文记录新事实，历史文档保留原样。
