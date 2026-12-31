# JX3BOX.API 开发文档

**JX3BOX.API 是面向剑网3魔盒公开接口的非官方 C# 客户端。** 首个使用方是惊羽诀配装计算器。首版先打通按图标 ID 读取 PNG、按方案 ID 读取配装这两条路径，再扩展游戏资源、装备和附魔查询。

| 项目 | 约定 |
|---|---|
| 文档基线 | 2026-12-30，正式服旗舰端 `std` |
| 工作目录 | `P:\GitHubRepos\JX3BOX.API\`，与 `P:\CalculatorDev\` 分开维护 |
| 已确定 | 使用名称 `JX3BOX.API`，独立项目，向使用方提供 C# 接口 |
| 推荐交付方式 | 独立 Git 仓库，发布 NuGet 包。计算器通过 `PackageReference` 使用指定版本 |
| 当前进度 | 已实现 SDK（P0–P3）：解决方案、13 个公开方法、net48 离线与在线测试、预发布包 0.1.0-preview.3；源码已推送至 https://github.com/zeratulag/JX3BOX.API （BSD 3-Clause）；尚未进行计算器联调与正式 NuGet 发布 |

[设计与接口](#design) · [图标](#icon) · [配装](#pz) · [游戏资源](#resource) · [装备和附魔](#equip) · [实测证据](#evidence) · [计算器接入](#consumer) · [开发与发布](#delivery) · [离线样本](#fixtures)

**阅读约定**　“实测”指当时获得的响应或运行结果。C# 类型、错误策略、缓存参数和发版流程属于建议设计。接口文档较早，历史样本也可能被作者更新，表中的数量和数值用于复验当时的结果。

## 从这里开始

先用 PowerShell 7 在空目录中验证两项公共服务，无需安装 SDK 或登录。以下命令只读，不保存图片或方案。

```powershell
$ErrorActionPreference = "Stop"
$reply = Invoke-RestMethod -Uri "https://cms.jx3box.com/api/cms/app/pz/1779563" -TimeoutSec 10
if ($reply.code -ne 0) { throw "JX3BOX $($reply.code) $($reply.msg)" }
$plan = $reply.data
[pscustomobject]@{
    Id       = $plan.id
    Title    = $plan.title
    Client   = $plan.client
    Level    = $plan.global_level
    Mount    = $plan.mount
    Score    = $plan.overview.score
    Attack   = $plan.data.PhysicsAttackPower
    Haste    = $plan.data.Haste
    Weapon   = $plan.content.PRIMARY_WEAPON.equip
    Icon     = $plan.snapshot.PRIMARY_WEAPON.equip._IconID
}
$png = Invoke-WebRequest -Uri "https://icon.jx3box.com/icon/2345.png" -TimeoutSec 10
$png | Select-Object StatusCode, RawContentLength
```

基线方案为「箭心犹在_临时」，等级 50，心法 10224，装分 17628，攻击力 8068，加速等级 39，主武器索引 46492，图标 6839。`2345` 是独立的缺图测试，不是该武器的图标。若线上数据已变，先看 `updated_at`，再用[固定样本](#fixtures)验证解析逻辑。

<a id="design"></a>

## 1. 项目设计与公开接口

### 1.1 工程边界

建议仓库、解决方案、类库、程序集、NuGet Package ID 和根命名空间统一使用 `JX3BOX.API`。NuGet 和 README 都注明非官方身份。曾讨论的 `JX3BOX.NET` 是旧名称。现有 [JX3BOX.JX3.Interact.ClientHelper](https://github.com/JX3BOX/JX3BOX.JX3.Interact.ClientHelper) 用于本地游戏客户端检测与启动，与本库职责独立。

```text
JX3BOX.API/
├── JX3BOX.API.sln
├── README.md
├── assets/
│   └── icon.png
├── docs/
│   ├── PRD.md
│   └── DEVELOPMENT.md
├── src/JX3BOX.API/
│   ├── JX3BOX.API.csproj
│   ├── Jx3BoxClient.cs
│   ├── Api/                 IconApi、PzApi、ResourceApi、EquipApi、EnchantApi
│   ├── Models/              配装、面板、装备、附魔、资源及分页模型
│   └── Internal/            HTTP 请求、响应解析、字段转换
└── tests/JX3BOX.API.Tests/
    ├── JX3BOX.API.Tests.csproj
    └── Fixtures/            离线输入和网页预期值
```

- 类库采用 SDK 风格 `.csproj`、[.NET Standard 2.0](https://learn.microsoft.com/en-us/dotnet/standard/net-standard)、Any CPU。保持公共调用方式兼容 .NET Framework 4.8 和 C# 7.3。测试项目使用可运行的目标框架，至少覆盖 Windows `net48`。
- HTTP 使用 `HttpClient`，JSON 使用 `Newtonsoft.Json 13.0.4`，与当前计算器一致。SDK 不依赖 WPF、Syncfusion、HandyControl、Fody、计算器源码或本地游戏数据。
- SDK 负责把魔盒不同响应统一成强类型模型，提供原始响应的可选读取方式。应用决定图标缓存、界面通知、方案适用性、本地数据匹配和计算规则。
- 初期只支持读取公开数据。`resource` 的 POST 用于批量查询。不实现登录、保存方案、绕过私有权限或上传本地角色数据。

#### 关键常量的可溯源性

凡是由上游接口定义的关键常量、枚举值和字段映射，都要能从代码直接追溯到原始网页。在定义处的 XML 文档注释中用 `<see href="…">` 链接原文，注明具体章节、表名和列名。整组定义共用来源时，在类型的 `<remarks>` 中注明一次即可。个别成员另有出处时，单独标注。

例如，`PzSlots` 和 `EquipPosition` 分别对应魔盒[《配装方案字段说明》](https://www.jx3box.com/tool/30424)「部位命名」表的 `KEY` 和 `POSITION` 列。后者还要注明 `position` 参数在[《配装器接口 API》](https://www.jx3box.com/tool/32035)中的「装备查询」和「附魔查询」两处用法。

新增或修改定义时，逐项核对原文并同步更新注释和测试。若原文没有说明，标明哪些结论来自实测，记录日期、公开端点和可复核的样本标识。SDK 自行选定的默认值应写明设计依据，避免误记为上游规定。

### 1.2 调用示例

以下为拟定接口，供实现和代码评审使用。在线验证使用了 HTTP 请求和独立测试程序。

```csharp
using JX3BOX.API;
using System.Threading;
using System.Threading.Tasks;

// 在应用中复用同一个客户端。以下方法属于调用方。
public sealed class Example
{
    private readonly Jx3BoxClient _client = new Jx3BoxClient();

    public async Task ReadAsync(CancellationToken ct)
    {
        var plan = await _client.Pz.GetAsync(1779563, ct);
        var attack = plan.Attributes.PhysicsAttackPower;
        var weapon = plan.EquipList[PzSlots.PrimaryWeapon];
        byte[] png = await _client.Icon.GetAsync(2345, ct);

        var equip = await _client.Equip.GetAsync(weapon.Eid, ct);
        var item = await _client.Resource.GetItemAsync(555, ct);
        var buff = await _client.Resource.GetBuffAsync(7659, 1, ct);
        var skill = await _client.Resource.GetSkillAsync(47037, 0, ct);
        var items = await _client.Resource.GetItemsMergedAsync(
            new[] { "6_44280", "7_111502", "8_51662" }, ct);
        var enchant = await _client.Enchant.GetAsync(16675, ct);
        var stone = await _client.Enchant.GetStoneAsync(843, ct);
    }
}
```

建议提供无参构造和接收外部 `HttpClient` 的构造。无参构造复用库内长生命周期客户端。外部传入的实例由调用方管理，SDK 不修改它的全局配置、不释放它。测试用 `HttpMessageHandler` 提供固定响应。所有请求末尾接受可选的 `CancellationToken`，下表省略该参数。

| 调用入口 | 建议返回类型 | 约定 |
|---|---|---|
| `Icon.GetAsync(int iconId)` | `Task<byte[]>` | 有效 PNG 文件内容 |
| `Pz.GetAsync(int planId)` | `Task<PzPlan>` | 方案详情，含部位、属性和奇穴 |
| `Pz.SearchAsync(PzQuery query)` | `Task<Page<PzSummary>>` | 公开方案列表，保留页码、总数 |
| `Resource.GetItemAsync(int itemId)` | `Task<ItemInfo>` | 物品总表的数字 ID |
| `Resource.GetItemsMergedAsync(IEnumerable<string> ids)` | `Task<IReadOnlyList<MergedItem>>` | 返回实际命中的记录，各条保留复合 ID |
| `Resource.GetSkillAsync(int id, int level)` | `Task<SkillInfo>` | 保留实际返回等级，允许图标为空 |
| `Resource.GetBuffAsync(int id, int level)` | `Task<BuffInfo>` | 以 ID 和等级共同识别 |
| `Equip.GetAsync(string eid)` | `Task<Equipment>` | 根据前缀选择装备表，核实返回的 ID |
| `Equip.SearchAsync(EquipQuery query)` | `Task<Page<Equipment>>` | 部位、名称、品级、属性和分页 |
| `Enchant.GetAsync(int id)` | `Task<Enchantment>` | 大小附魔详情 |
| `Enchant.GetStoneAsync(int id)` | `Task<Stone>` | 五彩石详情 |
| `Enchant.SearchAsync(EnchantQuery query)` | `Task<IReadOnlyList<Enchantment>>` | 附魔接口返回数组 |
| `Enchant.SearchStonesAsync(StoneQuery query)` | `Task<Page<Stone>>` | 五彩石接口返回分页对象 |

其余资源先用内部通用查询和投影处理。需要开放通用能力时，传资源类型、ID、字段列表，限制为已知服务和路径。保留原始字段可供排查，避免让应用层承担每种 JSON 形态的解析工作。

### 1.3 请求与错误约定

域名来自 [JX3BOX 公共配置](https://github.com/JX3BOX/jx3box-common/blob/master/data/jx3box.json)。三个域名返回格式不同，分别处理。

| 服务 | HTTPS 根地址 | 解析方式 |
|---|---|---|
| 图标 | `https://icon.jx3box.com/` | 二进制 PNG，检查 HTTP 状态和文件内容 |
| CMS | `https://cms.jx3box.com/` | 先检查 HTTP，再检查外层 `code`、`msg`、`data` |
| 游戏数据 | `https://node.jx3box.com/` | 按端点解析对象、数组、标量、文本或分页结果 |

- 默认正式服 `std`。`resource` 将其放在路径中，装备、附魔和方案列表使用 `client=std`。方案详情按 ID 获取，检查返回的 `client`。`origin` 仅做过物品连通性对照，本文没有验证其数据精度。
- 单条查询无结果时，建议统一抛 `Jx3BoxNotFoundException`，保留 HTTP 状态与可选业务码。集合查询无结果返回空集合。一个存在的对象缺少图标时返回可空 `IconId`，保留对象本身。
- 网络连接失败、服务端错误、业务拒绝和响应解析失败应可区分。调用方主动取消时传播 `OperationCanceledException`。超时单独识别，避免重试永久性失败。缺少必需 ID 时不能靠默认值构造成功对象。
- 正常请求异步执行，库内不依赖 UI 同步上下文。复用连接，按请求设置超时，限制下载大小。批量查询先去重，关联结果时核对 ID。日志保留端点、状态码和必要标识，避免记录完整方案、凭据或个人信息。

<a id="icon"></a>

## 2. 图标服务

`GET https://icon.jx3box.com/icon/{IconID}.png`。无需先调用其他接口。只要已有正确的正数 `IconID`，直接取图即可。

| 测试 ID | 原计算器内置 | HTTP | 类型与大小 | WPF 结果 |
|---|---|---|---|---|
| [2346](https://icon.jx3box.com/icon/2346.png) | 有，3437 B | 200 | PNG，3887 B | 48×48，可解码。正常流程优先内置 |
| [2345](https://icon.jx3box.com/icon/2345.png) | 无 | 200 | PNG，2643 B | 48×48，两个控件均从占位图刷新 |
| `99999999` | 无 | 404 | HTML，153 B | 保留占位图 |

这些样本无需登录、Token 或特殊请求头。文件大小用于识别当次响应，不能作为长期断言。建议 SDK 检查 HTTP 成功状态、类型与 PNG 签名 `89 50 4E 47 0D 0A 1A 0A`，应用成功解码后再写缓存。网络可访问性、服务配额和素材再分发许可应分别确认。

### 先区分缺少文件还是缺少标识

| 已知信息 | 取得图标的路径 |
|---|---|
| 有 `IconID`，缺 PNG | `Icon.GetAsync(iconId)` |
| 有物品总表 ID 或本地数字 `UIID` | `resource/std/item.{UIID}` → `IconID` → PNG |
| 有装备 `EID` | `resource/std/item_merged.{EID}` → `IconID`，或 `equip` → `_IconID` |
| 有附魔 ID | `enchant/primary` → `icon`。若为空，需另有本地数字 UIID 才能走物品表 |
| 只有技能或 Buff 标识 | 查询实际返回的等级和图标，并保留本地映射优先级。见[比对结果](#evidence) |

例如 [物品 2346](https://node.jx3box.com/resource/std/item.2346) 是棹歌流裳，图标 ID 为 `2095`。直接请求 `2346.png` 取到的是图标编号 2346，对应关系完全不同。

<a id="pz"></a>

## 3. 配装方案

参考 [配装器接口 API](https://www.jx3box.com/tool/32035) 和 [配装方案字段说明](https://www.jx3box.com/tool/30424)。前者最后修改于 2022-11-01，后者为 2021-12-10。文档中的 [方案 70](https://cms.jx3box.com/api/cms/app/pz/70) 仍可读取，属于 `std`、110 级、心法 10081，不能用它代替当前惊羽诀样本。

### 3.1 详情与列表

| 操作 | 方法与路径，根地址为 CMS | 实测 |
|---|---|---|
| [读取方案](https://cms.jx3box.com/api/cms/app/pz/1779563) | `GET /api/cms/app/pz/{id}` | `code=0`，方案位于外层 `data` |
| [查公开方案](https://cms.jx3box.com/api/cms/app/pz?client=std&mount=10224&per=5&page=1) | `GET /api/cms/app/pz?client=std&mount=10224&per=5&page=1` | `data` 含 `total,per,pages,page,list`。动态列表顺序会变 |
| 不存在的方案 | `GET /api/cms/app/pz/99999999` | HTTP 200，`{"code":50006,"msg":"方案不存在","data":null}` |

公开列表是额外实测入口。仅凭 `std` 无法判断游戏等级，详情还要核对 `global_level`。心法、等级限制属于消费端业务规则，SDK 应原样返回其他可读方案。配装网页的 `/pz/edit/1779563` 和 `/pz/view/1779563` 都对应同一个数字 ID。

### 3.2 字段映射

设 `p = response.data`。`p.data` 是面板，`p.content` 是装备配置，`p.snapshot` 保存详细快照。`p.overview` 仅含概览信息，不足以重建整个面板。

| 原始字段 | SDK 建议字段 | 网页「导出 → 数据版」或用途 |
|---|---|---|
| `p.id, p.title` | `Id, Title` | 方案 ID 用于核对，标题写入 `Title` |
| `p.client, p.global_level, p.mount` | `Client, GlobalLevel, Mount` | `Mount` 输出数字。源值兼容数字和数字字符串 |
| `p.overview.score` | `Score` | `Score`，避免从基础装备分相加猜测 |
| `p.data` | `Attributes` | 将对应字段平铺到导出对象根层。样本含 27 项，见附录 B |
| `p.content[slot]` | `EquipList[slot]` | `EquipList`，映射 `equip` 并保留强化配置 |
| `p.snapshot[slot].equip` | 装备详情 | `ID, Name, Level, UiID, _IconID` 等，校验部位及展示 |
| `p.talent_pzcode` | `Talents` | 保序提取 `id, name` 组成 `TalentCode`，额外的 `icon` 可用于展示 |
| `p.talent_id, p.talent_code` | 奇穴预设 ID 和编码 | `sq, xf, client, version` 用于追溯，避免用 `sq` 代替技能 ID |
| `p.status, p.updated_at` | 可见性和更新时间 | 样本 `status=0`。时间用于判断线上方案是否有变化 |

建议 `PzPlan.EquipList` 以部位名为键，值为 `PzEquipment`。`Attributes` 保留面板原有单位。比率使用 `double`，如 `0.0029296875` 代表 `0.29296875%`。面板显示值对应 `HastePercent`，不要误读为 `BaseHastePercent`。本次后者为 `0.0038583682070459737`。字段缺失和真实的数值 0 需要区分。

### 3.3 装备标识与空槽

计算器和网页导出使用 `EID = TabType + "_" + 装备主键`。样本 `content.HAT.id` 是空字符串，实际索引在 `content.HAT.equip`。应还原为 `7_111928`。`snapshot.HAT.equip.ID` 应与主键一致。不要把 `UiID`、`IconID` 或部位编号拼进 EID。

部位键、枚举成员和 EID 前缀的完整对照见 [README 3.3](../README.md#slots)。已知部位使用 `PzSlots` 字符串常量，装备与附魔查询使用可空枚举 `EquipPosition?`。

1. `EquipPosition.TertiaryWeapon` 与 `EquipPosition.PrimaryWeapon` 共用编号 0，`EquipPosition.Ring2` 与 `EquipPosition.Ring1` 共用编号 5。用独立的字符串键区分部位。仅在发送查询时将枚举转换为整数。
2. `strength` 是精炼等级，`embedding` 是按孔位排序的五行石等级数组。戒指样本为空数组。`stone` 是五彩石，`enhance` 是小附魔，`enchant` 是大附魔。
3. 对可选 ID 兼容空字符串、`null` 和数字。建议模型中用 `int?` 表示未设置，生成网页格式时再还原空字符串。不能将所有数字字段的 0 都转为空。
4. 跳过本次没有装备的 `TERTIARY_WEAPON`，其他心法可能使用此槽。旧方案可能含 `FOOD`，不应拼成装备。遇到不认识的非空部位时保留原始信息并给出诊断。
5. 面板、装备、奇穴可独立读取。单独缺少奇穴时保留可用配装。需要导入装备却未得到有效部位时，消费端应停止导入并保留原方案。

<a id="resource"></a>

## 4. 游戏数据 resource

参考 [游戏数据 API 开发者文档](https://www.jx3box.com/tool/44669)，最后修改于 2022-11-19。根地址为 `https://node.jx3box.com`。

### 4.1 查询语法与批量 POST

| GET 路径 | 预期形态或实测值 |
|---|---|
| `/resource/std/item.555` | 对象，胭脂盒，`IconID=251` |
| `/resource/std/item.555.Name` | 响应正文为裸文本 `胭脂盒`，即使标注 JSON 也未加引号 |
| `/resource/std/item.555.IconID` | 标量 `251` |
| `/resource/std/item.555.[ItemID,Name,IconID]` | 只含三个所选字段的对象 |
| `/resource/std/item.[555,556].IconID` | 标量数组 `[251,1248]` |
| `/resource/std/item.[555,556].[ItemID,Name,IconID]` | 两项对象组成的数组 |
| `/resource/std/item.[555,99999999].[ItemID,Name,IconID]` | 只命中一条，直接得到单个对象 |
| `/resource/std/item.99999999` | HTTP 200，正文 `[]`，仅查 `.IconID` 时也为 `[]` |

方括号可用 `%5B`、`%5D`。用 `curl.exe` 测试未编码的方括号时加 `--globoff`。需要关联结果时，选择多个字段且包含主键，不能依据响应下标还原。

多 ID 查询可直接向资源类型路径 POST。实测请求和响应如下。

```http
POST /resource/std/item_merged HTTP/1.1
Host: node.jx3box.com
Content-Type: application/json

{"ids":["6_44280","7_111502","8_51662"],"fields":["id","Name","IconID"]}
```

```json
[
  {"id":"6_44280","Name":"对影阎罗·魉","IconID":26005},
  {"id":"7_111502","Name":"崩窟护手","IconID":5882},
  {"id":"8_51662","Name":"蜀月御厨戒指·刀功","IconID":1231}
]
```

另一次按 `6_44280,7_111502,5_12002` 请求，服务最先返回 `5_12002`。单对象、数组、空数组统一为集合后再处理。对技能查询还要保留降级后的等级、重复结果和空字段。实测用每批 80 个 ID 完成装备核对，未探测服务上限。

### 4.2 资源类型与主键

文档列出的 14 类资源均取得过非空样本。下表路径片段接在 `/resource/std/` 后。取得数据只证明相应样本可读取，各字段的适用性需单独验证。

| 资源 | 示例 | 关键含义 |
|---|---|---|
| `item` | [item.555](https://node.jx3box.com/resource/std/item.555) | 物品总表，`ItemID` 连接本地数字 UIID |
| `item_merged` | [item_merged.6_44280](https://node.jx3box.com/resource/std/item_merged.6_44280) | `ItemType_ItemIndex`，普通物品用 5，装备用 6/7/8 |
| `equipdb` | [equipdb.6_100](https://node.jx3box.com/resource/std/equipdb.6_100) | `TabType_ID`，样本没有可用的 `IconID` |
| `armor` | [armor.111502](https://node.jx3box.com/resource/std/armor.111502) | 防具数字主键，样本 `IconID=null` |
| `weapon` | [weapon.44280](https://node.jx3box.com/resource/std/weapon.44280) | 武器或暗器主键，需区分数字 `UiID` |
| `trinket` | [trinket.51662](https://node.jx3box.com/resource/std/trinket.51662) | 饰品主键，样本 `IconID=null` |
| `equipset` | [equipset.7285](https://node.jx3box.com/resource/std/equipset.7285) | 套装 ID |
| `skill` | [skill.2716_0](https://node.jx3box.com/resource/std/skill.2716_0) | `SkillID_Level`，剑破虚空，`IconID` 是字符串 `"2949"` |
| `buff` | [buff.112_8](https://node.jx3box.com/resource/std/buff.112_8) | `BuffID_Level`，清心静气，图标 414 |
| `other` | [other.12002](https://node.jx3box.com/resource/std/other.12002) | 普通物品索引，不能与物品总表 ID 混用 |
| `enchant` | [enchant.12374](https://node.jx3box.com/resource/std/enchant.12374) | 附魔主键，`UIID` 可能是部位文字 |
| `doodad` | [doodad.1](https://node.jx3box.com/resource/std/doodad.1) | 交互物件 ID |
| `quest` | [quest.100](https://node.jx3box.com/resource/std/quest.100) | `QuestID`，名称为 `QuestName`。`quest.1` 为空 |
| `achievement` | [achievement.1](https://node.jx3box.com/resource/std/achievement.1) | 成就 ID |

**实测反例**　五彩石 `430` 的 `UIID=30001`、`TabType=5`、`TabIndex=12002`。`item.30001` 对应壹级、图标 2324，而 `item_merged.5_12002` 对应贰级、图标 2325。对这样的记录，优先按已知 UIID 或五彩石专用 ID 查询。不能按这一个例子推导所有索引都要减一。

<a id="equip"></a>

## 5. 装备、附魔与五彩石

本节均使用 `https://node.jx3box.com`，客户端通过查询参数显式指定 `client=std`。名称和中文关键词按 UTF-8 进行 URL 编码。

### 5.1 装备查询

`GET /equip/{subtype}?client=std&id={数字ID}`。从 `6_46492` 拆出类型 `weapon` 和 ID `46492`。按 ID 取单条时仍返回分页对象，读取 `list` 且检查实际 ID。

| 实测请求 | 装备名 | `_IconID` |
|---|---|---:|
| [weapon，46492](https://node.jx3box.com/equip/weapon?client=std&id=46492) | 寻踪觅宝·隐声弩 | 6839 |
| [armor，111928](https://node.jx3box.com/equip/armor?client=std&id=111928) | 寻踪觅宝·峙野帽 | 7986 |
| [trinket，51642](https://node.jx3box.com/equip/trinket?client=std&id=51642) | 倒悬渊·太浮 | 27012 |

**装备和方案快照优先取 `_IconID`。** 常规字段 `IconID` 可能缺失、为空或与 `_IconID` 不同。字段 `UiID` 可进一步查 `item`。`_Attrs`、`_AttrType`、`_Magic1Type` 至 `_Magic16Type`、`_DiamondAttributeID1` 至 `_DiamondAttributeID3` 等详细信息可用于展示和核查，计算器仍按本地数据计算。

| 参数 | 用途及限制 |
|---|---|
| `position, name, id` | 部位、名称模糊搜索、数字主键。位置表见 [README 3.3](../README.md#slots) |
| `level, min_level, max_level` | 精确品级或范围。建议精确值与范围二选一，查询范围时同时传上下限 |
| `attr, _attr` | 简化属性或精确属性名，多项以逗号连接。参考[属性名称对照表](https://www.jx3box.com/tool/8137) |
| `duty, pv_type` | 职责 1 内功、2 外功、3 防御、4 治疗。方向 1 PvE、2 PvP、3 PvX |
| `BelongSchool, MagicKind, pz` | 门派、类别、是否限定配装器检索范围。保留请求参数大小写 |
| `RecommendID, Quality, DetailType` | 文档列出的附加筛选，未逐一验证 |
| `page, per` | 页码、每页条数。实测默认每页 10 条，旧文档为 50 条。文档标注上限 100，未作上限测试 |

分页对象包含 `total, per, pages, page, list`。无结果时 `total=0`，`list=[]`。名称搜索 `weapon?client=std&position=0&name=对影阎罗&level=672&per=3` 得到 2 条，不能仅凭相似装备名选第一条。

**范围回归用例**　对 `/equip/armor?client=std&position=3&duty=2&pv_type=1&per=3` 分别追加以下条件。条数是当时数据，长期测试应检查返回品级及翻页行为。

| 附加条件 | 当时总数 | 观察 |
|---|---:|---|
| 无、仅 `min_level=900` 或仅 `max_level=1095` | 各 2764 | 三次首屏 ID 相同，仅传下限仍出现 1 品 |
| `min_level=900&max_level=1095` | 18 | 首三条品级 900、900、965 |
| `level=900` | 2 | 精确值筛选生效 |

### 5.2 附魔和五彩石

| 端点 | 请求参数 | 返回值 |
|---|---|---|
| `GET /enchant/primary` | `client, id, position, search, subtype` | 数组，无结果为 `[]` |
| `GET /enchant/stone` | `client, id, t1, t2, t3, level, search, attr, page, per` | 分页对象，无结果为 `list=[]` |

`subtype` 文档约定 1 小附魔、2 大附魔、3 五彩石、4 五行石。五彩石的 `t1/t2/t3` 按属性顺序精确筛选。`level` 文档列为 1 至 6。附魔和五彩石的图标字段是小写 `icon`。

| 样本 | 实际响应 | 使用建议 |
|---|---|---|
| [小附魔 16252](https://node.jx3box.com/enchant/primary?client=std&id=16252) | 加速等级提高 39，`icon=4362` | 同一 ID 的存档快照写作“急速”，实时接口写作“加速”。按 ID 匹配 |
| [大附魔 16675](https://node.jx3box.com/enchant/primary?client=std&id=16675) | 定尘血石·伤·腰，`icon=null`，`UIID` 为“腰带限时大附魔” | 本地数字 UIID 为 296454，[查物品表](https://node.jx3box.com/resource/std/item.296454) 得图标 28127 |
| [大附魔 16690](https://node.jx3box.com/enchant/primary?client=std&id=16690) | 定尘血玉·伤·腰，`icon=null` | 本地 UIID 296469 → 图标 28125 |
| [五彩石 843](https://node.jx3box.com/enchant/stone?client=std&id=843) | 彩·见切·锐刃·痛击(陆)，`stone_level=6`，`icon=2341` | 与主武器样本一致 |
| [五彩石 430](https://node.jx3box.com/enchant/stone?client=std&id=430) | 彩·霸体·锐刃·狂攻(壹)，`icon=2324` | `t1=atVitalityBase`、`t2=atPhysicsAttackPowerBase`、`t3=atMeleeWeaponDamageBase`、`level=1` 可复现 |

筛选 `subtype=2&position=6&search=伤` 的 21 条记录中，图标均为空。`subtype=1&position=3&search=加速` 的 51 条记录中，仅 15 条返回正数图标。**附魔 ID 本身不足以确定物品总表 ID。** SDK 不应猜测映射或内置某个计算器的对照表。

<a id="evidence"></a>

## 6. 已完成的验证与结论边界

### 6.1 方案 1779563 的网页对照

对照来源为[方案详情 API](https://cms.jx3box.com/api/cms/app/pz/1779563)、[用户指定的魔盒编辑页](https://www.jx3box.com/pz/edit/1779563)的装备属性面板和「导出 → 数据版」。无需编辑权限时，可访问[公开查看页](https://www.jx3box.com/pz/view/1779563)。网页导出和接口是两份独立采集的输入，附录保留了可复用的 JSON。

- 正式服 50 级惊羽诀，`mount=10224`，标题「箭心犹在_临时」，装分 17628。12 件装备均为 965 品、精炼 6/6，18 个镶嵌孔均为 7 级，部位、装备 ID、孔位和强化配置逐项一致。
- 帽子小附魔 16252，腰带和上衣大附魔分别为 16675、16678，主武器五彩石 843。其余部位的未设置状态也一致。
- 奇穴预设「【苍生铸世】寒江百里流」，预设 ID 589116。9 项技能的名称、ID 和顺序全部吻合，具体内容见附录 B。
- 网页导出的 27 项面板属性中，26 项原始数值完全相等。仅 `PhysicsCriticalStrikeRate` 有差异，API 为 `0.18986084174032977`，网页为 `0.18986084174032974`，绝对差约 `2.78 × 10⁻¹⁷`。按双精度浮点数比较，建议比率容差 `1e-12`，整数精确比较。

| 面板项目 | API 等级或数值 | 网页显示 |
|---|---:|---:|
| 力道 / 最大气血 | 2353 / 51196 | 2353 / 51196 |
| 基础攻击 / 攻击力 | 6727 / 8068 | 6727 / 8068 |
| 会心 | 1711 | 18.99% |
| 会心效果 | 208 | 180.94% |
| 破防 | 2630 | 25.34% |
| 无双 | 4109 | 58.32% |
| 加速 | 39 | 0.29% |
| 破招 | 0 | 0 |
| 外功防御 / 内功防御 | 455 / 419 | 4.04% / 3.73% |
| 御劲 / 化劲 | 0 / 0 | 0 / 9.96% |

页面上的百分数经过舍入。测试时以网页导出的原始比率为准，不能把会心效果 `1.80935…` 当作 `0.80935…`。面板等级为 0 时也不能推断比率必为 0，例如化劲。

### 6.2 三份方案与计算器解析器

在独立进程中使用 .NET Framework 的 `HttpClient`，将 CMS 返回映射到计算器所需结构，再调用现有 Release 程序的 `JBBB.TryReadFromJSON()`。按部位核对 EID、精炼、五行石数组、五彩石和大小附魔。

| 公开方案 | 装分 | 外功攻击 | 本地装备命中 | 转换后配置读回一致 |
|---|---:|---:|---:|---:|
| [1779563](https://cms.jx3box.com/api/cms/app/pz/1779563) | 17628 | 8068 | 12/12 | 12/12 |
| [1819804](https://cms.jx3box.com/api/cms/app/pz/1819804) | 23156 | 10044 | 12/12 | 12/12 |
| [1817302](https://cms.jx3box.com/api/cms/app/pz/1817302) | 24022 | 10033 | 12/12 | 12/12 |

- 三份原始 CMS JSON 直接传入现有解析器，均得到 `Success=true` 且 `EquipList=null`。只检查反序列化成功会漏掉这一问题。
- 36 个装备栏位涉及 35 件不同装备。快照与本地数据相比，装备图标 36/36 一致，五彩石 3/3 一致，小附魔 20/22 一致、2 个为空，大附魔 12 个均为空。这里按栏位出现次数统计。
- 对缺图涉及的 9 个不同附魔 ID，使用本地数字 UIID 查询 `item` 均补得匹配图标。验证过的 2 个小附魔为 `16598,16600`，7 个大附魔为 `16675,16678,16690–16694`。
- 计算器 `JY_Setting.json` 的 `DefaultJB` 与 1779563 的装备配置一致，面板仅有前述浮点差异。标题是 `Test_临时`，且保留旧的 12 奇穴，不能拿它当本次 9 奇穴的预期值。

### 6.3 正式服 resource 批量比对

本次使用 `P:\CalculatorDev\JYCalculator\JYCalculator\Resource\Data\` 的工作簿。装备按 EID，物品按数字 UIID，技能和 Buff 按 ID 与等级组成的键查询。仅保留标识格式有效且本地图标 ID 为正数的记录，按查询键去重。相同键的本地样本无图标冲突。

| 来源 | 查询 | 行数 → 有效行 → 去重键 | 键和图标均匹配 |
|---|---|---|---:|
| `pz.xlsx / armor` | `item_merged` | 194 → 194 → 194 | 194/194 |
| `pz.xlsx / weapon` | `item_merged` | 115 → 115 → 115 | 115/115 |
| `pz.xlsx / trinket` | `item_merged` | 146 → 146 → 146 | 146/146 |
| `JY_Output.xlsx / Item_DT` | `item` | 119 → 110 → 110 | 110/110 |
| `JY_Output.xlsx / QiXue` | `skill` | 60 → 60 → 36 | 36/36 |
| `JY_Output.xlsx / Buff` | `buff` | 89 → 54 → 54 | 38/54 |
| `JY_Data.xlsx / SkillInfo` | `skill` | 73 → 47 → 42 | 1/42 |

**如何解释这些数字**

- 455 件装备的名称、数字 UIID 和图标都一致，涉及 132 个不同图标，仓库中均已有 PNG。装备库全命中并不能验证缺图路径，缺图测试另用 `2345`。
- 54 个 Buff 键都返回对应等级，15 个图标为空或 0，1 个不同。`12740_1` 本地为 923，远端名称“测试”、图标 13。`7659_1`、`7659_2` 均返回命陨、图标 4557。
- 42 个伤害技能键的批量请求返回 24 行、23 个不同返回键。按请求键统计，37 个未得到相同等级的记录，其中包含空等级。余下 5 个里有 4 个图标为 0 或空，只有 `3121_1` 严格匹配。放宽到同 ID 且图标相同，仍仅 2/42。
- [穿心弩 3098_15](https://node.jx3box.com/resource/std/skill.3098_15) 返回等级 0、图标 3178，与本地图标一致。[追命箭 6920_28](https://node.jx3box.com/resource/std/skill.6920_28) 返回等级 0、图标 `"13"`，本地为 3177。`47037_0` 返回贯革梨花、等级 1、图标 28351。不得将请求等级填回响应来掩盖差异。
- 这些是特定工作簿与魔盒的匹配结果。不能将 `1/42` 解释为服务可用率，也不能将装备样本的 100% 外推到所有版本。计算器继续以对应版本解包和已确认业务规则为准。

当次核查使用的工作簿 SHA-256 如下。后续版本出现差异时，先确认输入是否相同。独立仓库不需要收录这些工作簿。

```text
pz.xlsx          30BB568EEB1E8F91039B64CA64FF9A625E1CDFB0845F7E8ABE9FA796A9F825F9
JY_Output.xlsx   952A9599460F896BDC0EDBC54A1E7DCA4D1EACEA3051133BE44D3EA22BA4BD56
JY_Data.xlsx     6AC9833C20233510105D3955881875E119F02123964CADE4047A86B263B980FB
```

<a id="consumer"></a>

## 7. 计算器如何接入

以下路径相对 `P:\CalculatorDev\`，只用于后续应用侧联调。SDK 的还原、构建、单元测试和打包都应能脱离该目录运行。

### 7.1 配装 ID 或链接导入

1. 保留已有的魔盒数据版 JSON 导入。新的输入路径接受正整数方案 ID，或从魔盒 `/pz/edit/{id}`、`/pz/view/{id}` 链接中解析 ID。只将数字交给 SDK，使用固定 CMS 主机发请求。
2. 计算器侧 `Jx3BoxAdapter` 获取 `PzPlan` 后核对正式服、当前等级和心法。当前预期为 `std / 50 / 10224`。不满足条件时向用户说明原因，避免覆盖当前配装。
3. 将 `Attributes` 映射到 `JBBB` 对应属性，将 `EquipList` 转成 `JBPZEquipSnapshotCollection`。按本地 EID、附魔与石头 ID 预检，列出无法匹配的部位。若需还原网页数据版，还要保留 `Mount` 和 `TalentCode`，当前 `JBBB` 模型没有这两个成员，需在适配时单独处理。
4. 校验完成后复用现有消息及加载流程。面板导入使用魔盒属性，装备导入使用本地数据重新计算。两种模式的结果应分别验收。超时、取消、无效方案和本地缺项都要测试原状态是否保留。

| 本地代码位置 | 核查点 |
|---|---|
| `JX3CalculatorShared/JX3CalculatorShared/ViewModels/ImportDataDialog/ImportDataJX3BoxViewModel.cs` | 现有文本解析和导入命令 |
| `JX3CalculatorShared/JX3CalculatorShared/Src/Class/JBBB.cs` | `TryReadFromJSON` 仅检查反序列化对象非空 |
| 同目录 `JBPZEquipSnapshot.cs`、`JBPZEquipSnapshotCollection.cs` | 装备 EID、可空强化 ID、镶嵌数组和部位字典 |
| `JX3PZ/JX3PZ/ViewModels/PzMainWindowViewModels.cs` | `Load(JBBB)` 使用 `EquipList`，空值会中断加载 |
| `JX3PZ/JX3PZ/ViewModels/PzTab/EquipSelectViewModel.cs` | `Load(string eid)` 未找到装备时会清空选择 |

### 7.2 缺图时的异步替换

原应用内置 860 张 `Resource/Icons/*.png`。29 处 XAML 绑定经 `IconIDToImgConverter → ImageLib.GetIcon → BindingTool.IconID2Image → Path2Image` 加载。当前 `new BitmapImage(packUri)` 缺图时会抛 `IOException`，创建失败也不会写入字典。

**已复现**　使用现有 Release 中的转换器做独立 WPF 测试。首次绑定缺图时 `Image.Source` 为空，已有图切到缺图时旧图可能残留，重复绑定会重复抛错。异常到达 `DispatcherUnhandledException`，测试中没有触发 `ImageFailed`。应用全局处理器会记录并提示错误，无法替代缺图处理。

**建议流程**

1. 内存已命中则复用，否则先尝试内置资源，再查 `%LocalAppData%\JYCalculator\Icons\{id}.png`。新版内置图应优先于旧缓存。负数是本地占位或部位图标，先查内置。没有对应图时退回 `-1.png`。只有正数可发起网络请求。
2. 首次缺图时立即返回占位图。按 ID 缓存独立的 `DrawingImage`，内部 `ImageDrawing.ImageSource` 初始指向默认位图。同一 ID 的多个控件共享该对象，不同 ID 不能共享同一个可变对象。
3. 后台请求 `Icon.GetAsync`。建议同 ID 合并请求，最多 4 个并发，单次超时 5 秒。404 暂存失败结果，网络临时错误允许稍后重试。断网时保留占位图，避免反复弹窗。
4. 在后台用 `BitmapCacheOption.OnLoad` 读取并解码，成功后冻结下载位图，回到 UI 线程替换内部图片。保留外层 `DrawingImage` 可变，利用 [WPF Freezable 变更通知](https://learn.microsoft.com/en-us/dotnet/desktop/wpf/advanced/freezable-objects-overview) 刷新。只有有效图片可写盘，磁盘写入失败不应阻止显示。
5. 计算器侧只扩展普通图标入口及缓存值类型为 `ImageSource`。检查 `JX3CalculatorShared/JX3CalculatorShared/Utils/BindingTool.cs`、`Views/Converter.cs` 和直接构造位图的 `JX3PZ/JX3PZ/ViewModels/EquipShow/EquipShowStoneViewModel.cs`。五行石 `Resource/Diamond` 和通用 `Resource/Images` 不接入该地址。

**独立实验结果**　用本地缺少的 2345 验证过两个 WPF 控件共享同一图源。下载期间 UI 仍能处理回调，下载后两张图均更新，转换器没有被再次调用。404 时两张图均保留占位。另以物品 555、技能 2716_0、Buff 112_8 实测从资源查询到图标 251、2949、414 的完整路径，三个 PNG 均成功解码并渲染。尚未在计算器本体实现磁盘缓存、并发策略或整窗回归。

<a id="delivery"></a>

## 8. 开发顺序、测试与发布

| 阶段 | 建议工作 | 最低验收条件 |
|---|---|---|
| P0 | 创建独立解决方案、类库与测试项目，建立 HTTP 和错误处理 | 不引用计算器也可构建。模拟 HTTP 失败、超时、取消、CMS 业务错误、异常正文 |
| P1 | 图标和配装详情 | 200 PNG、404 HTML、损坏图片。用附录 A 解析得到附录 B 的全部有效字段 |
| P2 | 资源查询与批量 POST | 通过裸文本、标量、数组、单对象、空结果、乱序、重复、等级不符和空图标测试 |
| P2 | 装备、附魔、五彩石和方案列表 | 通过三类 EID、分页、范围、未命中、空附魔图标及属性顺序测试 |
| P3 | 本地预发布包与计算器联调 | 真实应用导入与网页导出核对。验证缺图刷新、离线回退、失败不破坏原配装和 Release 单 EXE |
| 发布 | 版本化 NuGet 包、使用说明和可选的公开仓库 | 从干净环境还原、安装及测试，记录版本和破坏性变更 |

### 8.1 测试分层

- **默认离线**　提取附录 A、B 作为输入和独立预期。模拟 HTTP 响应。按键比较 JSON 对象，数组按顺序比较。精确核对 12 个部位、18 个孔、9 个奇穴、标题、心法、装分和所有 27 项面板值。加入错误码 50006、空槽、无对应装备、缺失面板等反例。
- **显式在线**　用第 2 至 5 节的公开样本做少量连通性和结构测试，记录时间与返回标识。若 `updated_at` 或方案内容变化，重新对照网页后再决定是否更新样本。不要让上游短暂不可用直接判定离线解析回归。
- **Windows 集成**　在 CalculatorDev 单独测试。使用 VS 2026 自带 MSBuild 构建 Debug/x64 与 Release/x64，验证真实启动、首次计算和导入后各部位。检查 [Costura](https://github.com/Fody/Costura) 是否嵌入 SDK 和所需依赖，再用隔离目录启动并实际调用 SDK。单看输出目录中是否存在 DLL 不足以验收。

### 8.2 NuGet 交付

推荐让计算器继续保留原有三个项目，由 `JYCalculator.csproj` 直接添加 [PackageReference](https://learn.microsoft.com/en-us/nuget/consume-packages/package-references-in-project-files)。SDK 源码不需要位于计算器仓库。必要时可以临时用项目引用联合调试，同一次构建只采用一种引用方式。

在 SDK 根目录执行以下命令。每步成功后再执行下一步，打包时直接复用 Release 测试构建的 DLL。

```powershell
dotnet restore .\JX3BOX.API.sln
dotnet test .\JX3BOX.API.sln -c Release --no-restore
dotnet pack .\src\JX3BOX.API\JX3BOX.API.csproj -c Release --no-build -o .\artifacts\packages
```

将 `artifacts\packages` 临时配置为本地包源，在计算器中安装对应版本。每个测试包使用新的预发布版本，避免本机缓存复用旧包。以下为首次联调的引用示例，方括号表示严格要求该版本。

```xml
<ItemGroup>
  <PackageReference Include="JX3BOX.API" Version="[0.1.0-preview.3]" />
</ItemGroup>
```

建议采用语义化版本、[Source Link 与调试符号](https://learn.microsoft.com/en-us/dotnet/standard/library-guidance/sourcelink)。许可证已确定为 BSD 3-Clause（见根目录 `LICENSE`），公开仓库为 https://github.com/zeratulag/JX3BOX.API ，通过 GitHub Actions 按版本标签测试和打包。正式发布前再核对包名可用性、发布账号权限和第三方数据使用条件。只发布 SDK 所需内容，排除个人信息、计算器私有代码、授权密钥、整份线上响应及游戏素材。版本列表见 [NuGet](https://www.nuget.org/packages/JX3BOX.API)。

<a id="nuget-publish"></a>

### 8.3 GitHub Actions 与 nuget.org

**首次配置**

1. 在 GitHub 仓库的 Settings → Environments 创建 `nuget` 环境。添加环境密钥 `NUGET_USER`，值为 nuget.org 个人资料中的用户名。建议限制为 `v*` 标签部署并配置发布审批。
2. 在 nuget.org 个人菜单进入 [Trusted Publishing](https://learn.microsoft.com/en-us/nuget/nuget-org/trusted-publishing)，选择包所有者，添加 GitHub 策略。仓库所有者填 `zeratulag`，仓库填 `JX3BOX.API`，工作流文件只填 `publish.yml`，环境填 `nuget`。包名范围限定为 `JX3BOX.API`。首次提交需允许创建新包，后续可限制为发布已有包的新版本。
3. 仅发布任务拥有 `id-token: write`，使用 [NuGet/login](https://github.com/NuGet/login) 换取短期密钥。仓库无需保存长期 NuGet API Key。

**发布步骤**

1. 在 `src/JX3BOX.API/JX3BOX.API.csproj` 更新 `Version` 和 `PackageReleaseNotes`，核对 `docs/NUGET.md`、许可证与提交内容。将变更合入主分支。未提交的改动不属于当前 Git 提交，不要将这种工作区构建的包上传到公开源。
2. 查看 [CI](../.github/workflows/ci.yml) 构建结果。需复核在线接口时，在 Actions → CI → Run workflow 手动运行。在线测试独立于离线发布检查。
3. 确认要对外发布后，在目标提交上创建与版本完全匹配的标签。以当前版本为例，执行 `git tag v0.1.0-preview.3` 和 `git push origin v0.1.0-preview.3` 会触发[公开发布](../.github/workflows/publish.yml)。普通分支推送不会上传到 nuget.org。
4. 标签工作流复用 CI，检查包版本、来源提交、README、许可证、XML 及实际测试的 DLL。发布任务下载同一次运行的包并上传，不重新构建。若索引完成，从仅配置 nuget.org 的新缓存按精确版本复装，运行 [PRD 独立示例](PRD.md#package)。

<a id="fixtures"></a>

## 附录　1779563 离线回归样本

两个代码块可分别保存为 `tests/JX3BOX.API.Tests/Fixtures/pz-1779563.api.json` 和 `pz-1779563.web.json`。前者模拟接口，后者作为预期。两者用途不同，不应从 SDK 的实际输出反向生成预期值。

### A. API 输入节选

源自 [CMS 方案接口](https://cms.jx3box.com/api/cms/app/pz/1779563)，`updated_at` 为 `2026-12-30T13:45:59.000Z`。保留外层业务码、原始部位结构、奇穴、27 项面板属性、总分和装备快照的关键字段。已删去用户资料、描述、其他属性和快照细节，调整了键顺序和排版。输入完整性测试需另采样。

```json
{
  "code": 0,
  "msg": "Success",
  "data": {
    "id": 1779563,
    "title": "箭心犹在_临时",
    "client": "std",
    "global_level": 50,
    "mount": 10224,
    "status": 0,
    "updated_at": "2026-12-30T13:45:59.000Z",
    "content": {
      "HAT": {"id":"","equip":111928,"skill":"","stone":"","enchant":"","enhance":16252,"strength":6,"embedding":[7,7]},
      "BELT": {"id":"","equip":111700,"skill":"","stone":"","enchant":16675,"enhance":"","strength":6,"embedding":[7,7]},
      "SHOES": {"id":"","equip":111706,"skill":"","stone":"","enchant":"","enhance":"","strength":6,"embedding":[7,7]},
      "WRIST": {"id":"","equip":111910,"skill":"","stone":"","enchant":"","enhance":"","strength":6,"embedding":[7,7]},
      "JACKET": {"id":"","equip":111724,"skill":"","stone":"","enchant":16678,"enhance":"","strength":6,"embedding":[7,7]},
      "RING_1": {"id":"","equip":51642,"skill":"","stone":"","enchant":"","enhance":"","strength":6,"embedding":[]},
      "RING_2": {"id":"","equip":49726,"skill":"","stone":"","enchant":"","enhance":"","strength":6,"embedding":[]},
      "BOTTOMS": {"id":"","equip":111712,"skill":"","stone":"","enchant":"","enhance":"","strength":6,"embedding":[7,7]},
      "PENDANT": {"id":"","equip":51626,"skill":"","stone":"","enchant":"","enhance":"","strength":6,"embedding":[7]},
      "NECKLACE": {"id":"","equip":51620,"skill":"","stone":"","enchant":"","enhance":"","strength":6,"embedding":[7]},
      "PRIMARY_WEAPON": {"id":"","equip":46492,"skill":"","stone":843,"enchant":"","enhance":"","strength":6,"embedding":[7,7,7]},
      "TERTIARY_WEAPON": {
        "id": "",
        "equip": "",
        "skill": "",
        "stone": "",
        "enchant": "",
        "enhance": "",
        "strength": 0,
        "embedding": [],
        "GrowthLevel": 0,
        "magic_change": {}
      },
      "SECONDARY_WEAPON": {"id":"","equip":46286,"skill":"","stone":"","enchant":"","enhance":"","strength":6,"embedding":[7]}
    },
    "talent_id": 589116,
    "talent_code": {"sq":"4,3,2,1,2,3,2,9,11","xf":"惊羽诀","client":"std","version":"v20261030"},
    "talent_pzcode": [
      {"id":18672,"icon":9552,"name":"百里追魂"},
      {"id":42927,"icon":13426,"name":"寒江夜雨"},
      {"id":46019,"icon":28352,"name":"箭穿七札"},
      {"id":45914,"icon":28351,"name":"贯革梨花"},
      {"id":37325,"icon":21976,"name":"牢甲利兵"},
      {"id":45917,"icon":28354,"name":"影灭余声"},
      {"id":6473,"icon":4557,"name":"千里无痕"},
      {"id":6461,"icon":7438,"name":"秋风散影"},
      {"id":6439,"icon":3224,"name":"夺魄之威"}
    ],
    "overview": {"score":17628},
    "data": {
      "Vitality": 4724,
      "Agility": 18,
      "Spirit": 18,
      "Spunk": 17,
      "Strength": 2353,
      "PhysicsAttackPowerBase": 6727,
      "PhysicsAttackPower": 8068,
      "PhysicsCriticalStrikeRate": 0.18986084174032977,
      "PhysicsCriticalStrike": 1711,
      "PhysicsCriticalDamagePowerPercent": 1.809350567825144,
      "PhysicsCriticalDamagePower": 208,
      "PhysicsOvercomePercent": 0.2534165464624303,
      "StrainPercent": 0.5831818252782142,
      "HastePercent": 0.0029296875,
      "SurplusValue": 0,
      "MaxHealth": 51196,
      "PhysicsShieldPercent": 0.04041613518708673,
      "LunarShieldPercent": 0.03733777228058043,
      "ToughnessDefCriticalPercent": 0,
      "DecriticalDamagePercent": 0.099609375,
      "MeleeWeaponAttackSpeed": 16,
      "MeleeWeaponDamage": 85,
      "MeleeWeaponDamageRand": 57,
      "PVXAllRound": 0,
      "PhysicsOvercome": 2630,
      "Strain": 4109,
      "Haste": 39
    },
    "snapshot": {
      "HAT": {
        "equip": {"ID":111928,"Name":"寻踪觅宝·峙野帽","Level":965,"_IconID":7986}
      },
      "BELT": {
        "equip": {"ID":111700,"Name":"裂壁腰带","Level":965,"_IconID":11600}
      },
      "SHOES": {
        "equip": {"ID":111706,"Name":"裂壁靴","Level":965,"_IconID":11603}
      },
      "WRIST": {
        "equip": {"ID":111910,"Name":"寻踪觅宝·峙野袖","Level":965,"_IconID":7987}
      },
      "JACKET": {
        "equip": {"ID":111724,"Name":"裂壁衣","Level":965,"_IconID":11601}
      },
      "RING_1": {
        "equip": {"ID":51642,"Name":"倒悬渊·太浮","Level":965,"_IconID":27012}
      },
      "RING_2": {
        "equip": {"ID":49726,"Name":"裂壁戒","Level":965,"_IconID":1233}
      },
      "BOTTOMS": {
        "equip": {"ID":111712,"Name":"裂壁裤","Level":965,"_IconID":11602}
      },
      "PENDANT": {
        "equip": {"ID":51626,"Name":"灵空·撼地坠","Level":965,"_IconID":4246}
      },
      "NECKLACE": {
        "equip": {"ID":51620,"Name":"灵空·撼地链","Level":965,"_IconID":2833}
      },
      "PRIMARY_WEAPON": {
        "equip": {"ID":46492,"Name":"寻踪觅宝·隐声弩","Level":965,"_IconID":6839}
      },
      "SECONDARY_WEAPON": {
        "equip": {"ID":46286,"Name":"崩石囊","Level":965,"_IconID":801}
      }
    }
  }
}
```

### B. 网页导出预期

源自同一方案网页的「导出 → 数据版」，只调整 JSON 排版。保留完整字段名、空值形式、奇穴顺序以及会心率末位。此格式由计算器侧适配器生成，SDK 内部模型不依赖 `JBBB`。

```json
{
  "Vitality": 4724,
  "Agility": 18,
  "Spirit": 18,
  "Spunk": 17,
  "Strength": 2353,
  "PhysicsAttackPowerBase": 6727,
  "PhysicsAttackPower": 8068,
  "PhysicsCriticalStrikeRate": 0.18986084174032974,
  "PhysicsCriticalStrike": 1711,
  "PhysicsCriticalDamagePowerPercent": 1.809350567825144,
  "PhysicsCriticalDamagePower": 208,
  "PhysicsOvercomePercent": 0.2534165464624303,
  "StrainPercent": 0.5831818252782142,
  "HastePercent": 0.0029296875,
  "SurplusValue": 0,
  "MaxHealth": 51196,
  "PhysicsShieldPercent": 0.04041613518708673,
  "LunarShieldPercent": 0.03733777228058043,
  "ToughnessDefCriticalPercent": 0,
  "DecriticalDamagePercent": 0.099609375,
  "MeleeWeaponAttackSpeed": 16,
  "MeleeWeaponDamage": 85,
  "MeleeWeaponDamageRand": 57,
  "PVXAllRound": 0,
  "PhysicsOvercome": 2630,
  "Strain": 4109,
  "Haste": 39,
  "EquipList": {
    "HAT": {"id":"7_111928","stone":"","enchant":"","enhance":16252,"strength":6,"embedding":[7,7]},
    "BELT": {"id":"7_111700","stone":"","enchant":16675,"enhance":"","strength":6,"embedding":[7,7]},
    "SHOES": {"id":"7_111706","stone":"","enchant":"","enhance":"","strength":6,"embedding":[7,7]},
    "WRIST": {"id":"7_111910","stone":"","enchant":"","enhance":"","strength":6,"embedding":[7,7]},
    "JACKET": {"id":"7_111724","stone":"","enchant":16678,"enhance":"","strength":6,"embedding":[7,7]},
    "RING_1": {"id":"8_51642","stone":"","enchant":"","enhance":"","strength":6,"embedding":[]},
    "RING_2": {"id":"8_49726","stone":"","enchant":"","enhance":"","strength":6,"embedding":[]},
    "BOTTOMS": {"id":"7_111712","stone":"","enchant":"","enhance":"","strength":6,"embedding":[7,7]},
    "PENDANT": {"id":"8_51626","stone":"","enchant":"","enhance":"","strength":6,"embedding":[7]},
    "NECKLACE": {"id":"8_51620","stone":"","enchant":"","enhance":"","strength":6,"embedding":[7]},
    "PRIMARY_WEAPON": {"id":"6_46492","stone":843,"enchant":"","enhance":"","strength":6,"embedding":[7,7,7]},
    "SECONDARY_WEAPON": {"id":"6_46286","stone":"","enchant":"","enhance":"","strength":6,"embedding":[7]}
  },
  "Title": "箭心犹在_临时",
  "TalentCode": [
    {"id":18672,"name":"百里追魂"},
    {"id":42927,"name":"寒江夜雨"},
    {"id":46019,"name":"箭穿七札"},
    {"id":45914,"name":"贯革梨花"},
    {"id":37325,"name":"牢甲利兵"},
    {"id":45917,"name":"影灭余声"},
    {"id":6473,"name":"千里无痕"},
    {"id":6461,"name":"秋风散影"},
    {"id":6439,"name":"夺魄之威"}
  ],
  "Mount": 10224,
  "Score": 17628
}
```

### C. 在文档目录核对两个样本

在文档所在目录运行下列 PowerShell 7 命令，无需联网或写文件。脚本按部位核对装备，按顺序核对奇穴，逐字段核对面板。它检查的是两份样本的一致性，仍需在实现后用相同标准测试 SDK 输出。

```powershell
$doc = Get-Content -LiteralPath .\DEVELOPMENT.md -Encoding utf8 -Raw
$appendix = $doc.Substring($doc.IndexOf('### A. API 输入节选'))
$blocks = [regex]::Matches($appendix, '(?ms)^```json\r?\n(.*?)\r?\n```[ \t]*\r?$')
if ($blocks.Count -ne 2) { throw "预期两个 JSON 样本" }
$api = $blocks[0].Groups[1].Value | ConvertFrom-Json -AsHashtable
$web = $blocks[1].Groups[1].Value | ConvertFrom-Json -AsHashtable
if ($api.code -ne 0 -or $api.data.id -ne 1779563) { throw "方案不符" }
$p = $api.data
if ($p.title -cne $web.Title -or $p.mount -ne $web.Mount -or $p.overview.score -ne $web.Score) {
    throw "标题、心法或装分不同"
}
$occupied = @($p.content.Keys | Where-Object { $p.content[$_].equip })
if ($occupied.Count -ne 12 -or $web.EquipList.Count -ne 12) { throw "装备部位数量不同" }
foreach ($slot in $occupied) {
    $src = $p.content[$slot]
    $dst = $web.EquipList[$slot]
    $type = if ($slot -like '*WEAPON') { 6 }
            elseif ($slot -in 'NECKLACE','PENDANT','RING_1','RING_2') { 8 }
            else { 7 }
    if ($dst.id -ne "${type}_$($src.equip)" -or $p.snapshot[$slot].equip.ID -ne $src.equip) {
        throw "$slot 装备标识不同"
    }
    foreach ($field in 'strength','stone','enhance','enchant','embedding') {
        if (($src[$field] -join ',') -cne ($dst[$field] -join ',')) {
            throw "$slot 的 $field 不同"
        }
    }
}
if ($p.talent_pzcode.Count -ne 9 -or $web.TalentCode.Count -ne 9) { throw "奇穴数量不同" }
for ($i = 0; $i -lt 9; $i++) {
    $a = $p.talent_pzcode[$i]
    $b = $web.TalentCode[$i]
    if ($a.id -ne $b.id -or $a.name -cne $b.name) { throw "奇穴第 $($i+1) 层不同" }
}
$panel = $p.data
if ($panel.Count -ne 27) { throw "API 节选中的面板字段数变化" }
$diff = @($panel.Keys | Where-Object { $panel[$_] -ne $web[$_] })
foreach ($field in $panel.Keys) {
    if (-not $web.ContainsKey($field)) { throw "网页样本缺字段 $field" }
    $tol = if ($field -match '(Rate|Percent)$') { 1e-12 } else { 0 }
    if ([Math]::Abs($panel[$field] - $web[$field]) -gt $tol) { throw "面板不符 $field" }
}
[pscustomobject]@{
    PlanId      = $api.data.id
    Slots       = $web.EquipList.Count
    Sockets     = @($web.EquipList.Values | ForEach-Object { $_.embedding }).Count
    Talents     = $web.TalentCode.Count
    Attributes  = $panel.Count
    ExactDiff   = $diff -join ", "
    CritAbsDiff = [Math]::Abs($panel.PhysicsCriticalStrikeRate - $web.PhysicsCriticalStrikeRate)
}
```

预期得到 `1779563 / 12 / 18 / 9 / 27`，仅 `PhysicsCriticalStrikeRate` 在严格比较时不同。
