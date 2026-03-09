using TaleWorlds.Core;
using TaleWorlds.MountAndBlade;

namespace DurabilityOverhaul.Patches
{
    /// <summary>Maps hit body part to armor equipment slot for durability.</summary>
    internal static class CombatDurabilityHelpers
    {
        /// <summary>Returns EquipmentIndex.None if no armor slot (e.g. None).</summary>
        public static EquipmentIndex BodyPartToArmorSlot(BoneBodyPartType bodyPart)
        {
            switch (bodyPart)
            {
                case BoneBodyPartType.Head:
                case BoneBodyPartType.Neck:
                    return EquipmentIndex.Head;
                case BoneBodyPartType.Chest:
                case BoneBodyPartType.Abdomen:
                case BoneBodyPartType.ShoulderLeft:
                case BoneBodyPartType.ShoulderRight:
                    return EquipmentIndex.Body;
                case BoneBodyPartType.ArmLeft:
                case BoneBodyPartType.ArmRight:
                    return EquipmentIndex.Gloves;
                case BoneBodyPartType.Legs:
                    return EquipmentIndex.Leg;
                default:
                    return EquipmentIndex.None;
            }
        }

        /// <summary>Finds the first weapon slot that is a shield, or -1. MissionEquipment has slots 0-4.</summary>
        public static int GetShieldSlotIndex(Agent agent)
        {
            if (agent?.Equipment == null) return -1;
            for (int i = 0; i < 5; i++)
            {
                var slot = (EquipmentIndex)i;
                var mw = agent.Equipment[slot];
                if (!mw.IsEmpty && mw.CurrentUsageItem?.IsShield == true)
                    return i;
            }
            return -1;
        }
    }
}
