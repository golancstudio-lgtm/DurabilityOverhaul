using DurabilityOverhaul.Behavior;
using HarmonyLib;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using TaleWorlds.CampaignSystem.ViewModelCollection;
using TaleWorlds.CampaignSystem.ViewModelCollection.Inventory;
using TaleWorlds.Core.ViewModelCollection;
using TaleWorlds.Library;
using TaleWorlds.Localization;

namespace DurabilityOverhaul.Patches
{
    [HarmonyPatch(typeof(ItemMenuVM), nameof(ItemMenuVM.SetItem))]
    internal static class ItemMenuVM_AddDurabilityTooltipPatch
    {
        static void Postfix(ItemMenuVM __instance)
        {
            if (__instance == null) return;

            var targetItem = (Traverse.Create(__instance).Field("_targetItem").GetValue() as ItemVM)?.ItemRosterElement;
            var comparedItem = (Traverse.Create(__instance).Field("_comparedItem").GetValue() as ItemVM)?.ItemRosterElement;

            float tdv = -1, cdv = -1;

            if (targetItem.HasValue)
            {
                var item = targetItem.Value;
                bool idDurable = __instance.IsDurable();
                bool isPlayerItem = __instance.IsPlayerItem || Helpers.GetInventory(false, true).Contains(item);
                if (idDurable)
                {
                    if (isPlayerItem)
                    {
                        if (!((DurabilityKey)item).HasDurability()) ((DurabilityKey)item).RegisterDurability();
                        ItemRosterElementDurabilityExtensions.Behavior.ValidateDurabilityInPlayerInventory(item.EquipmentElement);
                    }
                    tdv = isPlayerItem ? ((DurabilityKey)item).GetDurability() : -1;
                }
            }
            if (comparedItem.HasValue)
            {
                var item = comparedItem.Value;
                bool idDurable = __instance.IsDurable(true);
                bool isPlayerItem = Helpers.GetInventory().Contains(item);
                if (idDurable)
                {
                    if (isPlayerItem)
                    {
                        if (!((DurabilityKey)item).HasDurability()) ((DurabilityKey)item).RegisterDurability();
                        ItemRosterElementDurabilityExtensions.Behavior.ValidateDurabilityInPlayerInventory(item.EquipmentElement);
                    }
                    cdv = isPlayerItem ? ((DurabilityKey)item).GetDurability() : -1;
                }
            }
            if (targetItem.HasValue) ApplyDurabilityLine(__instance.TargetItemProperties, tdv, true, GetColorFromComparison(CompareValues(tdv, cdv), comparedItem.HasValue));
            if (comparedItem.HasValue) ApplyDurabilityLine(__instance.ComparedItemProperties, cdv, false, GetColorFromComparison(CompareValues(cdv, tdv), true));
        }

        private static void ApplyDurabilityLine(MBBindingList<ItemMenuTooltipPropertyVM> props, float durabilityValue, bool showDefinition, Color? color)
        {
            if (props == null) return;

            string definition = new TextObject("{=OLxoOWJ9IpfF}Durability:").ToString();

            var existing = props.FirstOrDefault(p => p != null && p.DefinitionLabel == definition);
            if (existing != null)
                props.Remove(existing);

            if (color.HasValue)
            {
                props.Add(new ItemMenuTooltipPropertyVM(
                    definition: showDefinition ? definition : " ",
                    value: durabilityValue != -1 ? $"{durabilityValue:0}%" : "?",
                    textHeight: 0,
                    color: color.Value,
                    onlyShowWhenExtended: false,
                    propertyHint: null
                ));
            }
            else
            {
                props.Add(new ItemMenuTooltipPropertyVM(
                    definition: showDefinition ? definition : " ",
                    value: durabilityValue != -1 ? $"{durabilityValue:0}%" : "?",
                    textHeight: 0,
                    onlyShowWhenExtended: false,
                    propertyHint: null
                ));
            }

            if (durabilityValue < 0) return;

            for (int i = 0; i < props.Count; i++)
            {
                var p = props[i];
                if (p == null || !p.IsDamageProperty()) continue;
                if (TryParseDamageValue(p.ValueLabel, out float v))
                {
                    p.ValueLabel = $"{p.ValueLabel} ({(int)(v * durabilityValue / 100)})";
                }
            }
        }

        private static bool TryParseDamageValue(string valueLabel, out float value)
        {
            value = 0f;
            if (string.IsNullOrEmpty(valueLabel)) return false;
            string digits = Regex.Replace(valueLabel, @"\D", "");
            return float.TryParse(digits, out value);
        }

        private static int CompareValues(float currentValue, float comparedValue) => CompareValues((int) currentValue, (int)comparedValue);

        private static int CompareValues(int currentValue, int comparedValue)
        {
            if (currentValue == -1 || comparedValue == -1)
            {
                return 0;
            }

            if (currentValue != comparedValue)
            {
                if (currentValue <= comparedValue)
                {
                    return -1;
                }

                return 1;
            }

            return 0;
        }

        private static Color? GetColorFromComparison(int result, bool isCompared)
        {
            switch (result)
            {
                case -1:
                    if (!isCompared)
                    {
                        return null;
                    }

                    return UIColors.NegativeIndicator;
                case 1:
                    if (!isCompared)
                    {
                        return null;
                    }

                    return UIColors.PositiveIndicator;
                default:
                    return null;
            }
        }
    }
}
