using MCM.Abstractions;
using MCM.Abstractions.Base.Global;
using MCM.Abstractions.FluentBuilder;
using MCM.Common;
using System;
using System.ComponentModel;

namespace DurabilityOverhaul.MCM
{
    /// <summary>
    /// Global MCM settings for Durability Overhaul, implemented via the MCM v5 Fluent Builder API.
    /// Use <c>DurabilityOverhaulSettings.Instance</c> to read/write values from code.
    /// </summary>
    public sealed class DurabilityOverhaulSettings : IDisposable
    {
        public const string InstanceID = "DurabilityOverhaul_v1";

        private static DurabilityOverhaulSettings? _instance;
        private FluentGlobalSettings? _settings;

        public static DurabilityOverhaulSettings Instance =>
            _instance ??= new DurabilityOverhaulSettings();

        #region Backing fields

        public bool ShowDebugMessages { get; set; }
        public bool EnableDurabilityDecay { get; set; } = true;
        public float DecayCooldownHours { get; set; } = 2f;
        public float DecayAmountPerTickMax { get; set; } = 10f;
        public float MinDamageAtZeroDurability { get; set; } = 0.5f;
        public float MaxDamageAt100Durability { get; set; } = 1f;
        public int RelationThresholdForRepair { get; set; } = 0;
        public int RepairCostDivisor { get; set; } = 5;
        public float RepairCostMultiplierOwnWorkshop { get; set; } = 0.5f;
        public float RepairCostMultiplierPayNotable { get; set; } = 1f;
        public int RtPerWeapon75To100 { get; set; } = 25;
        public int RtPerWeapon50To75 { get; set; } = 50;
        public int RtPerWeapon0To50 { get; set; } = 100;
        public bool NewWeaponsStartAtFullDurability { get; set; }

        #endregion

        /// <summary>
        /// Register this settings object in MCM using the Fluent Builder API.
        /// Call this once during submodule load.
        /// </summary>
        public void RegisterSettings()
        {
            int order = 0;

            var builder = BaseSettingsBuilder.Create(InstanceID, "Durability Overhaul");
            if (builder is null)
            {
                // MCM/ButterLib not available; run mod with default settings and no MCM UI.
                return;
            }

            // General
            builder.CreateGroup("General",
                groupBuilder => groupBuilder
                    .SetGroupOrder(order++)
                    .AddBool(nameof(ShowDebugMessages),
                        "Show debug messages",
                        new PropertyRef(typeof(DurabilityOverhaulSettings).GetProperty(nameof(ShowDebugMessages))!, this),
                        propBuilder => propBuilder
                            .SetRequireRestart(false)
                            .SetOrder(order++)
                            .SetHintText("Show in-game messages for durability reduction and missing durability in combat. Turn off for normal play."))
            );

            // Gameplay (Relation threshold only; decay toggle lives in Gameplay/Decay)
            builder.CreateGroup("Gameplay",
                groupBuilder => groupBuilder
                    .SetGroupOrder(order++)
                    .AddInteger(nameof(RelationThresholdForRepair),
                        "Relation threshold for repair",
                        -100, 100,
                        new PropertyRef(typeof(DurabilityOverhaulSettings).GetProperty(nameof(RelationThresholdForRepair))!, this),
                        propBuilder => propBuilder
                            .SetRequireRestart(false)
                            .SetOrder(order++)
                            .SetHintText("Minimum relation with a notable to repair at their settlement. 0 = neutral allowed."))
            );

            // Gameplay / Decay — first property is a group toggle so the UI can show/hide this group when off
            builder.CreateGroup("Gameplay/Decay",
                groupBuilder => groupBuilder
                    .SetGroupOrder(order++)
                    .AddToggle(nameof(EnableDurabilityDecay),
                        "Enable durability decay",
                        new PropertyRef(typeof(DurabilityOverhaulSettings).GetProperty(nameof(EnableDurabilityDecay))!, this),
                        toggleBuilder => toggleBuilder
                            .SetRequireRestart(false)
                            .SetOrder(order++)
                            .SetHintText("When enabled, weapon durability decreases over time. When disabled, decay does not run."))
                    .AddFloatingInteger(nameof(DecayCooldownHours),
                        "Decay cooldown (hours)",
                        0.25f, 24f,
                        new PropertyRef(typeof(DurabilityOverhaulSettings).GetProperty(nameof(DecayCooldownHours))!, this),
                        propBuilder => propBuilder
                            .SetRequireRestart(false)
                            .SetOrder(order++)
                            .SetHintText("Campaign hours between each decay tick. Higher = slower decay.")
                            .AddValueFormat("F1"))
                    .AddFloatingInteger(nameof(DecayAmountPerTickMax),
                        "Decay amount per tick (max)",
                        0.5f, 25f,
                        new PropertyRef(typeof(DurabilityOverhaulSettings).GetProperty(nameof(DecayAmountPerTickMax))!, this),
                        propBuilder => propBuilder
                            .SetRequireRestart(false)
                            .SetOrder(order++)
                            .SetHintText("Maximum durability points removed per tick (random 0 to this value).")
                            .AddValueFormat("F1"))
            );

            // Combat
            builder.CreateGroup("Combat",
                groupBuilder => groupBuilder
                    .SetGroupOrder(order++)
                    .AddFloatingInteger(nameof(MinDamageAtZeroDurability),
                        "Min damage at 0% durability",
                        0f, 1f,
                        new PropertyRef(typeof(DurabilityOverhaulSettings).GetProperty(nameof(MinDamageAtZeroDurability))!, this),
                        propBuilder => propBuilder
                            .SetRequireRestart(false)
                            .SetOrder(order++)
                            .SetHintText("Damage multiplier when durability is 0%. 0.5 = 50% damage.")
                            .AddValueFormat("P0"))
                    .AddFloatingInteger(nameof(MaxDamageAt100Durability),
                        "Max damage at 100% durability",
                        0f, 1f,
                        new PropertyRef(typeof(DurabilityOverhaulSettings).GetProperty(nameof(MaxDamageAt100Durability))!, this),
                        propBuilder => propBuilder
                            .SetRequireRestart(false)
                            .SetOrder(order++)
                            .SetHintText("Damage multiplier at full durability. Usually 1.0 = full damage.")
                            .AddValueFormat("P0"))
            );

            // Repair
            builder.CreateGroup("Repair",
                groupBuilder => groupBuilder
                    .SetGroupOrder(order++)
                    .AddInteger(nameof(RepairCostDivisor),
                        "Repair cost divisor",
                        1, 20,
                        new PropertyRef(typeof(DurabilityOverhaulSettings).GetProperty(nameof(RepairCostDivisor))!, this),
                        propBuilder => propBuilder
                            .SetRequireRestart(false)
                            .SetOrder(order++)
                            .SetHintText("Divides repair gold cost. Higher = cheaper repairs. Default 5."))
                    .AddFloatingInteger(nameof(RepairCostMultiplierOwnWorkshop),
                        "Repair cost multiplier (own workshop)",
                        0.25f, 1f,
                        new PropertyRef(typeof(DurabilityOverhaulSettings).GetProperty(nameof(RepairCostMultiplierOwnWorkshop))!, this),
                        propBuilder => propBuilder
                            .SetRequireRestart(false)
                            .SetOrder(order++)
                            .SetHintText("Multiplier when repairing at your own smithy (e.g. 0.5 = half cost).")
                            .AddValueFormat("P0"))
                    .AddFloatingInteger(nameof(RepairCostMultiplierPayNotable),
                        "Repair cost multiplier (pay notable)",
                        0.5f, 2f,
                        new PropertyRef(typeof(DurabilityOverhaulSettings).GetProperty(nameof(RepairCostMultiplierPayNotable))!, this),
                        propBuilder => propBuilder
                            .SetRequireRestart(false)
                            .SetOrder(order++)
                            .SetHintText("Multiplier when paying a notable to repair. Default 1.0.")
                            .AddValueFormat("P0"))
                    .AddInteger(nameof(RtPerWeapon75To100),
                        "RT per weapon (75%→100%)",
                        1, 100,
                        new PropertyRef(typeof(DurabilityOverhaulSettings).GetProperty(nameof(RtPerWeapon75To100))!, this),
                        propBuilder => propBuilder
                            .SetRequireRestart(false)
                            .SetOrder(order++)
                            .SetHintText("Repair tokens needed per weapon in the 75–100% band."))
                    .AddInteger(nameof(RtPerWeapon50To75),
                        "RT per weapon (50%→75%)",
                        1, 150,
                        new PropertyRef(typeof(DurabilityOverhaulSettings).GetProperty(nameof(RtPerWeapon50To75))!, this),
                        propBuilder => propBuilder
                            .SetRequireRestart(false)
                            .SetOrder(order++)
                            .SetHintText("Repair tokens needed per weapon in the 50–75% band."))
                    .AddInteger(nameof(RtPerWeapon0To50),
                        "RT per weapon (0%→50%)",
                        1, 200,
                        new PropertyRef(typeof(DurabilityOverhaulSettings).GetProperty(nameof(RtPerWeapon0To50))!, this),
                        propBuilder => propBuilder
                            .SetRequireRestart(false)
                            .SetOrder(order++)
                            .SetHintText("Repair tokens needed per weapon in the 0–50% band."))
            );

            // New weapons
            builder.CreateGroup("New weapons",
                groupBuilder => groupBuilder
                    .SetGroupOrder(order++)
                    .AddBool(nameof(NewWeaponsStartAtFullDurability),
                        "New weapons start at full durability",
                        new PropertyRef(typeof(DurabilityOverhaulSettings).GetProperty(nameof(NewWeaponsStartAtFullDurability))!, this),
                        propBuilder => propBuilder
                            .SetRequireRestart(false)
                            .SetOrder(order++)
                            .SetHintText("If enabled, newly-created weapons start at 100% durability instead of a random value."))
            );

            try
            {
                _settings = builder.BuildAsGlobal();
                _settings.Register();
            }
            catch
            {
                // Ignore
            }
        }

        public void Dispose()
        {
            try
            {
                _settings?.Unregister();
            }
            catch
            {
                // Ignore
            }
        }
    }
}
