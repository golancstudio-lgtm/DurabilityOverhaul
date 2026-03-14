using DurabilityOverhaul.Behavior;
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
    /// (called from MeleeHitCallback). We run after the original so we can modify ref attackCollisionData
    /// before MeleeHitCallback continues to CreateMeleeBlow / UpdateMomentumRemaining.
    /// </summary>
    [HarmonyPatch(typeof(Mission), "GetAttackCollisionResults")]
    internal static class Mission_MeleeHitCallbackShieldDurabilityPatch
    {
        private static float MinDamageMultiplier => DurabilityOverhaulSettingsAccess.MinDamageAtZeroDurability;
        private static float MaxDamageMultiplier => DurabilityOverhaulSettingsAccess.MaxDamageAt100Durability;

        private static bool TryGetDurability(EquipmentElement ee, out float durability)
        {
            durability = -1f;
            if (!Helpers.InBattle || ee.Item == null) return false;
            var ire = new ItemRosterElement(ee, 1);
            if (!ire.IsDurable()) return false;
            var dk = ItemRosterElementDurabilityExtensions.GetOrCreateBattleDurabilityKey(ire);
            durability = dk.GetDurability();
            return durability >= 0f;
        }

        private static bool TryGetWeaponDurability(in MissionWeapon attackerWeapon, out float durability)
        {
            if (attackerWeapon.IsEmpty || attackerWeapon.Item == null) { durability = -1f; return false; }
            return TryGetDurability(new EquipmentElement(attackerWeapon.Item, attackerWeapon.ItemModifier), out durability);
        }

        private static int ApplyDurabilityDamageScaling(int rawDamage, float durability, bool inverse = false)
        {
            if (rawDamage <= 0) return rawDamage;
            float durabilityNorm = MathF.Clamp(durability, 0f, 100f) / 100f;
            float minMult = MinDamageMultiplier;
            float maxMult = MaxDamageMultiplier;
            float mult = !inverse
                ? maxMult + (minMult - maxMult) * durabilityNorm
                : minMult + (maxMult - minMult) * durabilityNorm;
            int scaled = (int)MathF.Round(rawDamage * mult);
            return scaled < 0 ? 0 : scaled;
        }

        private static bool IsPlayerInvolved(Agent attacker, Agent victim) =>
            attacker?.IsMainAgent == true ||
            victim?.IsMainAgent == true ||
            attacker?.RiderAgent?.IsMainAgent == true ||
            victim?.RiderAgent?.IsMainAgent == true;

        /// <summary>
        /// Postfix: when AttackBlockedWithShield, scale ref attackCollisionData.InflictedDamage by weapon then shield durability, and apply decay to weapon and shield.
        /// </summary>
        static void Postfix(Agent attackerAgent, Agent victimAgent, ref AttackCollisionData attackCollisionData, in MissionWeapon attackerWeapon)
        {
            if (!attackCollisionData.AttackBlockedWithShield || attackCollisionData.InflictedDamage <= 0)
                return;
            if (victimAgent == null)
                return;
            if (!TryGetWeaponDurability(attackerWeapon, out float weaponDurability))
            {
                if (DurabilityOverhaulSettingsAccess.ShowDebugMessages && IsPlayerInvolved(attackerAgent, victimAgent))
                    InformationManager.DisplayMessage(new InformationMessage(new TextObject("{=rMfpMGWtsO9Y}No durability found to weapon!").ToString()));
                return;
            }

            int origDamage = attackCollisionData.InflictedDamage;
            int damage = ApplyDurabilityDamageScaling(origDamage, weaponDurability, inverse: false);

            int shieldSlot = CombatDurabilityHelpers.GetShieldSlotIndex(victimAgent);
            if (shieldSlot >= 0)
            {
                var shieldWeapon = victimAgent.Equipment[(EquipmentIndex)shieldSlot];
                if (!shieldWeapon.IsEmpty && shieldWeapon.Item != null &&
                    TryGetDurability(new EquipmentElement(shieldWeapon.Item, shieldWeapon.ItemModifier), out float shieldDurability))
                {
                    damage = ApplyDurabilityDamageScaling(damage, shieldDurability, inverse: true);
                    var shieldEe = new EquipmentElement(shieldWeapon.Item, shieldWeapon.ItemModifier);
                    TryApplyCombatDecay(shieldEe, attackerAgent!, victimAgent);
                }
            }

            attackCollisionData.InflictedDamage = damage;
            TryApplyWeaponDecay(attackerAgent!, victimAgent, attackerWeapon);

            if (DurabilityOverhaulSettingsAccess.ShowDebugMessages && IsPlayerInvolved(attackerAgent!, victimAgent) && damage != origDamage)
            {
                var msg = new TextObject("{=BPDUm5jzsGGC}Damage adjusted from {ORIG_DAMAGE} to {NEW_DAMAGE}");
                msg.SetTextVariable("ORIG_DAMAGE", origDamage);
                msg.SetTextVariable("NEW_DAMAGE", damage);
                InformationManager.DisplayMessage(new InformationMessage(msg.ToString()));
            }
        }

        private static void TryApplyWeaponDecay(Agent attacker, Agent victim, in MissionWeapon attackerWeapon)
        {
            if (attackerWeapon.IsEmpty || attackerWeapon.Item == null) return;
            TryApplyCombatDecay(new EquipmentElement(attackerWeapon.Item, attackerWeapon.ItemModifier), attacker, victim);
        }

        private static void TryApplyCombatDecay(EquipmentElement element, Agent attacker, Agent victim)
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
    }
}
