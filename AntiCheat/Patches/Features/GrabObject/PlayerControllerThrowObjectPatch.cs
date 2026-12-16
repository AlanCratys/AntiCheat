using GameNetcodeStuff;

using HarmonyLib;

using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;

using Unity.Netcode;
using UnityEngine;

using static AntiCheat.Patches.PatchHelper;

namespace AntiCheat.Patches
{
    [HarmonyPatch(typeof(PlayerControllerB))]
    [HarmonyWrapSafe]
    public static class PlayerControllerThrowObjectPatch
    {
        private const float ThrottleWindowSeconds = 5f;
        private const float MismatchLogThrottleSeconds = 10f;

        private const string ThrowMismatchFormat =
            "ThrowObjectClientRpc called for an object which is not the same as currentlyHeldObjectServer which is {0}, on player #{1}.";

        private const string PlaceMismatchFormat =
            "Exception: ThrowObjectClientRpc called for an object which is not the same as currentlyHeldObjectServer which is {0}, on player #{1}.";

        private sealed class PlayerThrottleState
        {
            public float LastLogTime;
            public int SuppressedCount;
        }

        private static readonly Dictionary<ulong, PlayerThrottleState> BlockedLogThrottle =
            new Dictionary<ulong, PlayerThrottleState>();

        private static float _lastMismatchLogTime = -100f;
        private static int _suppressedMismatchCount;

        internal static void Reset()
        {
            BlockedLogThrottle.Clear();
            _lastMismatchLogTime = -100f;
            _suppressedMismatchCount = 0;
        }

        private static readonly MethodInfo DebugLogErrorMethod =
            AccessTools.Method(typeof(Debug), nameof(Debug.LogError), new[] { typeof(object) });

        private static readonly MethodInfo FilteredMismatchLogMethod =
            AccessTools.Method(typeof(PlayerControllerThrowObjectPatch), nameof(LogMismatchErrorFiltered));

        [HarmonyPatch("__rpc_handler_2376977494")]
        [HarmonyPrefix]
        [HarmonyWrapSafe]
        public static bool ThrowObjectServerRpc(NetworkBehaviour target, FastBufferReader reader, __RpcParams rpcParams)
        {
            return ValidateThrowOrPlaceRpc(target, reader, rpcParams, "ThrowObjectServerRpc");
        }

        [HarmonyPatch("__rpc_handler_3830452098")]
        [HarmonyPrefix]
        [HarmonyWrapSafe]
        public static bool PlaceObjectServerRpc(NetworkBehaviour target, FastBufferReader reader, __RpcParams rpcParams)
        {
            return ValidateThrowOrPlaceRpc(target, reader, rpcParams, "PlaceObjectServerRpc");
        }

        private static bool ValidateThrowOrPlaceRpc(
            NetworkBehaviour target,
            FastBufferReader reader,
            __RpcParams rpcParams,
            string rpcName)
        {
            if (!Check(rpcParams, out var player))
            {
                return player != null;
            }

            if (PluginConfig.ThrowObjectGuard_Enable == null || !PluginConfig.ThrowObjectGuard_Enable.Value)
            {
                return true;
            }

            reader.ReadValueSafe(out NetworkObjectReference grabbedObject, default);
            if (rpcName == "ThrowObjectServerRpc")
            {
                reader.ReadValueSafe(out bool droppedInElevator, default);
                reader.ReadValueSafe(out bool droppedInShipRoom, default);
                reader.ReadValueSafe(out Vector3 targetFloorPos);
                reader.Seek(0);
                if (!IsFinite(targetFloorPos))
                {
                    LogBlockedThrottled(player, rpcName, "non-finite position", "NaN");
                    return false;
                }
            }
            else
            {
                reader.ReadValueSafe(out NetworkObjectReference parentObj, default);
                reader.ReadValueSafe(out Vector3 placePos);
                reader.Seek(0);
                if (!IsFinite(placePos))
                {
                    LogBlockedThrottled(player, rpcName, "non-finite position", "NaN");
                    return false;
                }
            }

            if (!grabbedObject.TryGet(out var netObj, null) || netObj == null)
            {
                LogBlockedThrottled(player, rpcName, "missing NetworkObject", "null");
                return false;
            }

            var grabbable = netObj.GetComponent<GrabbableObject>();
            if (grabbable == null)
            {
                LogBlockedThrottled(player, rpcName, "non-GrabbableObject", netObj.name);
                return false;
            }

            // Never allow a client to throw or place an item actively held by a different player.
            if (grabbable.isHeld && grabbable.playerHeldBy != null && grabbable.playerHeldBy != player)
            {
                LogBlockedThrottled(
                    player,
                    rpcName,
                    $"held by {grabbable.playerHeldBy.playerUsername}",
                    grabbable.itemProperties != null ? grabbable.itemProperties.itemName : grabbable.name);
                return false;
            }

            if (IsHeldOrOwnedByPlayer(player, grabbable))
            {
                return true;
            }

            // Optional compatibility for client-side in-ship auto-sort mods on loose ship items.
            if (PluginConfig.ThrowObjectGuard_AllowInShipUnheldSort != null &&
                PluginConfig.ThrowObjectGuard_AllowInShipUnheldSort.Value &&
                grabbable.isInShipRoom &&
                !grabbable.isHeld)
            {
                return true;
            }

            string itemName = grabbable.itemProperties != null ? grabbable.itemProperties.itemName : grabbable.name;
            LogBlockedThrottled(player, rpcName, "unheld item", itemName);
            return false;
        }

        private static bool IsHeldOrOwnedByPlayer(PlayerControllerB player, GrabbableObject grabbable)
        {
            if (player.currentlyHeldObjectServer == grabbable || grabbable.playerHeldBy == player)
            {
                return true;
            }

            foreach (var item in GetAllInventoryItems(player))
            {
                if (item == grabbable)
                {
                    return true;
                }
            }

            return false;
        }

        private static void LogBlockedThrottled(PlayerControllerB player, string rpcName, string reason, string itemName)
        {
            ulong key = player != null ? player.playerClientId : ulong.MaxValue;
            float now = Time.unscaledTime;

            if (!BlockedLogThrottle.TryGetValue(key, out var state))
            {
                state = new PlayerThrottleState { LastLogTime = -ThrottleWindowSeconds };
                BlockedLogThrottle[key] = state;
            }

            if (now - state.LastLogTime < ThrottleWindowSeconds)
            {
                state.SuppressedCount++;
                return;
            }

            int suppressed = state.SuppressedCount;
            state.SuppressedCount = 0;
            state.LastLogTime = now;

            string suffix = suppressed > 0 ? $" (+{suppressed} suppressed)" : string.Empty;
            if (player != null)
            {
                LogInfo(player, $"ThrowGuard.{rpcName}", $"reason:{reason}", $"item:{itemName}{suffix}");
            }
            else
            {
                LogInfo($"ThrowGuard.{rpcName};reason:{reason}|item:{itemName}{suffix}");
            }
        }

        [HarmonyPatch("ThrowObjectClientRpc")]
        [HarmonyTranspiler]
        [HarmonyWrapSafe]
        private static IEnumerable<CodeInstruction> ThrowObjectClientRpcTranspiler(IEnumerable<CodeInstruction> instructions)
        {
            return ReplaceMismatchDebugLogError(instructions, ThrowMismatchFormat);
        }

        [HarmonyPatch("PlaceObjectClientRpc")]
        [HarmonyTranspiler]
        [HarmonyWrapSafe]
        private static IEnumerable<CodeInstruction> PlaceObjectClientRpcTranspiler(IEnumerable<CodeInstruction> instructions)
        {
            return ReplaceMismatchDebugLogError(instructions, PlaceMismatchFormat);
        }

        private static IEnumerable<CodeInstruction> ReplaceMismatchDebugLogError(
            IEnumerable<CodeInstruction> instructions,
            string markerLiteral)
        {
            var list = new List<CodeInstruction>(instructions);
            if (DebugLogErrorMethod == null || FilteredMismatchLogMethod == null)
            {
                return list;
            }

            int sawMarkerWindow = 0;
            for (int i = 0; i < list.Count; i++)
            {
                var inst = list[i];
                if (inst.opcode == OpCodes.Ldstr && inst.operand is string s && s == markerLiteral)
                {
                    sawMarkerWindow = 16;
                    continue;
                }

                if (sawMarkerWindow > 0)
                {
                    sawMarkerWindow--;
                    if ((inst.opcode == OpCodes.Call || inst.opcode == OpCodes.Callvirt) &&
                        Equals(inst.operand, DebugLogErrorMethod))
                    {
                        inst.opcode = OpCodes.Call;
                        inst.operand = FilteredMismatchLogMethod;
                        sawMarkerWindow = 0;
                    }
                }
            }

            return list;
        }

        private static void LogMismatchErrorFiltered(object message)
        {
            if (PluginConfig.ThrowObjectGuard_Enable == null || !PluginConfig.ThrowObjectGuard_Enable.Value)
            {
                Debug.LogError(message);
                return;
            }

            float now = Time.unscaledTime;
            if (now - _lastMismatchLogTime < MismatchLogThrottleSeconds)
            {
                _suppressedMismatchCount++;
                return;
            }

            int suppressed = _suppressedMismatchCount;
            _suppressedMismatchCount = 0;
            _lastMismatchLogTime = now;

            string suffix = suppressed > 0 ? $" (+{suppressed} suppressed)" : string.Empty;
            AntiCheatPlugin.LogInfo($"[ThrowGuard] Suppressed mismatch error: {message}{suffix}");
        }
    }
}
