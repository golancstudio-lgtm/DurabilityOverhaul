using HarmonyLib;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.CampaignSystem.ViewModelCollection.Inventory;
using TaleWorlds.Core;
using TaleWorlds.Core.ViewModelCollection;
using TaleWorlds.InputSystem;
using TaleWorlds.Library;
using TaleWorlds.Localization;
using TaleWorlds.MountAndBlade;
using TaleWorlds.ObjectSystem;
using TaleWorlds.SaveSystem;
using static TaleWorlds.CampaignSystem.Conversation.ConversationSentence;

namespace DurabilityOverhaul.Behavior
{
    public class ItemRosterElementDurabilityCampaignBehavior : CampaignBehaviorBase
    {
        private Dictionary<ItemRosterElement, float> _itemRosterElementDurabilityValues = new Dictionary<ItemRosterElement, float>();

        private float durabilityDecayCooldown = 2, durabilityDecayMaxValue = 10, timeFromLastDecay = 0;

        private readonly Dictionary<int, int> repairCosts = new Dictionary<int, int>() { { 75, 25 }, { 50, 50 }, { 0, 150 } };

        private readonly float noteableRelationThreshold = -5;

        public ItemRosterElementDurabilityCampaignBehavior()
        {
            _itemRosterElementDurabilityValues = new Dictionary<ItemRosterElement, float>();
        }

        public float GetDurability(ItemRosterElement item) => _itemRosterElementDurabilityValues.TryGetValue(item, out float result) ? result : -1f;
        
        public void SetDurability(ItemRosterElement item, float newValue) => _itemRosterElementDurabilityValues[item] = TaleWorlds.Library.MathF.Clamp(newValue, 0, 100);

        public void RegisterDurability(ItemRosterElement item) => RegisterDurability(item, MBRandom.RandomFloatRanged(0, 100));
        
        public void RegisterDurability(ItemRosterElement item, float value)
        {
            if (item.EquipmentElement.Item != null)
            {
                _itemRosterElementDurabilityValues.Add(item, value);
                ValidateDurabilityInPlayerInventory();
                SortDictionary();
            }
        }

        public bool UnregisterDurability(ItemRosterElement item)
        {
            if (HasDurability(item))
            {
                _itemRosterElementDurabilityValues.Remove(item);
                ValidateDurabilityInPlayerInventory();
                SortDictionary();
                return true;
            }
            else return false;
        }

        public bool HasDurability(ItemRosterElement item) => _itemRosterElementDurabilityValues.ContainsKey(item);

        public bool IsDurable(object obj, bool comparedItem = false)
        {
            if (obj is ItemMenuVM imvm)
            {
                var x = (Traverse.Create(obj).Field(comparedItem ? "_comparedItem" : "_targetItem").GetValue() as ItemVM)?.ItemRosterElement;
                if (!x.HasValue) return false;
                var ire = x.Value;
                return ire.EquipmentElement.Item.HasWeaponComponent && imvm.TargetItemProperties.Any(x => x.DefinitionLabel.ToLower().Contains("damage"));
            }
            else if (obj is ItemRosterElement ire) return ire.EquipmentElement.Item.HasWeaponComponent;
            else return false;
        }

        private void SortDictionary()
        {
            if (Helpers.InBattle)
            {
                return;
            }

            Dictionary<ItemRosterElement, float> inv;

            inv = _itemRosterElementDurabilityValues;

            List<EquipmentElement> ees = new List<EquipmentElement>();

            foreach (var element in inv)
            {
                if (!ees.Contains(element.Key.EquipmentElement))
                {
                    ees.Add(element.Key.EquipmentElement);
                }
            }

            foreach (var ee in ees)
            {
                if (ee.IsInvalid())
                {
                    continue;
                }
                var common = inv.Where(x => x.Key.EquipmentElement.Equals(ee)).OrderByDescending(x => _itemRosterElementDurabilityValues[x.Key]).ToArray();
                if (common.Length < 2)
                {
                    continue;
                }
                foreach (var ck in common)
                {
                    _itemRosterElementDurabilityValues.Remove(ck.Key);
                }
                bool inEquipment = Helpers.GetInventory(false, true).Contains(new ItemRosterElement(ee.Item, 1));
                if (inEquipment) common[0] = new KeyValuePair<ItemRosterElement, float>(new ItemRosterElement(ee.Item, 1), common[0].Value);
                for (int i = inEquipment ? 1 : 0; i < common.Length; i++)
                {
                    common[i] = new KeyValuePair<ItemRosterElement, float>(new ItemRosterElement(ee.Item, common.Length - i + 1), common[i].Value);
                }
                foreach (var ck in common)
                {
                    _itemRosterElementDurabilityValues.Add(ck.Key, ck.Value);
                }
            }
        }

        private void ValidateDurabilityInPlayerInventory()
        {
            List<ItemRosterElement> itemsInInventory = Helpers.GetInventory();
            bool inBattle = Helpers.InBattle;
            foreach (var item in itemsInInventory)
            {
                if (inBattle)
                {
                    if (!item.HasDurability()) _itemRosterElementDurabilityValues.Add(item, MBRandom.RandomFloatRanged(0, 100));
                }
                else
                {
                    for (int i = 1; i <= item.Amount; i++)
                    {
                        var nitm = new ItemRosterElement(item.EquipmentElement, i);
                        if (!_itemRosterElementDurabilityValues.ContainsKey(nitm)) _itemRosterElementDurabilityValues.Add(nitm, 100);
                    }
                }
            }
            if (!inBattle)
            {
                List<ItemRosterElement> removeList = new List<ItemRosterElement>();
                foreach (var kvp in _itemRosterElementDurabilityValues)
                {
                    if (!itemsInInventory.Any(ire => ire.EquipmentElement.IsEqualTo(kvp.Key.EquipmentElement))) removeList.Add(kvp.Key);
                }
                foreach (var item in removeList)
                {
                    _itemRosterElementDurabilityValues.Remove(item);
                }
            }
        }

        public override void RegisterEvents()
        {
            CampaignEvents.TickEvent.AddNonSerializedListener(this, ReduceDurability);
            CampaignEvents.TickEvent.AddNonSerializedListener(this, (dt) => { ValidateDurabilityInPlayerInventory(); SortDictionary(); });
            CampaignEvents.OnAfterSessionLaunchedEvent.AddNonSerializedListener(this, new Action<CampaignGameStarter>(OnAfterSessionLaunchedEvent));
        }

        private void OnAfterSessionLaunchedEvent(CampaignGameStarter starter)
        {
            AddDialogs(starter);
        }

        private void AddDialogs(CampaignGameStarter starter)
        {
            starter.AddPlayerLine(
                id: "durability_player_ask_to_repair_weapons",
                inputToken: "hero_main_options",
                outputToken: "durability_notable_repair_weapons_a",
                text: "I am afraid my blades have worn off from all the fighting. Any chance you can sharpen them for me?",
                conditionDelegate: new OnConditionDelegate(() => Hero.OneToOneConversationHero.OwnedWorkshops.Any(w => w.WorkshopType.StringId == "smithy")),
                consequenceDelegate: null,
                priority: 100,
                clickableConditionDelegate: new OnClickableConditionDelegate(PlayerWarStatusClickableCondition),
                persuasionOptionDelegate: null
            );
            starter.AddDialogLine(
                id: "durability_notable_examine_weapons",
                inputToken: "durability_notable_repair_weapons_a",
                outputToken: "durability_notable_repair_weapons_b",
                text: "Yes of course! Come into my humble smithy and let me have a look at your weapons...",
                conditionDelegate: null,
                consequenceDelegate: () => { ValidateDurabilityInPlayerInventory(); SortDictionary(); UpdateTextVariables(); },
                priority: 100,
                clickableConditionDelegate: null
            );
            starter.AddDialogLine(
                id: "durability_notable_presents_repair_costs",
                inputToken: "durability_notable_repair_weapons_b",
                outputToken: "durability_notable_repair_weapons_c",
                text: "After some observations, here is the the state of your weapons:\n{IRED100} of your blades have 100% durability.\n{IRED75} of your blades have over 75% durability.\n{IRED50} of your blades have over 50% durability.\n{IRED0} of your blades have less than 50% durability.",
                conditionDelegate: null,
                consequenceDelegate: null,
                priority: 100,
                clickableConditionDelegate: null
            );
            starter.AddDialogLine(
                id: "durability_notable_ask_payment",
                inputToken: "durability_notable_repair_weapons_c",
                outputToken: "durability_hero_repair_options",
                text: "Repairing all your weapons will cost you {IRED0_RPCOST} {GOLD_ICON}. Are you willing to pay?",
                conditionDelegate: null,
                consequenceDelegate: null,
                priority: 100,
                clickableConditionDelegate: null
            );
            starter.AddPlayerLine(
                id: "durability_player_ask_to_repair_weapons_all",
                inputToken: "durability_hero_repair_options",
                outputToken: "durability_notable_get_paid",
                text: "Yes! Repair all my weapons please. {IRED0_RPCOST} {GOLD_ICON}",
                conditionDelegate: null,
                consequenceDelegate: () =>
                {
                    int cost =
                    _itemRosterElementDurabilityValues.Count(kvp => kvp.Value < 100 && kvp.Value >= 75) * repairCosts[75] +
                    _itemRosterElementDurabilityValues.Count(kvp => kvp.Value < 75 && kvp.Value >= 50) * repairCosts[50] +
                    _itemRosterElementDurabilityValues.Count(kvp => kvp.Value < 50) * repairCosts[0];
                    Hero.MainHero.ChangeHeroGold(-cost);
                    CampaignEventDispatcher.Instance.OnHeroOrPartyTradedGold((Hero.MainHero, null), (Hero.OneToOneConversationHero, null), (cost, ""), true);

                    _itemRosterElementDurabilityValues = _itemRosterElementDurabilityValues.Select(kvp => new KeyValuePair<ItemRosterElement, float>(kvp.Key, 100)).ToDictionary(kvp => kvp.Key, kvp => kvp.Value);
                },
                priority: 100,
                clickableConditionDelegate: new OnClickableConditionDelegate(Repair0OnClickableCondition),
                persuasionOptionDelegate: null
            );
            starter.AddPlayerLine(
                id: "durability_player_ask_to_repair_weapons_75",
                inputToken: "durability_hero_repair_options",
                outputToken: "durability_notable_get_paid",
                text: "Yes, but only those with 50% durability or more. {IRED75_RPCOST} {GOLD_ICON}",
                conditionDelegate: null,
                consequenceDelegate: () =>
                {
                    int cost =
                    _itemRosterElementDurabilityValues.Count(kvp => kvp.Value < 100 && kvp.Value >= 75) * repairCosts[75] +
                    _itemRosterElementDurabilityValues.Count(kvp => kvp.Value < 75 && kvp.Value >= 50) * repairCosts[50];
                    Hero.MainHero.ChangeHeroGold(-cost);
                    CampaignEventDispatcher.Instance.OnHeroOrPartyTradedGold((Hero.MainHero, null), (Hero.OneToOneConversationHero, null), (cost, ""), true);

                    _itemRosterElementDurabilityValues = _itemRosterElementDurabilityValues.Select(kvp => new KeyValuePair<ItemRosterElement, float>(kvp.Key, kvp.Value > 50 ? 100 : kvp.Value)).ToDictionary(kvp => kvp.Key, kvp => kvp.Value);
                },
                priority: 100,
                clickableConditionDelegate: new OnClickableConditionDelegate(Repair50OnClickableCondition),
                persuasionOptionDelegate: null
            );
            starter.AddPlayerLine(
                id: "durability_player_ask_to_repair_weapons_50",
                inputToken: "durability_hero_repair_options",
                outputToken: "durability_notable_get_paid",
                text: "Yes, but only those with 75% durability or more. {IRED50_RPCOST} {GOLD_ICON}",
                conditionDelegate: null,
                consequenceDelegate: () =>
                {
                    int cost =
                    _itemRosterElementDurabilityValues.Count(kvp => kvp.Value < 100 && kvp.Value >= 75) * repairCosts[75];
                    Hero.MainHero.ChangeHeroGold(-cost);
                    CampaignEventDispatcher.Instance.OnHeroOrPartyTradedGold((Hero.MainHero, null), (Hero.OneToOneConversationHero, null), (cost, ""), true);

                    _itemRosterElementDurabilityValues = _itemRosterElementDurabilityValues.Select(kvp => new KeyValuePair<ItemRosterElement, float>(kvp.Key, kvp.Value > 75 ? 100 : kvp.Value)).ToDictionary(kvp => kvp.Key, kvp => kvp.Value);
                },
                priority: 100,
                clickableConditionDelegate: new OnClickableConditionDelegate(Repair75OnClickableCondition),
                persuasionOptionDelegate: null
            );
            starter.AddPlayerLine(
                id: "durability_player_refuse_repair",
                inputToken: "durability_hero_repair_options",
                outputToken: "durability_notable_doesnt_get_paid",
                text: "No.",
                conditionDelegate: null,
                consequenceDelegate: null,
                priority: 100,
                clickableConditionDelegate: null,
                persuasionOptionDelegate: null
            );
            starter.AddDialogLine(
                id: "durability_notable_payment_positive",
                inputToken: "durability_notable_get_paid",
                outputToken: "hero_main_options",
                text: "Good as new! Nice doing bussiness with you.",
                conditionDelegate: null,
                consequenceDelegate: null,
                priority: 100,
                clickableConditionDelegate: null
            );
            starter.AddDialogLine(
                id: "durability_notable_payment_negetive",
                inputToken: "durability_notable_doesnt_get_paid",
                outputToken: "hero_main_options",
                text: "As you wish. Let me know if you change your mind.",
                conditionDelegate: null,
                consequenceDelegate: null,
                priority: 100,
                clickableConditionDelegate: null
            );
        }

        private bool Repair75OnClickableCondition(out TextObject explanation) => RepairOnClickableCondition(out explanation,
            _itemRosterElementDurabilityValues.Count(kvp => kvp.Value < 100 && kvp.Value >= 75) * repairCosts[75]);
        private bool Repair50OnClickableCondition(out TextObject explanation) => RepairOnClickableCondition(out explanation,
            _itemRosterElementDurabilityValues.Count(kvp => kvp.Value < 100 && kvp.Value >= 75) * repairCosts[75] +
            _itemRosterElementDurabilityValues.Count(kvp => kvp.Value < 75 && kvp.Value >= 50) * repairCosts[50]);
        private bool Repair0OnClickableCondition(out TextObject explanation) => RepairOnClickableCondition(out explanation,
            _itemRosterElementDurabilityValues.Count(kvp => kvp.Value < 100 && kvp.Value >= 75) * repairCosts[75] +
            _itemRosterElementDurabilityValues.Count(kvp => kvp.Value < 75 && kvp.Value >= 50) * repairCosts[50] +
            _itemRosterElementDurabilityValues.Count(kvp => kvp.Value < 50) * repairCosts[0]);
        private bool RepairOnClickableCondition(out TextObject explanation, int cost)
        {
            if (Hero.OneToOneConversationHero.GetRelationWithPlayer() < noteableRelationThreshold)
            {
                explanation = new TextObject("Improve your relation to repair your weapons at this noteable.");
                return false;
            }
            else if (Hero.MainHero.Gold < cost)
            {
                explanation = new TextObject("You don't have enough money to repair all of your weapons.");
                return false;
            }
            else
            {
                explanation = null;
                return true;
            }
        }
        private bool PlayerWarStatusClickableCondition(out TextObject explanation)
        {
            if (Hero.MainHero.MapFaction.IsAtWarWith(Settlement.CurrentSettlement.MapFaction))
            {
                explanation = new TextObject("You cannot repair your weapons in an enemy town.");
                return false;
            }
            else
            {
                explanation = null;
                return true;
            }
        }

        private void UpdateTextVariables()
        {
            int
                _100count = _itemRosterElementDurabilityValues.Count(kvp => kvp.Value == 100),
                _75count = _itemRosterElementDurabilityValues.Count(kvp => kvp.Value < 100 && kvp.Value >= 75),
                _50count = _itemRosterElementDurabilityValues.Count(kvp => kvp.Value < 75 && kvp.Value >= 50),
                _0count = _itemRosterElementDurabilityValues.Count(kvp => kvp.Value < 50);
            MBTextManager.SetTextVariable("IRED100", _100count);
            MBTextManager.SetTextVariable("IRED75", _75count);
            MBTextManager.SetTextVariable("IRED50", _50count);
            MBTextManager.SetTextVariable("IRED0", _0count);
            int
                _rp75 = _75count * repairCosts[75],
                _rp50 = _50count * repairCosts[50],
                _rp0 = _0count * repairCosts[0];
            MBTextManager.SetTextVariable("IRED75_RPCOST", _rp75);
            MBTextManager.SetTextVariable("IRED50_RPCOST", _rp50 + _rp75);
            MBTextManager.SetTextVariable("IRED0_RPCOST", _rp0 + _rp50 + _rp75);
        }

        private void ReduceDurability(float dt)
        {
            timeFromLastDecay += dt;
            if (timeFromLastDecay >= durabilityDecayCooldown)
            {
                int count = 0;
                foreach (var key in _itemRosterElementDurabilityValues.Keys.ToList())
                {
                    SetDurability(key, GetDurability(key) - MBRandom.RandomFloatRanged(0, durabilityDecayMaxValue));
                    count ++;
                }
                //InformationManager.DisplayMessage(new InformationMessage($"Reduced durability of {count} items by {durabilityDecayValue}"));
                timeFromLastDecay = 0;
            }
        }

        public override void SyncData(IDataStore dataStore)
        {
            var dataToSave = new List<string>();
            if (dataStore.IsSaving)
            {
                // Load the data to save into the list, can gather data from other parts of the mod
                dataToSave = GatherData();
            }
            dataStore.SyncData("dataToSave", ref dataToSave);
            if (dataStore.IsLoading)
            {
                // The save data has been loaded into dataToSave array.
                // Do whatever logic is necessary to restore the state based on the saved data
                RestoreData(dataToSave);
            }
        }

        private void RestoreData(List<string> dataToSave)
        {
            _itemRosterElementDurabilityValues = new Dictionary<ItemRosterElement, float>();
            foreach (var dts in dataToSave)
            {
                var temp = dts.Split(':');
                var ito = MBObjectManager.Instance.GetObject<ItemObject>(temp[0]);
                if (ito == null) throw new MBNullParameterException(nameof(ito));
                if (!int.TryParse(temp[1], out int amount)) throw new MBInvalidParameterException("amount");
                if (!float.TryParse(temp[2], out float durabilityValue)) throw new MBInvalidParameterException("durabilityValue");
                var ire = new ItemRosterElement(ito, amount);
                _itemRosterElementDurabilityValues.Add(ire, durabilityValue);
            }
            InformationManager.DisplayMessage(new InformationMessage($"Loaded directory with {dataToSave.Count} lines"));
            InformationManager.DisplayMessage(new InformationMessage($"Sanity check: dataToSave.Count({dataToSave.Count}) == _itemRosterElementDurabilityValues.Count({_itemRosterElementDurabilityValues.Count}) --> {dataToSave.Count == _itemRosterElementDurabilityValues.Count}"));
        }

        private List<string> GatherData()
        {
            var result = new List<string>();
            foreach (var ired in _itemRosterElementDurabilityValues)
            {
                string
                    id = ired.Key.EquipmentElement.Item.StringId,
                    amount = ired.Key.Amount.ToString(),
                    durabilityValue = ired.Value.ToString();
                result.Add($"{id}:{amount}:{durabilityValue}");
            }
            InformationManager.DisplayMessage(new InformationMessage($"Saved directory with {result.Count} lines"));
            InformationManager.DisplayMessage(new InformationMessage($"Sanity check: result.Count({result.Count}) == _itemRosterElementDurabilityValues.Count({_itemRosterElementDurabilityValues.Count}) --> {result.Count == _itemRosterElementDurabilityValues.Count}"));
            return result;
        }
    }

    public static class ItemRosterElementDurabilityExtensions
    {
        public static ItemRosterElementDurabilityCampaignBehavior Behavior = Campaign.Current.GetCampaignBehavior<ItemRosterElementDurabilityCampaignBehavior>();

        public static float GetDurability(this ItemRosterElement item) => Behavior.GetDurability(item);
        public static void SetDurability(this ItemRosterElement item, float newValue) => Behavior.SetDurability(item, newValue);
        public static void RegisterDurability(this ItemRosterElement item) => Behavior.RegisterDurability(item);
        public static void RegisterDurability(this ItemRosterElement item, float value) => Behavior.RegisterDurability(item, value);
        public static bool UnregisterDurability(this ItemRosterElement item) => Behavior.UnregisterDurability(item);
        public static bool HasDurability(this ItemRosterElement item) => Behavior.HasDurability(item);
        public static bool IsDurable(this object obj, bool comparedItem = false) => Behavior.IsDurable(obj, comparedItem);
    }
}
