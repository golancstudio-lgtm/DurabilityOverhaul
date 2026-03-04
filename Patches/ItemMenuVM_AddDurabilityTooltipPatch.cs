using DurabilityOverhaul.Behavior;
using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Policy;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Xml.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.ViewModelCollection.Inventory;
using TaleWorlds.Core;
using TaleWorlds.Core.ViewModelCollection;
using TaleWorlds.Library;
using TaleWorlds.Localization;

namespace DurabilityOverhaul.Patches
{
    [HarmonyPatch(typeof(ItemMenuVM), nameof(ItemMenuVM.SetItem))]
    internal static class ItemMenuVM_AddDurabilityTooltipPatch
    {
        static List<int> comparedIndices = new List<int>();

        static void Postfix(ItemMenuVM __instance)
        {
            if (__instance == null) return;

            var targetItem = (Traverse.Create(__instance).Field("_targetItem").GetValue() as ItemVM)?.ItemRosterElement;
            var comparedItem = (Traverse.Create(__instance).Field("_comparedItem").GetValue() as ItemVM)?.ItemRosterElement;

            bool idDurable, isPlayerItem;
            if (targetItem.HasValue)
            {
                var item = targetItem.Value;
                var itemObj = item.EquipmentElement.Item;
                idDurable = __instance.IsDurable();
                isPlayerItem = __instance.IsPlayerItem || Helpers.GetInventory(false, true).Contains(item);
                if (idDurable)
                {
                    if (isPlayerItem)
                    {
                        if (!((DurabilityKey)item).HasDurability()) ((DurabilityKey)item).RegisterDurability();
                        ItemRosterElementDurabilityExtensions.Behavior.ValidateDurabilityInPlayerInventory(item.EquipmentElement);
                    }
                    comparedIndices = new List<int>();
                    ApplyDurabilityLine(__instance.TargetItemProperties, isPlayerItem ? ((DurabilityKey)item).GetDurability() : -1, true);
                }
            }
            if (comparedItem.HasValue)
            {
                var item = comparedItem.Value;
                var itemObj = item.EquipmentElement.Item;
                idDurable = __instance.IsDurable(true);
                isPlayerItem = Helpers.GetInventory().Contains(item);
                if (idDurable)
                {
                    if (isPlayerItem)
                    {
                        if (!((DurabilityKey)item).HasDurability()) ((DurabilityKey)item).RegisterDurability();
                        ItemRosterElementDurabilityExtensions.Behavior.ValidateDurabilityInPlayerInventory(item.EquipmentElement);
                    }
                    ApplyDurabilityLine(__instance.ComparedItemProperties, isPlayerItem ? ((DurabilityKey)item).GetDurability() : -1, false);
                }
            }
        }

        private static void ApplyDurabilityLine(MBBindingList<ItemMenuTooltipPropertyVM> props, float durabilityValue, bool showDefinition)
        {
            if (props == null) return;

            string definition = new TextObject("{=OLxoOWJ9IpfF}Durability:").ToString();

            // Remove existing first (avoid duplicates + "sticky" on non-weapons)
            var existing = props.FirstOrDefault(p => p != null && p.DefinitionLabel == definition);
            if (existing != null)
                props.Remove(existing);

            props.Add(new ItemMenuTooltipPropertyVM(
                definition: showDefinition ? definition : " ",
                value: durabilityValue != -1 ? $"{durabilityValue:0}%" : "?",
                textHeight: 0,
                onlyShowWhenExtended: false,
                propertyHint: null
            ));

            if (showDefinition)
            {
                for (int i = 0; i < props.Count; i++)
                {
                    bool match =
                        props[i].DefinitionLabel != definition &&
                        !props[i].DefinitionLabel.ToLower().Contains("tier") &&
                        (
                            props[i].DefinitionLabel.ToLower().Contains("damage")
                        );

                    if (match)
                    {
                        float v = float.Parse(Regex.Replace(props[i].ValueLabel, @"\D", ""));
                        props[i].ValueLabel = $"{props[i].ValueLabel} ({v * durabilityValue / 100:0})";
                        comparedIndices.Add(i);
                    }
                }
            }
            else
            {
                foreach (int i in comparedIndices)
                {
                    float v = float.Parse(Regex.Replace(props[i].ValueLabel, @"\D", ""));
                    props[i].ValueLabel = $"{props[i].ValueLabel} ({v * durabilityValue / 100:0})";
                }
            }
        }
    }
}
