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
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.CampaignSystem.Settlements.Locations;
using TaleWorlds.CampaignSystem.Settlements.Workshops;
using TaleWorlds.Core;
using TaleWorlds.Localization;
using TaleWorlds.MountAndBlade;

namespace DurabilityOverhaul
{
    internal static class Helpers
    {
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
            LocationCharacter locationCharacter = Settlement.CurrentSettlement.LocationComplex.FindCharacter(oneToOneConversationAgent);
            string? specialTag = locationCharacter?.SpecialTargetTag;
            if (!string.IsNullOrEmpty(specialTag))
            {
                var workshop = Settlement.CurrentSettlement.Town.Workshops.FirstOrDefault(x => x.Tag == specialTag);
                if (setOwnerCharacterProperties) StringHelpers.SetCharacterProperties("OWNER", workshop?.Owner.CharacterObject, null, false);
                return workshop;
            }
            else return null;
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
