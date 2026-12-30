# JX3BOX.API 产品需求与验收规范

**交付目标**　将魔盒的公开只读接口封装为独立、非官方的 C# SDK，验证后以开源 NuGet 包 `JX3BOX.API` 发布。开发者只需给出业务标识或检索条件，即可得到类型明确的返回值，或知道调用失败的原因。

本文定义实现和验收要求，[README](../README.md) 提供方法签名、请求格式、实测值和离线样本。两份文件足以重建工程和默认测试。还原依赖、在线验证和正式发布分别需要对应的外部服务。

[交付顺序](#milestones) · [公共约定](#core) · [图标与配装](#first) · [资源和检索](#queries) · [测试](#tests) · [NuGet 验收](#package)

<a id="milestones"></a>

## 1. 交付顺序与边界

| 阶段 | 本阶段要交付什么 | 通过条件 |
| --- | --- | --- |
| P0 | 独立解决方案、类库、测试项目、请求和错误处理 | Release 构建成功，模拟请求能分别复现取消、超时、网络错误、HTTP 错误、业务错误和解析错误 |
| P1 | `Icon.GetAsync`、`Pz.GetAsync` 两个首版方法 | 离线校验 PNG 和失败响应。用公开方法把附录 A 解析成模型，逐项核对附录 B |
| P2 | `Pz.SearchAsync`、四个 Resource 方法、两个 Equip 方法、四个 Enchant 方法 | [13 个方法](../README.md#design)均有成功及异常或空结果测试，覆盖分页、乱序和等级差异 |
| P3 | NuGet 本地预发布包与独立使用示例 | 干净目录中只通过包引用即可还原、编译和运行。记录离线、在线和包测试各自的结果 |
| 公开发布 | 开源仓库、正式包、使用说明和版本记录 | 确认名称与许可，核对产物，发布后从公开源重新安装同一版本验证 |

**首次开发从 P0、P1 开始。** 完成 P1 就能按 P3 的方式验证首版预览包。只交付 P1 时，使用说明和版本记录须把 P2 标为计划能力。若开发完整范围，继续完成 P2 后重新打包并验证全部方法。

- 首版以正式服旗舰端 `std` 为默认查询范围。方案详情按 ID 读取并保留实际客户端、等级和心法。`origin` 未完成精度验证。
- 不做登录、私有数据访问、创建或修改方案、角色上传、页面抓取、游戏文件读取、界面渲染或持久化图片缓存。批量 POST 只读。
- 只在本项目内实现 SDK 和测试。不得依赖其他仓库、私有数据集或开发者机器上的固定目录。外部资料和线上样本用于复核，默认构建与测试不能下载业务数据。
- 实测样本说明上游曾经怎样响应。下面的模型命名、错误分类及测试约定是本项目的设计。标为“建议默认值”的数字是实现起点，可以依据实际验证调整并同步文档。

<a id="core"></a>

## 2. P0　工程与公共约定

### 2.1 从两个文件开始

项目根目录保留 `README.md`，其余项目文档放在 `docs/`。以下路径和工程命令均以项目根目录为基准。

1. 在根目录用 PowerShell 7 执行 [README 附录 C](../README.md#offline-check) 的核对脚本及其后的可选提取脚本。得到 `tests/JX3BOX.API.Tests/Fixtures/pz-1779563.api.json` 和 `pz-1779563.web.json`。不要以 SDK 输出生成第二份文件。
2. 按 [README 工程结构](../README.md#delivery) 建立 `JX3BOX.API.sln`，加入 `src/JX3BOX.API/JX3BOX.API.csproj` 和 `tests/JX3BOX.API.Tests/JX3BOX.API.Tests.csproj`。库使用 SDK 风格、`netstandard2.0`、Any CPU、`Newtonsoft.Json 13.0.4`。包 ID、程序集和根命名空间均为 `JX3BOX.API`。保留 `src/JX3BOX.API/Models/` 中的部位定义。若仅有两份文档，按第 3.2 节创建这两个文件。
3. 测试项目选择可运行的目标框架，至少能在 Windows `net48` 上通过 `dotnet test` 运行。引用类库项目，固定测试框架、适配器和测试 SDK 版本。把 Fixtures 作为测试资源随测试输出复制或嵌入。运行时从测试输出或程序集读取，不依赖当前目录或 Markdown 文件。
4. 先写能重放固定响应的 `HttpMessageHandler`。捕获请求方法、绝对 URI、查询参数、请求媒体类型和正文。未匹配请求直接让测试失败，不得转发到真实网络。随后按阶段实现公开方法并用 [README 构建命令](../README.md#delivery) 回归。

### 2.2 调用与请求

方法名、参数和返回类型以 [README 1.2](../README.md#design) 为准。类库应能在 .NET Framework 4.8 / C# 7.3 项目中使用。

| 要求 | 实现及检查方式 |
| --- | --- |
| 客户端 | `new Jx3BoxClient()` 复用长生命周期客户端。`new Jx3BoxClient(HttpClient)` 拒绝 null，不改其 `BaseAddress`、`Timeout` 或默认头，不释放外部实例。使用绝对 URI，调用后外部客户端仍能发送请求 |
| 路由 | 固定 HTTPS 主机 `icon.jx3box.com`、`cms.jx3box.com`、`node.jx3box.com`。按 [README 1.3](../README.md#design) 区分二进制、CMS 外层响应和直接正文。禁止传入任意 URL。中文及保留字符按 UTF-8 编码一次，保留参数名大小写 |
| 输入 | 数字 ID > 0，技能和 Buff 等级 ≥ 0。复合键为允许的前缀、一个下划线及正整数。拒绝空查询对象、负等级、路径片段及非法分页值。参数错误在发送前抛 `ArgumentException` 或其子类 |
| 异步 | 所有公开请求末尾加 `CancellationToken cancellationToken = default`。传递到发送和正文读取，库内不依赖同步上下文。按请求释放消息、响应及流。超时覆盖整个请求和读取过程 |
| 资源上限 | 建议默认值为单次 10 秒、图标 1 MiB、其他正文 8 MiB。先检查可用的 `Content-Length`，并对实际读取的字节数设上限。测试恰好达限、声明超限、无长度且实际超限及正文读取超时 |
| 数据 | 只在字段语义允许时转换数字字符串。缺值、空字符串、空数组和真实的 0 分别处理。模型应允许额外字段，提供按需查看原始业务字段的方式。未知字段不可覆盖已核对的 ID |
| 诊断 | 提供调用方可判断的异常类型或错误类别，保留必要的端点、HTTP 状态、业务码和内部异常。日志不写完整请求体、响应、用户资料或凭据。避免默认重试放大请求量 |

### 2.3 错误判定顺序

先判断取消和传输结果，再检查 HTTP 状态。CMS 成功响应还要检查外层 `code`，最后才解析业务对象。下面每一行都需要独立测试。

| 触发条件 | 调用方可观察的结果 |
| --- | --- |
| 调用前或传输中主动取消 | 传播 `OperationCanceledException`，已取消的请求不再发出 |
| 调用方未取消，请求超时 | 明确的超时错误，与主动取消可区分 |
| 连接失败、HTTP 403/429/5xx | 分别报告传输或 HTTP 错误。保留可用的状态码，错误正文即使为 HTML 也不应先报 JSON 错误 |
| 单条 HTTP 404，或 CMS 200 且 `code=50006` | `Jx3BoxNotFoundException`。后一种保留 HTTP 200 和业务码 50006 |
| CMS 其他非零业务码 | 业务错误，不能被 `data=null` 误判为未命中 |
| HTTP 200，单条查询返回约定的空结果，如 `[]` 或空 `list` | `Jx3BoxNotFoundException`。对数组或分页中的单条检索，只取目标 ID，不得取相似名称或首条替代 |
| 成功的集合查询无命中 | 返回空集合，分页对象保留实际页码、总数等元数据。HTTP 失败不能降级为空集合 |
| 缺业务码、成功响应缺必需对象、非空对象缺必需主键、详情 ID 错配、正文截断或格式错误 | 响应异常，说明端点与错误字段。合法但缺少可选图标的对象仍成功返回 |
| 正文超限 | 中断读取并报告大小限制，不返回部分对象或文件 |

### 2.4 关键常量的来源与验收

新增或修改上游定义的关键常量、枚举值或字段映射时，在定义处的 XML 文档注释中用 `<see href="…">` 直链原始网页，并注明对应章节、表名和列名。共用来源可集中写在类型的 `<remarks>` 中。仅有实测依据时注明日期、公开端点及样本标识，区分实测结果与 SDK 自定的默认值。

验收时从代码注释打开原文，逐项核对取值及含义，并同步检查测试用例。例如，按 [README 3.3](../README.md#slots) 所列原始网页核对 `PzSlots` 的 `KEY` 和 `EquipPosition` 的 `POSITION`。来源核对在开发和评审时进行，默认离线测试无需访问网页。

<a id="first"></a>

## 3. P1　图标与配装详情

### 3.1 按图标 ID 取 PNG

`Icon.GetAsync(2345, ct)` 只发一次 `GET https://icon.jx3box.com/icon/2345.png`。不查物品表，不替换 ID，不解码成平台图像对象。使用下列 1×1 PNG 的 Base64 作为离线成功响应。该图只用于测试，不需下载或分发游戏素材。

```text
iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNk+A8AAQUBAScY42YAAAAASUVORK5CYII=
```

| 用例 | 模拟输入 | 必须观察到的结果 |
| --- | --- | --- |
| I1 | 200，`image/png`，上述字节 | 返回完全相同的字节。不得断言线上图片恒为某个长度或尺寸 |
| I2 | 404，`text/html` | 未找到。200 且为 HTML 时则报告响应错误 |
| I3 | 200，PNG 类型，正文为空、少于 8 字节、签名错误或只剩签名 | 响应错误。至少校验媒体类型、8 字节签名和基本截断，不承诺解码所有像素或检出任意内部损坏 |
| I4 | ID 为 0、负数，或传入已取消令牌 | 分别得到参数错误或取消，均无网络请求 |

### 3.2 按方案 ID 读配装

`Pz.GetAsync(1779563, ct)` 只请求 `GET https://cms.jx3box.com/api/cms/app/pz/1779563`。详情不追加客户端参数，不根据装备数量再发请求。设 `p = response.data`。完整字段和部位表见 [README 第 3 节](../README.md#pz)。

| 模型部分 | 最低要求 |
| --- | --- |
| `PzPlan` | 从 `p.id` 核对 `Id`。保留 `Title, Client, GlobalLevel, Mount, Status, UpdatedAt` 和 `Score`。`mount` 支持数字和数字字符串，`Score` 只取 `overview.score`。时间保留时区含义 |
| `Attributes` | 读取 `p.data`。至少为附录 B 的全部 27 个面板键提供同名强类型属性。比率使用可空 `double`，整数按原值比较，缺项不能默认为 0。额外字段可通过原始数据读取 |
| `EquipList` | 类型为 `IReadOnlyDictionary<string, PzEquipment>`。按部位常量读取，如 `plan.EquipList[PzSlots.PrimaryWeapon]`。从 `p.content[slot].equip` 构造 `Eid`，保留精炼、按孔位排序的五行石、五彩石、小附魔和大附魔。三个可选 ID 用 `int?`，数字字符串可解析，空字符串或 null 表示未设置 |
| 装备快照 | 与相同部位的 `p.snapshot[slot].equip` 合并。保留 `ID, Name, Level, UiID, _IconID` 等可用值。优先使用 `_IconID`。缺快照时仍保留配置，两边 ID 冲突时不得将别件装备的名称或图标挂到当前装备 |
| `Talents` | 按 `talent_pzcode` 的顺序读取 `id, name, icon`。保留 `talent_id` 和 `talent_code` 中的 `sq, xf, client, version`。`sq` 表示选择序列，不能拿它填技能 ID |

部位前缀固定为武器和暗器 `6_`、防具 `7_`、首饰 `8_`。`content.HAT.id` 在样本中是空字符串，`content.HAT.equip=111928` 才产生 `7_111928`。

**部位常量和位置枚举**　按 [README 3.3](../README.md#slots) 的 13 行映射实现。两个公开类型均属于 `JX3BOX.API` 命名空间。

- `PzSlots.cs` 在 `public static class PzSlots` 中集中定义 `public const string`。C# 实现、测试和示例访问已知部位时一律使用常量，包括字典索引、`TryGetValue` 和分支判断。JSON 样本保留原始字段名，解析未知部位时保留上游键。
- `EquipPosition.cs` 在 `public enum EquipPosition` 中显式定义查询编号。`TertiaryWeapon = PrimaryWeapon`、`Ring2 = Ring1` 是共享编号的枚举别名。不要用枚举值当配装字典键，也不要通过 `ToString()` 反推原始部位。
- `EquipQuery.Position`、`EnchantQuery.Position` 均为 `EquipPosition?`。只在生成请求参数时转换为整数。按 `HasValue` 区分未筛选和编号 0。

### 3.3 方案验收

从 [README 附录 A、B](../README.md#fixtures) 读取两份独立文件。模拟 HTTP 返回 A，调用真实 `Pz.GetAsync`，从模型取值与 B 逐项比较。网页格式的转换只用于测试，不要求 SDK 增加网页导出方法。

| 用例 | 输入或变体 | 断言 |
| --- | --- | --- |
| PZ-1 | 原样 A | ID 1779563、`std`、等级 50、心法 10224、标题「箭心犹在_临时」、装分 17628、状态 0、更新时间 `2026-12-30T13:45:59Z`。另核对预设 589116 和版本 `v20261030` |
| PZ-2 | 对照 B 的 `EquipList` | 按键精确匹配 12 个部位，逐项比较 EID、精炼、18 个孔位的数组顺序及 3 类可选 ID。主武器 `6_46492`、图标 6839、石头 843，帽子小附魔 16252，腰带和上衣大附魔 16675、16678 |
| PZ-3 | 对照 B 的 `TalentCode` 和所有面板字段 | 9 个奇穴逐项核对名称、ID 与顺序。27 个属性逐项比较，整数精确相等，`Rate` 或 `Percent` 结尾的字段绝对误差 ≤ `1e-12`。`HastePercent=0.0029296875`，不能以 `BaseHastePercent` 覆盖 |
| PZ-4 | 把 `mount` 和一个非空可选 ID 改成数字字符串，空 ID 改为 null，增加未知字段 | 类型转换后业务值不变。`SurplusValue=0` 仍为 0。删除该字段后可区分缺失与 0 |
| PZ-5 | 分别移除面板、奇穴、快照、所有已装备部位 | 其余部分仍可读取，缺面板标为缺失，缺集合返回空集合。无装备时不能构造虚假的默认装备 |
| PZ-6 | 空第三武器、带有效装备的第三武器、`FOOD`、未知非空部位、快照 ID 冲突 | 跳过空槽和 `FOOD`，第三武器有值时按 `6_` 处理。未知部位保留原始信息并给出诊断。快照冲突须报告，不能静默拼接 |
| PZ-7 | 用不同的孔等级与两枚戒指构造顺序测试，将心法与等级改为其他合法值 | 数组顺序和部位身份不变，返回实际心法与等级。不能依赖样本中孔位全为 7 或固定部位数 |
| PZ-9 | 对照部位表逐项检查 13 个字符串常量和枚举值，构造同时有主武器、第三武器和两枚戒指的方案 | 常量值互不重复，与原始键逐字一致。13 个枚举成员对应 11 个编号。四件装备均能通过各自的 `PzSlots` 常量独立读回 |
| PZ-8 | 200 + `{"code":50006,"msg":"方案不存在","data":null}`，或将成功样本的 `data.id` 删除、换成另一个 ID | 前者为未找到，后两者为响应错误。不能只断言反序列化得到非空对象 |

<a id="queries"></a>

## 4. P2　公开检索与资源

### 4.1 请求和返回值

下表的公开方法均为异步方法。具体 C# 签名见 [README 1.2](../README.md#design)。只对本表开放强类型入口，其余资源类型作为内部解析与查询的参考。

| 入口 | 路由和输入 | 最少返回字段或规则 |
| --- | --- | --- |
| `Pz.SearchAsync` | CMS `GET /api/cms/app/pz`，`PzQuery` 支持 `client=std, mount, page, per` | 取外层 `data` 的分页对象。摘要含 `id, title, client, mount, global_level, status, updated_at` 等可用字段，不能要求每条都有详情面板 |
| `Resource.GetItemAsync` | Node `GET /resource/std/item.{itemId}` | `ItemID, Name, IconID`。按 `ItemID` 匹配 |
| `Resource.GetSkillAsync`、`GetBuffAsync` | Node `GET /resource/std/skill.{id}_{level}` 或 `buff.{id}_{level}` | 核对 `SkillID` 或 `BuffID`，保留实际 `Level, Name, IconID`。技能可能返回 0、空等级或其他等级。Buff 以 ID 和等级共同匹配，等级错配不得当成所查 Buff |
| `Resource.GetItemsMergedAsync` | Node `POST /resource/std/item_merged`，请求体见 [README 4.1](../README.md#resource) | `id, Name, IconID`，保留完整复合键。仅返回实际命中的记录，不补缺项、不按位置配对 |
| `Equip.GetAsync`、`SearchAsync` | Node `GET /equip/{subtype}?client=std`。详情拆分 EID 后追加 `id`，搜索由 `EquipQuery` 指定类别和筛选项 | `6 → weapon`、`7 → armor`、`8 → trinket`。两者都返回分页形态，单条取匹配的 `ID`。保留 EID、名称、品级、`UiID`、图标及原始属性 |
| `Enchant.GetAsync`、`SearchAsync` | Node `GET /enchant/primary?client=std`。详情传 `id`，`EnchantQuery` 支持 `position, search, subtype` | 根为数组。按 `ID` 核对详情。保留 `Name, UIID, subtype, icon`，`UIID` 可含部位文字 |
| `Enchant.GetStoneAsync`、`SearchStonesAsync` | Node `GET /enchant/stone?client=std`。详情传 `id`，`StoneQuery` 支持 `t1, t2, t3, level, search, attr, page, per` | 根为分页对象。保留 `ID, Name, UIID, stone_level, icon` 及属性信息。`t1/t2/t3` 不得排序或重新编号 |

**查询规则**

- 所有分页对象均保留 `total, per, pages, page, list`，对应 `Page<T>` 的总数、每页大小、总页数、当前页与只读集合。示例统一使用 `Items` 作为模型的集合属性。缺少必需结构要报错。页码与每页条数如传入必须为正数，不把历史默认页长、总数或上限写死。
- `EquipQuery` 至少支持类别、`position, name, id, level, min_level, max_level, attr, _attr, duty, pv_type, BelongSchool, MagicKind, pz, page, per`。属性多值按逗号拼接。精确品级与范围互斥，范围必须双端且下限 ≤ 上限。未验证筛选项见 [README 5.1](../README.md#equip)，不以推测行为作为验收依据。
- 批量请求只接受 `5_`、`6_`、`7_`、`8_` 开头的有效键。先去重，输入为空集合直接返回空集合。若分批，建议每批 80 个，历史成功批量不代表服务上限。使用 `application/json` 和 `{"ids":[...],"fields":["id","Name","IconID"]}`。核对结果键属于本批，未知键不可混入成功结果。不能因请求去重丢失响应中的重复行。
- 资源可按路径投影。按预期形态解析对象、数组、数字或裸文本。仅当预期文本时将未加引号的正文作为文本。对象查询遇到非 JSON 不能静默转成文本。图标字段支持数字及数字字符串，缺失、空白、null、0 视为没有可用图标，其他业务字段不套用该规则。

### 4.2 最小离线响应

以下 JSON 是按端点裁剪的测试输入集合。分页数字和方案摘要为测试构造值。测试时以每个键的**值**作为相应请求的响应体，不把整个集合传给 SDK。批量 POST 的完整三条响应见 [README 4.1](../README.md#resource)。

```json
{
  "plans": {"code":0,"msg":"Success","data":{"total":1,"per":5,"pages":1,"page":1,"list":[{"id":1779563,"title":"箭心犹在_临时","client":"std","mount":10224,"global_level":50,"status":0,"updated_at":"2026-12-30T13:45:59.000Z"}]}},
  "item": {"IdKey":556,"ItemID":555,"Name":"胭脂盒","IconID":251},
  "skill": {"SkillID":47037,"Level":1,"Name":"贯革梨花","IconID":"28351"},
  "buff": {"BuffID":7659,"Level":1,"Name":"命陨","IconID":4557},
  "mergedOne": {"id":"6_44280","Name":"对影阎罗·魉","IconID":26005},
  "weapon": {"total":1,"per":10,"pages":1,"page":1,"list":[{"ID":46492,"Name":"寻踪觅宝·隐声弩","Level":965,"UiID":239928,"_IconID":6839}]},
  "armor": {"total":1,"per":10,"pages":1,"page":1,"list":[{"ID":111928,"Name":"寻踪觅宝·峙野帽","Level":965,"UiID":239905,"IconID":null,"_IconID":7986}]},
  "trinket": {"total":1,"per":10,"pages":1,"page":1,"list":[{"ID":51642,"Name":"倒悬渊·太浮","Level":965,"UiID":246000,"IconID":null,"_IconID":27012}]},
  "enchant": [{"ID":16675,"Name":"定尘血石·伤·腰","UIID":"腰带限时大附魔","subtype":2,"icon":null}],
  "stone": {"total":1,"per":10,"pages":1,"page":1,"list":[{"ID":843,"Name":"彩·见切·锐刃·痛击(陆)","UIID":"30414","stone_level":6,"icon":2341}]},
  "emptyPage": {"total":0,"per":10,"pages":0,"page":1,"list":[]}
}
```

### 4.3 最低测试集

| 用例 | 输入 | 预期结果 |
| --- | --- | --- |
| Q1 | 按心法 10224 查询公开方案，`per=5, page=1`。再返回一个空页 | 路径和筛选正确，`plans` 中摘要不需要 `overview`。空页放在 CMS 响应的 `data` 中，保留元数据 |
| Q2 | `item.555` 及 [README 4.1](../README.md#resource) 的投影示例 | ID 为 555。裸文本“胭脂盒”、标量 251、`[251,1248]`、单对象、对象数组、`[]` 全部分别验证。空单条与空集合按第 2.3 节区分 |
| Q3 | 三键 POST，追加重复键和缺失键。对响应分别乱序、只给 `mergedOne`、给 `[]`、给重复项、给额外未知键 | 验证 JSON 字段、发送去重、按键关联、单对象归一化、空集合及重复保留。不接受未请求的键。若分批，覆盖边界两侧 |
| Q4 | `47037_0` 返回 `skill`，`3098_15` 返回等级 0，再构造空等级。`7659_1` 返回 `buff`，再换为错误等级 | 依次保留技能实际等级 1、0、空和可用图标。Buff 不将其他等级冒充命中。另测错误 ID、无效图标及同一技能多行 |
| Q5 | 三类装备详情，分页首条为其他 ID，`IconID` 与 `_IconID` 冲突，或目标不存在 | 检查三条不同路径、实际 ID 和 EID，还原图标 6839、7986、27012。不存在时不返回第一条。`5_12002` 不能用于装备接口 |
| Q6 | 搜索“对影阎罗”、包含 `&` 或 `+` 的关键词、多属性、`EquipPosition.PrimaryWeapon`、品级 900 或范围 900–1095、翻到第二页 | 逐项核对编码、大小写和页码。单边范围、倒置范围或混用精确值均在发请求前失败 |
| Q6a | 分别用 `EquipQuery` 和 `EnchantQuery` 测试空位置、两种共用编号的武器、暗器和两枚戒指 | `null` 省略参数，主武器与第三武器都发送 `position=0`，`SecondaryWeapon` 发送 `position=1`，两枚戒指都发送 `position=5`。不发送枚举名称 |
| Q7 | 附魔 16675 与 16252、空数组、五彩石 843、空分页 | 16675 保留文字 UIID 和空图标，16252 可用 `{"ID":16252,"subtype":1,"icon":4362,"UIID":"帽子","Name":"风语·头·铸（加速）"}` 组成数组。843 返回 6 级、图标 2341。详情与列表未命中语义不同 |
| Q8 | 五彩石 430 的 `t1=atVitalityBase`、`t2=atPhysicsAttackPowerBase`、`t3=atMeleeWeaponDamageBase`、`level=1` | 按指定次序构造查询。不能拿 `item_merged.5_12002` 的结果替代 `item.30001` 或五彩石详情 |

<a id="tests"></a>

## 5. 测试与证据

### 5.1 默认离线

从根目录按 [README 第 7 节](../README.md#delivery) 还原并运行 Release 测试。默认测试不得访问三个线上服务，即使网络可用也应使用模拟响应。检查测试确实被发现并执行，记录目标框架、通过、失败及跳过数。满足以下条件才算本阶段通过。

- 请求断言覆盖方法、路径、大小写、编码、查询参数和 POST 体。响应断言覆盖对象内容、集合顺序或键、错误类型及状态码。用可控的阻塞响应验证取消、超时和正文大小限制。分别阻塞打开响应流和读取正文，即使底层流不响应取消令牌，SDK 也要在放行前返回正确的异常。主动取消需保留调用方令牌。
- P1 必须经公开方法运行 I1–I4、PZ-1–PZ-9。只跑附录脚本不能证明 SDK 可用。P2 还应运行 Q1–Q8（含 Q6a），单独覆盖每个公开方法。内部投影解析可在内部测试中验证，不为测试扩大公开 API。
- 不依赖固定机器路径、历史对照集或在线响应长度。测试失败信息应能定位到请求标识、部位、字段或数组下标，不泄露完整响应。

### 5.2 显式在线

约定仅在 `JX3BOX_LIVE_TESTS=1` 时运行在线用例，默认跳过。以下命令在已有测试项目且还原成功后执行，临时启用在线组，同时复跑默认测试。在线组需有独立的测试名称和结果，不能将未执行记为通过。

```powershell
$previous = $env:JX3BOX_LIVE_TESTS
try {
    $env:JX3BOX_LIVE_TESTS = '1'
    dotnet test .\JX3BOX.API.sln -c Release --no-restore
    if ($LASTEXITCODE -ne 0) { throw "测试未通过" }
} finally {
    $env:JX3BOX_LIVE_TESTS = $previous
}
```

| 阶段 | 少量真实调用 | 记录或核对 |
| --- | --- | --- |
| P1 | `Icon.GetAsync(2345)`、`Pz.GetAsync(1779563)` | HTTP 和文件签名、实际方案 ID、客户端、更新时间、关键字段。若未更新，按固定样本复核。若已更新，核对网页再决定是否新增样本 |
| P2 | 公开方案第一页，物品 555、技能 `47037_0`、Buff `7659_1`、README 三键批量 POST | 核对实际键、返回等级、集合形态和页码。不要断言动态列表第一名 |
| P2 | 装备 `6_46492`、`7_111928`、`8_51642`，附魔 16675、五彩石 843，检索一次品级范围、附魔与有序石头属性 | 核对详情主键、响应形态、筛选范围及可空图标。不要锁死总数 |

记录时间、版本、端点、脱敏标识、状态和关键差异。网络中断或服务变更要与离线回归分开报告。若需更新基线，重新独立采集 API 与网页导出，先删去个人资料，再同步样本、测试和文档。不得用实现输出覆盖预期值。

<a id="package"></a>

## 6. P3　NuGet 安装验收与发布

### 6.1 本地预发布包

1. 使用 [README 打包命令](../README.md#delivery) 生成 `artifacts/packages/JX3BOX.API.0.1.0-preview.3.nupkg`。示例版本若已用过，改为新的预发布版本并同步下面的引用。
2. 检查包内 `lib/netstandard2.0/JX3BOX.API.dll`、目标框架及 `Newtonsoft.Json` 依赖。核对包名、版本、非官方声明、说明文档和仓库元数据。排除测试项目、Fixtures、私有配置、密钥、游戏素材和未经处理的响应。包说明可使用 README 的精简版。
3. 在源码目录外新建临时目录，将其绝对路径赋给 PowerShell 变量 `$smoke`。在目录中创建 SDK 风格控制台项目 `Smoke.csproj`，使用以下内容。禁止项目引用、手工复制 DLL 或引用源码。把 [README 1.1](../README.md#design) 中的 `Example` 保存为 `Example.cs`，验证公开调用能在 C# 7.3 下编译。

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net48</TargetFramework>
    <LangVersion>7.3</LangVersion>
  </PropertyGroup>
  <ItemGroup>
    <Reference Include="System.Net.Http" />
    <PackageReference Include="JX3BOX.API" Version="[0.1.0-preview.3]" />
  </ItemGroup>
</Project>
```

把测试输入 `pz-1779563.api.json` 复制到该目录。以下 `Program.cs` 只依赖 NuGet 包、框架类库和这一个样本，默认不联网。如果包包含 P2，另补各服务的读取、检索或批量调用。

<details>
<summary>首版独立安装验证程序 · Program.cs</summary>

```csharp
using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using JX3BOX.API;

internal sealed class FixtureHandler : HttpMessageHandler
{
    internal static readonly byte[] Png = Convert.FromBase64String(
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNk+A8AAQUBAScY42YAAAAASUVORK5CYII=");

    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        if (request.Method != HttpMethod.Get) throw new InvalidOperationException();
        HttpContent body;
        switch (request.RequestUri.AbsoluteUri)
        {
            case "https://icon.jx3box.com/icon/2345.png":
                body = new ByteArrayContent(Png);
                body.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("image/png");
                break;
            case "https://cms.jx3box.com/api/cms/app/pz/1779563":
                var json = File.ReadAllText("pz-1779563.api.json", Encoding.UTF8);
                body = new StringContent(json, Encoding.UTF8, "application/json");
                break;
            default:
                throw new InvalidOperationException("Unexpected request");
        }
        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = body });
    }
}

internal static class Program
{
    private static async Task<int> Main()
    {
        Console.WriteLine(typeof(Jx3BoxClient).Assembly.Location);
        using (var http = new HttpClient(new FixtureHandler()))
        {
            var client = new Jx3BoxClient(http);
            var png = await client.Icon.GetAsync(2345);
            var plan = await client.Pz.GetAsync(1779563);
            if (!png.SequenceEqual(FixtureHandler.Png) || plan.Id != 1779563 ||
                plan.EquipList.Count != 12 || plan.EquipList[PzSlots.PrimaryWeapon].Eid != "6_46492")
                return 1;
        }
        if (Environment.GetEnvironmentVariable("JX3BOX_LIVE_TESTS") == "1")
            await new Example().ReadAsync(CancellationToken.None);
        return 0;
    }
}
```

</details>

保持 `$smoke` 指向上述绝对路径，从 SDK 根目录执行下列命令。使用独立目录中的新包缓存，还原第三方依赖时可能需要联网。

```powershell
$feed = (Resolve-Path -LiteralPath '.\artifacts\packages').Path
$project = Join-Path $smoke 'Smoke.csproj'
$cache = Join-Path $smoke 'packages'
dotnet restore $project --packages $cache --source https://api.nuget.org/v3/index.json --source $feed
if ($LASTEXITCODE -ne 0) { throw "独立项目还原失败" }
dotnet build $project -c Release --no-restore
if ($LASTEXITCODE -ne 0) { throw "独立项目编译失败" }
Push-Location -LiteralPath $smoke
try {
    & '.\bin\Release\net48\Smoke.exe'
    if ($LASTEXITCODE -ne 0) { throw "包调用失败" }
} finally {
    Pop-Location
}
```

在 `obj/project.assets.json` 核对精确版本、包类型、编译和运行资产。比较本地包与缓存中对应 `.nupkg` 的 SHA-256，并核对实际加载程序集的路径与文件内容。只有来源一致、安装成功、调用断言通过才算通过。建议对同一版本的 `netstandard2.0` 库另用现代 .NET 项目复测。

### 6.2 公开发布前后

- 确认包名可用性、发布账号权限和第三方数据使用范围。项目采用 BSD 3-Clause 许可证（根目录 `LICENSE`），包元数据使用 `PackageLicenseExpression=BSD-3-Clause` 并记录仓库地址 https://github.com/zeratulag/JX3BOX.API ；不在元数据中虚构未发布的版本。
- 使用语义化版本。公开仓库包含源码、离线测试、许可证、使用说明及变更记录。更新 README 的进度、实际签名、安装命令和可用版本。标签发布前按[发布配置](../README.md#nuget-publish)核对版本、来源提交和包内 DLL。
- 将已通过验证的同一产物用于发布。正式推送需要明确的发布授权，开发和本地验证流程不得自动推送。发布后仅用公开源和新缓存复装指定版本，再复跑独立调用。
- 交付记录至少包含已实现阶段和方法、构建环境与测试数、在线验证时间和未验证项、包路径及版本、独立安装结果、尚未完成的发布事项。只生成本地包时明确标为本地预发布。
