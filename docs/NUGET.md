# JX3BOX.API

剑网 3 魔盒（JX3BOX）公开接口的非官方 C# 客户端。支持下载图标、读取和搜索公开配装，以及查询物品、技能、Buff、装备、附魔和五彩石。默认使用正式服旗舰端 `std`，无需登录。

目标框架为 .NET Standard 2.0，支持 .NET Framework 4.8 和现代 .NET。依赖 Newtonsoft.Json 13.0.4。

## 读取配装和下载图标

```csharp
using System.Threading;
using System.Threading.Tasks;
using JX3BOX.API;

public sealed class Example
{
    private readonly Jx3BoxClient client = new Jx3BoxClient();

    public async Task<byte[]> GetWeaponIconAsync(int planId, CancellationToken ct)
    {
        var plan = await client.Pz.GetAsync(planId, ct);
        PzEquipment weapon;
        if (!plan.EquipList.TryGetValue(PzSlots.PrimaryWeapon, out weapon) ||
            !weapon.IconId.HasValue)
            return null;

        return await client.Icon.GetAsync(weapon.IconId.Value, ct);
    }
}
```

复用同一个 `Jx3BoxClient`。也可以传入自己管理的 `HttpClient`。示例在没有主武器或缺少图标 ID 时返回空值。已知图标 ID 时可直接调用 `client.Icon.GetAsync(2345, ct)`。

- 单条查询未命中会抛出 `Jx3BoxNotFoundException`，集合查询未命中返回空集合。
- 主动取消会抛出 `OperationCanceledException`，单次请求超时会抛出 `Jx3BoxTimeoutException`。

[接口参考与示例](https://github.com/zeratulag/JX3BOX.API#design) · [问题反馈](https://github.com/zeratulag/JX3BOX.API/issues) · [BSD 3-Clause 许可证](https://github.com/zeratulag/JX3BOX.API/blob/main/LICENSE)
