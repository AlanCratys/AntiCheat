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
    [HarmonyPatch(typeof(ShipBuildModeManager))]
    [HarmonyWrapSafe]
    public static class ShipBuildModeManagerPatch
    {

        /// <summary>
        /// 放置飞船装饰事件(检测)
        /// Prefix ShipBuildModeManager.PlaceShipObjectServerRpc
        /// </summary>
        [HarmonyPatch("__rpc_handler_861494715")]
        [HarmonyPrefix]
        [HarmonyWrapSafe]
        public static bool __rpc_handler_861494715(NetworkBehaviour target, FastBufferReader reader, __RpcParams rpcParams)
        {
            if (Check(rpcParams, out var p))
            {
                if (PluginConfig.ShipBuild.Value)
                {
                    if (!CooldownManager.CheckCooldown("ShipBuild", p))
                    {
                        LogInfo(p, "ShipBuildModeManager.PlaceShipObjectServerRpc rejected", "cooldown ShipBuild");
                        return false;
                    }
                    Vector3 newPosition;
                    reader.ReadValueSafe(out newPosition);
                    Vector3 newRotation;
                    reader.ReadValueSafe(out newRotation);
                    reader.ReadValueSafe(out NetworkObjectReference objectRef, default);
                    reader.Seek(0);
                    if (!IsFinite(newPosition) || !IsFinite(newRotation))
                    {
                        LogInfo(p, "ShipBuildModeManager.PlaceShipObjectServerRpc rejected", "non-finite transform");
                        ShowMessage(locale.Msg_GetString("ShipBuild", new Dictionary<string, string>() {
                            { "{player}", p.playerUsername },
                            { "{position}", newPosition.ToString() },
                            { "{object}", "InvalidTransform" }
                        }), locale.Msg_GetString("ShipBuild"));
                        if (PluginConfig.ShipBuild2.Value) KickPlayer(p);
                        return false;
                    }
                    if (objectRef.TryGet(out var networkObject, null))
                    {
                        PlaceableShipObject placingObject = networkObject.gameObject.GetComponentInChildren<PlaceableShipObject>();
                        if (placingObject == null || placingObject.parentObject == null) return false;
                        LogInfo(p, "ShipBuildModeManager.PlaceShipObjectServerRpc", $"object:{placingObject.parentObject.name}", $"newPosition:{newPosition.ToString()}", $"newRotation:{newRotation}");
                        if (Math.Floor(newRotation.x) != Math.Floor(placingObject.mainMesh.transform.eulerAngles.x) || Math.Floor(newRotation.z) != Math.Floor(placingObject.mainMesh.transform.eulerAngles.z))
                        {
                            ShowMessage(locale.Msg_GetString("ShipBuild", new Dictionary<string, string>() {
                                    { "{player}",p.playerUsername },
                                    { "{position}",newRotation.ToString() },
                                    { "{object}",placingObject.parentObject.name }
                            }), locale.Msg_GetString("ShipBuild"));
                            if (PluginConfig.ShipBuild2.Value)
                            {
                                KickPlayer(p);
                            }
                            return false;
                        }
                        if (!StartOfRound.Instance.shipInnerRoomBounds.bounds.Contains(newPosition))
                        {
                            ShowMessage(locale.Msg_GetString("ShipBuild", new Dictionary<string, string>() {
                                { "{player}",p.playerUsername },
                                { "{position}",newPosition.ToString() },
                                { "{object}",placingObject.parentObject.name }
                            }), locale.Msg_GetString("ShipBuild"));
                            if (PluginConfig.ShipBuild2.Value)
                            {
                                KickPlayer(p);
                            }
                            return false;
                        }
                    }
                }
                return true;
            }
            else if (p == null)
            {
                return false;
            }
            return true;
        }

        [HarmonyPatch("__rpc_handler_3086821980")]
        [HarmonyPrefix]
        [HarmonyWrapSafe]
        public static bool StoreObjectServerRpc(NetworkBehaviour target, FastBufferReader reader, __RpcParams rpcParams)
        {
            if (Check(rpcParams, out var p))
            {
                reader.ReadValueSafe(out NetworkObjectReference objectRef, default);
                ByteUnpacker.ReadValueBitPacked(reader, out int playerWhoStored);
                reader.Seek(0);
                if (p.isPlayerDead || playerWhoStored != (int)p.playerClientId)
                {
                    LogInfo(p, "ShipBuildModeManager.StoreObjectServerRpc rejected", $"dead={p.isPlayerDead} who={playerWhoStored}");
                    return false;
                }
                if (objectRef.TryGet(out var networkObject, null) && networkObject != null)
                {
                    var placingObject = networkObject.gameObject.GetComponentInChildren<PlaceableShipObject>();
                    if (placingObject == null) return false;
                    var unlockables = StartOfRound.Instance?.unlockablesList?.unlockables;
                    bool canStore = unlockables != null &&
                                    placingObject.unlockableID >= 0 &&
                                    placingObject.unlockableID < unlockables.Count &&
                                    unlockables[placingObject.unlockableID] != null &&
                                    unlockables[placingObject.unlockableID].canBeStored;
                    float distSq = (p.transform.position - placingObject.transform.position).sqrMagnitude;
                    if (!canStore || distSq > 144f)
                    {
                        float dist = Mathf.Sqrt(distSq);
                        LogInfo(p, "ShipBuildModeManager.StoreObjectServerRpc rejected", $"canStore={canStore} dist={dist:F1} obj={placingObject.parentObject?.name}");
                        if (PluginConfig.ShipBuild.Value)
                        {
                            ShowMessage(locale.Msg_GetString("ShipBuild", new Dictionary<string, string>() {
                                { "{player}", p.playerUsername },
                                { "{position}", $"Store(dist={dist:F1})" },
                                { "{object}", placingObject.parentObject?.name ?? "Unknown" }
                            }), locale.Msg_GetString("ShipBuild"));
                            if (PluginConfig.ShipBuild2.Value) KickPlayer(p);
                        }
                        return false;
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
