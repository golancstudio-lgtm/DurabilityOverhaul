using DurabilityOverhaul.Behavior;
using DurabilityOverhaul.MCM;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.Localization;
using TaleWorlds.MountAndBlade;

namespace DurabilityOverhaul.Patches
{
    /// <summary>Shared helpers for combat durability: armor/shield slot mapping, durability lookup, damage scaling, and decay.</summary>
    internal static class CombatDurabilityHelpers
    {
        /// <summary>Returns EquipmentIndex.None if no armor slot (e.g. None).</summary>
        public static EquipmentIndex BodyPartToArmorSlot(BoneBodyPartType bodyPart)
        {
            switch (bodyPart)
            {
                case BoneBodyPartType.Head:
                case BoneBodyPartType.Neck:
                    return EquipmentIndex.Head;
                case BoneBodyPartType.Chest:
                case BoneBodyPartType.Abdomen:
                case BoneBodyPartType.ShoulderLeft:
                case BoneBodyPartType.ShoulderRight:
                    return EquipmentIndex.Body;
                case BoneBodyPartType.ArmLeft:
                case BoneBodyPartType.ArmRight:
                    return EquipmentIndex.Gloves;
                case BoneBodyPartType.Legs:
                    return EquipmentIndex.Leg;
                default:
                    return EquipmentIndex.None;
            }
        }

        /// <summary>Finds the first weapon slot that is a shield, or -1. MissionEquipment has slots 0-4.</summary>
        public static int GetShieldSlotIndex(Agent agent)
        {
            if (agent?.Equipment == null) return -1;
            for (int i = 0; i < 5; i++)
            {
                var slot = (EquipmentIndex)i;
                var mw = agent.Equipment[slot];
                if (!mw.IsEmpty && mw.CurrentUsageItem?.IsShield == true)
                    return i;
            }
            return -1;
        }

        /// <summary>In battle: uses GetOrCreateBattleDurabilityKey for the given equipment element.</summary>
        public static bool TryGetDurability(EquipmentElement ee, out float durability)
        {
            durability = -1f;
            if (!Helpers.InBattle || ee.Item == null) return false;
            var ire = new ItemRosterElement(ee, 1);
            if (!ire.IsDurable()) return false;
            var dk = ItemRosterElementDurabilityExtensions.GetOrCreateBattleDurabilityKey(ire);
            durability = dk.GetDurability();
            return durability >= 0f;
        }

        public static bool TryGetWeaponDurability(in MissionWeapon attackerWeapon, out float durability)
        {
            if (attackerWeapon.IsEmpty || attackerWeapon.Item == null) { durability = -1f; return false; }
            return TryGetDurability(new EquipmentElement(attackerWeapon.Item, attackerWeapon.ItemModifier), out durability);
        }

        /// <summary>
        /// Scale damage by durability. W(d)=b+(a-b)*(d/100), A(d)=a+b*(1-d/100).
        /// Weapon (isWeapon=true): 100% → maxMult, 0% → minMult.
        /// Shield/armor (isWeapon=false): 100% → maxMult, 0% → maxMult+minMult.
        /// </summary>
        public static int ApplyDurabilityDamageScaling(int rawDamage, float durability, bool isWeapon = true)
        {
            if (rawDamage <= 0) return rawDamage;
            float durabilityNorm = MathF.Clamp(durability, 0f, 100f) / 100f;
            float minMult = DurabilityOverhaulSettingsAccess.MinDamageAtZeroDurability;
            float maxMult = DurabilityOverhaulSettingsAccess.MaxDamageAt100Durability;
            float mult = isWeapon
                ? minMult + (maxMult - minMult) * durabilityNorm
                : maxMult + minMult * (1f - durabilityNorm);
            int scaled = (int)MathF.Round(rawDamage * mult);
            return scaled < 0 ? 0 : scaled;
        }

        public static bool IsPlayerInvolved(Agent attacker, Agent victim) =>
            attacker?.IsMainAgent == true ||
            victim?.IsMainAgent == true ||
            attacker?.RiderAgent?.IsMainAgent == true ||
            victim?.RiderAgent?.IsMainAgent == true;

        public static void TryApplyCombatDecay(EquipmentElement element, Agent attacker, Agent victim)
        {
            var ire = new ItemRosterElement(element, 1);
            if (!ire.IsDurable()) return;
            var dk = ItemRosterElementDurabilityExtensions.GetOrCreateBattleDurabilityKey(ire);
            float reduced = MBRandom.RandomFloatRanged(0, DurabilityOverhaulSettingsAccess.CombatDecayPerHitMax);
            dk.SetDurability(MathF.Max(0f, dk.GetDurability() - reduced));
            if (DurabilityOverhaulSettingsAccess.ShowDebugMessages && IsPlayerInvolved(attacker, victim))
            {
                var msg = new TextObject("{=wCr6o5QegDrl}Durability reduced by {REDUCED}");
                msg.SetTextVariable("REDUCED", reduced.ToString("F1"));
                InformationManager.DisplayMessage(new InformationMessage(msg.ToString()));
            }
        }

        /// <summary>Decay the given weapon; if isMissile, also decay wielded bow when different from projectile.</summary>
        public static void TryApplyWeaponDecay(Agent attacker, Agent victim, in MissionWeapon attackerWeapon, bool isMissile = false)
        {
            if (attackerWeapon.IsEmpty || attackerWeapon.Item == null) return;
            TryApplyCombatDecay(new EquipmentElement(attackerWeapon.Item, attackerWeapon.ItemModifier), attacker, victim);
            if (isMissile && attacker != null && !attacker.WieldedWeapon.IsEmpty && attacker.WieldedWeapon.Item != null && !attacker.WieldedWeapon.IsEqualTo(attackerWeapon))
                TryApplyCombatDecay(new EquipmentElement(attacker.WieldedWeapon.Item, attacker.WieldedWeapon.ItemModifier), attacker, victim);
        }
    }
}
