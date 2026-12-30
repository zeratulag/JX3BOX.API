namespace JX3BOX.API
{
    /// <summary>配装方案中 content、snapshot 和 EquipList 共用的部位键。</summary>
    /// <remarks>
    /// 常量值取自魔盒<see href="https://www.jx3box.com/tool/30424">《配装方案字段说明》</see>中「部位命名」表的 <c>KEY</c> 列。
    /// </remarks>
    public static class PzSlots
    {
        public const string PrimaryWeapon = "PRIMARY_WEAPON";
        public const string SecondaryWeapon = "SECONDARY_WEAPON";
        public const string TertiaryWeapon = "TERTIARY_WEAPON";

        public const string Hat = "HAT";
        public const string Jacket = "JACKET";
        public const string Belt = "BELT";
        public const string Wrist = "WRIST";
        public const string Bottoms = "BOTTOMS";
        public const string Shoes = "SHOES";

        public const string Necklace = "NECKLACE";
        public const string Pendant = "PENDANT";
        public const string Ring1 = "RING_1";
        public const string Ring2 = "RING_2";
    }
}
