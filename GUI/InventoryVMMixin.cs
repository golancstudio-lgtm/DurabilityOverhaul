using Bannerlord.UIExtenderEx.Attributes;
using Bannerlord.UIExtenderEx.ViewModels;
using DurabilityOverhaul;
using HarmonyLib;
using System;
using TaleWorlds.CampaignSystem.Inventory;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.CampaignSystem.ViewModelCollection.Inventory;
using TaleWorlds.Library;
using TaleWorlds.Localization;
using static TaleWorlds.CampaignSystem.Inventory.InventoryLogic;

namespace DurabilityOverhaul.GUI
{
    /// <summary>
    /// ViewModel mixin for the Inventory screen. Shows repair tokens (RT) in warehouse when in smithy workshop warehouse.
    /// </summary>
    [ViewModelMixin("RefreshValues")]
    internal class InventoryVMMixin : BaseViewModelMixin<SPInventoryVM>
    {
        private bool _isWarehouseRepairMaterialsVisible;
        private int _warehouseRepairTokensValue;

        public InventoryVMMixin(SPInventoryVM vm)
            : base(vm)
        {
            IsWarehouseRepairMaterialsVisible = false;
            WarehouseRepairTokensValue = 0;
            if (Traverse.Create(ViewModel as SPInventoryVM).Field("_inventoryLogic").GetValue() is InventoryLogic inventoryLogic) inventoryLogic.AfterTransfer += (il, x) => OnRefresh();
        }

        public override void OnRefresh()
        {
            Settlement? settlement = Settlement.CurrentSettlement;
            
            string? leftName = (ViewModel as SPInventoryVM)?.LeftInventoryOwnerName;

            if (settlement is null || !Helpers.IsInSmithyWarehouseInventory(leftName))
            {
                IsWarehouseRepairMaterialsVisible = false;
                WarehouseRepairTokensValue = 0;
                return;
            }

            int rt = Helpers.GetTotalRTInWarehouse(settlement);
            IsWarehouseRepairMaterialsVisible = true;
            WarehouseRepairTokensValue = rt;
        }

        [DataSourceProperty]
        public bool IsWarehouseRepairMaterialsVisible
        {
            get => _isWarehouseRepairMaterialsVisible;
            set
            {
                if (value != _isWarehouseRepairMaterialsVisible)
                {
                    _isWarehouseRepairMaterialsVisible = value;
                    ViewModel?.OnPropertyChangedWithValue(value);
                }
            }
        }

        [DataSourceProperty]
        public int WarehouseRepairTokensValue
        {
            get => _warehouseRepairTokensValue;
            set
            {
                if (value != _warehouseRepairTokensValue)
                {
                    _warehouseRepairTokensValue = value;
                    ViewModel?.OnPropertyChangedWithValue(value);
                }
            }
        }
    }
}
