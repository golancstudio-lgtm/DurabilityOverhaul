using DurabilityOverhaul.Behavior;
using DurabilityOverhaul.MCM;
using HarmonyLib;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace DurabilityOverhaul.Patches
{
    /// <summary>
    /// Applies durability-based damage scaling by modifying the blow before the original RegisterBlow runs.
    /// Uses a minimal Prefix (ref Blow) so we do not rewrite the game's logic; other mods and game updates remain compatible.
    /// </summary>
    [HarmonyPatch(typeof(Mission), "RegisterBlow")]
    internal static class Mission_ApplyDurabilityReductionPatch
    {
        private static float MinDamageMultiplier => DurabilityOverhaulSettings.Instance?.MinDamageAtZeroDurability ?? 0.50f;
        private static float MaxDamageMultiplier => DurabilityOverhaulSettings.Instance?.MaxDamageAt100Durability ?? 1.00f;

        private static bool TryGetWeaponDurability(in MissionWeapon attackerWeapon, out float durability)
        {
            durability = -1f;
            if (!Helpers.InBattle) return false;
            if (attackerWeapon.IsEmpty || attackerWeapon.Item == null) return false;

            var ee = new EquipmentElement(attackerWeapon.Item, attackerWeapon.ItemModifier);
            var ire = new ItemRosterElement(ee, 1);
            if (!ire.IsDurable()) return false;
            var dk = new DurabilityKey(ire, true);

            if (!dk.HasDurability())
                dk.RegisterDurability();

            durability = dk.GetDurability();
            return durability >= 0f;
        }

        private static int ApplyWeaponDurabilityDamageScaling(int rawDamage, float durability)
        {
            if (rawDamage <= 0) return rawDamage;
            float durabilityNorm = MathF.Clamp(durability, 0f, 100f) / 100f;
            float minMult = MinDamageMultiplier;
            float maxMult = MaxDamageMultiplier;
            float slope = maxMult - minMult;
            float mult = minMult + slope * durabilityNorm;
            int scaled = (int)MathF.Round(rawDamage * mult);
            return scaled < 0 ? 0 : scaled;
        }

        /// <summary>
        /// Prefix: scale blow damage by weapon durability, then let the original RegisterBlow run.
        /// Using ref Blow ensures the game sees the modified damage without reimplementing the method.
        /// </summary>
        static void Prefix(ref Blow b, in MissionWeapon attackerWeapon)
        {
            if (b.InflictedDamage <= 0) return;

            int origDamage = b.InflictedDamage;
            if (!TryGetWeaponDurability(attackerWeapon, out float weaponDurability))
            {
                if (DurabilityOverhaulSettings.Instance?.ShowDebugMessages == true)
                    InformationManager.DisplayMessage(new InformationMessage("No durability found to weapon!"));
                return;
            }

            b.InflictedDamage = ApplyWeaponDurabilityDamageScaling(b.InflictedDamage, weaponDurability);

            if (DurabilityOverhaulSettings.Instance?.ShowDebugMessages == true)
            {
                if (b.InflictedDamage < origDamage)
                    InformationManager.DisplayMessage(new InformationMessage($"Damage reduced from {origDamage} to {b.InflictedDamage}, {((float)b.InflictedDamage / origDamage * 100):0}%"));
                else if (origDamage > 0)
                    InformationManager.DisplayMessage(new InformationMessage("Durability is at 100%! No damage reduction."));
            }
        }
    }
}
