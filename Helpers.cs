using DurabilityOverhaul.Behavior;
using HarmonyLib;
using Helpers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CampaignBehaviors;
using TaleWorlds.CampaignSystem.GameMenus;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.CampaignSystem.Settlements.Locations;
using TaleWorlds.CampaignSystem.Settlements.Workshops;
using TaleWorlds.CampaignSystem.ViewModelCollection.Inventory;
using TaleWorlds.Core;
using TaleWorlds.LinQuick;
using TaleWorlds.Localization;
using TaleWorlds.MountAndBlade;
using TaleWorlds.ObjectSystem;

namespace DurabilityOverhaul
{
    internal static class Helpers
    {
        /// <summary>Item IDs that count as repair materials (ore + ingots). RT is derived from ItemObject.Value, not hardcoded.</summary>
        private static readonly HashSet<string> RepairMaterialItemIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "iron", "ironIngot1", "ironIngot2", "ironIngot3", "ironIngot4", "ironIngot5", "ironIngot6"
        };

        private static int _cachedMinRepairMaterialValue = -1;

        /// <summary>Lowest ItemObject.Value among all repair materials (e.g. Crude Iron). Cached. RT is linear in base cost.</summary>
        private static int GetRepairMaterialReferenceValue()
        {
            if (_cachedMinRepairMaterialValue > 0) return _cachedMinRepairMaterialValue;
            int min = int.MaxValue;
            foreach (string id in RepairMaterialItemIds)
            {
                var obj = MBObjectManager.Instance?.GetObject<ItemObject>(id);
                if (obj != null && obj.Value > 0 && obj.Value < min) min = obj.Value;
            }
            _cachedMinRepairMaterialValue = min == int.MaxValue ? 1 : min;
            return _cachedMinRepairMaterialValue;
        }
        public static List<ItemRosterElement> GetInventory(bool inventory = true, bool equipment = true)
        {
            List<ItemRosterElement> itemsInInventory = new List<ItemRosterElement>();

            //PlayerInventory
            if (inventory) itemsInInventory.AddRange(MobileParty.MainParty.ItemRoster);

            if (equipment)
            {
                //PlayerEquipmentSets
                Equipment b = Hero.MainHero.BattleEquipment, c = Hero.MainHero.CivilianEquipment, s = Hero.MainHero.StealthEquipment;
                for (int i = 0; i <= 11; i++)
                {
                    if (!b[i].IsEmpty) itemsInInventory.Add(new ItemRosterElement(b[i], 1));
                    if (!c[i].IsEmpty) itemsInInventory.Add(new ItemRosterElement(c[i], 1));
                    if (!s[i].IsEmpty) itemsInInventory.Add(new ItemRosterElement(s[i], 1));
                }
            }

            List<ItemRosterElement> removeList = new List<ItemRosterElement>();
            foreach (var item in itemsInInventory)
            {
                if (!item.IsDurable()) removeList.Add(item);
            }
            foreach (var item in removeList)
            {
                itemsInInventory.Remove(item);
            }
            return itemsInInventory;
        }

        public static T? GetVariableValue<T>(string variableName)
        {
            var dic = (Traverse.Create(typeof(MBTextManager)).Field("TextContext").Field("_variables").GetValue() as Dictionary<string, TextObject>);
            if (dic == null) return default;
            if (dic.TryGetValue(variableName, out TextObject? textObject))
            {
                if (textObject == null) return default;
                var value = Convert.ChangeType(textObject.Value, typeof(T));
                return value == null ? default : (T)value;
            }
            else return default;
        }

        public static Workshop? FindCurrentWorkshop(bool setOwnerCharacterProperties = true)
        {
            IAgent oneToOneConversationAgent = Campaign.Current.ConversationManager.OneToOneConversationAgent;
            if (oneToOneConversationAgent == null) return null;
            LocationCharacter locationCharacter = Settlement.CurrentSettlement?.LocationComplex?.FindCharacter(oneToOneConversationAgent);
            string? specialTag = locationCharacter?.SpecialTargetTag;
            if (!string.IsNullOrEmpty(specialTag))
            {
                var workshop = Settlement.CurrentSettlement.Town.Workshops.FirstOrDefault(x => x.Tag == specialTag);
                if (setOwnerCharacterProperties) StringHelpers.SetCharacterProperties("OWNER", workshop?.Owner.CharacterObject, null, false);
                return workshop;
            }
            // Map conversation: partner has no LocationCharacter, so use workshop set by RepairOptionsMenuBuilder via WorkshopsCharactersCampaignBehavior._currentWorkshop.
            var wccb = Campaign.Current.GetCampaignBehavior<WorkshopsCharactersCampaignBehavior>();
            if (wccb != null)
            {
                var cached = Traverse.Create(wccb).Field("_currentWorkshop").GetValue() as Workshop;
                if (cached != null)
                {
                    if (setOwnerCharacterProperties) StringHelpers.SetCharacterProperties("OWNER", cached.Owner?.CharacterObject, null, false);
                    return cached;
                }
            }
            return null;
        }

        /// <summary>
        /// Returns the index within a game menu of the first option whose IdString matches <paramref name="optionIdString"/>.
        /// Uses reflection to access CampaignGameStarter.GetPresumedGameMenu and GameMenu.MenuOptions.
        /// If the menu or option is not found, returns <paramref name="fallbackValue"/> (default -1).
        /// </summary>
        public static int GetMenuOptionIndex(CampaignGameStarter starter, string menuId, string optionIdString, int fallbackValue = -1)
        {
            if (starter == null || string.IsNullOrEmpty(menuId) || string.IsNullOrEmpty(optionIdString))
                return fallbackValue;

            try
            {
                var menu = Traverse.Create(starter).Method("GetPresumedGameMenu", menuId).GetValue<GameMenu>();
                if (menu == null)
                    return fallbackValue;

                var options = menu.MenuOptions.ToList();
                int index = options.FindIndex(o => o.IdString == optionIdString);
                return index >= 0 ? index : fallbackValue;
            }
            catch
            {
                return fallbackValue;
            }
        }

        /// <summary>True when the inventory screen is showing the warehouse of a smithy-type workshop (only then show RT widget).</summary>
        public static bool IsInSmithyWarehouseInventory(string? leftInventoryOwnerName = null)
        {
            Settlement? settlement = Settlement.CurrentSettlement;
            if (settlement?.Town == null) return false;
            if (settlement.Town.Workshops == null || !settlement.Town.Workshops.Any(w => w.WorkshopType?.StringId == "smithy"))
                return false;
            var workshop = FindCurrentWorkshop(false);
            if (workshop != null && workshop.WorkshopType?.StringId == "smithy")
                return true;
            if (leftInventoryOwnerName != null && leftInventoryOwnerName.IndexOf("Warehouse", StringComparison.OrdinalIgnoreCase) >= 0)
                return true;
            return false;
        }

        /// <summary>Gets the warehouse roster for the settlement (WorkshopsCampaignBehavior.GetWarehouseRoster).</summary>
        public static ItemRoster? GetWarehouseRoster(Settlement settlement)
        {
            if (settlement == null) return null;
            var wcb = Campaign.Current.GetCampaignBehavior<WorkshopsCampaignBehavior>();
            if (wcb == null) return null;
            var m = AccessTools.Method(typeof(WorkshopsCampaignBehavior), "GetWarehouseRoster");
            if (m == null) return null;
            return m.Invoke(wcb, new object[] { settlement }) as ItemRoster;
        }

        /// <summary>Repair Tokens per unit for an item; 0 if not a repair material. RT is linear in ItemObject.Value (float, not rounded).</summary>
        public static float GetRepairTokensPerUnit(ItemObject item)
        {
            if (item == null || !RepairMaterialItemIds.Contains(item.StringId)) return 0f;
            int refValue = GetRepairMaterialReferenceValue();
            if (refValue <= 0) return 0f;
            return Math.Max(1f, (float)item.Value / refValue);
        }

        /// <summary>Total Repair Tokens (RT) available in the settlement's warehouse. Rounded only when returning.</summary>
        public static int GetTotalRTInWarehouse(Settlement settlement)
        {
            ItemRoster? wr = GetWarehouseRoster(settlement);
            if (wr == null || wr.Count == 0) return 0;
            float total = 0f;
            for (int i = 0; i < wr.Count; i++)
            {
                ItemObject? item = wr.GetItemAtIndex(i);
                if (item == null) continue;
                int amount = wr.GetItemNumber(item);
                float rtPerUnit = GetRepairTokensPerUnit(item);
                total += amount * rtPerUnit;
            }
            return (int)Math.Round(total);
        }

        /// <summary>Total gold value of repair raw materials in the settlement's warehouse (market price at settlement).</summary>
        public static int GetTotalRepairMaterialsValueInWarehouse(Settlement settlement)
        {
            if (settlement?.Town == null) return 0;
            ItemRoster? wr = GetWarehouseRoster(settlement);
            if (wr == null || wr.Count == 0) return 0;
            int total = 0;
            for (int i = 0; i < wr.Count; i++)
            {
                ItemObject? item = wr.GetItemAtIndex(i);
                if (item == null) continue;
                float rtPerUnit = GetRepairTokensPerUnit(item);
                if (rtPerUnit <= 0f) continue;
                int amount = wr.GetItemNumber(item);
                if (amount <= 0) continue;
                int price = settlement.Town.GetItemPrice(item, MobileParty.MainParty);
                total += amount * price;
            }
            return total;
        }

        /// <summary>
        /// Consumes warehouse materials (lowest RT first) to cover rtNeeded. Removes consumed items from the warehouse.
        /// </summary>
        /// <param name="settlement">Settlement whose warehouse to use.</param>
        /// <param name="rtNeeded">Repair tokens required for the chosen repair option.</param>
        /// <param name="totalRawMaterialCostGold">Gold value of consumed materials (market price at settlement).</param>
        /// <returns>RT actually consumed (may exceed rtNeeded when taking whole units).</returns>
        public static int ConsumeWarehouseMaterialsForRepair(Settlement settlement, int rtNeeded, out int totalRawMaterialCostGold)
        {
            totalRawMaterialCostGold = 0;
            if (settlement?.Town == null || rtNeeded <= 0) return 0;

            ItemRoster? wr = GetWarehouseRoster(settlement);
            if (wr == null || wr.Count == 0) return 0;

            var list = new List<(ItemObject item, int amount, float rtPerUnit)>();
            for (int i = 0; i < wr.Count; i++)
            {
                ItemObject? item = wr.GetItemAtIndex(i);
                if (item == null) continue;
                int amount = wr.GetItemNumber(item);
                float rtPerUnit = GetRepairTokensPerUnit(item);
                if (rtPerUnit > 0f && amount > 0)
                    list.Add((item, amount, rtPerUnit));
            }
            list.Sort((a, b) => a.rtPerUnit.CompareTo(b.rtPerUnit));

            float rtRemaining = rtNeeded;
            float rtConsumed = 0f;
            foreach (var (item, amount, rtPerUnit) in list)
            {
                if (rtRemaining <= 0f) break;
                int takeAmount = amount;
                if (takeAmount * rtPerUnit > rtRemaining)
                    takeAmount = Math.Min(amount, (int)Math.Ceiling(rtRemaining / rtPerUnit));
                if (takeAmount <= 0) continue;

                int price = settlement.Town.GetItemPrice(item, Hero.MainHero.PartyBelongedTo);
                totalRawMaterialCostGold += takeAmount * price;
                float consumed = takeAmount * rtPerUnit;
                rtConsumed += consumed;
                rtRemaining -= consumed;
                wr.AddToCounts(item, -takeAmount);
            }
            return (int)Math.Round(rtConsumed);
        }

        public static bool IsDamageProperty(this ItemMenuTooltipPropertyVM propertyVM)
        {
            string
                d = new TextObject("{=s31DnnAf}Damage").ToString(),
                c = new TextObject("{=DU9SofaW}Cut").ToString(),
                p = new TextObject("{=Umb8XsZH}Pierce").ToString(),
                b = new TextObject("{=3syV6ymi}Blunt").ToString();
            return 
                propertyVM.DefinitionLabel.Contains(d) ||
                propertyVM.ValueLabel.Contains(c) ||
                propertyVM.ValueLabel.Contains(p) ||
                propertyVM.ValueLabel.Contains(b);
        }
            

        public static bool InBattle =>
            Mission.Current != null &&
                (
                    Mission.Current.Mode == MissionMode.Battle ||
                    Mission.Current.Mode == MissionMode.Duel ||
                    Mission.Current.Mode == MissionMode.Stealth ||
                    Mission.Current.Mode == MissionMode.Deployment ||
                    Mission.Current.Mode == MissionMode.Tournament
                );
    }
}
