using System.Collections.Generic;
using DurabilityOverhaul.Behavior;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.Engine;
using TaleWorlds.Engine.GauntletUI;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;
using TaleWorlds.MountAndBlade.View.MissionViews;
using TaleWorlds.ScreenSystem;

namespace DurabilityOverhaul.Missions
{
    /// <summary>Adds a small HUD layer showing equipped item durability (weapon, shield, armor) in battle. Refreshes only on blows (deliver/receive) and weapon switch.</summary>
    public class MissionDurabilityHUDLogic : MissionView
    {
        private const string MovieName = "DurabilityHUD";
        private MissionDurabilityHUDVM? _viewModel;
        private GauntletLayer? _layer;
        private bool _refreshDurabilityNextTick;
        private Agent? _mainAgentSubscribed;

        /// <summary>Raised when main agent changes wielded weapon/shield (used by patches if any).</summary>
        internal static event System.Action? MainAgentWeaponSwitch;

        public static void NotifyMainAgentWeaponSwitch() => MainAgentWeaponSwitch?.Invoke();


        public override void OnMissionScreenInitialize()
        {
            base.OnMissionScreenInitialize();
            if (!Helpers.InBattle)
                return;
            _viewModel = new MissionDurabilityHUDVM();
            _layer = new GauntletLayer("DurabilityOverhaulHUD", 200);
            _layer.LoadMovie(MovieName, _viewModel);
            _layer.IsFocusLayer = false;
            var screen = ScreenManager.TopScreen;
            screen?.AddLayer(_layer);
        }

        public override void OnMissionTick(float dt)
        {
            base.OnMissionTick(dt);
            if (_refreshDurabilityNextTick)
            {
                _refreshDurabilityNextTick = false;
                RefreshDurabilityText();
            }
            if (Mission?.MainAgent != null && _mainAgentSubscribed != Mission.MainAgent)
            {
                SubscribeToMainAgentWieldedItemChange();
                _refreshDurabilityNextTick = true;
            }
        }

        public override void OnRegisterBlow(Agent attacker, Agent victim, WeakGameEntity realHitEntity, Blow b, ref AttackCollisionData collisionData, in MissionWeapon attackerWeapon)
        {
            if (attacker?.IsMainAgent == true || victim?.IsMainAgent == true)
            {
                RefreshDurabilityText();
            }
        }

        public override void OnRemoveBehavior()
        {
            UnsubscribeFromMainAgentWieldedItemChange();
            if (_layer != null)
            {
                var screen = ScreenManager.TopScreen;
                screen?.RemoveLayer(_layer);
                _layer = null;
            }
            _viewModel = null;
            base.OnRemoveBehavior();
        }

        /// <summary>Subscribe to the game's delegate so we get notified when main agent switches weapon—no Agent patch needed, avoids 3D model issues.</summary>
        private void SubscribeToMainAgentWieldedItemChange()
        {
            var mainAgent = Mission?.MainAgent;
            if (mainAgent == null || mainAgent == _mainAgentSubscribed)
                return;
            //UnsubscribeFromMainAgentWieldedItemChange();
            mainAgent.OnMainAgentWieldedItemChange += OnMainAgentWieldedItemChange;
            _mainAgentSubscribed = mainAgent;
        }

        private void UnsubscribeFromMainAgentWieldedItemChange()
        {
            if (_mainAgentSubscribed == null) return;
            _mainAgentSubscribed.OnMainAgentWieldedItemChange -= OnMainAgentWieldedItemChange;
            _mainAgentSubscribed = null;
        }

        /// <summary>Called by game when main agent's wielded item changes; defer refresh to next tick so indices are up to date.</summary>
        private void OnMainAgentWieldedItemChange() => _refreshDurabilityNextTick = true;

        private void RefreshDurabilityText()
        {
            if (_viewModel == null)
                return;
            if (Mission?.MainAgent == null || Campaign.Current == null)
            {
                _viewModel.IsVisible = false;
                return;
            }

            // Reset per-slot durability values before rebuilding them
            _viewModel.HelmetDurability = "";
            _viewModel.ShouldersDurability = "";
            _viewModel.TorsoDurability = "";
            _viewModel.ArmsDurability = "";
            _viewModel.LegsDurability = "";
            _viewModel.WeaponDurability = "";
            _viewModel.ShieldDurability = "";
            _viewModel.MountArmorDurability = "";
            _viewModel.WeaponSprite = "";
            _viewModel.ShieldSprite = "";
            _viewModel.HelmetSprite = "";
            _viewModel.ShouldersSprite = "";
            _viewModel.TorsoSprite = "";
            _viewModel.ArmsSprite = "";
            _viewModel.LegsSprite = "";
            _viewModel.MountArmorSprite = "";

            var agent = Mission.MainAgent;
            var parts = new List<string>();
            var behavior = ItemRosterElementDurabilityExtensions.Behavior;
            if (behavior == null)
            {
                _viewModel.IsVisible = false;
                return;
            }
            // Wielded weapon (or first weapon slot if nothing wielded)
            var wielded = agent.WieldedWeapon;
            if (!wielded.IsEmpty && wielded.Item != null)
            {
                bool ranged = IsRangedWeapon(wielded.Item);
                _viewModel.WeaponSprite = ranged ? "bow_icon" : "weapon_icon";
                if (TryGetDurability(new EquipmentElement(wielded.Item, wielded.ItemModifier), out float d))
                {
                    parts.Add($"{wielded.GetModifiedItemName()} : {MathF.Round(d)}%");
                    _viewModel.WeaponDurability = $"{MathF.Round(d)}%";
                }
            }
            // Shield
            int shieldSlot = Patches.CombatDurabilityHelpers.GetShieldSlotIndex(agent);
            if (shieldSlot >= 0)
            {
                _viewModel.ShieldSprite = "shield_icon";
                var mw = agent.Equipment[(EquipmentIndex)shieldSlot];
                if (!mw.IsEmpty && mw.Item != null &&
                    TryGetDurability(new EquipmentElement(mw.Item, mw.ItemModifier), out float sd))
                {
                    parts.Add($"{mw.GetModifiedItemName()} : {MathF.Round(sd)}%");
                    _viewModel.ShieldDurability = $"{MathF.Round(sd)}%";
                }
            }
            // Body armor (most relevant in combat)
            if (agent.SpawnEquipment != null)
            {
                var head = agent.SpawnEquipment[EquipmentIndex.Head];
                if (head.Item != null && TryGetDurability(head, out float hd))
                {
                    _viewModel.HelmetSprite = "helmet_icon";
                    parts.Add($"{head.GetModifiedItemName()} : {MathF.Round(hd)}%");
                    _viewModel.HelmetDurability = $"{MathF.Round(hd)}%";
                }

                var cape = agent.SpawnEquipment[EquipmentIndex.Cape];
                if (cape.Item != null && TryGetDurability(cape, out float cd))
                {
                    _viewModel.ShouldersSprite = "shoulders_icon";
                    parts.Add($"{cape.GetModifiedItemName()} : {MathF.Round(cd)}%");
                    _viewModel.ShouldersDurability = $"{MathF.Round(cd)}%";
                }

                var body = agent.SpawnEquipment[EquipmentIndex.Body];
                if (body.Item != null && TryGetDurability(body, out float bd))
                {
                    _viewModel.TorsoSprite = "torso_icon";
                    parts.Add($"{body.GetModifiedItemName()} : {MathF.Round(bd)}%");
                    _viewModel.TorsoDurability = $"{MathF.Round(bd)}%";
                }

                var gloves = agent.SpawnEquipment[EquipmentIndex.Gloves];
                if (gloves.Item != null && TryGetDurability(gloves, out float gd))
                {
                    _viewModel.ArmsSprite = "arms_icon";
                    parts.Add($"{gloves.GetModifiedItemName()} : {MathF.Round(gd)}%");
                    _viewModel.ArmsDurability = $"{MathF.Round(gd)}%";
                }

                var legs = agent.SpawnEquipment[EquipmentIndex.Leg];
                if (legs.Item != null && TryGetDurability(legs, out float ld))
                {
                    _viewModel.LegsSprite = "legs_icon";
                    parts.Add($"{legs.GetModifiedItemName()} : {MathF.Round(ld)}%");
                    _viewModel.LegsDurability = $"{MathF.Round(ld)}%";
                }

                var mountArmor = agent.SpawnEquipment[EquipmentIndex.HorseHarness];
                if (mountArmor.Item != null && TryGetDurability(mountArmor, out float had))
                {
                    _viewModel.MountArmorSprite = "harness_icon";
                    parts.Add($"{mountArmor.GetModifiedItemName()} : {MathF.Round(had)}%");
                    _viewModel.MountArmorDurability = $"{MathF.Round(had)}%";
                }
            }
            if (parts.Count == 0)
            {
                _viewModel.IsVisible = false;
                return;
            }
            _viewModel.DurabilityText = string.Join("\n", parts);
            _viewModel.IsVisible = true;
        }

        private static bool TryGetDurability(EquipmentElement ee, out float durability)
        {
            durability = -1f;
            if (ee.Item == null || !Helpers.InBattle) return false;
            var ire = new ItemRosterElement(ee, 1);
            if (!ire.IsDurable()) return false;
            var dk = ItemRosterElementDurabilityExtensions.GetOrCreateBattleDurabilityKey(ire);
            durability = dk.GetDurability();
            return durability >= 0f;
        }

        /// <summary>Returns true if the item is a ranged weapon (bow, crossbow, throwing, etc.).</summary>
        private static bool IsRangedWeapon(ItemObject item)
        {
            return item?.WeaponComponent?.PrimaryWeapon?.IsRangedWeapon ?? false;
        }
    }
}
