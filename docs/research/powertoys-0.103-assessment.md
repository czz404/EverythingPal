# PowerToys 0.103 更新评估 — EverythingPal 是否需要更新

> 2026-12-28 复核，Windows x64，PowerToys 0.103.3551.0 / CmdPal 0.14.13551.0。
>
> **无需紧急重发 Store 版 1.0.3.0。建议做一次 1.0.4 小规模稳定性升级：修复首页回退行设置 ID 与冷启动零匹配提示，再评估 fallback v2。**
> 实测已安装包能加载、搜索，多匹配按回车能带原查询进入完整列表。另发现发布版跨进程读取逐行 ID 失败，影响开关和排序的可靠性；使用现有 SDK 0.12 的隔离原型已通过三行对照测试，修复已合入源码（§4.4）。冷启动首次零匹配提示缺失也已定位并合入源码修复（§4.5）。两项修复已通过 Release 构建与进程内探测，**尚未打包/部署/提交 Store**。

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
| 启动与搜索 | **无需仅为 0.103 重新编译**。宿主保留 SDK 0.12 的接口，已实测首页与完整页。 |
| 已合入源码的修复（待 1.0.4 打包） | **v1 回退行身份与冷启动刷新**。Store 1.0.3.0 跨进程未暴露逐行 ID，且异步回退行可能错过宿主刷新；两项均已修复并构建通过，待打包做界面回归，见 §4.4/§4.5。 |
| 必须升级 SDK？ | **否，而且目前也升不了**。0.103 新增接口只存在于宿主 winmd 与 PowerToys 源码；NuGet 最新仍为 0.12.260812002。 |
| 必须重打包/重新上架？ | **否**。宿主与扩展是两个独立 MSIX 包；0.103 没有要求扩展重新提交，也没有改变激活方式或权限要求。 |
| 自动受益 | 搜索稳定性、fallback 刷新/排序、图标/菜单/详情渲染等宿主修复对现有插件自动生效。 |
| 需要跟进的增强 | **fallback v2**：0.103 已实现并在内置“文件搜索”中启用；与本插件首页结果高度匹配，但需等 SDK 发布后再评估迁移。 |

## 3. ABI 差异：严格超集

用 `System.Reflection.Metadata` 对照本机宿主和 NuGet 0.12.260812002 的 `Microsoft.CommandPalette.Extensions.winmd`。排除 `<Module>` 后共 76 → 84 个类型。原有类型的接口 GUID、方法顺序和签名、字段及常量、要求实现的接口均一致。此检查只覆盖接口定义，实际跨进程可用性另测。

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
- 结论：0.14 宿主保留了 0.12 SDK 的接口定义。已安装的 EverythingPal 可以直接加载。

PowerToys 0.103 把整套 PowerToys 迁到了 .NET 11，但 **CmdPal 扩展是独立进程、由本插件自包含发布 .NET 10 运行时**，两者只通过 COM/WinRT 通信，宿主运行时升级不影响本插件；本机加载日志已印证。

## 4. 0.103 的 CmdPal 更新逐项影响

### 4.1 与新功能/新 API 有关的

| 0.103 更新 | PR | 与本插件的关系 / 需要改吗 |
|---|---|---|
| fallback v2 API（结果型 + 被动型 fallback） | #51786 | **仅 API/Toolkit**：新增 `IFallbackCommandItem3` / `IFallbackQueryHandler` / `IFallbackCommandResult` / `FallbackResultsItem` / `FallbackPassiveItem` / `FallbackQueryResult`。本插件未使用（SDK 0.12 也没有）。属于**可选升级机会**，见第 5 节。 |
| 宿主渲染 v2 fallback：每个结果型 fallback 独立分区 | #52092 | 0.103 起首页可用“提供者分区”展示异步结果（分隔符标题取 fallback 的 `DisplayTitle`/扩展名），支持进度快照、取消、`LoadMore`。本插件仍是 v1 fallback，不走这条路径，**无需改**。 |
| Windows 索引“文件搜索”改用 v2 fallback；PowerToys 模块命令也改用 | #52096、#52097 | 首页现在会直接出现 Windows 索引文件、设置、PowerToys 命令分组（release highlights 的 “Improved file search”）。这是宿主内置能力；本插件 v1 fallback 仍可使用，但首页会多出内置文件来源，**属产品竞争/定位考虑，不是兼容问题**。 |
| Fluent 风格 Adaptive Cards | #51205、#51208–#51210、#51219、#51222 | 结果页使用 `IDetails`。设置页使用 Toolkit 表单，建议验证已有输入框、下拉列表和设置保存。新图表等控件无需接入。 |
| Tray menu（托盘菜单可固定命令/页面） | #51689、#51690 | 宿主新增托盘浮窗与设置，没有扩展 SDK 变更；扩展命令/页面由宿主通用 pin 机制管理，**无需改**。 |
| Dock 页面独立 flyout、Mica 背景、多行搜索框 | #51092、#51470、#52128 | 纯宿主 UI/设置；本插件不实现 dock band、不自定义搜索框，**无需改**。 |
| 返回首页时保留搜索文本 | #52090 | 宿主行为；本插件 fallback 对相同 query 幂等（`_query` 去重），返回首页不会重复开搜，**无需改**。 |

### 4.2 搜索稳定性与排序

| 更新 | PR | 与本插件的关系 |
|---|---|---|
| 顶层查询、快速输入与后台刷新修复 | #51599、#51944、#51945、#52445 | 完整页使用 `RaiseItemsChanged`。v1 回退行异步更新 `Title` 等属性，能否赶上首页刷新需单独验证。 |
| 优先刷新用户输入 | #51945 | 首页输入刷新目标为 50 ms，普通刷新节流为 100 ms。`FallbackItemSlowTimeout` 的 200 ms 只用于同步调用阻塞时调度其他工作线程。 |
| 标题为空的回退行 | #51944 | 展示时仍会过滤空白标题。回退行在第一次刷新后才获得标题时，要验证后续刷新能否显示它。 |
| 按提供者区分回退项 | #51625 | `FallbackKey` 带提供者 ID，排序仍能匹配旧 ID。前提是宿主取得相同的行 ID。开关、全局显示、排序分别读取设置，见 §4.4。 |
| 扩展名权重 | #51588 | `MainListRanker.ClassifyTier` 对无词法匹配的全局回退项提供 `FallbackFloor`。非空标题仍有机会显示，写入查询词会影响排名。 |
| 页面操作/状态消息/空嵌套页/命令栏刷新 | #51998、#52250、#52457、#52482 | 宿主页面框架修复；本插件 `DynamicListPage` 的加载/状态列表自动受益，**无需改**。 |
| Awake 等内置命令执行后关闭面板（`CommandResult.Dismiss`） | #52310 | 本插件 `OpenItemCommand` / `RevealInExplorerCommand` 等本来就返回 `CommandResult.Dismiss()`，无需跟随。 |

### 4.3 现有 v1 回退调用仍受支持

对照 `v0.103.3551` 的 CmdPal 源码（`src/modules/cmdpal/Microsoft.CmdPal.UI.ViewModels/`）：

- `TopLevelFallbackViewModel`：只有当对象实现 `IFallbackCommandItem3` 时才标为 v2；否则 `IsFallbackV2 == false`，仍按 v1 调用 `FallbackHandler.UpdateQuery(newQuery)`。
- `MainListPage`：v1 fallback 仍分入 `activeFallbacks`（由 `FallbackUpdateManager` 调度）并参与 `_fallbackItems` / `_globalFallbackSources` 的原有展示路径；v2 结果型 fallback 才另走 `FallbackResultQueryManager` 与独立分区。
- [FallbackUpdateManager](https://github.com/microsoft/PowerToys/blob/v0.103.3551/src/modules/cmdpal/Microsoft.CmdPal.UI.ViewModels/FallbackUpdateManager.cs#L110-L170) 调用宿主包装方法，在同步 `UpdateQuery` 调用前后比较标题。EverythingPal 排队执行异步任务后就返回，插件自己的 50 ms 去抖和 ES 搜索发生在返回之后。200 ms 不能当作结果过期时间或展示保证。
- `ProviderSettings.WithConnection`：v1 扩展 fallback 的 `IncludeInGlobalResults` 默认仍为 `false`，行为与 0.102 一致。

### 4.4 让宿主读到逐行 ID

`EverythingFallbackItem` 为各行传入 `czz404.everythingpal.fallback.{index}`，同时为初始 `NoOpCommand` 设置了相同的 `czz404.everythingpal.fallback`。行 ID 和当前动作的 ID 是两个值。用户输入发生变化时，动作可以切换为打开文件、完整结果页或空操作。

[宿主加载器](https://github.com/microsoft/PowerToys/blob/v0.103.3551/src/modules/cmdpal/Microsoft.CmdPal.UI.ViewModels/CommandProviderWrapper.cs#L518-L540) 在获取命令前调用 `ICommandProvider2.GetApiExtensionStubs()`，通过返回的示例对象发现接口。Store 包内的 0.12 Toolkit 只返回 `IExtendedAttributesProvider` 示例。[新版 Toolkit](https://github.com/microsoft/PowerToys/blob/v0.103.3551/src/modules/cmdpal/extensionsdk/Microsoft.CommandPalette.Extensions.Toolkit/CommandProvider.cs#L65-L132) 专门为 `IFallbackCommandItem2` 增加了一个独立示例。该接口在 0.12 已存在，提供行 ID。v2 使用另一个接口 `IFallbackCommandItem3` 提供查询处理器。

[TopLevelFallbackViewModel](https://github.com/microsoft/PowerToys/blob/v0.103.3551/src/modules/cmdpal/Microsoft.CmdPal.UI.ViewModels/TopLevelFallbackViewModel.cs#L33-L46) 取不到 `IFallbackCommandItem2.Id` 时，`_fallbackId` 为空。启用判断仍用这个字段查找，展示用的 `Id` 则退回动作 ID 或宿主生成值。后者还用于全局显示和排序。即使 UI 能显示搜索结果，仍存在开关不生效、排序变化或多行共用设置的风险。

| 对照环境 | 接口示例数 | 跨进程读取 `IFallbackCommandItem2.Id` |
|---|---:|---|
| 已安装的 Store 1.0.3.0，默认 1 行 | 1 | `QueryInterface` 返回 `0x80004002`（`E_NOINTERFACE`）。`IFallbackCommandItem` 和 `IFallbackHandler` 成功 |
| 代码副本，按原发布参数裁剪，3 行 | 1 | 三行都失败，初始动作 ID 都是 `czz404.everythingpal.fallback` |
| 同一副本，仅补上接口示例，3 行 | 2 | 三次均返回 `S_OK`，可读到 `.0`、`.1`、`.2` |

复现使用独立的 .NET 10 客户端，通过 `CoCreateInstance` 取 `IExtension`，按宿主顺序读取接口示例、顶层命令和回退行。两份副本均来自 `58e18ff`，使用独立 CLSID、临时设置和日志、控制台生命周期、x64 Release 自包含裁剪发布，未安装到系统。对照变量为在 `EverythingPalCommandsProvider` 上显式重新实现 `ICommandProvider2.GetApiExtensionStubs()`，保留基类返回值并追加一个仅实现 `IFallbackCommandItem2` 的示例对象。普通进程内类型检查无法覆盖这个问题。两份裁剪构建均有 Windows SDK 和 WinRT.Runtime 的 IL2104 警告。

真实 CmdPal 设置页的回退卡片将 `AutomationId` 绑定到 `fallback.Id`。在多匹配和零匹配后，分别观察到提供者前缀加数字的生成值和无后缀的 `czz404.everythingpal.fallback`。本机 Store 身份下没有 `.0`，开发包身份另有 `.0` 等记录。旧版 [0.102 实测记录](../qa/notes/powertoys-0.102-runtime.md) 也出现过无后缀键，现有证据不足以归因于 0.103 更新。

**发版前建议用独立身份的已打包版本验证。** 切换 0、1、3、5 行，在单匹配、多匹配、无结果后检查行 ID，并逐行验证开关、全局显示、排序及重载后的持久化。旧键与新键无法保证一一对应，升级说明需提示用户检查原有设置。保留用户配置文件。

**修复已合入产品源码（2026-12-28）**：`EverythingPalCommandsProvider` 显式重新实现 `ICommandProvider2.GetApiExtensionStubs()`，在基类返回值后追加仅实现 `IFallbackCommandItem2` 的 `FallbackIdStub`；`ICommandProvider2` 和 `IFallbackCommandItem2` 均为 SDK 0.12 已有接口，未升级 NuGet 依赖。应用补丁后 `dotnet build src\EverythingPal\EverythingPal.csproj -c Release` 通过（0 警告 0 错误）；进程内探测显示 `GetApiExtensionStubs()` 返回 2 个示例（含 `IFallbackCommandItem2`），默认回退行 `Id = czz404.everythingpal.fallback.0`。**尚未打包/部署**，发布前仍需按上段验证。

### 4.5 冷启动首次零匹配提示缺失：根因与修复

**现象（Store 1.0.3.0 修复前）**：两次扩展进程重启后的首次零匹配查询，扩展日志已有 `NoResults`，但首页等待约 1.35–1.6 秒仍看不到“没有匹配结果”提示；先做一次有匹配查询后再查零匹配则能显示。

**根因**：[宿主 `FallbackUpdateManager`](https://github.com/microsoft/PowerToys/blob/v0.103.3551/src/modules/cmdpal/Microsoft.CmdPal.UI.ViewModels/FallbackUpdateManager.cs#L130-L175) 在同步调用 `UpdateQuery(query)` 前后比较 fallback 行的 `Title`，只有同步返回时标题已变化才调用 `_onFallbackChanged()` 触发首页刷新；而本插件的 `UpdateQuery` 只是启动异步任务并立即返回，标题要等 50 ms 去抖 + ES 查询后才改变，宿主这次比较恒为未变化。同时宿主 [`GetSearchViewItems`](https://github.com/microsoft/PowerToys/blob/v0.103.3551/src/modules/cmdpal/Microsoft.CmdPal.UI.ViewModels/Commands/MainListPage.cs#L378-L395) 会过滤 `Title` 为空的 fallback 行。有匹配的查询后续还有图标升级、继续输入或内置 v2 来源到达等额外刷新机会；冷启动直接粘贴一个零匹配查询时没有后续刷新，状态行就来不及出现。200 ms 的 `FallbackItemSlowTimeout` 只是慢同步调用的线程调度阈值，不是结果有效期。

**修复（已合入产品源码，待打包验证）**：

- `EverythingFallbackGroup.OnUpdateQuery` 在同步返回前给所有行写入非空 pending 标题（`query…`、空副标题、应用图标、空操作命令），保证宿主看到 `Title` 变化并立即刷新，且所有行在首次刷新时可渲染；
- 异步结果/状态返回后直接更新同一行对象的 `Title`/`Subtitle`/`Command`/`Icon`，宿主已有的属性订阅把新内容反映到已渲染行；
- `DistributeAsync` 不再先 `ClearAll()`，只清除不会被新结果立即覆盖的行，避免已显示行短暂变空；无结果/错误时先写第 1 行状态再清除第 2..N 行；
- 多行设置下若结果数少于行数，清掉多余行后调用一次 provider 的 `RaiseItemsChanged()`，让宿主重读并移除空白行（默认 1 行设置不会走此路径）。

**待验证**：尚未用修复后的已打包版本做真实界面复验；需要覆盖冷启动直接粘贴首个查询（零匹配与有匹配）、快速删改、多行 1/3/5 行，以及 §4.4 的逐行开关/全局显示/排序/重载持久化。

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
  - 结果标题必须非空，命令需为 `IInvokableCommand` 或 `IPage`。同一快照内重复的非空 `command.Id` 会被跳过。空 ID 可用，建议为可重复识别的结果分配稳定 ID。
- 内置“文件搜索”已使用该 API（#52096），说明这是 0.103 起宿主实际走的首页文件搜索路径，而非未启用的草案 API。

### 5.2 迁移的收益与取舍

- 一个 `FallbackResultsItem` 可以提供多条结果，宿主负责取消旧查询和切换快照。每个文件可提供自己的打开、定位和复制路径操作。建议保留“查看全部结果”入口，并明确多匹配回车是否继续打开完整页。当前 v1 所有多匹配行的主动作都是完整页，只有第一行显示提示。
- [首页合并顺序](https://github.com/microsoft/PowerToys/blob/v0.103.3551/src/modules/cmdpal/Microsoft.CmdPal.UI.ViewModels/Commands/MainListPageResultFactory.cs#L127-L158) 为全局结果、v2 来源分区、普通回退。v1 勾选“包含在全局结果中”后可以参与首段排名。结果型 v2 没有这个开关，原本排在前面的结果可能下移。迁移时应比较同一查询的首选项和回车操作。
- [宿主的分页与校验](https://github.com/microsoft/PowerToys/blob/v0.103.3551/src/modules/cmdpal/Microsoft.CmdPal.UI.ViewModels/FallbackResultQueryManager.cs) 要求原样回传 `Query` 和 `QueryId`。仅在调用 ES 时规范化搜索词，响应中的 `Query` 保留原文。进度和加载更多都返回**当前完整快照**。例如先显示 5 条，再加载 5 条，第二次要返回累计 10 条。
- 首版原型可以在当前结果上限内缓存已排序的结果，再按请求数量展示。`ResultRanker` 会对默认排序重新评分，单独对 ES 分页做排序可能引起顺序变化。`es.exe` 的 `-viewport-offset` 和 `-viewport-count` 可留作性能优化，需验证与 `-n`、JSON 导出、排序的组合。

### 5.3 迁移条件

1. 以正式发布、实际包含 `IFallbackCommandItem3`、`FallbackResultsItem` 和相关接口示例的 SDK 为准。2026-12-28 的 NuGet 版本索引最高为 `0.12.260812002`。仅出现 0.13 版本号不足以判定支持。
2. 旧宿主只会调用 `UpdateQuery`。新版 `FallbackResultsItem` 默认实现为空。如需支持 PowerToys 0.102，应在旧宿主验证回退行为、扩展激活和完整页入口。
3. 迁移时保留 `FallbackRows=0` 的关闭意图，评估 1–5 行旧配置和默认请求 5 条的差异。以真实持久化键为准，不能假设每台机器都存在 `.0`。升级到带专用示例的 Toolkit 后，重新检查 §4.4 中的临时实现。

## 6. 本机验证记录

| 验证 | 结果 |
|---|---|
| 已安装 PowerToys | `%LOCALAPPDATA%\PowerToys\PowerToys.exe` FileVersion/ProductVersion `0.103.3551.0` |
| 已安装 CmdPal | `Microsoft.CommandPalette` **0.14.13551.0** x64，Publisher Microsoft Corporation |
| host ABI | `BuildInfo.xml` 的 `BinaryVersion 0.14.2612.21001`、`SemanticVersion 0.14.261221001`、`StoreVersion 0.14.13551.0` |
| 已安装 EverythingPal | `EverythingPal.EverythingPal` **1.0.3.0** x64（Store PFN） |
| 新宿主日志（`%LOCALAPPDATA%\Microsoft\PowerToys\CmdPal\Logs\0.103.3551.0\Log_2026-12-28.log`） | `Started extension EverythingPal.EverythingPal_1.0.3.0_x64__33w78pmn50ga4 in 440 ms`；`Loaded 2 command(s) and 0 band(s) from EverythingPal... in 104 ms`。首次启动正常，稍后设置页重载的日志另列 |
| 扩展日志（`%LOCALAPPDATA%\EverythingPal\Logs\extension.log`） | 2026-12-28 08:16 新宿主启动时 `COM server started` / `GetProvider requested: Commands`，加载成功 |
| Store 包无头搜索 | `EverythingPal.exe --search-test readme` 返回 `status: Ok` 和 20 条记录，退出码 0 |
| 真实首页与完整列表 | UI Automation 输入 `EverythingPal.Core`，普通回退区显示“查看更多结果”。分别通过 UIA 激活和选中该行按 Enter 验证，均保留查询并显示 50 条匹配结果。未打开真实文件 |
| 零匹配提示（Store 1.0.3.0，修复前） | 两次扩展进程重新启动后的首次零匹配查询，日志有 `NoResults`，分别等待约 1.35 秒和 1.6 秒后 UIA 未找到提示。一次有匹配的查询后再查零匹配，出现“没有匹配结果”。根因与源码修复见 §4.5，待打包复验 |
| 设置页 | 只读查看，未切换选项。CmdPal 自动写入默认项并重载扩展，期间两次记录 `Failed to load settings page` / `0x800706BA`，日志未指定提供者。重开后可读到结果上限、排序和主页行数控件。未验证保存操作 |
| Core 测试 | Release x64，163 项全部通过（本轮源码改动前，由另一位 agent 用 xUnit 进程内运行器执行）。本次改动后标准 VSTest 仍因 testhost 监听父进程 `Win32Exception(5)` 启动失败，属既有环境限制 |
| 修复后构建探测 | `dotnet build src\EverythingPal\EverythingPal.csproj -c Release`：0 警告 0 错误。进程内探测：`GetApiExtensionStubs()` 返回 2 个示例且含 `IFallbackCommandItem2`；默认回退行 `Id = czz404.everythingpal.fallback.0` |

## 7. 建议的后续动作

1. **2026-12-30 更新：1.0.4.0 已通过 Microsoft Store 认证并上架**（Submission 5；Partner Center 显示 “Congrats! Your product is now updated.”）；Store live 版本为 1.0.4.0（含本报告相关修复及资源管理器定位修复）。详见 `HANDOVER.md` 2026-12-30 段。
2. **积累足够内容后再打包并回归**。用现有 SDK 0.12 和 Store 身份打包，在独立身份的已打包版本上验证 §4.4 的逐行 ID、开关、全局显示、排序与重载持久化，以及 §4.5 的冷启动零匹配/有匹配、快速删改、多行 1/3/5 行刷新；通过后再提交 Store。发布说明需提示用户检查原有回退行设置（旧键无法保证与新键一一对应）。
3. **单独规划 v2**。等 [NuGet SDK](https://api.nuget.org/v3-flatcontainer/microsoft.commandpalette.extensions/index.json) 提供完整支持后，验证分区位置、旧宿主和设置迁移，再决定是否替换 v1。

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
- 项目内对照：`src/EverythingPal/Commands/EverythingFallbackItem.cs`、`EverythingPalCommandsProvider.cs`、`Pages/EverythingPalPage.cs`、`Directory.Packages.props`；修复后的接口示例与冷启动 pending 标题分别位于 `EverythingPalCommandsProvider.cs` 和 `Commands/EverythingFallbackItem.cs`

> 说明：`docs/research/platform-and-store-research.md`（2026-10-20）中“没有 API 让一个 fallback 返回多行”的结论在 0.103 之前成立；自 0.103 / CmdPal 0.14 起被 fallback v2 取代，本文记录新事实，历史文档保留原样。
