using AntiCheat.Utils;

using BepInEx;
using BepInEx.Configuration;

using GameNetcodeStuff;

using HarmonyLib;

using Netcode.Transports.Facepunch;

using Steamworks;
using Steamworks.Data;
using Steamworks.ServerList;

using System;
using System.CodeDom;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Configuration;
using System.IO;
using System.Linq;
using System.Net.Http.Headers;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

using TMPro;

using Unity.Collections.LowLevel.Unsafe;
using Unity.Netcode;

using UnityEngine;
using UnityEngine.Events;

using static UnityEngine.GraphicsBuffer;

using static AntiCheat.Patches.PatchHelper;

namespace AntiCheat.Patches
{
    [HarmonyPatch(typeof(HauntedMaskItem))]
    [HarmonyWrapSafe]
    public static class HauntedMaskItemPatch
    {
        // V81 FinishAttaching kills the holder before CreateMimicServerRpc.
        // Capture the host's own position and held object before death drops the inventory.
        private static readonly Dictionary<ulong, (HauntedMaskItem Mask, Vector3 Position, double Time)> Deaths = new();

        internal static void ResetDeaths() => Deaths.Clear();
        internal static void ForgetDeath(ulong clientId) => Deaths.Remove(clientId);

        internal static void RecordDeath(PlayerControllerB player, CauseOfDeath cause, bool spawnBody)
        {
            Deaths.Remove(player.actualClientId);
            if (spawnBody && cause == CauseOfDeath.Suffocation && PluginConfig.Mask.Value &&
                player.currentlyHeldObjectServer is HauntedMaskItem mask && mask != null && mask.playerHeldBy == player)
                Deaths[player.actualClientId] = (mask, player.transform.position, Time.realtimeSinceStartupAsDouble);
        }

        private static bool MatchesHolder(HauntedMaskItem mask, PlayerControllerB player, Vector3 position)
        {
            if (mask.playerHeldBy != null)
                return mask.playerHeldBy == player && (position - player.transform.position).sqrMagnitude <= 100f;

            return player.isPlayerDead && player.causeOfDeath == CauseOfDeath.Suffocation &&
                Deaths.TryGetValue(player.actualClientId, out var death) && death.Mask == mask &&
                Time.realtimeSinceStartupAsDouble - death.Time <= 3.0 &&
                (position - death.Position).sqrMagnitude <= 100f;
        }

        /// <summary>
        /// 使用面具生成假人事件(一个面具只能生成一个假人)
        /// Prefix HauntedMaskItem.CreateMimicServerRpc
        /// </summary>
        [HarmonyPatch("__rpc_handler_1065539967")]
        [HarmonyPrefix]
        [HarmonyWrapSafe]
        public static bool __rpc_handler_1065539967(NetworkBehaviour target, FastBufferReader reader, __RpcParams rpcParams)
        {
            if (Check(rpcParams, out var p))
            {
                if (PluginConfig.Mask.Value)
                {
                    reader.ReadValueSafe(out bool inFactory, default);
                    reader.ReadValueSafe(out Vector3 playerPosAtDeath);
                    reader.Seek(0);
                    var mask = target as HauntedMaskItem;
                    if (mask == null || !IsFinite(playerPosAtDeath) || !MatchesHolder(mask, p, playerPosAtDeath) ||
                        mjs.Contains(target.GetInstanceID()))
                    {
                        LogInfo(p, "HauntedMaskItem.CreateMimicServerRpc rejected", $"heldBy={mask?.playerHeldBy?.playerUsername} pos={playerPosAtDeath}");
                        ShowMessage(locale.Msg_GetString("Mask", new Dictionary<string, string>() {
                            { "{player}",p.playerUsername }
                        }));
                        if (PluginConfig.Mask2.Value)
                        {
                            KickPlayer(p);
                        }
                        return false;
                    }
                    else
                    {
                        Deaths.Remove(p.actualClientId);
                        mjs.Add(target.GetInstanceID());
                    }
                }
            }
            else if (p == null)
            {
                return false;
            }
            return true;
        }
    }
}
