namespace JX3BOX.API
{
    /// <summary>装备和附魔查询的 position 参数。共享编号的部位由 <see cref="PzSlots"/> 区分。</summary>
    /// <remarks>
    /// 编号取自魔盒<see href="https://www.jx3box.com/tool/30424">《配装方案字段说明》</see>中「部位命名」表的 <c>POSITION</c> 列。
    /// 参数用法见<see href="https://www.jx3box.com/tool/32035">《配装器接口 API》</see>中的「装备查询」和「附魔查询」。
    /// </remarks>
    public enum EquipPosition
    {
        PrimaryWeapon = 0,
        SecondaryWeapon = 1,
        TertiaryWeapon = PrimaryWeapon,
        Jacket = 2,
        Hat = 3,
        Necklace = 4,
        Ring1 = 5,
        Ring2 = Ring1,
        Belt = 6,
        Pendant = 7,
        Bottoms = 8,
        Shoes = 9,
        Wrist = 10
    }
}
