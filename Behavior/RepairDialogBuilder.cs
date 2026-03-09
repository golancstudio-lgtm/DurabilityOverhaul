using System;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Localization;
using static TaleWorlds.CampaignSystem.Conversation.ConversationSentence;

namespace DurabilityOverhaul.Behavior
{
    /// <summary>Registers repair dialogs (notable, shopworker, blacksmith) with the campaign. All logic lives on the behavior.</summary>
    internal sealed class RepairDialogBuilder
    {
        private readonly ItemRosterElementDurabilityCampaignBehavior _behavior;

        public RepairDialogBuilder(ItemRosterElementDurabilityCampaignBehavior behavior)
        {
            _behavior = behavior ?? throw new ArgumentNullException(nameof(behavior));
        }

        public void AddDialogs(CampaignGameStarter starter)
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
                clickableConditionDelegate: new OnClickableConditionDelegate(_behavior.PlayerWarStatusClickableCondition),
                persuasionOptionDelegate: null
            );
            starter.AddDialogLine(
                id: "durability_notable_examine_weapons",
                inputToken: "durability_blacksmith_repair_weapons_a",
                outputToken: "durability_blacksmith_repair_weapons_b",
                text: "{=ie2HdslsMo8O}Yes of course! Come into my humble forge and let me have a look at your weapons...",
                conditionDelegate: null,
                consequenceDelegate: () => _behavior.OnRepairDialogOpened(MCM.DurabilityOverhaulSettingsAccess.RepairCostMultiplierPayBlacksmith, Helpers.GetTotalRTInWarehouse(Settlement.CurrentSettlement)),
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
                consequenceDelegate: () => _behavior.ApplyRepairWithWarehouse(MCM.DurabilityOverhaulSettingsAccess.RepairCostMultiplierPayBlacksmith, payToNotable: false, minDurabilityThreshold: null),
                priority: 100,
                clickableConditionDelegate: new OnClickableConditionDelegate(_behavior.Repair0OnClickableCondition),
                persuasionOptionDelegate: null
            );
            starter.AddPlayerLine(
                id: "durability_blacksmith_player_ask_to_repair_weapons_50",
                inputToken: "durability_blacksmith_hero_repair_options",
                outputToken: "durability_blacksmith_get_paid",
                text: "{=3YMVoaXjPU4q}Yes, but only those with 50% durability or more. {IRED50_RPCOST} {GOLD_ICON}",
                conditionDelegate: null,
                consequenceDelegate: () => _behavior.ApplyRepairWithWarehouse(MCM.DurabilityOverhaulSettingsAccess.RepairCostMultiplierPayBlacksmith, payToNotable: false, minDurabilityThreshold: 50f),
                priority: 100,
                clickableConditionDelegate: new OnClickableConditionDelegate(_behavior.Repair50OnClickableCondition),
                persuasionOptionDelegate: null
            );
            starter.AddPlayerLine(
                id: "durability_blacksmith_player_ask_to_repair_weapons_75",
                inputToken: "durability_blacksmith_hero_repair_options",
                outputToken: "durability_blacksmith_get_paid",
                text: "{=VjJQ9YgcMFDM}Yes, but only those with 75% durability or more. {IRED75_RPCOST} {GOLD_ICON}",
                conditionDelegate: null,
                consequenceDelegate: () => _behavior.ApplyRepairWithWarehouse(MCM.DurabilityOverhaulSettingsAccess.RepairCostMultiplierPayBlacksmith, payToNotable: false, minDurabilityThreshold: 75f),
                priority: 100,
                clickableConditionDelegate: new OnClickableConditionDelegate(_behavior.Repair75OnClickableCondition),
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
                consequenceDelegate: new OnConsequenceDelegate(() => _behavior.OnRepairDialogOpened(MCM.DurabilityOverhaulSettingsAccess.RepairCostMultiplierOwnWorkshop, Helpers.GetTotalRTInWarehouse(Settlement.CurrentSettlement))),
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
                consequenceDelegate: () => _behavior.ApplyRepairWithWarehouse(MCM.DurabilityOverhaulSettingsAccess.RepairCostMultiplierOwnWorkshop, payToNotable: false, minDurabilityThreshold: null),
                priority: 100,
                clickableConditionDelegate: new OnClickableConditionDelegate(_behavior.Repair0OnClickableCondition),
                persuasionOptionDelegate: null
            );
            starter.AddPlayerLine(
                id: "durability_player_owner_repair_weapons_50",
                inputToken: "durability_owner_repair_options",
                outputToken: "durability_shopworker_repair_paid",
                text: "{=3YMVoaXjPU4q}Yes, but only those with 50% durability or more. {IRED50_RPCOST} {GOLD_ICON}",
                conditionDelegate: null,
                consequenceDelegate: () => _behavior.ApplyRepairWithWarehouse(MCM.DurabilityOverhaulSettingsAccess.RepairCostMultiplierOwnWorkshop, payToNotable: false, minDurabilityThreshold: 50f),
                priority: 100,
                clickableConditionDelegate: new OnClickableConditionDelegate(_behavior.Repair50OnClickableCondition),
                persuasionOptionDelegate: null
            );
            starter.AddPlayerLine(
                id: "durability_player_owner_repair_weapons_75",
                inputToken: "durability_owner_repair_options",
                outputToken: "durability_shopworker_repair_paid",
                text: "{=VjJQ9YgcMFDM}Yes, but only those with 75% durability or more. {IRED75_RPCOST} {GOLD_ICON}",
                conditionDelegate: null,
                consequenceDelegate: () => _behavior.ApplyRepairWithWarehouse(MCM.DurabilityOverhaulSettingsAccess.RepairCostMultiplierOwnWorkshop, payToNotable: false, minDurabilityThreshold: 75f),
                priority: 100,
                clickableConditionDelegate: new OnClickableConditionDelegate(_behavior.Repair75OnClickableCondition),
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
                clickableConditionDelegate: new OnClickableConditionDelegate(_behavior.PlayerWarStatusClickableCondition),
                persuasionOptionDelegate: null
            );
            starter.AddDialogLine(
                id: "durability_notable_examine_weapons",
                inputToken: "durability_notable_repair_weapons_a",
                outputToken: "durability_notable_repair_weapons_b",
                text: "{=zW9Iw6deFZpP}Yes of course! Come into my humble smithy and let me have a look at your weapons...",
                conditionDelegate: null,
                consequenceDelegate: () => _behavior.OnRepairDialogOpened(MCM.DurabilityOverhaulSettingsAccess.RepairCostMultiplierPayNotable, Helpers.GetTotalRTInWarehouse(Settlement.CurrentSettlement)),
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
                consequenceDelegate: () => _behavior.ApplyRepairWithWarehouse(MCM.DurabilityOverhaulSettingsAccess.RepairCostMultiplierPayNotable, payToNotable: true, minDurabilityThreshold: null),
                priority: 100,
                clickableConditionDelegate: new OnClickableConditionDelegate(_behavior.Repair0OnClickableCondition),
                persuasionOptionDelegate: null
            );
            starter.AddPlayerLine(
                id: "durability_player_ask_to_repair_weapons_50",
                inputToken: "durability_hero_repair_options",
                outputToken: "durability_notable_get_paid",
                text: "{=3YMVoaXjPU4q}Yes, but only those with 50% durability or more. {IRED50_RPCOST} {GOLD_ICON}",
                conditionDelegate: null,
                consequenceDelegate: () => _behavior.ApplyRepairWithWarehouse(MCM.DurabilityOverhaulSettingsAccess.RepairCostMultiplierPayNotable, payToNotable: true, minDurabilityThreshold: 50f),
                priority: 100,
                clickableConditionDelegate: new OnClickableConditionDelegate(_behavior.Repair50OnClickableCondition),
                persuasionOptionDelegate: null
            );
            starter.AddPlayerLine(
                id: "durability_player_ask_to_repair_weapons_75",
                inputToken: "durability_hero_repair_options",
                outputToken: "durability_notable_get_paid",
                text: "{=VjJQ9YgcMFDM}Yes, but only those with 75% durability or more. {IRED75_RPCOST} {GOLD_ICON}",
                conditionDelegate: null,
                consequenceDelegate: () => _behavior.ApplyRepairWithWarehouse(MCM.DurabilityOverhaulSettingsAccess.RepairCostMultiplierPayNotable, payToNotable: true, minDurabilityThreshold: 75f),
                priority: 100,
                clickableConditionDelegate: new OnClickableConditionDelegate(_behavior.Repair75OnClickableCondition),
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
    }
}
