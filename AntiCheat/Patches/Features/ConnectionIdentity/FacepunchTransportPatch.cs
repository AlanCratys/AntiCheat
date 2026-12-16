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
    [HarmonyPatch(typeof(FacepunchTransport))]
    [HarmonyWrapSafe]
    public static class FacepunchTransportPatch
    {

        /// <summary>
        /// 代码来源 @Charlese2 HostFixes
        /// 客户端连接事件，获取真实的SteamID
        /// </summary>
        [HarmonyPatch("Steamworks.ISocketManager.OnConnecting")]
        [HarmonyPrefix]
        [HarmonyWrapSafe]
        public static bool FacepunchTransportOnConnecting(Connection connection, ConnectionInfo info)
        {
            NetIdentity identity = info.Identity;
            ulong steamId = identity.IsSteamId ? identity.SteamId.Value : 0UL;
            if (steamId == 0)
            {
                LogInfo($"FacepunchTransport.OnConnecting transport {connection.Id} reported unresolved SteamID (IsSteamId={identity.IsSteamId}); deferring identity bind to OnConnected/ConnectionApproval.");
                return true;
            }
            if (IsKickedSteamId(steamId))
            {
                LogInfo($"Refused connecting kicked SteamID {steamId}.");
                return false;
            }
            var players = StartOfRound.Instance?.allPlayerScripts;
            if (players != null)
            {
                for (int i = 0; i < players.Length; i++)
                {
                    var p = players[i];
                    if (p != null && p.isPlayerControlled && p.playerSteamId == steamId)
                    {
                        LogInfo($"{steamId} repeatedly joins the game.");
                        return false;
                    }
                }
            }
            ConnectionIdtoSteamIdMap[connection.Id] = steamId;
            if (PluginConfig.OperationLog.Value && !AntiCheatPlugin.HasJoinNotifier())
            {
                ShowMessageHostOnly(locale.OperationLog_GetString("JoinLobby", new Dictionary<string, string>() {
                    { "{player}", new Friend(steamId).Name }
                }));
            }
            return true;
        }

        [HarmonyPatch("Steamworks.ISocketManager.OnConnected")]
        [HarmonyPostfix]
        [HarmonyWrapSafe]
        public static void FacepunchTransportOnConnected(FacepunchTransport __instance, Connection connection, ConnectionInfo info)
        {
            if (ConnectionIdtoSteamIdMap.TryGetValue(connection.Id, out ulong existing) && existing != 0)
            {
                return;
            }
            ulong steamId = info.Identity.IsSteamId ? info.Identity.SteamId.Value : 0UL;
            if (steamId == 0 && __instance?.connectedClients != null &&
                __instance.connectedClients.TryGetValue(connection.Id, out var client))
            {
                steamId = client.steamId.Value;
            }
            if (steamId == 0)
            {
                return;
            }
            if (IsKickedSteamId(steamId))
            {
                LogInfo($"Closed connected kicked SteamID {steamId} (transport {connection.Id}).");
                connection.Close();
                return;
            }
            ConnectionIdtoSteamIdMap[connection.Id] = steamId;
        }


        /// <summary>
        /// 代码来源 @Charlese2 HostFixes
        /// 客户端断开连接事件
        /// Prefix FacepunchTransport.OnDisconnected
        /// </summary>
        [HarmonyPatch("Steamworks.ISocketManager.OnDisconnected")]
        [HarmonyPrefix]
        [HarmonyWrapSafe]
        public static void FacepunchTransportOnDisconnected(Connection connection, ConnectionInfo info)
        {
            if (NetworkManager.Singleton?.IsListening == true)
            {
                if (ConnectionIdtoSteamIdMap.TryGetValue(connection.Id, out ulong steamId))
                {
                    if (steamId != 0)
                    {
                        HUDManagerRoundSyncPatch.SyncAllPlayerLevelsServerRpcCalls.Remove(steamId);
                        StartOfRoundPatch.SyncShipUnlockablesServerRpcCalls.Remove(steamId);
                        StartOfRoundPatch.SyncAlreadyHeldObjectsServerRpcCalls.Remove(steamId);
                    }
                    ConnectionIdtoSteamIdMap.Remove(connection.Id);
                }
            }
        }
    }
}
