# JX3BOX.API 交付记录

**状态**　本地预发布，尚未公开发布。记录日期 2026-12-30。

## 已实现范围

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

## 构建环境与测试

- 环境：Windows，.NET SDK 11.0.101，PowerShell 7.7.1，.NET Framework 4.8.1 运行时（测试目标 `net48`），Newtonsoft.Json 13.0.4，xUnit 2.9.3 + Microsoft.NET.Test.Sdk 18.13.0 + xunit.runner.visualstudio 4.0.2。
- 测试命令：`dotnet test .\JX3BOX.API.sln -c Release --no-restore`。
- 默认离线测试（2026-12-30）：**通过 117，失败 0，跳过 6**（在线测试在未设置环境变量时跳过）。覆盖 I1–I4、PZ-1–PZ-9、Q1–Q8（含 Q6a）、P0 的取消/超时/网络/HTTP/CMS 业务/解析/大小限制与输入校验，均经 `HttpMessageHandler` 模拟，不访问线上服务。
- 在线测试（2026-12-30，设置 `JX3BOX_LIVE_TESTS=1` 后全量运行）：**通过 123，失败 0，跳过 0**。覆盖图标 2345、方案 1779563、公开方案第一页、物品 555、技能 47037_0、Buff 7659_1、`item_merged` 三键批量、装备 `6_46492` / `7_111928` / `8_51642` 与品级范围检索、附魔 16675 / 16252、五彩石 843、五彩石 430 有序属性检索。
- 未验证或未覆盖项：`origin` 数据精度；`EquipQuery` 的 `RecommendID`、`Quality`、`DetailType` 未纳入最低支持范围；在线测试不断言动态列表顺序、总数或响应长度；未进行 `P:\CalculatorDev\` 计算器侧联调；未进行正式 NuGet 发布。

## 本地 NuGet 预发布包

- 产物：`artifacts/packages/JX3BOX.API.0.1.0-preview.1.nupkg`（本地预发布，未推送）。
- 包内条目：`lib/netstandard2.0/JX3BOX.API.dll`、`lib/netstandard2.0/JX3BOX.API.xml`、`JX3BOX.API.nuspec` 等；不包含测试项目、Fixtures、凭据、个人资料或游戏素材。
- 元数据：包 ID `JX3BOX.API`，版本 `0.1.0-preview.1`，非官方说明，依赖 `Newtonsoft.Json 13.0.4`；未虚构开源许可证、仓库或项目地址。
- SHA-256：`5586F864E126AD7727BB85FECA63A2D87EA8A8E1007FEB7701AE413EC5316890`（本地 nupkg 与独立还原缓存中的 `.nupkg` 一致）。
- 独立安装验证（`net48`，C# 7.3）：在源码目录外创建 `Smoke.csproj`，`PackageReference Version="[0.1.0-preview.1]"`，使用 README 1.1 的 `Example.cs` 与 PRD 6.1 的 `Program.cs`，以独立包缓存（本地源 + nuget.org）还原 → 编译 → 运行退出码 0。`obj/project.assets.json` 中依赖范围为 `JX3BOX.API >= 0.1.0-preview.1 <= 0.1.0-preview.1`，`type=package`，compile 与 runtime 资产为 `lib/netstandard2.0/JX3BOX.API.dll`。实际加载的程序集 `bin\Release\net48\JX3BOX.API.dll` 与缓存 DLL、源码构建 DLL 的 SHA-256 均为 `87FB4913A1F5A6ACDEBF4C03E54ADC81466A6986FE8BAF00A67E452D14A7CB14`。
- 附加现代 .NET 复测（建议项）：`net10.0` 独立项目使用同一版本包还原、编译并运行退出码 0。

## 尚未完成

- 计算器侧集成联调（方案导入、缺图异步替换、WPF 整窗回归）。
- 开源许可选择、公开仓库、正式 NuGet 发布及发布后从公开源复装验证。
- 文档差异已对齐：`docs/DEVELOPMENT.md` 示例原先写 `GetSkillAsync(47037, 1, ct)`，已统一为与 README 一致的 `GetSkillAsync(47037, 0, ct)`。
