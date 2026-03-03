using Bannerlord.UIExtenderEx;
using DurabilityOverhaul.Behavior;
using HarmonyLib;
using Helpers;
using System.Collections.Generic;
using System.Linq;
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
        protected override void OnSubModuleLoad()
        {
            base.OnSubModuleLoad();
            new Harmony("com.golan.durabilityoverhaul").PatchAll();

            var uiExtender = new UIExtender("DurabilityOverhaul");
            uiExtender.Register(typeof(SubModule).Assembly);
            uiExtender.Enable();

            var spriteData = UIResourceManager.SpriteData;
            var resourceContext = UIResourceManager.ResourceContext;
            var resourceDepot = UIResourceManager.ResourceDepot;

            SpriteCategory _category = spriteData.SpriteCategories["ui_repairtoken"]; // select which category to load, put your category name here
            _category.Load(resourceContext, resourceDepot); // load the selected category

        }

        protected override void InitializeGameStarter(Game game, IGameStarter starterObject)
        {
            if (starterObject is CampaignGameStarter starter)
            {
                starter.AddBehavior(new ItemRosterElementDurabilityCampaignBehavior());
            }
        }
    }
}