using Bannerlord.UIExtenderEx;
using BUTR.DependencyInjection;
using DurabilityOverhaul.Behavior;
using DurabilityOverhaul.MCM;
using DurabilityOverhaul.Missions;
using HarmonyLib;
using Helpers;
using MCM.Abstractions;
using MCM.Internal.Extensions;
using System.Collections.Generic;
using System.Text;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Core;
using TaleWorlds.Engine.GauntletUI;
using TaleWorlds.InputSystem;
using TaleWorlds.Library;
using TaleWorlds.Localization;
using TaleWorlds.MountAndBlade;
using TaleWorlds.TwoDimension;


namespace DurabilityOverhaul
{
    public class SubModule : MBSubModuleBase
    {
        protected override void OnBeforeInitialModuleScreenSetAsRoot()
        {
            base.OnBeforeInitialModuleScreenSetAsRoot();

            DurabilityOverhaulSettings.Instance.RegisterSettings();
        }

        protected override void OnSubModuleUnloaded()
        {
            base.OnSubModuleUnloaded();

            DurabilityOverhaulSettings.Instance.Dispose();
        }

        protected override void OnSubModuleLoad()
        {
            base.OnSubModuleLoad();
            new Harmony("com.golan.durabilityoverhaul").PatchAll();



            var uiExtender = Bannerlord.UIExtenderEx.UIExtender.Create("DurabilityOverhaul");
            uiExtender.Register(typeof(SubModule).Assembly);
            uiExtender.Enable();

            var spriteData = UIResourceManager.SpriteData;
            var resourceContext = UIResourceManager.ResourceContext;
            var resourceDepot = UIResourceManager.ResourceDepot;

            SpriteCategory
                _category_repairtoken = spriteData.SpriteCategories["ui_reapirtoken"],
                _category_durabilityicons = spriteData.SpriteCategories["ui_durabilityicons"]; 
            _category_repairtoken.Load(resourceContext, resourceDepot);
            _category_durabilityicons.Load(resourceContext, resourceDepot);

        }

        protected override void InitializeGameStarter(Game game, IGameStarter starterObject)
        {
            if (starterObject is CampaignGameStarter starter)
            {
                starter.AddBehavior(new ItemRosterElementDurabilityCampaignBehavior());
            }
        }

        public override void OnMissionBehaviorInitialize(Mission mission)
        {
            base.OnMissionBehaviorInitialize(mission);
            mission.AddMissionBehavior(new MissionDurabilityHUDLogic());
        }
    }
}