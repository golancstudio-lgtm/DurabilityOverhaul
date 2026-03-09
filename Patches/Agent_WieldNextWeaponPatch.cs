using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using DurabilityOverhaul.Missions;
using HarmonyLib;
using TaleWorlds.MountAndBlade;

namespace DurabilityOverhaul.Patches
{
    /// <summary>Transpiler kept for reference; not applied (no [HarmonyPatch]) to avoid 3D model distortion. Weapon-switch notify is done via Agent.OnMainAgentWieldedItemChange in MissionDurabilityHUDLogic.</summary>
    // [HarmonyPatch(typeof(Agent), nameof(Agent.WieldNextWeapon))] — disabled: use delegate instead
    internal static class Agent_WieldNextWeaponPatch
    {
        private static readonly MethodInfo NotifyIfMainAgentMethod = AccessTools.Method(typeof(Agent_WieldNextWeaponPatch), nameof(NotifyIfMainAgent));

        /// <summary>Called from injected IL: if agent is main agent, notifies HUD to refresh durability. Static so we can reference it from the transpiler.</summary>
        private static void NotifyIfMainAgent(Agent agent)
        {
            if (agent?.IsMainAgent == true)
                MissionDurabilityHUDLogic.NotifyMainAgentWeaponSwitch();
        }

        /// <summary>Insert a call to NotifyIfMainAgent(this) immediately before the method's ret, so our logic runs inside the original method instead of as a separate patch frame.</summary>
        [HarmonyTranspiler]
        static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            bool inserted = false;
            foreach (var instruction in instructions)
            {
                if (!inserted && instruction.opcode == OpCodes.Ret)
                {
                    yield return new CodeInstruction(OpCodes.Ldarg_0); // push 'this' (Agent)
                    yield return new CodeInstruction(OpCodes.Call, NotifyIfMainAgentMethod);
                    inserted = true;
                }
                yield return instruction;
            }
        }
    }
}
