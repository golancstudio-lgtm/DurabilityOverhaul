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
    /// For shield blocks, Mission.RegisterBlow is never called (MeleeHitCallback skips it when Blocked).
    /// This patch applies durability scaling to damage done to the shield by patching GetAttackCollisionResults
    /// (called from MeleeHitCallback). Postfix runs after the original so we can modify ref attackCollisionData
    /// before MeleeHitCallback continues to CreateMeleeBlow / UpdateMomentumRemaining.
    /// </summary>
    [HarmonyPatch(typeof(Mission), "GetAttackCollisionResults")]
    internal static class Mission_MeleeHitCallbackShieldDurabilityPatch
    {
        /// <summary>
        /// Postfix: when AttackBlockedWithShield, scale ref attackCollisionData.InflictedDamage by weapon then shield durability, and apply decay to weapon and shield.
        /// </summary>
        static void Postfix(Agent attackerAgent, Agent victimAgent, ref AttackCollisionData attackCollisionData, in MissionWeapon attackerWeapon)
        {
            if (!attackCollisionData.AttackBlockedWithShield || attackCollisionData.InflictedDamage <= 0)
                return;
            if (victimAgent == null)
                return;
            if (!CombatDurabilityHelpers.TryGetWeaponDurability(attackerWeapon, out float weaponDurability))
            {
                if (DurabilityOverhaulSettingsAccess.ShowDebugMessages && CombatDurabilityHelpers.IsPlayerInvolved(attackerAgent, victimAgent))
                    InformationManager.DisplayMessage(new InformationMessage(new TextObject("{=rMfpMGWtsO9Y}No durability found for this item!").ToString()));
                return;
            }

            int origDamage = attackCollisionData.InflictedDamage;
            int damage = CombatDurabilityHelpers.ApplyDurabilityDamageScaling(origDamage, weaponDurability, isWeapon: true);

            int shieldSlot = CombatDurabilityHelpers.GetShieldSlotIndex(victimAgent);
            if (shieldSlot >= 0)
            {
                var shieldWeapon = victimAgent.Equipment[(EquipmentIndex)shieldSlot];
                if (!shieldWeapon.IsEmpty && shieldWeapon.Item != null &&
                    CombatDurabilityHelpers.TryGetDurability(new EquipmentElement(shieldWeapon.Item, shieldWeapon.ItemModifier), out float shieldDurability))
                {
                    damage = CombatDurabilityHelpers.ApplyDurabilityDamageScaling(damage, shieldDurability, isWeapon: false);
                    CombatDurabilityHelpers.TryApplyCombatDecay(new EquipmentElement(shieldWeapon.Item, shieldWeapon.ItemModifier), attackerAgent!, victimAgent);
                }
            }

            attackCollisionData.InflictedDamage = damage;
            CombatDurabilityHelpers.TryApplyWeaponDecay(attackerAgent!, victimAgent, attackerWeapon);

            if (DurabilityOverhaulSettingsAccess.ShowDebugMessages && CombatDurabilityHelpers.IsPlayerInvolved(attackerAgent!, victimAgent) && damage != origDamage)
            {
                var msg = new TextObject("{=BPDUm5jzsGGC}Damage adjusted from {ORIG_DAMAGE} to {NEW_DAMAGE}");
                msg.SetTextVariable("ORIG_DAMAGE", origDamage);
                msg.SetTextVariable("NEW_DAMAGE", damage);
                InformationManager.DisplayMessage(new InformationMessage(msg.ToString()));
            }
        }
    }
}
