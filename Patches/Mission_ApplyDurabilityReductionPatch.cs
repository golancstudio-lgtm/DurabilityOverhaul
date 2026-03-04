using DurabilityOverhaul.Behavior;
using DurabilityOverhaul.MCM;
using HarmonyLib;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.Localization;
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
                    InformationManager.DisplayMessage(new InformationMessage(new TextObject("{=rMfpMGWtsO9Y}No durability found to weapon!").ToString()));
                return;
            }

            b.InflictedDamage = ApplyWeaponDurabilityDamageScaling(b.InflictedDamage, weaponDurability);

            if (DurabilityOverhaulSettings.Instance?.ShowDebugMessages == true)
            {
                if (b.InflictedDamage < origDamage)
                {
                    var msg = new TextObject("{=BPDUm5jzsGGC}Damage reduced from {ORIG_DAMAGE} to {NEW_DAMAGE}, {PERCENT}%");
                    msg.SetTextVariable("ORIG_DAMAGE", origDamage);
                    msg.SetTextVariable("NEW_DAMAGE", b.InflictedDamage);
                    msg.SetTextVariable("PERCENT", (int)((float)b.InflictedDamage / origDamage * 100));
                    InformationManager.DisplayMessage(new InformationMessage(msg.ToString()));
                }
                else if (origDamage > 0)
                    InformationManager.DisplayMessage(new InformationMessage(new TextObject("{=9AAUXNoKemSy}Durability is at 100%! No damage reduction.").ToString()));
            }
        }
    }
}
