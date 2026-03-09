using DurabilityOverhaul.Behavior;
using DurabilityOverhaul.MCM;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.Engine;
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
        private static float MinDamageMultiplier => DurabilityOverhaulSettingsAccess.MinDamageAtZeroDurability;
        private static float MaxDamageMultiplier => DurabilityOverhaulSettingsAccess.MaxDamageAt100Durability;

        /// <summary>In battle: uses GetOrCreateBattleDurabilityKey (prefer fromBattle=false, else fromBattle=true).</summary>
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
            float slope = maxMult - minMult;
            float mult = minMult + slope * durabilityNorm;
            if (inverse) mult = 2f - mult; // for shield/armor: low durability = more damage
            int scaled = (int)MathF.Round(rawDamage * mult);
            return scaled < 0 ? 0 : scaled;
        }

        private static bool IsPlayerInvolved(Agent attacker, Agent victim) =>
            attacker?.IsMainAgent == true ||
            victim?.IsMainAgent == true ||
            attacker?.RiderAgent?.IsMainAgent == true ||
            victim?.RiderAgent?.IsMainAgent == true;

        /// <summary>
        /// Prefix: scale blow damage by attacker weapon durability; if blocked by shield, scale by victim shield durability; if body hit, scale by victim armor durability. Apply decay to all involved items.
        /// </summary>
        static void Prefix(Agent attacker, Agent victim, ref Blow b, ref AttackCollisionData collisionData, ref MissionWeapon attackerWeapon)
        {
            if (b.InflictedDamage <= 0) return;

            int origDamage = b.InflictedDamage;

            // 1) Attacker weapon durability (existing)
            if (!TryGetWeaponDurability(attackerWeapon, out float weaponDurability))
            {
                if (DurabilityOverhaulSettingsAccess.ShowDebugMessages && IsPlayerInvolved(attacker, victim))
                    InformationManager.DisplayMessage(new InformationMessage(new TextObject("{=rMfpMGWtsO9Y}No durability found to weapon!").ToString()));
                return;
            }
            float bowDurability = 100f;
            if (b.IsMissile && attacker != null && !attacker.WieldedWeapon.IsEmpty)
                TryGetWeaponDurability(attacker.WieldedWeapon, out bowDurability);

            b.InflictedDamage = ApplyDurabilityDamageScaling(b.InflictedDamage, weaponDurability * bowDurability / 100f, inverse: false);
            if (collisionData.InflictedDamage > 0)
                collisionData.InflictedDamage = ApplyDurabilityDamageScaling(collisionData.InflictedDamage, weaponDurability * bowDurability / 100f, inverse: false);

            // 2) Victim shield: if block with shield, scale damage by shield durability (low durability = more damage gets through) and decay shield
            if (victim != null && collisionData.AttackBlockedWithShield)
            {
                int shieldSlot = CombatDurabilityHelpers.GetShieldSlotIndex(victim);
                if (shieldSlot >= 0)
                {
                    var shieldWeapon = victim.Equipment[(EquipmentIndex)shieldSlot];
                    if (!shieldWeapon.IsEmpty && shieldWeapon.Item != null &&
                        TryGetDurability(new EquipmentElement(shieldWeapon.Item, shieldWeapon.ItemModifier), out float shieldDurability))
                    {
                        b.InflictedDamage = ApplyDurabilityDamageScaling(b.InflictedDamage, shieldDurability, inverse: true);
                        if (collisionData.InflictedDamage > 0)
                            collisionData.InflictedDamage = ApplyDurabilityDamageScaling(collisionData.InflictedDamage, shieldDurability, inverse: true);
                        var shieldEe = new EquipmentElement(shieldWeapon.Item, shieldWeapon.ItemModifier);
                        TryApplyCombatDecay(shieldEe, attacker!, victim!);
                    }
                }
            }

            // 3) Victim armor: if body hit, scale damage by armor slot durability and decay that armor
            if (victim != null && victim.SpawnEquipment != null && collisionData.VictimHitBodyPart != BoneBodyPartType.None)
            {
                var armorSlot = CombatDurabilityHelpers.BodyPartToArmorSlot(collisionData.VictimHitBodyPart);
                if (armorSlot != EquipmentIndex.None)
                {
                    var armorEe = victim.SpawnEquipment[armorSlot];
                    if (armorEe.Item != null &&
                        TryGetDurability(armorEe, out float armorDurability))
                    {
                        b.InflictedDamage = ApplyDurabilityDamageScaling(b.InflictedDamage, armorDurability, inverse: true);
                        if (collisionData.InflictedDamage > 0)
                            collisionData.InflictedDamage = ApplyDurabilityDamageScaling(collisionData.InflictedDamage, armorDurability, inverse: true);
                        TryApplyCombatDecay(armorEe, attacker!, victim!);
                    }
                }
            }

            if (DurabilityOverhaulSettingsAccess.ShowDebugMessages && IsPlayerInvolved(attacker!, victim!) && b.InflictedDamage != origDamage)
            {
                var msg = new TextObject("{=BPDUm5jzsGGC}Damage adjusted from {ORIG_DAMAGE} to {NEW_DAMAGE}");
                msg.SetTextVariable("ORIG_DAMAGE", origDamage);
                msg.SetTextVariable("NEW_DAMAGE", b.InflictedDamage);
                InformationManager.DisplayMessage(new InformationMessage(msg.ToString()));
            }

            // Attacker weapon decay
            if (!attackerWeapon.IsEmpty && attackerWeapon.Item != null)
            {
                TryApplyCombatDecay(new EquipmentElement(attackerWeapon.Item, attackerWeapon.ItemModifier), attacker!, victim!);
                if (b.IsMissile && attacker != null && !attacker.WieldedWeapon.IsEmpty && attacker.WieldedWeapon.Item != null && !attacker.WieldedWeapon.IsEqualTo(attackerWeapon))
                    TryApplyCombatDecay(new EquipmentElement(attacker.WieldedWeapon.Item, attacker.WieldedWeapon.ItemModifier), attacker, victim!);
            }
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
