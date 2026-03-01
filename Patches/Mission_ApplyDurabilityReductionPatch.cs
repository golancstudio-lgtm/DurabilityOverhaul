using DurabilityOverhaul.Behavior;
using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TaleWorlds.Core;
using TaleWorlds.Engine;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;
using static TaleWorlds.MountAndBlade.Mission;

namespace DurabilityOverhaul.Patches
{
    [HarmonyPatch(typeof(Mission), "RegisterBlow")]
    internal static class Mission_ApplyDurabilityReductionPatch
    {
        // --- Durability damage scaling (weapon) ---
        // Tweak these to change how harsh low durability is.
        private const float MinDamageMultiplierAtZeroDurability = 0.50f; // 0 durability => 50% damage
        private const float MaxDamageMultiplierAtFullDurability = 1.00f; // 100 durability => 100% damage

        private static bool TryGetWeaponDurability(in MissionWeapon attackerWeapon, out float durability)
        {
            durability = -1f;

            if (!Helpers.InBattle) return false;

            if (attackerWeapon.IsEmpty || attackerWeapon.Item == null) return false;

            // Recreate the same "key" struct you use elsewhere: ItemRosterElement(EquipmentElement, amount)
            var ee = new EquipmentElement(attackerWeapon.Item, attackerWeapon.ItemModifier);
            var ire = new ItemRosterElement(ee, 1);
            if (!ire.IsDurable()) return false;
            var dk = new DurabilityKey(ire, true);

            if (!dk.HasDurability())
            {
                // If it wasn't registered yet (common in missions), register it once.
                dk.RegisterDurability();
            }

            durability = dk.GetDurability();
            return durability >= 0f;
        }

        private static int ApplyWeaponDurabilityDamageScaling(int rawDamage, float durability)
        {
            // Clamp durability to [0..100] and map it to [Min..Max] multiplier.
            float d = TaleWorlds.Library.MathF.Clamp(durability, 0f, 100f) / 100f;
            float mult = MinDamageMultiplierAtZeroDurability + (MaxDamageMultiplierAtFullDurability - MinDamageMultiplierAtZeroDurability) * d;

            if (rawDamage <= 0) return rawDamage;
            int scaled = (int)TaleWorlds.Library.MathF.Round(rawDamage * mult);
            return (scaled < 0) ? 0 : scaled;
        }

        static bool Prefix(Mission __instance, Agent attacker, Agent victim, WeakGameEntity realHitEntity, Blow b, ref AttackCollisionData collisionData, in MissionWeapon attackerWeapon, ref CombatLogData combatLogData)
        {
            b.VictimBodyPart = collisionData.VictimHitBodyPart;
            int origDamage = b.InflictedDamage;
            // Apply durability-based damage scaling BEFORE any UI/log calculations happen.
            // This ensures battle log / floating numbers match the actual reduced damage.
            float weaponDurability = -1;
            if (b.InflictedDamage > 0 && TryGetWeaponDurability(attackerWeapon, out weaponDurability))
            {
                b.InflictedDamage = ApplyWeaponDurabilityDamageScaling(b.InflictedDamage, weaponDurability);
            }

            if (!collisionData.AttackBlockedWithShield)
            {
                if (collisionData.IsColliderAgent)
                {
                    if (b.SelfInflictedDamage > 0 && attacker != null && attacker.IsActive() && attacker.IsFriendOf(victim))
                    {
                        attacker.CreateBlowFromBlowAsReflection(b, collisionData, out Blow blow, out AttackCollisionData attackCollisionData);
                        if (victim.IsMount && attacker.MountAgent != null)
                        {
                            attacker.MountAgent.RegisterBlow(blow, attackCollisionData);
                        }
                        else
                        {
                            attacker.RegisterBlow(blow, attackCollisionData);
                        }
                    }
                    if (b.InflictedDamage > 0)
                    {
                        combatLogData.IsFatalDamage = (victim != null && victim.Health - (float)b.InflictedDamage < 1f);
                        combatLogData.InflictedDamage = b.InflictedDamage - combatLogData.ModifiedDamage;
                        var printAttackCollisionResults = AccessTools.Method(typeof(Mission), "PrintAttackCollisionResults");
                        printAttackCollisionResults.Invoke(__instance, new object[] { attacker, victim, null, collisionData, combatLogData });
                    }
                    victim.RegisterBlow(b, collisionData);
                }
                else if (collisionData.EntityExists)
                {
                    MissionWeapon missionWeapon;
                    if (b.IsMissile)
                    {
                        var dir = (Traverse.Create(__instance).Field("missilesDictionary").GetValue() as Dictionary<int, Missile>) ?? throw new NullReferenceException();
                        missionWeapon = dir[b.WeaponRecord.AffectorWeaponSlotOrMissileIndex].Weapon;
                    }
                    else
                    {
                        missionWeapon = ((attacker != null && b.WeaponRecord.HasWeapon()) ? attacker.Equipment[b.WeaponRecord.AffectorWeaponSlotOrMissileIndex] : MissionWeapon.Invalid);
                    }
                    var onEntityHit = AccessTools.Method(typeof(Mission), "OnEntityHit");
                    onEntityHit.Invoke(__instance, new object[] { realHitEntity, attacker, b.InflictedDamage, (DamageTypes)collisionData.DamageType, b.GlobalPosition, b.SwingDirection, missionWeapon, b.WeaponRecord.AffectorWeaponSlotOrMissileIndex, combatLogData });
                    if (attacker != null && b.SelfInflictedDamage > 0 && attacker.IsActive())
                    {
                        attacker.CreateBlowFromBlowAsReflection(b, collisionData, out Blow blow2, out AttackCollisionData attackCollisionData2);
                        attacker.RegisterBlow(blow2, attackCollisionData2);
                    }
                }
                if (weaponDurability == -1 && b.InflictedDamage > 0) InformationManager.DisplayMessage(new InformationMessage("No durability found to weapon!"));
                else if (origDamage > 0)
                {
                    if (b.InflictedDamage < origDamage)
                    {
                        InformationManager.DisplayMessage(new InformationMessage($"Damage reduced from {origDamage} to {b.InflictedDamage}, {((float)b.InflictedDamage / origDamage * 100):0}%"));
                    }
                    else
                    {
                        InformationManager.DisplayMessage(new InformationMessage($"Durability is at 100%! no damage reduction"));
                    }
                } 
            }
            foreach (MissionBehavior missionBehavior in __instance.MissionBehaviors)
            {
                missionBehavior.OnRegisterBlow(attacker, victim, realHitEntity, b, ref collisionData, attackerWeapon);
            }
            return false;
        }
    }
}
