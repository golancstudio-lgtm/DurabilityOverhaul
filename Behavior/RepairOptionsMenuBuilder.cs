using System;
using System.Linq;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CampaignBehaviors;
using TaleWorlds.CampaignSystem.Conversation;
using TaleWorlds.CampaignSystem.GameMenus;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.CampaignSystem.Settlements.Workshops;
using TaleWorlds.Core;
using TaleWorlds.Localization;

namespace DurabilityOverhaul.Behavior
{
    /// <summary>Adds "Repair options" to the town menu and a submenu with Visit blacksmith / Visit smithy owner / Visit your smithy. Uses Traverse to set workshop context for "Visit your smithy" map conversation.</summary>
    internal static class RepairOptionsMenuBuilder
    {
        private const string MenuIdRepairOptions = "durability_repair_options";
        private const string MenuIdTown = "town";

        private const string LocoRepairOptionsTitle = "{=9kLmN2pQrS4T}Repair options";
        private const string LocoRepairOptionsEntry = "{=5xYzA7bCdE0F}Repair options";
        private const string LocoVisitBlacksmith = "{=3gHiJ8kLmN1O}Visit blacksmith";
        private const string LocoVisitSmithyOwner = "{=6pQrS2tUvW5X}Visit smithy owner";
        private const string LocoVisitYourSmithy = "{=2yZaB9cDeF4G}Visit your smithy";
        private const string LocoBack = "{=E1OwmQFb}Back";

        public static void AddRepairOptionsMenu(CampaignGameStarter starter)
        {
            starter.AddGameMenu(
                MenuIdRepairOptions,
                LocoRepairOptionsTitle,
                OnInitRepairOptions,
                GameMenu.MenuOverlayType.SettlementWithCharacters,
                GameMenu.MenuFlags.None,
                null);

            starter.AddGameMenuOption(MenuIdRepairOptions, "visit_blacksmith", LocoVisitBlacksmith, ConditionVisitBlacksmith, ConsequenceVisitBlacksmith, false, -1, false, null);
            starter.AddGameMenuOption(MenuIdRepairOptions, "visit_smithy_owner", LocoVisitSmithyOwner, ConditionVisitSmithyOwner, ConsequenceVisitSmithyOwner, false, -1, false, null);
            starter.AddGameMenuOption(MenuIdRepairOptions, "visit_your_smithy", LocoVisitYourSmithy, ConditionVisitYourSmithy, ConsequenceVisitYourSmithy, false, -1, false, null);
            starter.AddGameMenuOption(MenuIdRepairOptions, "back_to_town", LocoBack, ConditionBack, _ => GameMenu.SwitchToMenu(MenuIdTown), false, -1, false, null);

            // Insert directly after the vanilla "Enter smithy" (town_smithy) option if it already exists on the town menu.
            int insertIndex = Helpers.GetMenuOptionIndex(starter, MenuIdTown, "town_smithy", 10) + 1; // 11 = tested fallback placing us after "Enter smithy"

            starter.AddGameMenuOption(MenuIdTown, "durability_repair_options_entry", LocoRepairOptionsEntry, ConditionInTown, _ => GameMenu.SwitchToMenu(MenuIdRepairOptions), false, insertIndex, false, null);
        }

        private static void OnInitRepairOptions(MenuCallbackArgs args)
        {
            args.MenuTitle = new TextObject(LocoRepairOptionsTitle);
        }

        private static bool ConditionInTown(MenuCallbackArgs args)
        {
            args.optionLeaveType = GameMenuOption.LeaveType.Submenu;
            return Settlement.CurrentSettlement?.Town != null;
        }

        private static bool ConditionBack(MenuCallbackArgs args)
        {
            args.optionLeaveType = GameMenuOption.LeaveType.Leave;
            return true;
        }

        private static bool ConditionVisitBlacksmith(MenuCallbackArgs args)
        {
            args.optionLeaveType = GameMenuOption.LeaveType.Conversation;
            Settlement s = Settlement.CurrentSettlement;
            return s?.Town != null && s.Culture?.Blacksmith != null;
        }

        private static bool ConditionVisitSmithyOwner(MenuCallbackArgs args)
        {
            args.optionLeaveType = GameMenuOption.LeaveType.Conversation;
            Settlement s = Settlement.CurrentSettlement;
            return s?.Town?.Workshops != null && s.Town.Workshops.Any(w => w.WorkshopType != null && w.WorkshopType.StringId == "smithy" && w.Owner != Hero.MainHero);
        }

        private static bool ConditionVisitYourSmithy(MenuCallbackArgs args)
        {
            args.optionLeaveType = GameMenuOption.LeaveType.Conversation;
            Settlement s = Settlement.CurrentSettlement;
            return s?.Town?.Workshops != null && s.Town.Workshops.Any(w => w.Owner == Hero.MainHero && w.WorkshopType?.StringId == "smithy");
        }

        private static void ConsequenceVisitBlacksmith(MenuCallbackArgs args)
        {
            Settlement settlement = Settlement.CurrentSettlement;
            if (settlement?.Culture?.Blacksmith == null)
                return;
            var playerData = new ConversationCharacterData(CharacterObject.PlayerCharacter, MobileParty.MainParty?.Party);
            var partnerData = new ConversationCharacterData(settlement.Culture.Blacksmith, settlement.Party);
            Campaign.Current.ConversationManager.OpenMapConversation(playerData, partnerData);
        }

        private static void ConsequenceVisitSmithyOwner(MenuCallbackArgs args)
        {
            Settlement settlement = Settlement.CurrentSettlement;
            if (settlement?.Town?.Workshops == null)
                return;
            Workshop? smithy = settlement.Town.Workshops.FirstOrDefault(w => w.WorkshopType?.StringId == "smithy" && w.Owner != Hero.MainHero);
            Hero? owner = smithy?.Owner;
            if (owner == null)
                return;
            var playerData = new ConversationCharacterData(CharacterObject.PlayerCharacter, MobileParty.MainParty?.Party);
            var partnerData = new ConversationCharacterData(owner.CharacterObject, settlement.Party);
            Campaign.Current.ConversationManager.OpenMapConversation(playerData, partnerData);
        }

        private static void ConsequenceVisitYourSmithy(MenuCallbackArgs args)
        {
            Settlement settlement = Settlement.CurrentSettlement;
            if (settlement?.Town?.Workshops == null)
                return;
            Workshop? mySmithy = settlement.Town.Workshops.FirstOrDefault(w => w.Owner == Hero.MainHero && w.WorkshopType?.StringId == "smithy");
            if (mySmithy == null)
                return;

            CharacterObject? shopworkerCharacter = settlement.Culture?.ShopWorker;
            if (shopworkerCharacter == null)
                return;

            // Set workshop context so FindCurrentWorkshop() returns mySmithy during the map conversation (cleared in OnConversationEnd).
            var wccb = Campaign.Current.GetCampaignBehavior<WorkshopsCharactersCampaignBehavior>();
            if (wccb != null)
                Traverse.Create(wccb).Field("_currentWorkshop").SetValue(mySmithy);

            var playerData = new ConversationCharacterData(CharacterObject.PlayerCharacter, MobileParty.MainParty?.Party);
            var partnerData = new ConversationCharacterData(shopworkerCharacter, settlement.Party);
            Campaign.Current.ConversationManager.OpenMapConversation(playerData, partnerData);
        }
    }
}
