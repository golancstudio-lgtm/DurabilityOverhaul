using DurabilityOverhaul.Behavior;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Core;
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
