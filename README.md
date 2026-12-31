# JX3BOX.API

JX3BOX.API 是面向剑网 3 魔盒（JX3BOX）公开接口的非官方 C# SDK。项目目标是**开发并验证一套强类型、异步的 .NET 客户端，以开源 NuGet 包的形式发布**。支持按图标 ID 下载 PNG、按方案 ID 读取公开配装，以及查询物品、技能、Buff、装备和附魔。

> **当前版本**　[0.1.0-preview.3](https://www.nuget.org/packages/JX3BOX.API/0.1.0-preview.3)（预发布）。已实现 13 个异步接口，目标框架为 `netstandard2.0`，依赖 `Newtonsoft.Json 13.0.4`。项目采用 BSD 3-Clause 许可证。接口样本基线为 2026-12-30，正式服旗舰端 `std`。

```powershell
dotnet add package JX3BOX.API --version 0.1.0-preview.3
```

[快速验证](#quickstart) · [C# 接口](#design) · [图标](#icon) · [配装](#pz) · [游戏资源](#resource) · [装备和附魔](#equip) · [实测结果](#evidence) · [构建与打包](#delivery) · [离线样本](#fixtures)

<a id="quickstart"></a>

## 快速验证

**离线**　在项目根目录或 `docs/` 中用 PowerShell 7 运行[附录 C](#offline-check)。单独使用本文件时，在 `README.md` 所在目录运行即可。核对样本无需安装 .NET SDK。

**在线**　以下 PowerShell 7 示例直接访问公开服务，无需登录，不写文件。先检查方案的业务码和 ID，再单独请求一个图标。

```powershell
$ErrorActionPreference = "Stop"
$reply = Invoke-RestMethod -Uri "https://cms.jx3box.com/api/cms/app/pz/1779563" -TimeoutSec 10
if ($reply.code -ne 0) { throw "JX3BOX $($reply.code) $($reply.msg)" }
$plan = $reply.data
if ($plan.id -ne 1779563) { throw "方案 ID 不符" }
[pscustomobject]@{
    Id       = $plan.id
    Title    = $plan.title
    Updated  = $plan.updated_at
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
if ($png.StatusCode -ne 200 -or ([string]$png.Headers['Content-Type']) -notmatch '^image/png\b' -or
    $png.Content.Length -le 8 -or [BitConverter]::ToString($png.Content, 0, 8) -ne '89-50-4E-47-0D-0A-1A-0A') {
    throw "图标响应不符合预期"
}
$png | Select-Object StatusCode, RawContentLength
```

固定样本中的方案为「箭心犹在_临时」，等级 50，心法 10224，装分 17628，攻击力 8068，加速等级 39。主武器的装备标识为 `6_46492`，图标 ID 为 `6839`。`2345` 是独立的下载示例。方案可以被更新，线上数值有变化时先检查 `updated_at`。

<a id="design"></a>

## 1. C# 接口设计

SDK 只读取公开数据。批量查询使用 POST，不提供登录、写入方案或上传角色数据的功能。调用方决定如何缓存图片、显示数据和使用配装。SDK 无需 UI 框架、本地游戏文件或外部项目。

### 1.1 首版调用示例

以下示例兼容 C# 7.3。在调用方复用同一个 `Jx3BoxClient`。如果已经知道图标 ID，可以直接调用 `Icon.GetAsync`。

```csharp
using System.Threading;
using System.Threading.Tasks;
using JX3BOX.API;

public sealed class Example
{
    private readonly Jx3BoxClient _client = new Jx3BoxClient();

    public async Task ReadAsync(CancellationToken ct)
    {
        var plan = await _client.Pz.GetAsync(1779563, ct);
        var attack = plan.Attributes.PhysicsAttackPower;
        var weapon = plan.EquipList[PzSlots.PrimaryWeapon];
        var eid = weapon.Eid;  // 样本为 6_46492
        byte[] png = await _client.Icon.GetAsync(2345, ct);
    }
}
```

示例按固定样本读取已知字段。其他方案可能缺少面板或某个部位，使用前应先检查 `Attributes` 和 `plan.EquipList.TryGetValue(PzSlots.PrimaryWeapon, out var weapon)`。

### 1.2 公开方法

`new Jx3BoxClient()` 复用库内长生命周期 HTTP 客户端。`new Jx3BoxClient(httpClient)` 使用调用方提供的 `HttpClient`，不改变其全局配置，也不负责释放它。所有方法最后均接受可选的 `CancellationToken`，下表省略该参数。

| 阶段 | 调用入口 | 建议返回类型 | 约定 |
| --- | --- | --- | --- |
| P1 | `Icon.GetAsync(int iconId)` | `Task<byte[]>` | 有效 PNG 文件内容 |
| P1 | `Pz.GetAsync(int planId)` | `Task<PzPlan>` | 方案详情，含部位、属性和奇穴 |
| P2 | `Pz.SearchAsync(PzQuery query)` | `Task<Page<PzSummary>>` | 公开方案列表，保留页码、总数 |
| P2 | `Resource.GetItemAsync(int itemId)` | `Task<ItemInfo>` | 物品总表的数字 ID |
| P2 | `Resource.GetItemsMergedAsync(IEnumerable<string> ids)` | `Task<IReadOnlyList<MergedItem>>` | 返回实际命中的记录，各条保留复合 ID |
| P2 | `Resource.GetSkillAsync(int id, int level)` | `Task<SkillInfo>` | 保留实际返回等级，允许图标为空 |
| P2 | `Resource.GetBuffAsync(int id, int level)` | `Task<BuffInfo>` | 以 ID 和等级共同识别 |
| P2 | `Equip.GetAsync(string eid)` | `Task<Equipment>` | 根据前缀选择装备表，核实返回的 ID |
| P2 | `Equip.SearchAsync(EquipQuery query)` | `Task<Page<Equipment>>` | 部位、名称、品级、属性和分页 |
| P2 | `Enchant.GetAsync(int id)` | `Task<Enchantment>` | 大小附魔详情 |
| P2 | `Enchant.GetStoneAsync(int id)` | `Task<Stone>` | 五彩石详情 |
| P2 | `Enchant.SearchAsync(EnchantQuery query)` | `Task<IReadOnlyList<Enchantment>>` | 附魔接口返回数组 |
| P2 | `Enchant.SearchStonesAsync(StoneQuery query)` | `Task<Page<Stone>>` | 五彩石接口返回分页对象 |

P2 示例沿用上面的 `_client`、`weapon` 和 `ct`。

```csharp
var equip = await _client.Equip.GetAsync(weapon.Eid, ct);
var item = await _client.Resource.GetItemAsync(555, ct);
var buff = await _client.Resource.GetBuffAsync(7659, 1, ct);
var skill = await _client.Resource.GetSkillAsync(47037, 0, ct);
var items = await _client.Resource.GetItemsMergedAsync(
    new[] { "6_44280", "7_111502", "8_51662" }, ct);
var enchant = await _client.Enchant.GetAsync(16675, ct);
var hatEnchants = await _client.Enchant.SearchAsync(new EnchantQuery { Position = EquipPosition.Hat }, ct);
var stone = await _client.Enchant.GetStoneAsync(843, ct);
```

其余资源先通过内部查询与字段投影处理。仅允许已知服务和路径。模型提供可选的原始字段读取方式，便于核查类型差异和新增字段。

### 1.3 服务、响应和错误

域名来自 [JX3BOX 公共配置](https://github.com/JX3BOX/jx3box-common/blob/master/data/jx3box.json)。三个域名返回格式不同，分别处理。

| 服务 | HTTPS 根地址 | 解析方式 |
|---|---|---|
| 图标 | `https://icon.jx3box.com/` | 二进制 PNG，检查 HTTP 状态和文件内容 |
| CMS | `https://cms.jx3box.com/` | 先检查 HTTP，再检查外层 `code`、`msg`、`data` |
| 游戏数据 | `https://node.jx3box.com/` | 按端点解析对象、数组、标量、文本或分页结果 |

- 默认正式服 `std`。`resource` 将其放在路径中，装备、附魔和方案列表使用 `client=std`。方案详情按 ID 获取，检查返回的 `client`。`origin` 仅做过物品连通性对照，其数据精度未验证。
- 单条查询无结果抛 `Jx3BoxNotFoundException`，保留 HTTP 状态和可用的业务码。集合查询无结果返回空集合，分页结果仍保留分页信息。对象存在但无图标时保留对象，`IconId` 为空。
- 分别处理网络连接失败、HTTP 非成功状态、CMS 业务拒绝、异常正文和超时。调用方主动取消时传播 `OperationCanceledException`。缺少必需 ID 或返回了错误的对象时，不用默认值补齐。
- 异步请求不依赖 UI 同步上下文。限制单次请求耗时和响应体大小。批量请求前去重，收到响应后按主键核对。诊断信息只保留端点、状态码与必要标识，不记录完整响应或个人信息。

<a id="icon"></a>

## 2. 图标服务

`GET https://icon.jx3box.com/icon/{IconID}.png`。无需先调用其他接口。只要已有正确的正数 `IconID`，直接取图即可。

| 图标 ID | HTTP | 当次响应 | 预期处理 |
| --- | --- | --- | --- |
| [2346](https://icon.jx3box.com/icon/2346.png) | 200 | PNG，3887 B，48×48 | 返回 PNG 字节 |
| [2345](https://icon.jx3box.com/icon/2345.png) | 200 | PNG，2643 B，48×48 | 返回 PNG 字节 |
| `99999999` | 404 | HTML，153 B | 报告未找到，不能把 HTML 交给图像解码器 |

先检查 HTTP 状态，再排除空正文、仅有签名等截断情况，并检查媒体类型 `image/png` 和文件签名 `89 50 4E 47 0D 0A 1A 0A`。类型和签名校验不能替代完整解码。文件长度和像素尺寸仅记录当次响应。公开可读不代表已取得素材再分发许可。

### 按已知标识查找图标

| 已知信息 | 取得图标的路径 |
|---|---|
| 有 `IconID`，缺 PNG | `Icon.GetAsync(iconId)` |
| 有物品总表 ID 或数字 `UIID` | `resource/std/item.{UIID}` → `IconID` → PNG |
| 有装备 `EID` | `resource/std/item_merged.{EID}` → `IconID`，或 `equip` → `_IconID` |
| 有附魔 ID | `enchant/primary` → `icon`。若为空，需另有数字 UIID 才能走物品表 |
| 只有技能或 Buff 标识 | 以 ID 和等级查询，核对实际返回的等级及图标。参见[比对结果](#evidence) |

例如 [物品 2346](https://node.jx3box.com/resource/std/item.2346) 是棹歌流裳，图标 ID 为 `2095`。直接请求 `2346.png` 取到的是图标编号 2346，对应关系完全不同。

<a id="pz"></a>

## 3. 配装方案

参考 [配装器接口 API](https://www.jx3box.com/tool/32035) 和 [配装方案字段说明](https://www.jx3box.com/tool/30424)。前者最后修改于 2022-11-01，后者为 2021-12-10。文档中的 [方案 70](https://cms.jx3box.com/api/cms/app/pz/70) 在基线核对时可读取，属于 `std`、110 级、心法 10081，可用于验证不同等级和心法的兼容性。

### 3.1 详情与列表

| 操作 | 方法与路径，根地址为 CMS | 实测 |
|---|---|---|
| [读取方案](https://cms.jx3box.com/api/cms/app/pz/1779563) | `GET /api/cms/app/pz/{id}` | `code=0`，方案位于外层 `data` |
| [查公开方案](https://cms.jx3box.com/api/cms/app/pz?client=std&mount=10224&per=5&page=1) | `GET /api/cms/app/pz?client=std&mount=10224&per=5&page=1` | `data` 含 `total,per,pages,page,list`。动态列表顺序会变 |
| 不存在的方案 | `GET /api/cms/app/pz/99999999` | HTTP 200，`{"code":50006,"msg":"方案不存在","data":null}` |

`/pz/edit/1779563` 与 `/pz/view/1779563` 对应同一个数字 ID。SDK 接收正整数，使用固定 CMS 地址发请求。`std` 不能确定等级，SDK 也不按特定等级或心法过滤详情。列表样本包含 `id, title, client, mount, global_level, status, updated_at` 等字段，没有详情中的 `overview`。摘要不应凭空生成装分。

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

<a id="slots"></a>

### 3.3 装备标识与空槽

网页导出使用 `EID = TabType + "_" + 装备主键`。样本 `content.HAT.id` 是空字符串，实际索引在 `content.HAT.equip`。应还原为 `7_111928`。`snapshot.HAT.equip.ID` 应与主键一致。不要把 `UiID`、`IconID` 或部位编号拼进 EID。

已知部位使用 `PzSlots` 中的 `public const string` 访问。`EquipQuery.Position` 和 `EnchantQuery.Position` 使用 `EquipPosition?`，构造请求时才转为整数。两个类型都在 `JX3BOX.API` 命名空间中。

下表的原始部位键和位置编号分别取自魔盒[《配装方案字段说明》](https://www.jx3box.com/tool/30424)「部位命名」表的 `KEY` 和 `POSITION` 列。查询参数的用法见[《配装器接口 API》](https://www.jx3box.com/tool/32035)中的「装备查询」和「附魔查询」。

| EID 前缀 | 原始部位键 | 字符串常量 | 查询枚举 | `position` |
| --- | --- | --- | --- | ---: |
| `6_` | `PRIMARY_WEAPON` | `PzSlots.PrimaryWeapon` | `EquipPosition.PrimaryWeapon` | 0 |
| `6_` | `SECONDARY_WEAPON` | `PzSlots.SecondaryWeapon` | `EquipPosition.SecondaryWeapon` | 1 |
| `6_` | `TERTIARY_WEAPON` | `PzSlots.TertiaryWeapon` | `EquipPosition.TertiaryWeapon` | 0 |
| `7_` | `HAT` | `PzSlots.Hat` | `EquipPosition.Hat` | 3 |
| `7_` | `JACKET` | `PzSlots.Jacket` | `EquipPosition.Jacket` | 2 |
| `7_` | `BELT` | `PzSlots.Belt` | `EquipPosition.Belt` | 6 |
| `7_` | `WRIST` | `PzSlots.Wrist` | `EquipPosition.Wrist` | 10 |
| `7_` | `BOTTOMS` | `PzSlots.Bottoms` | `EquipPosition.Bottoms` | 8 |
| `7_` | `SHOES` | `PzSlots.Shoes` | `EquipPosition.Shoes` | 9 |
| `8_` | `NECKLACE` | `PzSlots.Necklace` | `EquipPosition.Necklace` | 4 |
| `8_` | `PENDANT` | `PzSlots.Pendant` | `EquipPosition.Pendant` | 7 |
| `8_` | `RING_1` | `PzSlots.Ring1` | `EquipPosition.Ring1` | 5 |
| `8_` | `RING_2` | `PzSlots.Ring2` | `EquipPosition.Ring2` | 5 |

1. `TertiaryWeapon = PrimaryWeapon`、`Ring2 = Ring1` 是枚举别名。位置编号无法唯一确定部位，`EquipList` 始终按原始字符串键区分。查询时 `null` 表示省略 `position`，主武器和第三武器都必须显式发送 `position=0`。
2. `strength` 是精炼等级，`embedding` 是按孔位排序的五行石等级数组。戒指样本为空数组。`stone` 是五彩石，`enhance` 是小附魔，`enchant` 是大附魔。
3. 对可选 ID 兼容空字符串、`null` 和数字。建议模型中用 `int?` 表示未设置，生成网页格式时再还原空字符串。不能将所有数字字段的 0 都转为空。
4. 跳过本次没有装备的 `TERTIARY_WEAPON`，其他心法可能使用此槽。旧方案可能含 `FOOD`，不应拼成装备。遇到不认识的非空部位时保留原始信息并给出诊断。
5. 面板、装备和奇穴可分别读取。缺少其中一项时保留其余有效数据，缺失的值不能伪装成 0。

<a id="resource"></a>

## 4. 游戏资源查询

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

按示例字段 POST `6_44280` 和 `7_99999999` 时，只命中前者，正文直接为 `{"id":"6_44280","Name":"对影阎罗·魉","IconID":26005}`。批量方法仍应返回一项集合。

### 4.2 资源类型与主键

文档列出的 14 类资源均取得过非空样本。下表路径片段接在 `/resource/std/` 后。取得数据只证明相应样本可读取，各字段的适用性需单独验证。

| 资源 | 示例 | 关键含义 |
|---|---|---|
| `item` | [item.555](https://node.jx3box.com/resource/std/item.555) | 物品总表，`ItemID` 对应数字 UIID |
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

`item.555` 同时返回 `IdKey=556` 和 `ItemID=555`。应使用 `ItemID` 核对请求。技能和 Buff 分别使用 `SkillID`、`BuffID` 与 `Level`，图标字段可能是数字、数字字符串、0 或空值。查询 `skill.47037_0` 实际得到 `SkillID=47037, Level=1, IconID="28351"`。按请求值回填等级会掩盖这种差异。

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

**装备和方案快照优先取 `_IconID`。** 常规字段 `IconID` 可能缺失、为空或与 `_IconID` 不同。字段 `UiID` 可进一步查 `item`。`_Attrs`、`_AttrType`、`_Magic1Type` 至 `_Magic16Type`、`_DiamondAttributeID1` 至 `_DiamondAttributeID3` 等详细信息可用于展示和核查。

| 参数 | 用途及限制 |
|---|---|
| `position, name, id` | 部位、名称模糊搜索、数字主键。见[部位常量与位置枚举](#slots) |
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
| [大附魔 16675](https://node.jx3box.com/enchant/primary?client=std&id=16675) | 定尘血石·伤·腰，`icon=null`，`UIID` 为“腰带限时大附魔” | 已知数字 UIID 为 296454 时，[查物品表](https://node.jx3box.com/resource/std/item.296454) 得图标 28127 |
| [大附魔 16690](https://node.jx3box.com/enchant/primary?client=std&id=16690) | 定尘血玉·伤·腰，`icon=null` | 用已知数字 UIID 296469 查得图标 28125 |
| [五彩石 843](https://node.jx3box.com/enchant/stone?client=std&id=843) | 彩·见切·锐刃·痛击(陆)，`stone_level=6`，`icon=2341` | 与主武器样本一致 |
| [五彩石 430](https://node.jx3box.com/enchant/stone?client=std&id=430) | 彩·霸体·锐刃·狂攻(壹)，`icon=2324` | `t1=atVitalityBase`、`t2=atPhysicsAttackPowerBase`、`t3=atMeleeWeaponDamageBase`、`level=1` 可复现 |

筛选 `subtype=2&position=6&search=伤` 的 21 条记录中，图标均为空。`subtype=1&position=3&search=加速` 的 51 条记录中，仅 15 条返回正数图标。**附魔 ID 本身不足以确定物品总表 ID。** SDK 不应猜测映射或硬编码对照表。

两类记录都用 `ID` 核对主键。实测 `enchant/primary` 的 `UIID` 可能为“帽子”，`enchant/stone` 的 `UIID` 也可能为数字字符串 `"30414"`。保留原始含义，不强制转为整数。

<a id="evidence"></a>

## 6. 实测结果与适用范围

### 6.1 配装方案 1779563

对照来源为[方案详情 API](https://cms.jx3box.com/api/cms/app/pz/1779563)、[魔盒编辑页](https://www.jx3box.com/pz/edit/1779563) 的装备属性面板和「导出 → 数据版」。无需编辑权限时，可访问[公开查看页](https://www.jx3box.com/pz/view/1779563)。网页导出和接口是两份独立采集的输入，附录保留了可复用的 JSON。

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

### 6.2 其他公开方案和空图标

| 方案 | 装分 | 外功攻击 | 已装备部位数 |
| --- | ---: | ---: | ---: |
| [1779563](https://cms.jx3box.com/api/cms/app/pz/1779563) | 17628 | 8068 | 12 |
| [1819804](https://cms.jx3box.com/api/cms/app/pz/1819804) | 23156 | 10044 | 12 |
| [1817302](https://cms.jx3box.com/api/cms/app/pz/1817302) | 24022 | 10033 | 12 |

三份样本共 36 个装备栏位，涉及 35 件不同装备。按出现次数计，22 个小附魔中有 2 个图标为空，12 个大附魔的图标全部为空。另有数字 UIID 时，9 个不同的缺图附魔均可通过 `item` 查得图标。这只验证了已有 UIID 时的查询路径。

### 6.3 资源按键比对

下表来自一次正式服批量核对。对照集中先筛选标识有效且参考图标 ID 为正数的记录，再按查询键去重。装备使用 EID，物品使用数字 UIID，技能和 Buff 使用 ID 与等级。分母是去重后的查询键数。原始对照集不随 SDK 发布。以下统计只说明当次样本的匹配程度，自动化测试不依赖这份对照集。

| 对照类别 | 接口 | 原始行 → 有效行 → 去重键 | 键和图标均匹配 |
| --- | --- | --- | ---: |
| 防具 | `item_merged` | 194 → 194 → 194 | 194/194 |
| 武器 | `item_merged` | 115 → 115 → 115 | 115/115 |
| 首饰 | `item_merged` | 146 → 146 → 146 | 146/146 |
| 物品 | `item` | 119 → 110 → 110 | 110/110 |
| 奇穴 | `skill` | 60 → 60 → 36 | 36/36 |
| Buff | `buff` | 89 → 54 → 54 | 38/54 |
| 伤害技能 | `skill` | 73 → 47 → 42 | 1/42 |

- 455 件装备的名称、数字 UIID 和图标均与对照集一致，共涉及 132 个不同图标。此结果不能外推到所有版本。
- 54 个 Buff 键都返回对应等级，15 个图标为空或 0，1 个不同。`12740_1` 对照集为 923，远端名称“测试”、图标 13。`7659_1`、`7659_2` 均返回命陨、图标 4557。
- 42 个伤害技能键的批量请求返回 24 行、23 个不同返回键。按请求键统计，37 个未得到相同等级的记录，其中包含空等级。余下 5 个里有 4 个图标为 0 或空，只有 `3121_1` 严格匹配。放宽到同 ID 且图标相同，仍仅 2/42。
- [穿心弩 3098_15](https://node.jx3box.com/resource/std/skill.3098_15) 返回等级 0、图标 3178，与对照集中的图标一致。[追命箭 6920_28](https://node.jx3box.com/resource/std/skill.6920_28) 返回等级 0、图标 `"13"`，对照集为 3177。`47037_0` 返回贯革梨花、等级 1、图标 28351。不得将请求等级填回响应来掩盖差异。
- `1/42` 衡量特定样本中返回键和图标的严格匹配率，不能解释为服务可用率。独立的端到端样本中，物品 `555`、技能 `2716_0`、Buff `112_8` 分别查得图标 `251`、`2949`、`414`，三张 PNG 均能解码。

<a id="delivery"></a>

## 7. 构建、测试与打包

工程目录与命令如下。仓库、解决方案、程序集、根命名空间和 NuGet 包统一使用 `JX3BOX.API`。

```text
JX3BOX.API/
├── JX3BOX.API.sln
├── README.md                项目说明、接口参考与离线样本
├── .github/workflows/       CI 与 NuGet 标签发布
├── assets/                  NuGet 包图标 icon.png
├── docs/                    产品需求、开发文档和 NuGet 包说明
├── src/JX3BOX.API/
│   ├── JX3BOX.API.csproj
│   ├── Jx3BoxClient.cs
│   ├── Api/                 IconApi、PzApi、ResourceApi、EquipApi、EnchantApi
│   ├── Models/              PzSlots.cs、EquipPosition.cs 及各业务模型
│   └── Internal/            HTTP 请求、响应解析、字段转换
└── tests/JX3BOX.API.Tests/
    ├── JX3BOX.API.Tests.csproj
    └── Fixtures/            离线输入和网页预期值
```

- 类库采用 SDK 风格 `.csproj`、[.NET Standard 2.0](https://learn.microsoft.com/en-us/dotnet/standard/net-standard)、Any CPU。HTTP 使用 `HttpClient`，JSON 使用 `Newtonsoft.Json 13.0.4`。
- Windows 兼容性验证使用 .NET SDK、.NET Framework 4.8 运行时及对应的引用程序集。测试项目至少覆盖 `net48`，调用示例使用 C# 7.3。
- P0 建立项目、请求与错误处理。P1 完成图标下载和配装详情。P2 扩展资源、列表和装备相关查询。P3 从本地包安装，在独立项目中验证公开接口。
- 默认测试通过 `HttpMessageHandler` 模拟响应，使用[附录](#fixtures)中的两份固定样本。仅当环境变量 `JX3BOX_LIVE_TESTS=1` 时才运行在线测试。记录时间、请求标识与响应结构，避免把远端数据更新当成解析错误。

在项目根目录用 PowerShell 运行。首次还原依赖可能需要网络，默认测试过程中无需访问魔盒。

```powershell
dotnet restore .\JX3BOX.API.sln
if ($LASTEXITCODE -ne 0) { throw "还原失败" }
dotnet test .\JX3BOX.API.sln -c Release --no-restore
if ($LASTEXITCODE -ne 0) { throw "测试失败" }
dotnet pack .\src\JX3BOX.API\JX3BOX.API.csproj -c Release --no-build -o .\artifacts\packages
if ($LASTEXITCODE -ne 0) { throw "打包失败" }
```

版本号取自类库项目的 `<Version>`。将 `artifacts/packages` 作为临时本地包源，在独立项目中用精确版本安装，每次重新打包使用新版本。安装后应编译并运行首版调用示例，确认实际加载了包中的 DLL。

```xml
<ItemGroup>
  <PackageReference Include="JX3BOX.API" Version="[0.1.0-preview.3]" />
</ItemGroup>
```

公开发布前核对包名可用性、第三方数据使用条件和包内容。采用语义化版本，记录破坏性变更。包中不包含凭据、个人资料、原始响应文件或游戏素材。项目采用 BSD 3-Clause 开源许可证（SPDX：`BSD-3-Clause`，见仓库根目录 `LICENSE`），包元数据已填写该许可证表达式。

<a id="nuget-publish"></a>

### 7.1 GitHub Actions 发布

分支推送和 Pull Request 触发 Windows 构建、离线测试、打包和产物检查。手动运行 Actions 中的 **CI** 可额外执行独立的在线测试。只有向原仓库推送与类库版本完全一致的 `v` 标签（如 `v0.1.0-preview.3`）才会进入发布流程。

首次发布前先配置 [NuGet Trusted Publishing](https://learn.microsoft.com/en-us/nuget/nuget-org/trusted-publishing)。信任仓库 `zeratulag/JX3BOX.API`、工作流 `publish.yml` 和环境 `nuget`，在 GitHub 同名环境中设置 `NUGET_USER` 为 NuGet 用户名。发布任务只上传 CI 验证过的包，使用临时凭据。

<a id="fixtures"></a>

## 附录　1779563 离线回归样本

下列两个 JSON 块分别是 API 输入和网页「导出 → 数据版」预期。它们独立采集，不能从 SDK 输出反向生成预期。可直接跳到[附录 C](#offline-check)进行核对。

<!-- pz-1779563-begin -->

<details>
<summary>A. API 输入节选 · pz-1779563.api.json</summary>

源自 [CMS 方案接口](https://cms.jx3box.com/api/cms/app/pz/1779563)，`updated_at` 为 `2026-12-30T13:45:59.000Z`。保留外层业务码、原始部位结构、奇穴、27 项面板属性、总分和装备快照的关键字段。已删去用户资料、描述、其他属性和快照细节，调整了键顺序和排版。线上面板当次有 98 个字段。这里仅选取网页导出的 27 项，解析器应允许额外字段。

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

</details>

<details>
<summary>B. 网页导出预期 · pz-1779563.web.json</summary>

源自同一方案的网页导出，只调整 JSON 排版。保留字段名、空值形式、奇穴顺序以及会心率末位。比较时从强类型模型提取对应字段，无需让 SDK 生成网页格式。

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

</details>

<!-- pz-1779563-end -->

<a id="offline-check"></a>

### C. 离线核对与提取样本

在项目根目录、`docs/` 或仅有 `README.md` 的独立目录中，用 PowerShell 7 执行下列代码。脚本只读本文件，先核对部位和装备，再按顺序核对奇穴，最后逐字段比较面板。脚本验证的是样本间的一致性，SDK 实现后仍需用模拟 HTTP 请求测试其公开方法。

```powershell
$readme = if (Test-Path -LiteralPath './README.md' -PathType Leaf) { './README.md' } else { '../README.md' }
$readme = (Resolve-Path -LiteralPath $readme).Path
$doc = Get-Content -LiteralPath $readme -Encoding utf8 -Raw
$start = $doc.IndexOf('<!-- pz-1779563-begin -->')
$end = $doc.IndexOf('<!-- pz-1779563-end -->')
if ($start -lt 0 -or $end -le $start) { throw "找不到离线样本" }
$appendix = $doc.Substring($start, $end - $start)
$blocks = [regex]::Matches($appendix, '(?ms)^```json\r?\n(.*?)\r?\n```[ \t]*\r?$')
if ($blocks.Count -ne 2) { throw "预期两个 JSON 样本" }
$apiJson = $blocks[0].Groups[1].Value
$webJson = $blocks[1].Groups[1].Value
$api = $apiJson | ConvertFrom-Json -AsHashtable
$web = $webJson | ConvertFrom-Json -AsHashtable
if ($api.code -ne 0 -or $api.data.id -ne 1779563) { throw "方案不符" }
$p = $api.data
if ($p.client -cne 'std' -or $p.global_level -ne 50) { throw "客户端或等级不同" }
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
        if (-not $src.ContainsKey($field) -or -not $dst.ContainsKey($field)) { throw "$slot 缺字段 $field" }
        if (($src[$field] -join ',') -cne ($dst[$field] -join ',')) {
            throw "$slot 的 $field 不同"
        }
    }
}
$sockets = @($web.EquipList.Values | ForEach-Object { $_.embedding }).Count
if ($sockets -ne 18) { throw "镶嵌孔数量不同" }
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
    if (-not $web.ContainsKey($field) -or $null -eq $web[$field] -or $null -eq $panel[$field]) { throw "面板缺字段 $field" }
    $tol = if ($field -match '(Rate|Percent)$') { 1e-12 } else { 0 }
    if ([Math]::Abs($panel[$field] - $web[$field]) -gt $tol) { throw "面板不符 $field" }
}
[pscustomobject]@{
    PlanId      = $api.data.id
    Slots       = $web.EquipList.Count
    Sockets     = $sockets
    Talents     = $web.TalentCode.Count
    Attributes  = $panel.Count
    ExactDiff   = $diff -join ", "
    CritAbsDiff = [Math]::Abs($panel.PhysicsCriticalStrikeRate - $web.PhysicsCriticalStrikeRate)
}
```

预期得到 `PlanId=1779563`、`Slots=12`、`Sockets=18`、`Talents=9`、`Attributes=27`。仅 `PhysicsCriticalStrikeRate` 存在约 `2.78 × 10⁻¹⁷` 的尾差。整数精确比较，比率允许 `1e-12` 的绝对误差。

如需生成单元测试输入，在同一 PowerShell 会话通过上述核对后执行以下可选步骤。脚本以 `README.md` 所在目录为根目录，只创建缺少的文件，不覆盖已有样本。

```powershell
$root = Split-Path -Parent $readme
$dir = Join-Path $root 'tests/JX3BOX.API.Tests/Fixtures'
$null = New-Item -ItemType Directory -Path $dir -Force
foreach ($kind in 'api','web') {
    $file = Join-Path $dir "pz-1779563.$kind.json"
    $json = if ($kind -eq 'api') { $apiJson } else { $webJson }
    if (Test-Path -LiteralPath $file) {
        if (((Get-Content -LiteralPath $file -Encoding utf8 -Raw) -replace "\r\n","`n").Trim() -cne ($json -replace "\r\n","`n").Trim()) {
            throw "已有样本与 README 不同，请核对 $file"
        }
        continue
    }
    Set-Content -LiteralPath $file -Encoding utf8NoBOM -Value $json
}
```
