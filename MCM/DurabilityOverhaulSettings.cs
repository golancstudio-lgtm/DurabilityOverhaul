using MCM.Abstractions;
using MCM.Abstractions.Base.Global;
using MCM.Abstractions.FluentBuilder;
using MCM.Common;
using System;
using System.ComponentModel;
using TaleWorlds.Localization;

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

        public bool ShowDebugMessages { get; set; } = false;
        public bool EnableDurabilityDecay { get; set; } = true;
        public float DecayAmountPerDayMax { get; set; } = 5f;
        public float MinDamageAtZeroDurability { get; set; } = 0.5f;
        public float MaxDamageAt100Durability { get; set; } = 1f;
        /// <summary>Max durability points removed per weapon hit (random 0 to this value). Combat decay is always active.</summary>
        public float CombatDecayPerHitMax { get; set; } = 0.25f;
        public int RelationThresholdForRepair { get; set; } = 0;
        public int RepairCostDivisor { get; set; } = 15;
        public float RepairCostMultiplierOwnWorkshop { get; set; } = 0.5f;
        public float RepairCostMultiplierPayNotable { get; set; } = 1f;
        public float RepairCostMultiplierPayBlacksmith { get; set; } = 2f;
        public int RtPerWeapon75To100 { get; set; } = 25;
        public int RtPerWeapon50To75 { get; set; } = 50;
        public int RtPerWeapon0To50 { get; set; } = 100;
        public bool NewWeaponsStartAtFullDurability { get; set; } = true;

        #endregion

        private static string RtPerWeaponLabel(string band)
        {
            var to = new TextObject("{=IoFDfxfrTdx0}RT per item ({BAND} range)");
            to.SetTextVariable("BAND", band);
            return to.ToString();
        }

        private static string RtPerWeaponHint(string band)
        {
            var to = new TextObject("{=ATYKckftwNiw}Repair tokens needed per item in the {BAND} durability range.");
            to.SetTextVariable("BAND", band);
            return to.ToString();
        }

        /// <summary>
        /// Register this settings object in MCM using the Fluent Builder API.
        /// Call this once during submodule load.
        /// </summary>
        public void RegisterSettings()
        {
            int order = 0;

            var builder = BaseSettingsBuilder.Create(InstanceID, new TextObject("{=ZU5qHWbdLSSX}Durability Overhaul").ToString());
            if (builder is null)
            {
                // MCM/ButterLib not available; run mod with default settings and no MCM UI.
                return;
            }
            builder.SetFormat("json");
            builder.SetFolderName("Global\\DurabilityOverhaul");

            // General
            builder.CreateGroup(new TextObject("{=dy618XA4vtKd}General").ToString(),
                groupBuilder => groupBuilder
                    .SetGroupOrder(order++)
                    .AddBool(nameof(ShowDebugMessages),
                        new TextObject("{=hUhBd2DVor3b}Show debug messages").ToString(),
                        new PropertyRef(typeof(DurabilityOverhaulSettings).GetProperty(nameof(ShowDebugMessages))!, this),
                        propBuilder => propBuilder
                            .SetRequireRestart(false)
                            .SetOrder(order++)
                            .SetHintText(new TextObject("{=vGGPpYutmpSK}Show messages when durability is reduced or missing in combat. Turn off for normal play.").ToString()))
            );

            // Gameplay (Relation threshold only; decay toggle lives in Gameplay/Decay)
            builder.CreateGroup(new TextObject("{=rWOYUVz3W62U}Gameplay").ToString(),
                groupBuilder => groupBuilder
                    .SetGroupOrder(order++)
                    .AddInteger(nameof(RelationThresholdForRepair),
                        new TextObject("{=VdaA3Y2dO97v}Relation threshold for repair").ToString(),
                        -100, 100,
                        new PropertyRef(typeof(DurabilityOverhaulSettings).GetProperty(nameof(RelationThresholdForRepair))!, this),
                        propBuilder => propBuilder
                            .SetRequireRestart(false)
                            .SetOrder(order++)
                            .SetHintText(new TextObject("{=W4hxOHEozcj2}Minimum relation with the notable to repair at their settlement. Set to 0 to allow neutral relation.").ToString()))
            );

            // Gameplay / Decay — first property is a group toggle so the UI can show/hide this group when off
            builder.CreateGroup(new TextObject("{=pU4LDKfooEj5}Gameplay/Decay").ToString(),
                groupBuilder => groupBuilder
                    .SetGroupOrder(order++)
                    .AddToggle(nameof(EnableDurabilityDecay),
                        new TextObject("{=Mz6B63rN6mzR}Enable durability decay").ToString(),
                        new PropertyRef(typeof(DurabilityOverhaulSettings).GetProperty(nameof(EnableDurabilityDecay))!, this),
                        toggleBuilder => toggleBuilder
                            .SetRequireRestart(false)
                            .SetOrder(order++)
                            .SetHintText(new TextObject("{=d0scriYypIgA}When enabled, weapon, armor, and shield durability decreases over time. When disabled, durability does not decay.").ToString()))
                    .AddFloatingInteger(nameof(DecayAmountPerDayMax),
                        new TextObject("{=sYt1Sxo6tBxF}Decay amount per day (max)").ToString(),
                        0.5f, 20f,
                        new PropertyRef(typeof(DurabilityOverhaulSettings).GetProperty(nameof(DecayAmountPerDayMax))!, this),
                        propBuilder => propBuilder
                            .SetRequireRestart(false)
                            .SetOrder(order++)
                            .SetHintText(new TextObject("{=bPPD0aBDTwiH}Maximum durability points removed per in-game day (random 0 to this value).").ToString())
                            .AddValueFormat("F1"))
            );

            // Combat
            builder.CreateGroup(new TextObject("{=30zz2dPf58RH}Combat").ToString(),
                groupBuilder => groupBuilder
                    .SetGroupOrder(order++)
                    .AddFloatingInteger(nameof(MinDamageAtZeroDurability),
                        new TextObject("{=tnhNJUFYTm23}Min damage at 0% durability").ToString(),
                        0f, 1f,
                        new PropertyRef(typeof(DurabilityOverhaulSettings).GetProperty(nameof(MinDamageAtZeroDurability))!, this),
                        propBuilder => propBuilder
                            .SetRequireRestart(false)
                            .SetOrder(order++)
                            .SetHintText(new TextObject("{=M18NvVPDIbdQ}Damage multiplier when durability is 0%. 0.5 = 50% damage.").ToString())
                            .AddValueFormat("P0"))
                    .AddFloatingInteger(nameof(MaxDamageAt100Durability),
                        new TextObject("{=Oki2PhLTotPI}Max damage at 100% durability").ToString(),
                        1f, 2f,
                        new PropertyRef(typeof(DurabilityOverhaulSettings).GetProperty(nameof(MaxDamageAt100Durability))!, this),
                        propBuilder => propBuilder
                            .SetRequireRestart(false)
                            .SetOrder(order++)
                            .SetHintText(new TextObject("{=AVYyKCuDlw4j}Damage multiplier at full durability. Usually 1.0 = full damage.").ToString())
                            .AddValueFormat("P0"))
                    .AddFloatingInteger(nameof(CombatDecayPerHitMax),
                        new TextObject("{=ndh0HzJDfAtg}Durability decay per hit (max)").ToString(),
                        0f, 1f,
                        new PropertyRef(typeof(DurabilityOverhaulSettings).GetProperty(nameof(CombatDecayPerHitMax))!, this),
                        propBuilder => propBuilder
                            .SetRequireRestart(false)
                            .SetOrder(order++)
                            .SetHintText(new TextObject("{=MPYt1y8vgvCz}Maximum durability points removed per weapon or shield hit (random 0 to this value). Combat decay is always active.").ToString())
                            .AddValueFormat("F1"))
            );

            // Repair
            builder.CreateGroup(new TextObject("{=NEMyKwWteN3O}Repair").ToString(),
                groupBuilder => groupBuilder
                    .SetGroupOrder(order++)
                    .AddInteger(nameof(RepairCostDivisor),
                        new TextObject("{=2k14ABjB2BJl}Repair cost divisor").ToString(),
                        1, 50,
                        new PropertyRef(typeof(DurabilityOverhaulSettings).GetProperty(nameof(RepairCostDivisor))!, this),
                        propBuilder => propBuilder
                            .SetRequireRestart(false)
                            .SetOrder(order++)
                            .SetHintText(new TextObject("{=31zzvegTCNvx}Divides repair cost in denars. Higher = cheaper repairs. Default 15.").ToString()))
                    .AddFloatingInteger(nameof(RepairCostMultiplierOwnWorkshop),
                        new TextObject("{=jiXT7IJEJxBL}Repair cost multiplier (own workshop)").ToString(),
                        0.25f, 1f,
                        new PropertyRef(typeof(DurabilityOverhaulSettings).GetProperty(nameof(RepairCostMultiplierOwnWorkshop))!, this),
                        propBuilder => propBuilder
                            .SetRequireRestart(false)
                            .SetOrder(order++)
                            .SetHintText(new TextObject("{=QnUVSmUF2mID}Multiplier when repairing at your own smithy (e.g. 0.5 = half cost).").ToString())
                            .AddValueFormat("P0"))
                    .AddFloatingInteger(nameof(RepairCostMultiplierPayNotable),
                        new TextObject("{=KHWcVb0hpU2b}Repair cost multiplier (pay notable)").ToString(),
                        0.5f, 2f,
                        new PropertyRef(typeof(DurabilityOverhaulSettings).GetProperty(nameof(RepairCostMultiplierPayNotable))!, this),
                        propBuilder => propBuilder
                            .SetRequireRestart(false)
                            .SetOrder(order++)
                            .SetHintText(new TextObject("{=5RuRp9dH0b65}Multiplier when paying a notable to repair. Default 1.0.").ToString())
                            .AddValueFormat("P0"))
                    .AddFloatingInteger(nameof(RepairCostMultiplierPayBlacksmith),
                        new TextObject("{=kY3GgEbHjZb9}Repair cost multiplier (pay blacksmith)").ToString(),
                        0.5f, 5f,
                        new PropertyRef(typeof(DurabilityOverhaulSettings).GetProperty(nameof(RepairCostMultiplierPayBlacksmith))!, this),
                        propBuilder => propBuilder
                            .SetRequireRestart(false)
                            .SetOrder(order++)
                            .SetHintText(new TextObject("{=X0z0Yc87d4Qq}Multiplier when paying a blacksmith to repair using only your repair tokens. Default 2.0.").ToString())
                            .AddValueFormat("P0"))
                    .AddInteger(nameof(RtPerWeapon75To100),
                        RtPerWeaponLabel("75%→100%"),
                        1, 100,
                        new PropertyRef(typeof(DurabilityOverhaulSettings).GetProperty(nameof(RtPerWeapon75To100))!, this),
                        propBuilder => propBuilder
                            .SetRequireRestart(false)
                            .SetOrder(order++)
                            .SetHintText(RtPerWeaponHint("75–100%")))
                    .AddInteger(nameof(RtPerWeapon50To75),
                        RtPerWeaponLabel("50%→75%"),
                        1, 150,
                        new PropertyRef(typeof(DurabilityOverhaulSettings).GetProperty(nameof(RtPerWeapon50To75))!, this),
                        propBuilder => propBuilder
                            .SetRequireRestart(false)
                            .SetOrder(order++)
                            .SetHintText(RtPerWeaponHint("50–75%")))
                    .AddInteger(nameof(RtPerWeapon0To50),
                        RtPerWeaponLabel("0%→50%"),
                        1, 200,
                        new PropertyRef(typeof(DurabilityOverhaulSettings).GetProperty(nameof(RtPerWeapon0To50))!, this),
                        propBuilder => propBuilder
                            .SetRequireRestart(false)
                            .SetOrder(order++)
                            .SetHintText(RtPerWeaponHint("0–50%")))
            );

            // New weapons
            builder.CreateGroup(new TextObject("{=8vY6YRlBCt6l}New weapons, armor, and shields").ToString(),
                groupBuilder => groupBuilder
                    .SetGroupOrder(order++)
                    .AddBool(nameof(NewWeaponsStartAtFullDurability),
                        new TextObject("{=DZmTlB0d2FV9}New weapons, armor, and shields start at full durability").ToString(),
                        new PropertyRef(typeof(DurabilityOverhaulSettings).GetProperty(nameof(NewWeaponsStartAtFullDurability))!, this),
                        propBuilder => propBuilder
                            .SetRequireRestart(false)
                            .SetOrder(order++)
                            .SetHintText(new TextObject("{=U7sGlOaxP4Qh}If enabled, newly created weapons, armor, and shields start at 100% durability instead of a random value.").ToString()))
            );

            // Presets

            // Casual: slower decay, cheaper and lighter repairs
            builder.CreatePreset("DurabilityOverhaul_Casual", "Casual (slower decay, cheaper repairs)", preset =>
            {
                preset.SetPropertyValue(nameof(EnableDurabilityDecay), true);
                preset.SetPropertyValue(nameof(DecayAmountPerDayMax), 3f);
                preset.SetPropertyValue(nameof(MinDamageAtZeroDurability), 0.6f);
                preset.SetPropertyValue(nameof(MaxDamageAt100Durability), 1.1f);
                preset.SetPropertyValue(nameof(CombatDecayPerHitMax), 0.15f);
                preset.SetPropertyValue(nameof(RelationThresholdForRepair), -10);
                preset.SetPropertyValue(nameof(RepairCostDivisor), 25);
                preset.SetPropertyValue(nameof(RepairCostMultiplierOwnWorkshop), 0.4f);
                preset.SetPropertyValue(nameof(RepairCostMultiplierPayNotable), 0.8f);
                preset.SetPropertyValue(nameof(RepairCostMultiplierPayBlacksmith), 1.5f);
                preset.SetPropertyValue(nameof(RtPerWeapon75To100), 20);
                preset.SetPropertyValue(nameof(RtPerWeapon50To75), 40);
                preset.SetPropertyValue(nameof(RtPerWeapon0To50), 80);
                preset.SetPropertyValue(nameof(NewWeaponsStartAtFullDurability), true);
            });

            // Hardcore: faster decay, more punishing repairs
            builder.CreatePreset("DurabilityOverhaul_Hardcore", "Hardcore (faster decay, costly repairs)", preset =>
            {
                preset.SetPropertyValue(nameof(EnableDurabilityDecay), true);
                preset.SetPropertyValue(nameof(DecayAmountPerDayMax), 10f);
                preset.SetPropertyValue(nameof(MinDamageAtZeroDurability), 0.3f);
                preset.SetPropertyValue(nameof(MaxDamageAt100Durability), 1.0f);
                preset.SetPropertyValue(nameof(CombatDecayPerHitMax), 0.75f);
                preset.SetPropertyValue(nameof(RelationThresholdForRepair), 10);
                preset.SetPropertyValue(nameof(RepairCostDivisor), 8);
                preset.SetPropertyValue(nameof(RepairCostMultiplierOwnWorkshop), 0.75f);
                preset.SetPropertyValue(nameof(RepairCostMultiplierPayNotable), 1.25f);
                preset.SetPropertyValue(nameof(RepairCostMultiplierPayBlacksmith), 2.5f);
                preset.SetPropertyValue(nameof(RtPerWeapon75To100), 35);
                preset.SetPropertyValue(nameof(RtPerWeapon50To75), 70);
                preset.SetPropertyValue(nameof(RtPerWeapon0To50), 140);
                preset.SetPropertyValue(nameof(NewWeaponsStartAtFullDurability), false);
            });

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
