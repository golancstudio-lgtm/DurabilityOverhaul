using System;
using System.Collections.Generic;
using System.Linq;
using DurabilityOverhaul.MCM;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.CampaignSystem.Settlements.Workshops;
using TaleWorlds.CampaignSystem.ViewModelCollection.Inventory;
using TaleWorlds.Core;
using TaleWorlds.Core.ViewModelCollection;
using TaleWorlds.Library;
using TaleWorlds.Localization;
using TaleWorlds.MountAndBlade;
using TaleWorlds.ObjectSystem;
using TaleWorlds.SaveSystem;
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
            float value = DurabilityOverhaulSettingsAccess.NewWeaponsStartAtFullDurability ? 100f : MBRandom.RandomFloatRanged(0, 100);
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

        /// <summary>In battle: prefer a key with fromBattle==false (campaign); if none, use/register fromBattle==true so campaign can remove battle-only keys later.</summary>
        public DurabilityKey GetOrCreateBattleDurabilityKey(ItemRosterElement ire)
        {
            var dkFalse = new DurabilityKey(ire, false);
            if (HasDurability(dkFalse)) return dkFalse;
            var dkTrue = new DurabilityKey(ire, true);
            if (!HasDurability(dkTrue)) RegisterDurability(dkTrue);
            return dkTrue;
        }

        /// <summary>True if the item is a weapon (including shield) or armor and should have durability.</summary>
        public bool IsDurable(object obj, bool comparedItem = false)
        {
            if (obj is ItemMenuVM imvm)
            {
                var x = (Traverse.Create(obj).Field(comparedItem ? "_comparedItem" : "_targetItem").GetValue() as ItemVM)?.ItemRosterElement;
                if (!x.HasValue) return false;
                return IsItemDurable(x.Value.EquipmentElement.Item);
            }
            if (obj is ItemRosterElement ire)
                return IsItemDurable(ire.EquipmentElement.Item);
            return false;
        }

        private static bool IsItemDurable(ItemObject item)
        {
            if (item == null) return false;
            if (item.HasWeaponComponent) return true; // weapons and shields
            if (item.HasArmorComponent) return true;
            return false;
        }

        /// <summary>Copy battle durability into campaign keys (so armor/shield damage persists), then remove all fromBattle keys.</summary>
        public void RemoveAllBattleElements()
        {
            var battleEntries = _itemRosterElementDurabilityValues.Where(kvp => kvp.Key.fromBattle).ToList();
            foreach (var kvp in battleEntries)
            {
                var dkCampaign = new DurabilityKey(kvp.Key.ire, false);
                SetDurability(dkCampaign, kvp.Value);
            }
            _itemRosterElementDurabilityValues = _itemRosterElementDurabilityValues.Where(kvp => !kvp.Key.fromBattle).ToDictionary(kvp => kvp.Key, kvp => kvp.Value);
        }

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
                            float durability = DurabilityOverhaulSettingsAccess.NewWeaponsStartAtFullDurability ? 100f : MBRandom.RandomFloatRanged(0, 100);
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
            new RepairDialogBuilder(this).AddDialogs(starter);
        }

        /// <summary>Called when a repair dialog is opened: ensure all weapons have durability, validate, then update text variables.</summary>
        internal void OnRepairDialogOpened(float costModifier, int totalRTInWarehouse)
        {
            EnsureAllPlayerWeaponsHaveDurability();
            var ees = _itemRosterElementDurabilityValues.Keys.Select(ire => ire.ire.EquipmentElement).Distinct().ToArray();
            foreach (var ee in ees)
                ValidateDurabilityInPlayerInventory(ee);
            ValidateDurabilityOnlyInInventory();
            UpdateRepairTextVariables(costModifier, totalRTInWarehouse);
        }

        internal void ApplyRepairWithWarehouse(float costModifier, bool payToNotable, float? minDurabilityThreshold)
        {
            int include75 = 1, include50 = minDurabilityThreshold.HasValue && minDurabilityThreshold.Value <= 50f ? 1 : 0, include0 = minDurabilityThreshold == null ? 1 : 0;
            var (rtNeeded, originalCostGold) = GetRtNeededAndOriginalCost(include75, include50, include0, costModifier);
            int rtConsumed = Helpers.ConsumeWarehouseMaterialsForRepair(Settlement.CurrentSettlement, rtNeeded, out _);
            float valuePerRT = GetValuePerRT(rtNeeded, originalCostGold);
            int finalCost = MathF.Max(0, (int)MathF.Round(originalCostGold - rtConsumed * valuePerRT));
            if (payToNotable)
                GiveGoldAction.ApplyBetweenCharacters(Hero.MainHero, Hero.OneToOneConversationHero, finalCost);
            else
                GiveGoldAction.ApplyForCharacterToSettlement(Hero.MainHero, Settlement.CurrentSettlement, finalCost);
            if (!minDurabilityThreshold.HasValue)
                ApplyRepairAll();
            else
                ApplyRepairThreshold(minDurabilityThreshold.Value);
        }

        internal bool Repair75OnClickableCondition(out TextObject? explanation) => RepairOnClickableCondition(out explanation, Helpers.GetVariableValue<int>("IRED75_RPCOST"), GetRtNeededForOption(true, false, false));
        internal bool Repair50OnClickableCondition(out TextObject? explanation) => RepairOnClickableCondition(out explanation, Helpers.GetVariableValue<int>("IRED50_RPCOST"), GetRtNeededForOption(true, true, false));
        internal bool Repair0OnClickableCondition(out TextObject? explanation) => RepairOnClickableCondition(out explanation, Helpers.GetVariableValue<int>("IRED0_RPCOST"), GetRtNeededForOption(true, true, true));
        internal bool PlayerWarStatusClickableCondition(out TextObject? explanation)
        {
            if (Hero.MainHero.MapFaction.IsAtWarWith(Settlement.CurrentSettlement.MapFaction))
            {
                explanation = new TextObject("{=jRmIeYRpLR3g}You cannot repair your weapons in an enemy town.");
                return false;
            }
            explanation = null;
            return true;
        }

        /// <summary>
        /// Registers durability for every durable item (weapons, shields, armor) in the player's inventory that does not yet have an entry.
        /// Call this when opening the repair dialog so newly added items are included in the count and repair options.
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

        /// <summary>Single pass over durability dictionary: (count100, count75, count50, count0).</summary>
        private (int count100, int count75, int count50, int count0) GetDurabilityBucketCounts()
        {
            int c100 = 0, c75 = 0, c50 = 0, c0 = 0;
            foreach (var kvp in _itemRosterElementDurabilityValues)
            {
                float v = kvp.Value;
                if (v == 100) c100++;
                else if (v >= 75) c75++;
                else if (v >= 50) c50++;
                else c0++;
            }
            return (c100, c75, c50, c0);
        }

        private int GetRtNeededForOption(bool include75, bool include50, bool include0)
        {
            var (_, count75, count50, count0) = GetDurabilityBucketCounts();
            return (include75 ? count75 * IronUnitsPerWeapon75To100 : 0)
                + (include50 ? count50 * IronUnitsPerWeapon50To75 : 0)
                + (include0 ? count0 * IronUnitsPerWeapon0To50 : 0);
        }

        private bool RepairOnClickableCondition(out TextObject? explanation, int cost, int rtNeeded)
        {
            if (rtNeeded <= 0)
            {
                explanation = new TextObject("{=ANXbS3GxkPxn}There is nothing to repair in this option.");
                return false;
            }
            int relThreshold = DurabilityOverhaulSettingsAccess.RelationThresholdForRepair;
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

        // Repair cost model: 1 iron unit = 1 RT. cost = (RT_needed - RT_in_warehouse) * iron_price * costModifier / RepairCostDivisor
        private int IronUnitsPerWeapon75To100 => DurabilityOverhaulSettingsAccess.RtPerWeapon75To100;
        private int IronUnitsPerWeapon50To75 => DurabilityOverhaulSettingsAccess.RtPerWeapon50To75;
        private int IronUnitsPerWeapon0To50 => DurabilityOverhaulSettingsAccess.RtPerWeapon0To50;
        private int RepairCostDivisor => DurabilityOverhaulSettingsAccess.RepairCostDivisor;

        private void UpdateRepairTextVariables(float costModifier = 1.0f, int totalRTInWarehouse = 0)
        {
            var (count100, count75, count50, count0) = GetDurabilityBucketCounts();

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
            var (_, count75, count50, count0) = GetDurabilityBucketCounts();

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

        private void ReduceDurability(float dt)
        {
            if (!DurabilityOverhaulSettingsAccess.EnableDurabilityDecay) return;

            float cooldown = DurabilityOverhaulSettingsAccess.DecayCooldownHours;
            float maxDecay = DurabilityOverhaulSettingsAccess.DecayAmountPerTickMax;
            timeFromLastDecay += dt;
            if (timeFromLastDecay >= cooldown)
            {
                EnsureAllPlayerWeaponsHaveDurability();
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
                if (temp.Length < 3) continue;
                var ito = MBObjectManager.Instance.GetObject<ItemObject>(temp[0]);
                if (ito == null) throw new MBNullParameterException(nameof(ito));
                if (!int.TryParse(temp[1], out int amount)) throw new MBInvalidParameterException("amount");
                bool fromBattle = false;
                float durabilityValue;
                if (temp.Length >= 4)
                {
                    if (!bool.TryParse(temp[2], out fromBattle)) fromBattle = false;
                    if (!float.TryParse(temp[3], out durabilityValue)) throw new MBInvalidParameterException("durabilityValue");
                }
                else
                {
                    if (!float.TryParse(temp[2], out durabilityValue)) throw new MBInvalidParameterException("durabilityValue");
                }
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
}
