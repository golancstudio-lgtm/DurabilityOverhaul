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
        public float DecayCooldownHours { get; set; } = 2f;
        public float DecayAmountPerTickMax { get; set; } = 10f;
        public float MinDamageAtZeroDurability { get; set; } = 0.5f;
        public float MaxDamageAt100Durability { get; set; } = 1f;
        /// <summary>Max durability points removed per weapon hit (random 0 to this value). Combat decay is always active.</summary>
        public float CombatDecayPerHitMax { get; set; } = 1f;
        public int RelationThresholdForRepair { get; set; } = 0;
        public int RepairCostDivisor { get; set; } = 5;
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
            var to = new TextObject("{=IoFDfxfrTdx0}RT per weapon ({BAND})");
            to.SetTextVariable("BAND", band);
            return to.ToString();
        }

        private static string RtPerWeaponHint(string band)
        {
            var to = new TextObject("{=ATYKckftwNiw}Repair tokens needed per weapon in the {BAND} band.");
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
                            .SetHintText(new TextObject("{=vGGPpYutmpSK}Show in-game messages for durability reduction and missing durability in combat. Turn off for normal play.").ToString()))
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
                            .SetHintText(new TextObject("{=W4hxOHEozcj2}Minimum relation with a notable to repair at their settlement. 0 = neutral allowed.").ToString()))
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
                            .SetHintText(new TextObject("{=d0scriYypIgA}When enabled, weapon durability decreases over time. When disabled, decay does not run.").ToString()))
                    .AddFloatingInteger(nameof(DecayCooldownHours),
                        new TextObject("{=5lPcdES7Kef6}Decay cooldown (hours)").ToString(),
                        0.25f, 24f,
                        new PropertyRef(typeof(DurabilityOverhaulSettings).GetProperty(nameof(DecayCooldownHours))!, this),
                        propBuilder => propBuilder
                            .SetRequireRestart(false)
                            .SetOrder(order++)
                            .SetHintText(new TextObject("{=Rk2hPdfXuui5}Campaign hours between each decay tick. Higher = slower decay.").ToString())
                            .AddValueFormat("F1"))
                    .AddFloatingInteger(nameof(DecayAmountPerTickMax),
                        new TextObject("{=sYt1Sxo6tBxF}Decay amount per tick (max)").ToString(),
                        0.5f, 25f,
                        new PropertyRef(typeof(DurabilityOverhaulSettings).GetProperty(nameof(DecayAmountPerTickMax))!, this),
                        propBuilder => propBuilder
                            .SetRequireRestart(false)
                            .SetOrder(order++)
                            .SetHintText(new TextObject("{=bPPD0aBDTwiH}Maximum durability points removed per tick (random 0 to this value).").ToString())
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
                        0f, 1f,
                        new PropertyRef(typeof(DurabilityOverhaulSettings).GetProperty(nameof(MaxDamageAt100Durability))!, this),
                        propBuilder => propBuilder
                            .SetRequireRestart(false)
                            .SetOrder(order++)
                            .SetHintText(new TextObject("{=AVYyKCuDlw4j}Damage multiplier at full durability. Usually 1.0 = full damage.").ToString())
                            .AddValueFormat("P0"))
                    .AddFloatingInteger(nameof(CombatDecayPerHitMax),
                        new TextObject("{=ndh0HzJDfAtg}Durability decay per hit (max)").ToString(),
                        0f, 10f,
                        new PropertyRef(typeof(DurabilityOverhaulSettings).GetProperty(nameof(CombatDecayPerHitMax))!, this),
                        propBuilder => propBuilder
                            .SetRequireRestart(false)
                            .SetOrder(order++)
                            .SetHintText(new TextObject("{=MPYt1y8vgvCz}Maximum durability points removed per weapon hit (random 0 to this value). Combat decay is always active.").ToString())
                            .AddValueFormat("F1"))
            );

            // Repair
            builder.CreateGroup(new TextObject("{=NEMyKwWteN3O}Repair").ToString(),
                groupBuilder => groupBuilder
                    .SetGroupOrder(order++)
                    .AddInteger(nameof(RepairCostDivisor),
                        new TextObject("{=2k14ABjB2BJl}Repair cost divisor").ToString(),
                        1, 20,
                        new PropertyRef(typeof(DurabilityOverhaulSettings).GetProperty(nameof(RepairCostDivisor))!, this),
                        propBuilder => propBuilder
                            .SetRequireRestart(false)
                            .SetOrder(order++)
                            .SetHintText(new TextObject("{=31zzvegTCNvx}Divides repair gold cost. Higher = cheaper repairs. Default 5.").ToString()))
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
            builder.CreateGroup(new TextObject("{=8vY6YRlBCt6l}New weapons").ToString(),
                groupBuilder => groupBuilder
                    .SetGroupOrder(order++)
                    .AddBool(nameof(NewWeaponsStartAtFullDurability),
                        new TextObject("{=DZmTlB0d2FV9}New weapons start at full durability").ToString(),
                        new PropertyRef(typeof(DurabilityOverhaulSettings).GetProperty(nameof(NewWeaponsStartAtFullDurability))!, this),
                        propBuilder => propBuilder
                            .SetRequireRestart(false)
                            .SetOrder(order++)
                            .SetHintText(new TextObject("{=U7sGlOaxP4Qh}If enabled, newly-created weapons start at 100% durability instead of a random value.").ToString()))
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
