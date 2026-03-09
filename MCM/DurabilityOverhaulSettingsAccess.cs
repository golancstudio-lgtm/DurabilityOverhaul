using System;

namespace DurabilityOverhaul.MCM
{
    /// <summary>
    /// Centralized access to Durability Overhaul settings with fallback defaults.
    /// Use this instead of <c>DurabilityOverhaulSettings.Instance?.X ?? default</c> so defaults live in one place.
    /// </summary>
    internal static class DurabilityOverhaulSettingsAccess
    {
        public static bool ShowDebugMessages => DurabilityOverhaulSettings.Instance?.ShowDebugMessages ?? false;
        public static bool EnableDurabilityDecay => DurabilityOverhaulSettings.Instance?.EnableDurabilityDecay ?? true;
        public static float DecayCooldownHours => DurabilityOverhaulSettings.Instance?.DecayCooldownHours ?? 2f;
        public static float DecayAmountPerTickMax => DurabilityOverhaulSettings.Instance?.DecayAmountPerTickMax ?? 10f;
        public static float MinDamageAtZeroDurability => DurabilityOverhaulSettings.Instance?.MinDamageAtZeroDurability ?? 0.5f;
        public static float MaxDamageAt100Durability => DurabilityOverhaulSettings.Instance?.MaxDamageAt100Durability ?? 1f;
        public static float CombatDecayPerHitMax => DurabilityOverhaulSettings.Instance?.CombatDecayPerHitMax ?? 1f;
        public static int RelationThresholdForRepair => DurabilityOverhaulSettings.Instance?.RelationThresholdForRepair ?? 0;
        public static int RepairCostDivisor => DurabilityOverhaulSettings.Instance?.RepairCostDivisor ?? 5;
        public static float RepairCostMultiplierOwnWorkshop => DurabilityOverhaulSettings.Instance?.RepairCostMultiplierOwnWorkshop ?? 0.5f;
        public static float RepairCostMultiplierPayNotable => DurabilityOverhaulSettings.Instance?.RepairCostMultiplierPayNotable ?? 1f;
        public static float RepairCostMultiplierPayBlacksmith => DurabilityOverhaulSettings.Instance?.RepairCostMultiplierPayBlacksmith ?? 2f;
        public static int RtPerWeapon75To100 => DurabilityOverhaulSettings.Instance?.RtPerWeapon75To100 ?? 25;
        public static int RtPerWeapon50To75 => DurabilityOverhaulSettings.Instance?.RtPerWeapon50To75 ?? 50;
        public static int RtPerWeapon0To50 => DurabilityOverhaulSettings.Instance?.RtPerWeapon0To50 ?? 100;
        public static bool NewWeaponsStartAtFullDurability => DurabilityOverhaulSettings.Instance?.NewWeaponsStartAtFullDurability ?? true;
    }
}
