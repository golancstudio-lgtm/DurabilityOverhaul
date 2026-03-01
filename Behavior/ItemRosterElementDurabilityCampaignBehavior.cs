using HarmonyLib;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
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
using System.Linq;
using TaleWorlds.Localization.TextProcessor;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.Settlements.Workshops;
using MathF = TaleWorlds.Library.MathF;

namespace DurabilityOverhaul.Behavior
{
    public class ItemRosterElementDurabilityCampaignBehavior : CampaignBehaviorBase
    {
        private Dictionary<DurabilityKey, float> _itemRosterElementDurabilityValues = new Dictionary<DurabilityKey, float>();

        private float durabilityDecayCooldown = 2, durabilityDecayMaxValue = 10, timeFromLastDecay = 0;

        private readonly Dictionary<int, int> repairCosts = new Dictionary<int, int>() { { 75, 25 }, { 50, 50 }, { 0, 150 } };

        private readonly float noteableRelationThreshold = -5;

        public ItemRosterElementDurabilityCampaignBehavior()
        {
            _itemRosterElementDurabilityValues = new Dictionary<DurabilityKey, float>();
        }

        public float GetDurability(DurabilityKey item) => _itemRosterElementDurabilityValues.TryGetValue(item, out float result) ? result : -1f;
        
        public void SetDurability(DurabilityKey item, float newValue) => _itemRosterElementDurabilityValues[item] = TaleWorlds.Library.MathF.Clamp(newValue, 0, 100);

        public void RegisterDurability(DurabilityKey item) => RegisterDurability(item, MBRandom.RandomFloatRanged(0, 100));
        
        public void RegisterDurability(DurabilityKey item, float value)
        {
            if (item.ire.EquipmentElement.Item != null)
            {
                _itemRosterElementDurabilityValues.Add(item, value);
                ValidateDurabilityInPlayerInventory(item.ire.EquipmentElement);
            }
        }

        public bool UnregisterDurability(DurabilityKey item)
        {
            if (HasDurability(item))
            {
                _itemRosterElementDurabilityValues.Remove(item);
                ValidateDurabilityInPlayerInventory(item.ire.EquipmentElement);
                return true;
            }
            else return false;
        }

        public bool HasDurability(DurabilityKey item) => _itemRosterElementDurabilityValues.ContainsKey(item);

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

        public void RemoveAllBattleElements() => _itemRosterElementDurabilityValues = _itemRosterElementDurabilityValues.Where(kvp => !kvp.Key.fromBattle).ToDictionary(kvp => kvp.Key, kvp => kvp.Value);

        public void ValidateDurabilityInPlayerInventory(EquipmentElement ee)
        {
            bool inBattle = Helpers.InBattle;

            if (!inBattle)
            {
                var equipped = Helpers.GetInventory(false, true);

                var kvps = _itemRosterElementDurabilityValues.Where(kvp => kvp.Key.ire.EquipmentElement.IsEqualTo(ee));

                var keys = kvps.Select(kvp => kvp.Key).ToList();
                var values = kvps.Select(kvp => kvp.Value).ToList();
                int maxAmount = keys.Max(ire => ire.ire.Amount);
                if (keys.Count < maxAmount)
                {
                    for (int i = 1; i < maxAmount; i++)
                    {
                        var ire = new ItemRosterElement(ee, i);
                        if (!keys.Contains((DurabilityKey)ire))
                        {
                            float durability = MBRandom.RandomFloatRanged(0, 100);
                            keys.Add((DurabilityKey)ire);
                            values.Add(durability);
                            _itemRosterElementDurabilityValues.Add((DurabilityKey)ire, durability);
                        }
                    }
                }

                values = values.OrderByDescending(v => v).ToList();
                bool preferOne = equipped.Any(ire => ire.EquipmentElement.IsEqualTo(ee));
                if (preferOne)
                {
                    keys = keys.OrderBy(ire => ire, new PreferOneComparer()).ThenByDescending(x => x.ire.Amount).ToList();
                } 
                else keys = keys.OrderByDescending(ire => ire.ire.Amount).ToList();
                for (int i = 0; i < keys.Count; i++)
                {
                    _itemRosterElementDurabilityValues[keys[i]] = values[i];
                }
            }
        }

        public void ValidateDurabilityOnlyInInventory()
        {
            var inv = Helpers.GetInventory();
            var markForRemove = new List<DurabilityKey>();
            foreach (var ire in _itemRosterElementDurabilityValues)
            {
                if (!inv.Any(ire_inv => ire_inv.EquipmentElement.IsEqualTo(ire.Key.ire.EquipmentElement))) markForRemove.Add(ire.Key);
            }
            foreach (var ire in markForRemove)
            {
                _itemRosterElementDurabilityValues.Remove(ire);
            }
        }

        private class PreferOneComparer : IComparer<ItemRosterElement>
        {
            public int Compare(ItemRosterElement x, ItemRosterElement y)
            {
                bool x1 = x.Amount == 1;
                bool y1 = y.Amount == 1;

                if (x1 != y1)
                    return x1 ? -1 : 1;

                    return 0;
            }
        }

        public override void RegisterEvents()
        {
            CampaignEvents.TickEvent.AddNonSerializedListener(this, ReduceDurability);
            CampaignEvents.OnAfterSessionLaunchedEvent.AddNonSerializedListener(this, new Action<CampaignGameStarter>(OnAfterSessionLaunchedEvent));
            CampaignEvents.OnPlayerBattleEndEvent.AddNonSerializedListener(this, x => RemoveAllBattleElements());
        }

        private void OnAfterSessionLaunchedEvent(CampaignGameStarter starter)
        {
            AddDialogs(starter);
        }

        private void AddDialogs(CampaignGameStarter starter)
        {
            AddNotableDialog(starter);
            AddShopworkerDialog(starter);
        }

        private void AddShopworkerDialog(CampaignGameStarter starter)
        {
            starter.AddPlayerLine(
                id: "durability_player_shopworker_question",
                inputToken: "player_ask_questions2",
                outputToken: "shopkeeper_answer_repair",
                text: "Can I repair my weapons here?",
                conditionDelegate: new OnConditionDelegate(() =>
                {
                    var w = Helpers.FindCurrentWorkshop();
                    if (w == null) return false;
                    return w.Owner != Hero.MainHero && w.WorkshopType.StringId == "smithy";
                }),
                consequenceDelegate: null,
                priority: 100,
                clickableConditionDelegate: null,
                persuasionOptionDelegate: null
                );
            starter.AddDialogLine(
                id: "durability_shopworker_answer_talk_to_owner",
                inputToken: "shopkeeper_answer_repair",
                outputToken: "start_2",
                text: "This workshop belongs to {OWNER.LINK}. You need to talk to {?OWNER.GENDER}her{?}him{\\?}.",
                conditionDelegate: null,
                consequenceDelegate: null,
                priority: 100,
                clickableConditionDelegate: null
            );

            starter.AddPlayerLine(
                id: "durability_player_shopworker_repair_start",
                inputToken: "player_options",
                outputToken: "shopkeeper_durability_start",
                text: "I want to repair my weapons.",
                conditionDelegate: new OnConditionDelegate(() => Helpers.FindCurrentWorkshop(false)?.WorkshopType.StringId == "smithy"),
                consequenceDelegate: null,
                priority: 100,
                clickableConditionDelegate: null,
                persuasionOptionDelegate: null
            );
            starter.AddDialogLine(
                id: "durability_shopworker1",
                inputToken: "shopkeeper_durability_start",
                outputToken: "player_durability_yes_no1",
                text: "Sure, boss. Do you want me to walk you through the process?",
                conditionDelegate: null,
                consequenceDelegate: new OnConsequenceDelegate(() =>
                {
                    var ees = _itemRosterElementDurabilityValues.Keys.Select(ire => ire.ire.EquipmentElement).Distinct().ToArray();
                    foreach (var ee in ees)
                    {
                        ValidateDurabilityInPlayerInventory(ee);
                    }
                    ValidateDurabilityOnlyInInventory();
                    UpdateRepairTextVariables(0.5f);
                }),
                priority: 100,
                clickableConditionDelegate: null
            );
            starter.AddPlayerLine(
                id: "durability_player_owner1",
                inputToken: "player_durability_yes_no1",
                outputToken: "shopkeeper_durability_positive1",
                text: "Yes.",
                conditionDelegate: null,
                consequenceDelegate: null,
                priority: 100,
                clickableConditionDelegate: null,
                persuasionOptionDelegate: null
            );
            starter.AddDialogLine(
                id: "durability_shopworker1",
                inputToken: "shopkeeper_durability_positive1",
                outputToken: "shopkeeper_durability_repair1",
                text: "First I take a look at all of your blades and then I will tell you how much it will cost to repair them.\nIf you put raw materials in the storehouse, I can use them instead of buying at the market, so the cost to repair will be much lower.",
                conditionDelegate: null,
                consequenceDelegate: null,
                priority: 100,
                clickableConditionDelegate: null
            );
            starter.AddPlayerLine(
                id: "durability_player_owner1",
                inputToken: "player_durability_yes_no1",
                outputToken: "shopkeeper_durability_repair1",
                text: "No.",
                conditionDelegate: null,
                consequenceDelegate: null,
                priority: 100,
                clickableConditionDelegate: null,
                persuasionOptionDelegate: null
            );
            starter.AddDialogLine(
                id: "durability_shopworker1",
                inputToken: "shopkeeper_durability_repair1",
                outputToken: "shopkeeper_durability_repair2",
                text: "After some observations, here is the the state of your weapons:\n{IRED100} of your blades have 100% durability.\n{IRED75} of your blades have over 75% durability.\n{IRED50} of your blades have over 50% durability.\n{IRED0} of your blades have less than 50% durability.",
                conditionDelegate: null,
                consequenceDelegate: null,
                priority: 100,
                clickableConditionDelegate: null
            );
            starter.AddDialogLine(
                id: "durability_shopworker2",
                inputToken: "shopkeeper_durability_repair2",
                outputToken: "durability_owner_repair_options",
                text: "Repairing all your weapons will cost you {IRED0_RPCOST} {GOLD_ICON}. What do you say boss??",
                conditionDelegate: null,
                consequenceDelegate: null,
                priority: 100,
                clickableConditionDelegate: null
            );
            starter.AddPlayerLine(
                id: "durability_player_owner_repair_all",
                inputToken: "durability_owner_repair_options",
                outputToken: "durability_shopworker_repair_paid",
                text: "Yes! Repair all my weapons. {IRED0_RPCOST} {GOLD_ICON}",
                conditionDelegate: null,
                consequenceDelegate: () =>
                {
                    int cost = Helpers.GetVariableValue<int>("IRED0_RPCOST");
                    GiveGoldAction.ApplyForCharacterToSettlement(Hero.MainHero, Settlement.CurrentSettlement, cost);

                    _itemRosterElementDurabilityValues = _itemRosterElementDurabilityValues.Select(kvp => new KeyValuePair<DurabilityKey, float>(kvp.Key, 100)).ToDictionary(kvp => kvp.Key, kvp => kvp.Value);
                },
                priority: 100,
                clickableConditionDelegate: new OnClickableConditionDelegate(Repair0OnClickableCondition),
                persuasionOptionDelegate: null
            );
            starter.AddPlayerLine(
                id: "durability_player_owner_repair_weapons_50",
                inputToken: "durability_owner_repair_options",
                outputToken: "durability_shopworker_repair_paid",
                text: "Yes, but only those with 50% durability or more. {IRED50_RPCOST} {GOLD_ICON}",
                conditionDelegate: null,
                consequenceDelegate: () =>
                {
                    int cost = Helpers.GetVariableValue<int>("IRED50_RPCOST");
                    GiveGoldAction.ApplyForCharacterToSettlement(Hero.MainHero, Settlement.CurrentSettlement, cost);

                    _itemRosterElementDurabilityValues = _itemRosterElementDurabilityValues.Select(kvp => new KeyValuePair<DurabilityKey, float>(kvp.Key, kvp.Value > 50 ? 100 : kvp.Value)).ToDictionary(kvp => kvp.Key, kvp => kvp.Value);
                },
                priority: 100,
                clickableConditionDelegate: new OnClickableConditionDelegate(Repair50OnClickableCondition),
                persuasionOptionDelegate: null
            );
            starter.AddPlayerLine(
                id: "durability_player_owner_repair_weapons_75",
                inputToken: "durability_owner_repair_options",
                outputToken: "durability_shopworker_repair_paid",
                text: "Yes, but only those with 75% durability or more. {IRED75_RPCOST} {GOLD_ICON}",
                conditionDelegate: null,
                consequenceDelegate: () =>
                {
                    int cost = Helpers.GetVariableValue<int>("IRED75_RPCOST");
                    Hero.MainHero.ChangeHeroGold(-cost);
                    GiveGoldAction.ApplyForCharacterToSettlement(Hero.MainHero, Settlement.CurrentSettlement, cost);

                    _itemRosterElementDurabilityValues = _itemRosterElementDurabilityValues.Select(kvp => new KeyValuePair<DurabilityKey, float>(kvp.Key, kvp.Value > 75 ? 100 : kvp.Value)).ToDictionary(kvp => kvp.Key, kvp => kvp.Value);
                },
                priority: 100,
                clickableConditionDelegate: new OnClickableConditionDelegate(Repair75OnClickableCondition),
                persuasionOptionDelegate: null
            );
            starter.AddPlayerLine(
                id: "durability_player_owner_refuse_repair",
                inputToken: "durability_owner_repair_options",
                outputToken: "durability_shopworker_repair_doesnt_get_paid",
                text: "No.",
                conditionDelegate: null,
                consequenceDelegate: null,
                priority: 100,
                clickableConditionDelegate: null,
                persuasionOptionDelegate: null
            );
            starter.AddDialogLine(
                id: "durability_shopworker_payment_positive",
                inputToken: "durability_shopworker_repair_paid",
                outputToken: "shopkeeper_start",
                text: "There you go, boss. Good as new!.",
                conditionDelegate: null,
                consequenceDelegate: null,
                priority: 100,
                clickableConditionDelegate: null
            );
            starter.AddDialogLine(
                id: "durability_shopworker_payment_negetive",
                inputToken: "durability_shopworker_repair_doesnt_get_paid",
                outputToken: "shopkeeper_start",
                text: "As you wish, boss.",
                conditionDelegate: null,
                consequenceDelegate: null,
                priority: 100,
                clickableConditionDelegate: null
            );
        }

        private void AddNotableDialog(CampaignGameStarter starter)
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
                consequenceDelegate: () =>
                {
                    var ees = _itemRosterElementDurabilityValues.Keys.Select(ire => ire.ire.EquipmentElement).Distinct().ToArray();
                    foreach (var ee in ees)
                    {
                        ValidateDurabilityInPlayerInventory(ee);
                    }
                    ValidateDurabilityOnlyInInventory();
                    UpdateRepairTextVariables();
                },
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
                    int cost = Helpers.GetVariableValue<int>("IRED0_RPCOST");
                    GiveGoldAction.ApplyBetweenCharacters(Hero.MainHero, Hero.OneToOneConversationHero, cost);

                    _itemRosterElementDurabilityValues = _itemRosterElementDurabilityValues.Select(kvp => new KeyValuePair<DurabilityKey, float>(kvp.Key, 100)).ToDictionary(kvp => kvp.Key, kvp => kvp.Value);
                },
                priority: 100,
                clickableConditionDelegate: new OnClickableConditionDelegate(Repair0OnClickableCondition),
                persuasionOptionDelegate: null
            );
            starter.AddPlayerLine(
                id: "durability_player_ask_to_repair_weapons_50",
                inputToken: "durability_hero_repair_options",
                outputToken: "durability_notable_get_paid",
                text: "Yes, but only those with 50% durability or more. {IRED50_RPCOST} {GOLD_ICON}",
                conditionDelegate: null,
                consequenceDelegate: () =>
                {
                    int cost = Helpers.GetVariableValue<int>("IRED50_RPCOST");
                    GiveGoldAction.ApplyBetweenCharacters(Hero.MainHero, Hero.OneToOneConversationHero, cost);

                    _itemRosterElementDurabilityValues = _itemRosterElementDurabilityValues.Select(kvp => new KeyValuePair<DurabilityKey, float>(kvp.Key, kvp.Value > 50 ? 100 : kvp.Value)).ToDictionary(kvp => kvp.Key, kvp => kvp.Value);
                },
                priority: 100,
                clickableConditionDelegate: new OnClickableConditionDelegate(Repair50OnClickableCondition),
                persuasionOptionDelegate: null
            );
            starter.AddPlayerLine(
                id: "durability_player_ask_to_repair_weapons_75",
                inputToken: "durability_hero_repair_options",
                outputToken: "durability_notable_get_paid",
                text: "Yes, but only those with 75% durability or more. {IRED75_RPCOST} {GOLD_ICON}",
                conditionDelegate: null,
                consequenceDelegate: () =>
                {
                    int cost = Helpers.GetVariableValue<int>("IRED75_RPCOST");
                    Hero.MainHero.ChangeHeroGold(-cost);
                    GiveGoldAction.ApplyBetweenCharacters(Hero.MainHero, Hero.OneToOneConversationHero, cost);

                    _itemRosterElementDurabilityValues = _itemRosterElementDurabilityValues.Select(kvp => new KeyValuePair<DurabilityKey, float>(kvp.Key, kvp.Value > 75 ? 100 : kvp.Value)).ToDictionary(kvp => kvp.Key, kvp => kvp.Value);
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

        private bool Repair75OnClickableCondition(out TextObject? explanation) => RepairOnClickableCondition(out explanation, Helpers.GetVariableValue<int>("IRED75_RPCOST"));
        private bool Repair50OnClickableCondition(out TextObject? explanation) => RepairOnClickableCondition(out explanation, Helpers.GetVariableValue<int>("IRED50_RPCOST"));
        private bool Repair0OnClickableCondition(out TextObject? explanation) => RepairOnClickableCondition(out explanation, Helpers.GetVariableValue<int>("IRED0_RPCOST"));
        private bool RepairOnClickableCondition(out TextObject? explanation, int cost)
        {
            if (Hero.OneToOneConversationHero != null && Hero.OneToOneConversationHero.IsNotable && Hero.OneToOneConversationHero.GetRelationWithPlayer() < noteableRelationThreshold)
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
        private bool PlayerWarStatusClickableCondition(out TextObject? explanation)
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

        private void UpdateRepairTextVariables(float costModifier = 1.0f, int ignotsInWarehouse = 0)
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
            int ignotCost = Settlement.CurrentSettlement.Town.GetItemPrice(MBObjectManager.Instance.GetObject<ItemObject>("iron"), Hero.MainHero.PartyBelongedTo);
            int
                _rp75 = MathF.Round(_75count * MathF.Max(25 - ignotsInWarehouse, 0) * ignotCost * costModifier / 5),
                _rp50 = MathF.Round(_50count * MathF.Max(50 - ignotsInWarehouse, 0) * ignotCost * costModifier / 5),
                _rp0 = MathF.Round(_0count * MathF.Max(100 - ignotsInWarehouse, 0) * ignotCost * costModifier / 5);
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
            _itemRosterElementDurabilityValues = new Dictionary<DurabilityKey, float>();
            foreach (var dts in dataToSave)
            {
                var temp = dts.Split(':');
                var ito = MBObjectManager.Instance.GetObject<ItemObject>(temp[0]);
                if (ito == null) throw new MBNullParameterException(nameof(ito));
                if (!int.TryParse(temp[1], out int amount)) throw new MBInvalidParameterException("amount");
                if (!float.TryParse(temp[2], out float durabilityValue)) throw new MBInvalidParameterException("durabilityValue");
                var ire = new ItemRosterElement(ito, amount);
                _itemRosterElementDurabilityValues.Add((DurabilityKey)ire, durabilityValue);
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
                    id = ired.Key.ire.EquipmentElement.Item.StringId,
                    amount = ired.Key.ire.Amount.ToString(),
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
        public static readonly ItemRosterElementDurabilityCampaignBehavior Behavior = Campaign.Current.GetCampaignBehavior<ItemRosterElementDurabilityCampaignBehavior>();

        public static float GetDurability(this DurabilityKey item) => Behavior.GetDurability(item);
        public static void SetDurability(this DurabilityKey item, float newValue) => Behavior.SetDurability(item, newValue);
        public static void RegisterDurability(this DurabilityKey item) => Behavior.RegisterDurability(item);
        public static void RegisterDurability(this DurabilityKey item, float value) => Behavior.RegisterDurability(item, value);
        public static bool UnregisterDurability(this DurabilityKey item) => Behavior.UnregisterDurability(item);
        public static bool HasDurability(this DurabilityKey item) => Behavior.HasDurability(item);
        public static bool IsDurable(this object obj, bool comparedItem = false) => Behavior.IsDurable(obj, comparedItem);
    }

    public struct DurabilityKey
    {
        public ItemRosterElement ire;
        public bool fromBattle;

        public DurabilityKey(ItemRosterElement ire)
        {
            this.ire = ire;
            fromBattle = false;
        }
        public DurabilityKey(ItemRosterElement ire, bool fromBattle) : this(ire)
        {
            this.fromBattle = fromBattle;
        }

        public override string ToString() => ire.ToString() + $"fromBattle: {fromBattle}";

        public static implicit operator ItemRosterElement(DurabilityKey x) => x.ire;
        public static explicit operator DurabilityKey(ItemRosterElement x) => new DurabilityKey(x);
    }
}
