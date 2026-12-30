# JX3BOX.API 交付记录

## 2026-12-31　0.1.0-preview.3 本地验证

**状态**　已修复正文超时和取消延迟，完成本地打包和独立安装验证。尚未推送版本标签，未向 nuget.org 上传。

- 修复前，8 个计时与阻塞用例均失败。修复后全部通过。对延迟 1.6 秒发送正文的本机 HTTP 服务，设置 400 ms 超时，包内 SDK 在 414 ms 后抛出超时异常。另一次在收到响应头后 400 ms 主动取消，约 415 ms 后收到取消异常（从收到响应头算起）。
- Windows、.NET SDK 11.0.101、Release 构建 0 警告、0 错误。默认测试通过 121 项，跳过 6 项在线测试。开启在线测试后 127 项全部通过。
- 通过精确包引用 `[0.1.0-preview.3]` 独立安装，`net48` 和 `net10.0` 均通过编译、离线调用和在线调用。直接引用包再运行 127 项项目测试和 9 项补充验证，136 项全部通过。
- 本地包 `artifacts/packages/JX3BOX.API.0.1.0-preview.3.nupkg` 共 44,803 字节，内含类库、XML 文档、精简 README 和 LICENSE。包 SHA-256 为 `AAB447BF3C71EDDE199675943B25DF316E7FC8B0CB5E40D66DE6D20E14E80C4D`。安装及实际加载的 DLL 与本地构建一致。
- 本地产物来自未提交的工作区，构建时关闭了源代码管理查询和 Source Link，避免指向旧提交。公开发布由标签工作流从对应提交重新构建和验证。
- 两份 GitHub Actions 工作流通过 actionlint 1.7.12 校验。本地演练已检查版本标签、来源提交与实际测试 DLL，不匹配的标签和提交均被拒绝。尚未在 GitHub 托管环境运行或验证 OIDC 授权。

首次发布前按[开发文档第 8.3 节](DEVELOPMENT.md#nuget-publish)配置 GitHub 环境和 nuget.org 信任策略。

## 2026-12-30　0.1.0-preview.2 历史记录

以下内容记录当次交付时的范围和结果。该包的来源提交早于版本元数据提交，后续发布增加了来源一致性检查。

### 已实现范围

- 阶段：P0、P1、P2、P3 均已完成。
- 公开方法（13 个，末尾均接受可选 `CancellationToken`）：
  - `Icon.GetAsync`
  - `Pz.GetAsync`、`Pz.SearchAsync`
  - `Resource.GetItemAsync`、`Resource.GetItemsMergedAsync`、`Resource.GetSkillAsync`、`Resource.GetBuffAsync`
  - `Equip.GetAsync`、`Equip.SearchAsync`
  - `Enchant.GetAsync`、`Enchant.GetStoneAsync`、`Enchant.SearchAsync`、`Enchant.SearchStonesAsync`
- 模型：`PzPlan`、`PzAttributes`（27 个面板字段，缺失为 null）、`PzEquipment`、`PzTalent`、`PzTalentCode`、`PzSummary`、`Page<T>`、`ItemInfo`、`MergedItem`、`SkillInfo`、`BuffInfo`、`Equipment`、`Enchantment`、`Stone`、`EquipQuery`、`EnchantQuery`、`StoneQuery`、`PzQuery`、`EquipSubtype`、`PzSlots`、`EquipPosition`。模型提供 `Raw` 原始字段。
- 异常：`Jx3BoxException`、`Jx3BoxNotFoundException`、`Jx3BoxHttpException`、`Jx3BoxBusinessException`、`Jx3BoxResponseException`、`Jx3BoxResponseTooLargeException`、`Jx3BoxTimeoutException`、`Jx3BoxTransportException`。
- 默认值（SDK 内部，可通过 `InternalsVisibleTo` 在测试中调整）：单次请求超时 10 秒，图标 1 MiB，其他正文 8 MiB，`item_merged` 每批 80 个 ID。默认客户端 `std`。
- 许可证：BSD 3-Clause（仓库根目录 `LICENSE`），包元数据使用 `PackageLicenseExpression=BSD-3-Clause`。

### 构建环境与测试

- 环境：Windows，.NET SDK 11.0.101，PowerShell 7.7.1，.NET Framework 4.8.1 运行时（测试目标 `net48`），Newtonsoft.Json 13.0.4，xUnit 2.9.3 + Microsoft.NET.Test.Sdk 18.13.0 + xunit.runner.visualstudio 4.0.2。
- 测试命令：`dotnet test .\JX3BOX.API.sln -c Release --no-restore`。
- 默认离线测试（2026-12-30）：**通过 117，失败 0，跳过 6**（在线测试在未设置环境变量时跳过）。覆盖 I1–I4、PZ-1–PZ-9、Q1–Q8（含 Q6a）、P0 的取消/超时/网络/HTTP/CMS 业务/解析/大小限制与输入校验，均经 `HttpMessageHandler` 模拟，不访问线上服务。
- 在线测试（2026-12-30，设置 `JX3BOX_LIVE_TESTS=1` 后全量运行）：**通过 123，失败 0，跳过 0**。覆盖图标 2345、方案 1779563、公开方案第一页、物品 555、技能 47037_0、Buff 7659_1、`item_merged` 三键批量、装备 `6_46492` / `7_111928` / `8_51642` 与品级范围检索、附魔 16675 / 16252、五彩石 843、五彩石 430 有序属性检索。
- 未验证或未覆盖项：`origin` 数据精度；`EquipQuery` 的 `RecommendID`、`Quality`、`DetailType` 未纳入最低支持范围；在线测试不断言动态列表顺序、总数或响应长度；未进行 `P:\CalculatorDev\` 计算器侧联调；未进行正式 NuGet 发布。

### 本地 NuGet 预发布包

- 产物：`artifacts/packages/JX3BOX.API.0.1.0-preview.2.nupkg`（本地预发布，未推送至 NuGet；取代初版 `0.1.0-preview.1`）。
- 包内条目：`lib/netstandard2.0/JX3BOX.API.dll`、`lib/netstandard2.0/JX3BOX.API.xml`、`JX3BOX.API.nuspec` 等；不包含测试项目、Fixtures、凭据、个人资料或游戏素材。
- 元数据：包 ID `JX3BOX.API`，版本 `0.1.0-preview.2`，非官方说明，依赖 `Newtonsoft.Json 13.0.4`；许可证表达式 `BSD-3-Clause`；仓库地址 `https://github.com/zeratulag/JX3BOX.API`；未虚构未发布的版本。
- SHA-256：`84DBAC92FE244FED46546837AB7CABA9CCBA9F0291D6B13281924D42FC6EF3CE`（本地 nupkg 与独立还原缓存中的 `.nupkg` 一致）。
- 独立安装验证（`net48`，C# 7.3）：在源码目录外创建 `Smoke.csproj`，`PackageReference Version="[0.1.0-preview.2]"`，使用 README 1.1 的 `Example.cs` 与 PRD 6.1 的 `Program.cs`，以独立包缓存（本地源 + nuget.org）还原 → 编译 → 运行退出码 0。`obj/project.assets.json` 中依赖范围为 `JX3BOX.API >= 0.1.0-preview.2 <= 0.1.0-preview.2`，`type=package`，compile 与 runtime 资产为 `lib/netstandard2.0/JX3BOX.API.dll`。实际加载的程序集 `bin\Release\net48\JX3BOX.API.dll` 与缓存 DLL、源码构建 DLL 的 SHA-256 均为 `2A04838B26B788316A4438C25FA3DDE16851398E9825A9A88E44A4B8A8320A0D`。
- 附加现代 .NET 复测（建议项）：`net10.0` 独立项目使用同一版本包还原、编译并运行退出码 0。

### 当时尚未完成

- 计算器侧集成联调（方案导入、缺图异步替换、WPF 整窗回归）。
- 正式 NuGet 发布及发布后从公开源复装验证。
- 文档差异已对齐：`docs/DEVELOPMENT.md` 示例原先写 `GetSkillAsync(47037, 1, ct)`，已统一为与 README 一致的 `GetSkillAsync(47037, 0, ct)`。
