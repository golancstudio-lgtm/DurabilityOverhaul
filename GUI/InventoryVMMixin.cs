using Bannerlord.UIExtenderEx.Attributes;
using Bannerlord.UIExtenderEx.ViewModels;
using DurabilityOverhaul;
using DurabilityOverhaul.Behavior;
using HarmonyLib;
using System;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Inventory;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.CampaignSystem.ViewModelCollection.Inventory;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.Localization;
using static TaleWorlds.CampaignSystem.Inventory.InventoryLogic;

namespace DurabilityOverhaul.GUI
{
    /// <summary>
    /// ViewModel mixin for the Inventory screen. Shows repair tokens (RT) in warehouse when in smithy workshop warehouse,
    /// and durability percent for each equipped slot (weapons, shield, armor, mount, harness).
    /// </summary>
    [ViewModelMixin("RefreshValues")]
    internal class InventoryVMMixin : BaseViewModelMixin<SPInventoryVM>
    {
        private bool _isWarehouseRepairMaterialsVisible;
        private int _warehouseRepairTokensValue;
        private string _headSlotDurability = "";
        private string _cloakSlotDurability = "";
        private string _torsoSlotDurability = "";
        private string _gloveSlotDurability = "";
        private string _bootSlotDurability = "";
        private string _mountSlotDurability = "";
        private string _harnessSlotDurability = "";
        private string _weapon1SlotDurability = "";
        private string _weapon2SlotDurability = "";
        private string _weapon3SlotDurability = "";
        private string _weapon4SlotDurability = "";
        private string _bannerSlotDurability = "";

        public InventoryVMMixin(SPInventoryVM vm)
            : base(vm)
        {
            IsWarehouseRepairMaterialsVisible = false;
            WarehouseRepairTokensValue = 0;
            if (Traverse.Create(ViewModel as SPInventoryVM).Field("_inventoryLogic").GetValue() is InventoryLogic inventoryLogic)
                inventoryLogic.AfterTransfer += (il, x) => OnRefresh();
        }

        public override void OnRefresh()
        {
            Settlement? settlement = Settlement.CurrentSettlement;
            string? leftName = (ViewModel as SPInventoryVM)?.LeftInventoryOwnerName;

            if (settlement is null || !Helpers.IsInSmithyWarehouseInventory(leftName))
            {
                IsWarehouseRepairMaterialsVisible = false;
                WarehouseRepairTokensValue = 0;
            }
            else
            {
                int rt = Helpers.GetTotalRTInWarehouse(settlement);
                IsWarehouseRepairMaterialsVisible = true;
                WarehouseRepairTokensValue = rt;
            }

            RefreshEquippedSlotDurabilities();
        }

        private void RefreshEquippedSlotDurabilities()
        {
            var hero = Hero.MainHero;
            if (hero == null) return;
            var eq = hero.BattleEquipment;

            string GetDurabilityText(EquipmentIndex index)
            {
                var ee = eq[index];
                if (ee.Item == null) return "";
                var ire = new ItemRosterElement(ee, 1);
                if (!ire.IsDurable()) return "";
                var dk = new DurabilityKey(ire, false);
                if (!dk.HasDurability()) dk.RegisterDurability();
                float d = dk.GetDurability();
                return d >= 0 ? $"{(int)d}%" : "";
            }

            HeadSlotDurability = GetDurabilityText(EquipmentIndex.Head);
            CloakSlotDurability = GetDurabilityText(EquipmentIndex.Cape);
            TorsoSlotDurability = GetDurabilityText(EquipmentIndex.Body);
            GloveSlotDurability = GetDurabilityText(EquipmentIndex.Gloves);
            BootSlotDurability = GetDurabilityText(EquipmentIndex.Leg);
            MountSlotDurability = GetDurabilityText(EquipmentIndex.Horse);
            HarnessSlotDurability = GetDurabilityText(EquipmentIndex.HorseHarness);
            Weapon1SlotDurability = GetDurabilityText(EquipmentIndex.WeaponItemBeginSlot);
            Weapon2SlotDurability = GetDurabilityText(EquipmentIndex.WeaponItemBeginSlot + 1);
            Weapon3SlotDurability = GetDurabilityText(EquipmentIndex.WeaponItemBeginSlot + 2);
            Weapon4SlotDurability = GetDurabilityText(EquipmentIndex.WeaponItemBeginSlot + 3);
            BannerSlotDurability = GetDurabilityText(EquipmentIndex.ExtraWeaponSlot);
        }

        private void SetSlotDurability(ref string field, string value, string name)
        {
            if (field == value) return;
            field = value;
            ViewModel?.OnPropertyChangedWithValue(value, name);
        }

        [DataSourceProperty] public bool IsWarehouseRepairMaterialsVisible { get => _isWarehouseRepairMaterialsVisible; set { if (value != _isWarehouseRepairMaterialsVisible) { _isWarehouseRepairMaterialsVisible = value; ViewModel?.OnPropertyChangedWithValue(value); } } }
        [DataSourceProperty] public int WarehouseRepairTokensValue { get => _warehouseRepairTokensValue; set { if (value != _warehouseRepairTokensValue) { _warehouseRepairTokensValue = value; ViewModel?.OnPropertyChangedWithValue(value); } } }

        [DataSourceProperty] public string HeadSlotDurability { get => _headSlotDurability; set => SetSlotDurability(ref _headSlotDurability, value, "HeadSlotDurability"); }
        [DataSourceProperty] public string CloakSlotDurability { get => _cloakSlotDurability; set => SetSlotDurability(ref _cloakSlotDurability, value, "CloakSlotDurability"); }
        [DataSourceProperty] public string TorsoSlotDurability { get => _torsoSlotDurability; set => SetSlotDurability(ref _torsoSlotDurability, value, "TorsoSlotDurability"); }
        [DataSourceProperty] public string GloveSlotDurability { get => _gloveSlotDurability; set => SetSlotDurability(ref _gloveSlotDurability, value, "GloveSlotDurability"); }
        [DataSourceProperty] public string BootSlotDurability { get => _bootSlotDurability; set => SetSlotDurability(ref _bootSlotDurability, value, "BootSlotDurability"); }
        [DataSourceProperty] public string MountSlotDurability { get => _mountSlotDurability; set => SetSlotDurability(ref _mountSlotDurability, value, "MountSlotDurability"); }
        [DataSourceProperty] public string HarnessSlotDurability { get => _harnessSlotDurability; set => SetSlotDurability(ref _harnessSlotDurability, value, "HarnessSlotDurability"); }
        [DataSourceProperty] public string Weapon1SlotDurability { get => _weapon1SlotDurability; set => SetSlotDurability(ref _weapon1SlotDurability, value, "Weapon1SlotDurability"); }
        [DataSourceProperty] public string Weapon2SlotDurability { get => _weapon2SlotDurability; set => SetSlotDurability(ref _weapon2SlotDurability, value, "Weapon2SlotDurability"); }
        [DataSourceProperty] public string Weapon3SlotDurability { get => _weapon3SlotDurability; set => SetSlotDurability(ref _weapon3SlotDurability, value, "Weapon3SlotDurability"); }
        [DataSourceProperty] public string Weapon4SlotDurability { get => _weapon4SlotDurability; set => SetSlotDurability(ref _weapon4SlotDurability, value, "Weapon4SlotDurability"); }
        [DataSourceProperty] public string BannerSlotDurability { get => _bannerSlotDurability; set => SetSlotDurability(ref _bannerSlotDurability, value, "BannerSlotDurability"); }
    }
}
