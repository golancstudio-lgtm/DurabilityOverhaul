using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.Core;

namespace DurabilityOverhaul.Behavior
{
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

    public static class ItemRosterElementDurabilityExtensions
    {
        public static ItemRosterElementDurabilityCampaignBehavior Behavior =>
            Campaign.Current.GetCampaignBehavior<ItemRosterElementDurabilityCampaignBehavior>();

        public static float GetDurability(this DurabilityKey item) => Behavior.GetDurability(item);
        public static void SetDurability(this DurabilityKey item, float newValue) => Behavior.SetDurability(item, newValue);
        public static void RegisterDurability(this DurabilityKey item) => Behavior.RegisterDurability(item);
        public static void RegisterDurability(this DurabilityKey item, float value) => Behavior.RegisterDurability(item, value);
        public static bool UnregisterDurability(this DurabilityKey item) => Behavior.UnregisterDurability(item);
        public static bool HasDurability(this DurabilityKey item) => Behavior.HasDurability(item);
        public static bool IsDurable(this object obj, bool comparedItem = false) => Behavior.IsDurable(obj, comparedItem);
        /// <summary>In battle: get the key to use for get/set (prefer fromBattle=false; else use/register fromBattle=true).</summary>
        public static DurabilityKey GetOrCreateBattleDurabilityKey(ItemRosterElement ire) => Behavior.GetOrCreateBattleDurabilityKey(ire);
    }
}
