using DurabilityOverhaul.MCM;
using HarmonyLib;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.CampaignSystem.Settlements.Workshops;
using TaleWorlds.CampaignSystem.ViewModelCollection.Inventory;
using TaleWorlds.Core;
using TaleWorlds.Core.ViewModelCollection;
using TaleWorlds.InputSystem;
using TaleWorlds.Library;
using TaleWorlds.LinQuick;
using TaleWorlds.Localization;
using TaleWorlds.Localization.TextProcessor;
using TaleWorlds.MountAndBlade;
using TaleWorlds.ObjectSystem;
using TaleWorlds.SaveSystem;
using static TaleWorlds.CampaignSystem.Conversation.ConversationSentence;
using MathF = TaleWorlds.Library.MathF;

namespace DurabilityOverhaul.Behavior
{
    public class ItemRosterElementDurabilityCampaignBehavior : CampaignBehaviorBase
    {
        private Dictionary<DurabilityKey, float> _itemRosterElementDurabilityValues = new Dictionary<DurabilityKey, float>();

        private float timeFromLastDecay = 0;

        public ItemRosterElementDurabilityCampaignBehavior()
        {
            _itemRosterElementDurabilityValues = new Dictionary<DurabilityKey, float>();
        }

        public float GetDurability(DurabilityKey item) => _itemRosterElementDurabilityValues.TryGetValue(item, out float result) ? result : -1f;
        
        public void SetDurability(DurabilityKey item, float newValue) => _itemRosterElementDurabilityValues[item] = TaleWorlds.Library.MathF.Clamp(newValue, 0, 100);

        public void RegisterDurability(DurabilityKey item)
        {
            float value = DurabilityOverhaulSettings.Instance?.NewWeaponsStartAtFullDurability == true
                ? 100f
                : MBRandom.RandomFloatRanged(0, 100);
            RegisterDurability(item, value);
        }
        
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
                return ire.EquipmentElement.Item is not null && ire.EquipmentElement.Item.HasWeaponComponent && imvm.TargetItemProperties.Any(x => x.DefinitionLabel.ToLower().Contains(new TextObject("{=s31DnnAf}Damage").ToString().ToLower()));
            }
            else if (obj is ItemRosterElement ire) return ire.EquipmentElement.Item is not null && ire.EquipmentElement.Item.HasWeaponComponent;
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
                    for (int i = 1; i <= maxAmount; i++)
                    {
                        var ire = new ItemRosterElement(ee, i);
                        if (!keys.Contains((DurabilityKey)ire))
                        {
                            float durability = DurabilityOverhaulSettings.Instance?.NewWeaponsStartAtFullDurability == true ? 100f : MBRandom.RandomFloatRanged(0, 100);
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

        private class PreferOneComparer : IComparer<DurabilityKey>
        {
            public int Compare(DurabilityKey x, DurabilityKey y)
            {
                bool x1 = x.ire.Amount == 1;
                bool y1 = y.ire.Amount == 1;
                if (x1 != y1) return x1 ? -1 : 1;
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
            AddBlacksmithDialog(starter);
        }

        private void AddBlacksmithDialog(CampaignGameStarter starter)
        {
            starter.AddPlayerLine(
                id: "durability_blacksmith_player_ask_to_repair_weapons",
                inputToken: "blacksmith_player",
                outputToken: "durability_blacksmith_repair_weapons_a",
                text: "{=A6ZUMXQgIIMv}I am afraid my blades have worn off from all the fighting. Any chance you can sharpen them for me?",
                conditionDelegate: null,
                consequenceDelegate: null,
                priority: 100,
                clickableConditionDelegate: new OnClickableConditionDelegate(PlayerWarStatusClickableCondition),
                persuasionOptionDelegate: null
            );
            starter.AddDialogLine(
                id: "durability_notable_examine_weapons",
                inputToken: "durability_blacksmith_repair_weapons_a",
                outputToken: "durability_blacksmith_repair_weapons_b",
                text: "{=ie2HdslsMo8O}Yes of course! Come into my humble forge and let me have a look at your weapons...",
                conditionDelegate: null,
                consequenceDelegate: () =>
                {
                    EnsureAllPlayerWeaponsHaveDurability();
                    var ees = _itemRosterElementDurabilityValues.Keys.Select(ire => ire.ire.EquipmentElement).Distinct().ToArray();
                    foreach (var ee in ees)
                    {
                        ValidateDurabilityInPlayerInventory(ee);
                    }
                    ValidateDurabilityOnlyInInventory();
                    UpdateRepairTextVariables(DurabilityOverhaulSettings.Instance?.RepairCostMultiplierPayBlacksmith ?? 2f, Helpers.GetTotalRTInWarehouse(Settlement.CurrentSettlement));
                },
                priority: 100,
                clickableConditionDelegate: null
            );
            starter.AddDialogLine(
                id: "durability_blacksmith_presents_repair_costs",
                inputToken: "durability_blacksmith_repair_weapons_b",
                outputToken: "durability_blacksmith_repair_weapons_c",
                text: "{=grmDnalYBnNR}After some observations, here is the state of your weapons:\n{IRED100} of your blades have 100% durability.\n{IRED75} of your blades have over 75% durability.\n{IRED50} of your blades have over 50% durability.\n{IRED0} of your blades have less than 50% durability.",
                conditionDelegate: null,
                consequenceDelegate: null,
                priority: 100,
                clickableConditionDelegate: null
            );
            starter.AddDialogLine(
                id: "durability_blacksmith_ask_payment",
                inputToken: "durability_blacksmith_repair_weapons_c",
                outputToken: "durability_blacksmith_hero_repair_options",
                text: "{=hVzabvipht5G}Repairing all your weapons will cost you {IRED0_RPCOST} {GOLD_ICON}. Are you willing to pay?",
                conditionDelegate: null,
                consequenceDelegate: null,
                priority: 100,
                clickableConditionDelegate: null
            );
            starter.AddPlayerLine(
                id: "durability_blacksmith_player_ask_to_repair_weapons_all",
                inputToken: "durability_blacksmith_hero_repair_options",
                outputToken: "durability_blacksmith_get_paid",
                text: "{=b5gRrUsG8b9O}Yes! Repair all my weapons please. {IRED0_RPCOST} {GOLD_ICON}",
                conditionDelegate: null,
                consequenceDelegate: () => ApplyRepairWithWarehouseAll(DurabilityOverhaulSettings.Instance?.RepairCostMultiplierPayBlacksmith ?? 2f, payToNotable: false),
                priority: 100,
                clickableConditionDelegate: new OnClickableConditionDelegate(Repair0OnClickableCondition),
                persuasionOptionDelegate: null
            );
            starter.AddPlayerLine(
                id: "durability_blacksmith_player_ask_to_repair_weapons_50",
                inputToken: "durability_blacksmith_hero_repair_options",
                outputToken: "durability_blacksmith_get_paid",
                text: "{=3YMVoaXjPU4q}Yes, but only those with 50% durability or more. {IRED50_RPCOST} {GOLD_ICON}",
                conditionDelegate: null,
                consequenceDelegate: () => ApplyRepairWithWarehouse50(DurabilityOverhaulSettings.Instance?.RepairCostMultiplierPayBlacksmith ?? 2f, payToNotable: false),
                priority: 100,
                clickableConditionDelegate: new OnClickableConditionDelegate(Repair50OnClickableCondition),
                persuasionOptionDelegate: null
            );
            starter.AddPlayerLine(
                id: "durability_blacksmith_player_ask_to_repair_weapons_75",
                inputToken: "durability_blacksmith_hero_repair_options",
                outputToken: "durability_blacksmith_get_paid",
                text: "{=VjJQ9YgcMFDM}Yes, but only those with 75% durability or more. {IRED75_RPCOST} {GOLD_ICON}",
                conditionDelegate: null,
                consequenceDelegate: () => ApplyRepairWithWarehouse75(DurabilityOverhaulSettings.Instance?.RepairCostMultiplierPayBlacksmith ?? 2f, payToNotable: false),
                priority: 100,
                clickableConditionDelegate: new OnClickableConditionDelegate(Repair75OnClickableCondition),
                persuasionOptionDelegate: null
            );
            starter.AddPlayerLine(
                id: "durability_blacksmith_player_refuse_repair",
                inputToken: "durability_blacksmith_hero_repair_options",
                outputToken: "durability_blacksmith_doesnt_get_paid",
                text: "{=OVly5DIIY0xq}No.",
                conditionDelegate: null,
                consequenceDelegate: null,
                priority: 100,
                clickableConditionDelegate: null,
                persuasionOptionDelegate: null
            );
            starter.AddDialogLine(
                id: "durability_notable_payment_positive",
                inputToken: "durability_blacksmith_get_paid",
                outputToken: "blacksmith_player",
                text: "{=UdWKYQJb62M2}Good as new! Nice doing business with you.",
                conditionDelegate: null,
                consequenceDelegate: null,
                priority: 100,
                clickableConditionDelegate: null
            );
            starter.AddDialogLine(
                id: "durability_notable_payment_negative",
                inputToken: "durability_blacksmith_doesnt_get_paid",
                outputToken: "blacksmith_player",
                text: "{=3TV4rQ6jE69Y}As you wish. Let me know if you change your mind.",
                conditionDelegate: null,
                consequenceDelegate: null,
                priority: 100,
                clickableConditionDelegate: null
            );
        }

        private void AddShopworkerDialog(CampaignGameStarter starter)
        {
            starter.AddPlayerLine(
                id: "durability_player_shopworker_question",
                inputToken: "player_ask_questions2",
                outputToken: "shopkeeper_answer_repair",
                text: "{=GZxZAoCZbAdN}Can I repair my weapons here?",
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
                text: "{=JKGAhgeQfG64}This workshop belongs to {OWNER.LINK}. You need to talk to {?OWNER.GENDER}her{?}him{\\?}.",
                conditionDelegate: null,
                consequenceDelegate: null,
                priority: 100,
                clickableConditionDelegate: null
            );

            starter.AddPlayerLine(
                id: "durability_player_shopworker_repair_start",
                inputToken: "player_options",
                outputToken: "shopkeeper_durability_start",
                text: "{=JaHEPGbBZWkE}I want to repair my weapons.",
                conditionDelegate: new OnConditionDelegate(() => Helpers.FindCurrentWorkshop(false)?.WorkshopType.StringId == "smithy"),
                consequenceDelegate: null,
                priority: 100,
                clickableConditionDelegate: null,
                persuasionOptionDelegate: null
            );
            starter.AddDialogLine(
                id: "durability_shopworker_walk_through",
                inputToken: "shopkeeper_durability_start",
                outputToken: "player_durability_yes_no1",
                text: "{=2Hp3fLfpqCPJ}Sure, boss. Do you want me to walk you through the process?",
                conditionDelegate: null,
                consequenceDelegate: new OnConsequenceDelegate(() =>
                {
                    EnsureAllPlayerWeaponsHaveDurability();
                    var ees = _itemRosterElementDurabilityValues.Keys.Select(ire => ire.ire.EquipmentElement).Distinct().ToArray();
                    foreach (var ee in ees)
                    {
                        ValidateDurabilityInPlayerInventory(ee);
                    }
                    ValidateDurabilityOnlyInInventory();
                    UpdateRepairTextVariables(DurabilityOverhaulSettings.Instance?.RepairCostMultiplierOwnWorkshop ?? 0.5f, Helpers.GetTotalRTInWarehouse(Settlement.CurrentSettlement));
                }),
                priority: 100,
                clickableConditionDelegate: null
            );
            starter.AddPlayerLine(
                id: "durability_player_yes",
                inputToken: "player_durability_yes_no1",
                outputToken: "shopkeeper_durability_positive1",
                text: "{=5PbuWpYE8zp3}Yes.",
                conditionDelegate: null,
                consequenceDelegate: null,
                priority: 100,
                clickableConditionDelegate: null,
                persuasionOptionDelegate: null
            );
            starter.AddDialogLine(
                id: "durability_shopworker_blades_cost",
                inputToken: "shopkeeper_durability_positive1",
                outputToken: "shopkeeper_durability_repair1",
                text: "{=rOWOiV48mg8d}First I take a look at all of your blades and then I will tell you how much it will cost to repair them.\nIf you put raw materials in the storehouse, I can use them instead of buying at the market, so the cost to repair will be much lower.",
                conditionDelegate: null,
                consequenceDelegate: null,
                priority: 100,
                clickableConditionDelegate: null
            );
            starter.AddPlayerLine(
                id: "durability_player_no",
                inputToken: "player_durability_yes_no1",
                outputToken: "shopkeeper_durability_repair1",
                text: "{=OVly5DIIY0xq}No.",
                conditionDelegate: null,
                consequenceDelegate: null,
                priority: 100,
                clickableConditionDelegate: null,
                persuasionOptionDelegate: null
            );
            starter.AddDialogLine(
                id: "durability_shopworker_weapons_state",
                inputToken: "shopkeeper_durability_repair1",
                outputToken: "shopkeeper_durability_repair2",
                text: "{=grmDnalYBnNR}After some observations, here is the state of your weapons:\n{IRED100} of your blades have 100% durability.\n{IRED75} of your blades have over 75% durability.\n{IRED50} of your blades have over 50% durability.\n{IRED0} of your blades have less than 50% durability.",
                conditionDelegate: null,
                consequenceDelegate: null,
                priority: 100,
                clickableConditionDelegate: null
            );
            starter.AddDialogLine(
                id: "durability_shopworker2",
                inputToken: "shopkeeper_durability_repair2",
                outputToken: "durability_owner_repair_options",
                text: "{=u0l4PKAUQTi6}Repairing all your weapons will cost you {IRED0_RPCOST} {GOLD_ICON}. What do you say, boss?",
                conditionDelegate: null,
                consequenceDelegate: null,
                priority: 100,
                clickableConditionDelegate: null
            );
            starter.AddPlayerLine(
                id: "durability_player_owner_repair_all",
                inputToken: "durability_owner_repair_options",
                outputToken: "durability_shopworker_repair_paid",
                text: "{=KxdzZ1zGNJlO}Yes! Repair all my weapons. {IRED0_RPCOST} {GOLD_ICON}",
                conditionDelegate: null,
                consequenceDelegate: () => ApplyRepairWithWarehouseAll(DurabilityOverhaulSettings.Instance?.RepairCostMultiplierOwnWorkshop ?? 0.5f, payToNotable: false),
                priority: 100,
                clickableConditionDelegate: new OnClickableConditionDelegate(Repair0OnClickableCondition),
                persuasionOptionDelegate: null
            );
            starter.AddPlayerLine(
                id: "durability_player_owner_repair_weapons_50",
                inputToken: "durability_owner_repair_options",
                outputToken: "durability_shopworker_repair_paid",
                text: "{=3YMVoaXjPU4q}Yes, but only those with 50% durability or more. {IRED50_RPCOST} {GOLD_ICON}",
                conditionDelegate: null,
                consequenceDelegate: () => ApplyRepairWithWarehouse50(DurabilityOverhaulSettings.Instance?.RepairCostMultiplierOwnWorkshop ?? 0.5f, payToNotable: false),
                priority: 100,
                clickableConditionDelegate: new OnClickableConditionDelegate(Repair50OnClickableCondition),
                persuasionOptionDelegate: null
            );
            starter.AddPlayerLine(
                id: "durability_player_owner_repair_weapons_75",
                inputToken: "durability_owner_repair_options",
                outputToken: "durability_shopworker_repair_paid",
                text: "{=VjJQ9YgcMFDM}Yes, but only those with 75% durability or more. {IRED75_RPCOST} {GOLD_ICON}",
                conditionDelegate: null,
                consequenceDelegate: () => ApplyRepairWithWarehouse75(DurabilityOverhaulSettings.Instance?.RepairCostMultiplierOwnWorkshop ?? 0.5f, payToNotable: false),
                priority: 100,
                clickableConditionDelegate: new OnClickableConditionDelegate(Repair75OnClickableCondition),
                persuasionOptionDelegate: null
            );
            starter.AddPlayerLine(
                id: "durability_player_owner_refuse_repair",
                inputToken: "durability_owner_repair_options",
                outputToken: "durability_shopworker_repair_doesnt_get_paid",
                text: "{=OVly5DIIY0xq}No.",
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
                text: "{=ujTq11aTy4k5}There you go, boss. Good as new!.",
                conditionDelegate: null,
                consequenceDelegate: null,
                priority: 100,
                clickableConditionDelegate: null
            );
            starter.AddDialogLine(
                id: "durability_shopworker_payment_negative",
                inputToken: "durability_shopworker_repair_doesnt_get_paid",
                outputToken: "shopkeeper_start",
                text: "{=zujL6svtcDKj}As you wish, boss.",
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
                text: "{=A6ZUMXQgIIMv}I am afraid my blades have worn off from all the fighting. Any chance you can sharpen them for me?",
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
                text: "{=zW9Iw6deFZpP}Yes of course! Come into my humble smithy and let me have a look at your weapons...",
                conditionDelegate: null,
                consequenceDelegate: () =>
                {
                    EnsureAllPlayerWeaponsHaveDurability();
                    var ees = _itemRosterElementDurabilityValues.Keys.Select(ire => ire.ire.EquipmentElement).Distinct().ToArray();
                    foreach (var ee in ees)
                    {
                        ValidateDurabilityInPlayerInventory(ee);
                    }
                    ValidateDurabilityOnlyInInventory();
                    UpdateRepairTextVariables(DurabilityOverhaulSettings.Instance?.RepairCostMultiplierPayNotable ?? 1f, Helpers.GetTotalRTInWarehouse(Settlement.CurrentSettlement));
                },
                priority: 100,
                clickableConditionDelegate: null
            );
            starter.AddDialogLine(
                id: "durability_notable_presents_repair_costs",
                inputToken: "durability_notable_repair_weapons_b",
                outputToken: "durability_notable_repair_weapons_c",
                text: "{=grmDnalYBnNR}After some observations, here is the state of your weapons:\n{IRED100} of your blades have 100% durability.\n{IRED75} of your blades have over 75% durability.\n{IRED50} of your blades have over 50% durability.\n{IRED0} of your blades have less than 50% durability.",
                conditionDelegate: null,
                consequenceDelegate: null,
                priority: 100,
                clickableConditionDelegate: null
            );
            starter.AddDialogLine(
                id: "durability_notable_ask_payment",
                inputToken: "durability_notable_repair_weapons_c",
                outputToken: "durability_hero_repair_options",
                text: "{=hVzabvipht5G}Repairing all your weapons will cost you {IRED0_RPCOST} {GOLD_ICON}. Are you willing to pay?",
                conditionDelegate: null,
                consequenceDelegate: null,
                priority: 100,
                clickableConditionDelegate: null
            );
            starter.AddPlayerLine(
                id: "durability_player_ask_to_repair_weapons_all",
                inputToken: "durability_hero_repair_options",
                outputToken: "durability_notable_get_paid",
                text: "{=b5gRrUsG8b9O}Yes! Repair all my weapons please. {IRED0_RPCOST} {GOLD_ICON}",
                conditionDelegate: null,
                consequenceDelegate: () => ApplyRepairWithWarehouseAll(DurabilityOverhaulSettings.Instance?.RepairCostMultiplierPayNotable ?? 1f, payToNotable: true),
                priority: 100,
                clickableConditionDelegate: new OnClickableConditionDelegate(Repair0OnClickableCondition),
                persuasionOptionDelegate: null
            );
            starter.AddPlayerLine(
                id: "durability_player_ask_to_repair_weapons_50",
                inputToken: "durability_hero_repair_options",
                outputToken: "durability_notable_get_paid",
                text: "{=3YMVoaXjPU4q}Yes, but only those with 50% durability or more. {IRED50_RPCOST} {GOLD_ICON}",
                conditionDelegate: null,
                consequenceDelegate: () => ApplyRepairWithWarehouse50(DurabilityOverhaulSettings.Instance?.RepairCostMultiplierPayNotable ?? 1f, payToNotable: true),
                priority: 100,
                clickableConditionDelegate: new OnClickableConditionDelegate(Repair50OnClickableCondition),
                persuasionOptionDelegate: null
            );
            starter.AddPlayerLine(
                id: "durability_player_ask_to_repair_weapons_75",
                inputToken: "durability_hero_repair_options",
                outputToken: "durability_notable_get_paid",
                text: "{=VjJQ9YgcMFDM}Yes, but only those with 75% durability or more. {IRED75_RPCOST} {GOLD_ICON}",
                conditionDelegate: null,
                consequenceDelegate: () => ApplyRepairWithWarehouse75(DurabilityOverhaulSettings.Instance?.RepairCostMultiplierPayNotable ?? 1f, payToNotable: true),
                priority: 100,
                clickableConditionDelegate: new OnClickableConditionDelegate(Repair75OnClickableCondition),
                persuasionOptionDelegate: null
            );
            starter.AddPlayerLine(
                id: "durability_player_refuse_repair",
                inputToken: "durability_hero_repair_options",
                outputToken: "durability_notable_doesnt_get_paid",
                text: "{=OVly5DIIY0xq}No.",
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
                text: "{=UdWKYQJb62M2}Good as new! Nice doing business with you.",
                conditionDelegate: null,
                consequenceDelegate: null,
                priority: 100,
                clickableConditionDelegate: null
            );
            starter.AddDialogLine(
                id: "durability_notable_payment_negative",
                inputToken: "durability_notable_doesnt_get_paid",
                outputToken: "hero_main_options",
                text: "{=3TV4rQ6jE69Y}As you wish. Let me know if you change your mind.",
                conditionDelegate: null,
                consequenceDelegate: null,
                priority: 100,
                clickableConditionDelegate: null
            );
        }

        /// <summary>
        /// Registers durability for every durable weapon in the player's inventory that does not yet have an entry.
        /// Call this when opening the repair dialog so newly added weapons are included in the count and repair options.
        /// </summary>
        private void EnsureAllPlayerWeaponsHaveDurability()
        {
            foreach (ItemRosterElement ire in Helpers.GetInventory())
            {
                var dk = (DurabilityKey)ire;
                if (!dk.HasDurability())
                    RegisterDurability(dk);
            }
        }

        private void ApplyRepairAll()
        {
            var keys = _itemRosterElementDurabilityValues.Keys.ToList();
            foreach (var key in keys)
                _itemRosterElementDurabilityValues[key] = 100f;
        }

        private void ApplyRepairThreshold(float minDurability)
        {
            var keys = _itemRosterElementDurabilityValues.Keys.ToList();
            foreach (var key in keys)
            {
                if (_itemRosterElementDurabilityValues[key] > minDurability)
                    _itemRosterElementDurabilityValues[key] = 100f;
            }
        }

        private int GetRtNeededForOption(bool include75, bool include50, bool include0)
        {
            int count75 = _itemRosterElementDurabilityValues.Count(kvp => kvp.Value < 100 && kvp.Value >= 75);
            int count50 = _itemRosterElementDurabilityValues.Count(kvp => kvp.Value < 75 && kvp.Value >= 50);
            int count0 = _itemRosterElementDurabilityValues.Count(kvp => kvp.Value < 50);
            return (include75 ? count75 * IronUnitsPerWeapon75To100 : 0)
                + (include50 ? count50 * IronUnitsPerWeapon50To75 : 0)
                + (include0 ? count0 * IronUnitsPerWeapon0To50 : 0);
        }

        private bool Repair75OnClickableCondition(out TextObject? explanation) => RepairOnClickableCondition(out explanation, Helpers.GetVariableValue<int>("IRED75_RPCOST"), GetRtNeededForOption(true, false, false));
        private bool Repair50OnClickableCondition(out TextObject? explanation) => RepairOnClickableCondition(out explanation, Helpers.GetVariableValue<int>("IRED50_RPCOST"), GetRtNeededForOption(true, true, false));
        private bool Repair0OnClickableCondition(out TextObject? explanation) => RepairOnClickableCondition(out explanation, Helpers.GetVariableValue<int>("IRED0_RPCOST"), GetRtNeededForOption(true, true, true));
        private bool RepairOnClickableCondition(out TextObject? explanation, int cost, int rtNeeded)
        {
            if (rtNeeded <= 0)
            {
                explanation = new TextObject("{=ANXbS3GxkPxn}There is nothing to repair in this option.");
                return false;
            }
            int relThreshold = DurabilityOverhaulSettings.Instance?.RelationThresholdForRepair ?? 0;
            if (Hero.OneToOneConversationHero != null && Hero.OneToOneConversationHero.IsNotable && Hero.OneToOneConversationHero.GetRelationWithPlayer() < relThreshold)
            {
                explanation = new TextObject("{=r2nEr57r0zvJ}Improve your relation to repair your weapons at this notable.");
                return false;
            }
            if (Hero.MainHero.Gold < cost)
            {
                explanation = new TextObject("{=S2tB6vfJ6NoF}You don't have enough money to repair all of your weapons.");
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
                explanation = new TextObject("{=jRmIeYRpLR3g}You cannot repair your weapons in an enemy town.");
                return false;
            }
            else
            {
                explanation = null;
                return true;
            }
        }

        // Repair cost model: 1 iron unit = 1 RT. cost = (RT_needed - RT_in_warehouse) * iron_price * costModifier / RepairCostDivisor
        private int IronUnitsPerWeapon75To100 => DurabilityOverhaulSettings.Instance?.RtPerWeapon75To100 ?? 25;
        private int IronUnitsPerWeapon50To75 => DurabilityOverhaulSettings.Instance?.RtPerWeapon50To75 ?? 50;
        private int IronUnitsPerWeapon0To50 => DurabilityOverhaulSettings.Instance?.RtPerWeapon0To50 ?? 100;
        private int RepairCostDivisor => DurabilityOverhaulSettings.Instance?.RepairCostDivisor ?? 5;

        private void UpdateRepairTextVariables(float costModifier = 1.0f, int totalRTInWarehouse = 0)
        {
            int count100 = _itemRosterElementDurabilityValues.Count(kvp => kvp.Value == 100);
            int count75 = _itemRosterElementDurabilityValues.Count(kvp => kvp.Value < 100 && kvp.Value >= 75);
            int count50 = _itemRosterElementDurabilityValues.Count(kvp => kvp.Value < 75 && kvp.Value >= 50);
            int count0 = _itemRosterElementDurabilityValues.Count(kvp => kvp.Value < 50);

            MBTextManager.SetTextVariable("IRED100", count100);
            MBTextManager.SetTextVariable("IRED75", count75);
            MBTextManager.SetTextVariable("IRED50", count50);
            MBTextManager.SetTextVariable("IRED0", count0);

            ItemObject? iron = MBObjectManager.Instance.GetObject<ItemObject>("iron");
            int ironPrice = iron != null ? Settlement.CurrentSettlement.Town.GetItemPrice(iron, Hero.MainHero.PartyBelongedTo) : 0;

            int rtFor75 = count75 * IronUnitsPerWeapon75To100;
            int rtFor50 = rtFor75 + count50 * IronUnitsPerWeapon50To75;
            int rtForAll = rtFor50 + count0 * IronUnitsPerWeapon0To50;

            int rtToPay75 = MathF.Max(0, rtFor75 - totalRTInWarehouse);
            int rtToPay50 = MathF.Max(0, rtFor50 - totalRTInWarehouse);
            int rtToPayAll = MathF.Max(0, rtForAll - totalRTInWarehouse);

            int cost75 = (int)MathF.Round(rtToPay75 * ironPrice * costModifier / RepairCostDivisor);
            int cost50 = (int)MathF.Round(rtToPay50 * ironPrice * costModifier / RepairCostDivisor);
            int costAll = (int)MathF.Round(rtToPayAll * ironPrice * costModifier / RepairCostDivisor);

            MBTextManager.SetTextVariable("IRED75_RPCOST", cost75);
            MBTextManager.SetTextVariable("IRED50_RPCOST", cost50);
            MBTextManager.SetTextVariable("IRED0_RPCOST", costAll);
        }

        /// <summary>Gets RT needed and original (full) gold cost for an option. include75/50/0 = which buckets (1 = include).</summary>
        private (int rtNeeded, int originalCostGold) GetRtNeededAndOriginalCost(int include75, int include50, int include0, float costModifier)
        {
            int count75 = _itemRosterElementDurabilityValues.Count(kvp => kvp.Value < 100 && kvp.Value >= 75);
            int count50 = _itemRosterElementDurabilityValues.Count(kvp => kvp.Value < 75 && kvp.Value >= 50);
            int count0 = _itemRosterElementDurabilityValues.Count(kvp => kvp.Value < 50);

            int rtNeeded = include75 * (count75 * IronUnitsPerWeapon75To100)
                + include50 * (count50 * IronUnitsPerWeapon50To75)
                + include0 * (count0 * IronUnitsPerWeapon0To50);

            ItemObject? iron = MBObjectManager.Instance.GetObject<ItemObject>("iron");
            int ironPrice = iron != null ? Settlement.CurrentSettlement.Town.GetItemPrice(iron, Hero.MainHero.PartyBelongedTo) : 0;
            int originalCostGold = (int)MathF.Round(rtNeeded * ironPrice * costModifier / RepairCostDivisor);
            return (rtNeeded, originalCostGold);
        }

        /// <summary>Gold value of 1 RT so display and payment use the same valuation (cost and RT correlate).</summary>
        private static float GetValuePerRT(int rtNeeded, int originalCostGold) =>
            rtNeeded > 0 ? (float)originalCostGold / rtNeeded : 0f;

        /// <summary>Applies repair all: consumes warehouse materials (low RT first). FinalCost = OriginalCost - (RT_consumed × valuePerRT).</summary>
        private void ApplyRepairWithWarehouseAll(float costModifier, bool payToNotable)
        {
            var (rtNeeded, originalCostGold) = GetRtNeededAndOriginalCost(1, 1, 1, costModifier);
            int rtConsumed = Helpers.ConsumeWarehouseMaterialsForRepair(Settlement.CurrentSettlement, rtNeeded, out _);
            float valuePerRT = GetValuePerRT(rtNeeded, originalCostGold);
            int finalCost = MathF.Max(0, (int)MathF.Round(originalCostGold - rtConsumed * valuePerRT));
            if (payToNotable)
                GiveGoldAction.ApplyBetweenCharacters(Hero.MainHero, Hero.OneToOneConversationHero, finalCost);
            else
                GiveGoldAction.ApplyForCharacterToSettlement(Hero.MainHero, Settlement.CurrentSettlement, finalCost);
            ApplyRepairAll();
        }

        private void ApplyRepairWithWarehouse75(float costModifier, bool payToNotable)
        {
            var (rtNeeded, originalCostGold) = GetRtNeededAndOriginalCost(1, 0, 0, costModifier);
            int rtConsumed = Helpers.ConsumeWarehouseMaterialsForRepair(Settlement.CurrentSettlement, rtNeeded, out _);
            float valuePerRT = GetValuePerRT(rtNeeded, originalCostGold);
            int finalCost = MathF.Max(0, (int)MathF.Round(originalCostGold - rtConsumed * valuePerRT));
            if (payToNotable)
                GiveGoldAction.ApplyBetweenCharacters(Hero.MainHero, Hero.OneToOneConversationHero, finalCost);
            else
                GiveGoldAction.ApplyForCharacterToSettlement(Hero.MainHero, Settlement.CurrentSettlement, finalCost);
            ApplyRepairThreshold(75f);
        }

        private void ApplyRepairWithWarehouse50(float costModifier, bool payToNotable)
        {
            var (rtNeeded, originalCostGold) = GetRtNeededAndOriginalCost(1, 1, 0, costModifier);
            int rtConsumed = Helpers.ConsumeWarehouseMaterialsForRepair(Settlement.CurrentSettlement, rtNeeded, out _);
            float valuePerRT = GetValuePerRT(rtNeeded, originalCostGold);
            int finalCost = MathF.Max(0, (int)MathF.Round(originalCostGold - rtConsumed * valuePerRT));
            if (payToNotable)
                GiveGoldAction.ApplyBetweenCharacters(Hero.MainHero, Hero.OneToOneConversationHero, finalCost);
            else
                GiveGoldAction.ApplyForCharacterToSettlement(Hero.MainHero, Settlement.CurrentSettlement, finalCost);
            ApplyRepairThreshold(50f);
        }

        private void ReduceDurability(float dt)
        {
            var s = DurabilityOverhaulSettings.Instance;
            if (s == null || !s.EnableDurabilityDecay) return;

            float cooldown = s.DecayCooldownHours;
            float maxDecay = s.DecayAmountPerTickMax;
            timeFromLastDecay += dt;
            if (timeFromLastDecay >= cooldown)
            {
                foreach (var key in _itemRosterElementDurabilityValues.Keys.ToList())
                    SetDurability(key, GetDurability(key) - MBRandom.RandomFloatRanged(0, maxDecay));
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
            _itemRosterElementDurabilityValues.Clear();
            foreach (var dts in dataToSave)
            {
                var temp = dts.Split(':');
                var ito = MBObjectManager.Instance.GetObject<ItemObject>(temp[0]);
                if (ito == null) throw new MBNullParameterException(nameof(ito));
                if (!int.TryParse(temp[1], out int amount)) throw new MBInvalidParameterException("amount");
                if (!bool.TryParse(temp[2], out bool fromBattle)) fromBattle = false;
                if (!float.TryParse(temp[2], out float durabilityValue)) throw new MBInvalidParameterException("durabilityValue");
                var ire = new ItemRosterElement(ito, amount);
                var dk = new DurabilityKey(ire, fromBattle);
                if (!_itemRosterElementDurabilityValues.ContainsKey(dk)) _itemRosterElementDurabilityValues.Add(dk, durabilityValue);
            }
        }

        private List<string> GatherData()
        {
            var result = new List<string>();
            foreach (var ired in _itemRosterElementDurabilityValues)
            {
                string
                    id = ired.Key.ire.EquipmentElement.Item.StringId,
                    amount = ired.Key.ire.Amount.ToString(),
                    fromBattle = ired.Key.fromBattle.ToString(),
                    durabilityValue = ired.Value.ToString();
                result.Add($"{id}:{amount}:{fromBattle}:{durabilityValue}");
            }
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
