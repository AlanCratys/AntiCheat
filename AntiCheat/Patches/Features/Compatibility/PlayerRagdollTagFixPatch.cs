using HarmonyLib;

using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;

using UnityEngine;

namespace AntiCheat.Patches
{
    /// <summary>
    /// Prevents Unity 'Tag: PlayerRagdoll4 is not defined.' exceptions in 5+ player lobbies (MoreCompany)
    /// when DeadBodyInfo.Start assigns tags for playerObjectId >= 4, and ensures those corpses still
    /// attach cleanly to PlayerPhysicsRegion (e.g. Company Cruiser / Mineshaft elevator) without
    /// falsely aliasing players 0..3.
    /// </summary>
    [HarmonyPatch]
    [HarmonyWrapSafe]
    public static class PlayerRagdollTagFixPatch
    {
        private static readonly MethodInfo SetTagMethod =
            AccessTools.PropertySetter(typeof(GameObject), nameof(GameObject.tag));

        private static readonly MethodInfo SetSafeRagdollTagMethod =
            AccessTools.Method(typeof(PlayerRagdollTagFixPatch), nameof(SetSafeRagdollTag));

        [HarmonyPatch(typeof(DeadBodyInfo), nameof(DeadBodyInfo.Start))]
        [HarmonyPriority(Priority.Last)]
        [HarmonyTranspiler]
        [HarmonyWrapSafe]
        private static IEnumerable<CodeInstruction> DeadBodyStartTranspiler(IEnumerable<CodeInstruction> instructions)
        {
            var list = new List<CodeInstruction>(instructions);
            if (SetTagMethod == null || SetSafeRagdollTagMethod == null)
            {
                return list;
            }

            for (int i = 0; i < list.Count; i++)
            {
                var inst = list[i];
                if ((inst.opcode == OpCodes.Callvirt || inst.opcode == OpCodes.Call) &&
                    Equals(inst.operand, SetTagMethod))
                {
                    inst.opcode = OpCodes.Call;
                    inst.operand = SetSafeRagdollTagMethod;
                }
            }

            return list;
        }

        private static void SetSafeRagdollTag(GameObject target, string tag)
        {
            if (target == null)
            {
                return;
            }

            if (PluginConfig.RagdollTagFix_Enable != null &&
                PluginConfig.RagdollTagFix_Enable.Value &&
                IsUndefinedPlayerRagdollTag(tag))
            {
                // Leave tag as "Untagged" instead of triggering Unity's undefined tag exception.
                return;
            }

            target.tag = tag;
        }

        internal static bool IsUndefinedPlayerRagdollTag(string tag)
        {
            if (string.IsNullOrEmpty(tag) || !tag.StartsWith("PlayerRagdoll", StringComparison.Ordinal))
            {
                return false;
            }

            return int.TryParse(tag.Substring("PlayerRagdoll".Length), out int index) && index >= 4;
        }

        [HarmonyPatch(typeof(PlayerPhysicsRegion), "OnTriggerStay")]
        [HarmonyPriority(Priority.Last)]
        [HarmonyPostfix]
        [HarmonyWrapSafe]
        private static void PlayerPhysicsRegionOnTriggerStayPostfix(PlayerPhysicsRegion __instance, Collider other)
        {
            if (PluginConfig.RagdollTagFix_Enable == null || !PluginConfig.RagdollTagFix_Enable.Value)
            {
                return;
            }

            if (__instance == null || other == null || !__instance.physicsTransform || !__instance.physicsCollider)
            {
                return;
            }

            GameObject go = other.gameObject;
            if (go.layer != 20 || !string.Equals(go.name, "spine.002", StringComparison.Ordinal))
            {
                return;
            }

            // Players 0..3 have PlayerRagdoll..PlayerRagdoll3 and are already handled by vanilla OnTriggerStay.
            if (!go.CompareTag("Untagged"))
            {
                return;
            }

            DeadBodyInfo deadBody = go.GetComponentInParent<DeadBodyInfo>();
            if (deadBody != null && deadBody.playerObjectId >= 4 && !deadBody.isParentedToPhysicsRegion)
            {
                deadBody.SetPhysicsParent(__instance.physicsTransform, __instance.physicsCollider);
            }
        }
    }
}
