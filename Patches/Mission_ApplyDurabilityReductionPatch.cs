using DurabilityOverhaul.MCM;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.Localization;
using TaleWorlds.MountAndBlade;

namespace DurabilityOverhaul.Patches
{
    /// <summary>
    /// Applies durability-based damage scaling for weapons, shields, and armor by modifying the blow before the original RegisterBlow runs.
    /// </summary>
    [HarmonyPatch(typeof(Mission), "RegisterBlow")]
    internal static class Mission_ApplyDurabilityReductionPatch
    {
        /// <summary>
        /// Prefix: On blocked — scale damage to shield by weapon then shield durability; decay weapon and shield.
        /// On not blocked — scale damage to victim by weapon then armor durability; decay weapon and armor.
        /// Ranged: weapon durability for scaling = weaponDurability * bowDurability / 100f.
        /// </summary>
        static void Prefix(Agent attacker, Agent victim, ref Blow b, ref AttackCollisionData collisionData, ref MissionWeapon attackerWeapon)
        {
            if (b.InflictedDamage <= 0) return;

            int origDamage = b.InflictedDamage;

            if (!CombatDurabilityHelpers.TryGetWeaponDurability(attackerWeapon, out float weaponDurability))
            {
                if (DurabilityOverhaulSettingsAccess.ShowDebugMessages && CombatDurabilityHelpers.IsPlayerInvolved(attacker, victim))
                    InformationManager.DisplayMessage(new InformationMessage(new TextObject("{=rMfpMGWtsO9Y}No durability found for this item!").ToString()));
                return;
            }

            float effectiveWeaponDurability = weaponDurability;
            if (b.IsMissile && attacker != null && !attacker.WieldedWeapon.IsEmpty && CombatDurabilityHelpers.TryGetWeaponDurability(attacker.WieldedWeapon, out float bowDurability))
                effectiveWeaponDurability = weaponDurability * bowDurability / 100f;

            if (victim != null && collisionData.AttackBlockedWithShield)
            {
                int damage = CombatDurabilityHelpers.ApplyDurabilityDamageScaling(origDamage, effectiveWeaponDurability, isWeapon: true);
                int shieldSlot = CombatDurabilityHelpers.GetShieldSlotIndex(victim);
                if (shieldSlot >= 0)
                {
                    var shieldWeapon = victim.Equipment[(EquipmentIndex)shieldSlot];
                    if (!shieldWeapon.IsEmpty && shieldWeapon.Item != null &&
                        CombatDurabilityHelpers.TryGetDurability(new EquipmentElement(shieldWeapon.Item, shieldWeapon.ItemModifier), out float shieldDurability))
                    {
                        damage = CombatDurabilityHelpers.ApplyDurabilityDamageScaling(damage, shieldDurability, isWeapon: false);
                        CombatDurabilityHelpers.TryApplyCombatDecay(new EquipmentElement(shieldWeapon.Item, shieldWeapon.ItemModifier), attacker!, victim!);
                    }
                }
                b.InflictedDamage = damage;
                if (collisionData.InflictedDamage > 0) collisionData.InflictedDamage = damage;
                CombatDurabilityHelpers.TryApplyWeaponDecay(attacker!, victim!, attackerWeapon, b.IsMissile);
            }
            else if (victim != null && victim.SpawnEquipment != null && collisionData.VictimHitBodyPart != BoneBodyPartType.None)
            {
                int damage = CombatDurabilityHelpers.ApplyDurabilityDamageScaling(origDamage, effectiveWeaponDurability, isWeapon: true);
                var armorSlot = CombatDurabilityHelpers.BodyPartToArmorSlot(collisionData.VictimHitBodyPart);
                if (armorSlot != EquipmentIndex.None)
                {
                    var armorEe = victim.SpawnEquipment[armorSlot];
                    if (armorEe.Item != null && CombatDurabilityHelpers.TryGetDurability(armorEe, out float armorDurability))
                    {
                        damage = CombatDurabilityHelpers.ApplyDurabilityDamageScaling(damage, armorDurability, isWeapon: false);
                        CombatDurabilityHelpers.TryApplyCombatDecay(armorEe, attacker!, victim!);
                    }
                }
                b.InflictedDamage = damage;
                if (collisionData.InflictedDamage > 0) collisionData.InflictedDamage = damage;
                CombatDurabilityHelpers.TryApplyWeaponDecay(attacker!, victim!, attackerWeapon, b.IsMissile);
            }
            else
            {
                int damage = CombatDurabilityHelpers.ApplyDurabilityDamageScaling(origDamage, effectiveWeaponDurability, isWeapon: true);
                b.InflictedDamage = damage;
                if (collisionData.InflictedDamage > 0) collisionData.InflictedDamage = damage;
                CombatDurabilityHelpers.TryApplyWeaponDecay(attacker!, victim!, attackerWeapon, b.IsMissile);
            }

            if (DurabilityOverhaulSettingsAccess.ShowDebugMessages && CombatDurabilityHelpers.IsPlayerInvolved(attacker!, victim!) && b.InflictedDamage != origDamage)
            {
                var msg = new TextObject("{=BPDUm5jzsGGC}Damage adjusted from {ORIG_DAMAGE} to {NEW_DAMAGE}");
                msg.SetTextVariable("ORIG_DAMAGE", origDamage);
                msg.SetTextVariable("NEW_DAMAGE", b.InflictedDamage);
                InformationManager.DisplayMessage(new InformationMessage(msg.ToString()));
            }
        }
    }
}
