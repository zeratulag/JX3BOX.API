using Newtonsoft.Json.Linq;

namespace JX3BOX.API
{
    /// <summary>配装方案面板属性（对应 CMS 方案详情的 data 字段）。缺失字段为 null，与数值 0 区分。</summary>
    /// <remarks>字段名与魔盒网页「导出 → 数据版」的面板字段一致。比率字段为 double，其余为整数。</remarks>
    public sealed class PzAttributes
    {
        internal PzAttributes(JObject raw)
        {
            Raw = raw;
        }

        /// <summary>原始面板字段集合，可用于读取额外字段或核查类型。</summary>
        public JObject Raw { get; }

        public int? Vitality { get; internal set; }

        public int? Agility { get; internal set; }

        public int? Spirit { get; internal set; }

        public int? Spunk { get; internal set; }

        public int? Strength { get; internal set; }

        public int? PhysicsAttackPowerBase { get; internal set; }

        public int? PhysicsAttackPower { get; internal set; }

        public double? PhysicsCriticalStrikeRate { get; internal set; }

        public int? PhysicsCriticalStrike { get; internal set; }

        public double? PhysicsCriticalDamagePowerPercent { get; internal set; }

        public int? PhysicsCriticalDamagePower { get; internal set; }

        public double? PhysicsOvercomePercent { get; internal set; }

        public double? StrainPercent { get; internal set; }

        public double? HastePercent { get; internal set; }

        public int? SurplusValue { get; internal set; }

        public int? MaxHealth { get; internal set; }

        public double? PhysicsShieldPercent { get; internal set; }

        public double? LunarShieldPercent { get; internal set; }

        public double? ToughnessDefCriticalPercent { get; internal set; }

        public double? DecriticalDamagePercent { get; internal set; }

        public int? MeleeWeaponAttackSpeed { get; internal set; }

        public int? MeleeWeaponDamage { get; internal set; }

        public int? MeleeWeaponDamageRand { get; internal set; }

        public int? PVXAllRound { get; internal set; }

        public int? PhysicsOvercome { get; internal set; }

        public int? Strain { get; internal set; }

        public int? Haste { get; internal set; }
    }
}
