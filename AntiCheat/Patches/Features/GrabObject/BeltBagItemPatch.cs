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
    [HarmonyPatch(typeof(BeltBagItem))]
    [HarmonyWrapSafe]
    public static class BeltBagItemPatch
    {


        /// <summary>
        /// 添加物品到腰包事件
        /// Prefix BeltBagItem.TryAddObjectToBagServerRpc
        /// </summary>
        [HarmonyPatch("__rpc_handler_2988305002")]
        [HarmonyPrefix]
        [HarmonyWrapSafe]
        public static bool __rpc_handler_2988305002(NetworkBehaviour target, FastBufferReader reader, __RpcParams rpcParams)
        {
            if (Check(rpcParams, out var p))
            {
                if (PluginConfig.GrabObject.Value)
                {
                    reader.ReadValueSafe(out NetworkObjectReference netObjectRef, default);
                    ByteUnpacker.ReadValueBitPacked(reader, out int playerWhoAdded);
                    reader.Seek(0);
                    var bag = target as BeltBagItem;
                    if (bag == null || bag.playerHeldBy != p || playerWhoAdded != (int)p.playerClientId)
                    {
                        LogInfo(p, "BeltBagItem.TryAddObjectToBagServerRpc rejected", $"heldBy={bag?.playerHeldBy?.playerUsername} who={playerWhoAdded}");
                        return false;
                    }
                    if (netObjectRef.TryGet(out NetworkObject networkObject, null))
                    {
                        GrabbableObject component = networkObject.GetComponent<GrabbableObject>();
                        if (component == null) return false;
                        if (!component.isHeld && !component.isHeldByEnemy &&
                            (AntiCheatPlugin.IsPluginInstalled("mattymatty.BagConfig") ||
                             (!component.itemProperties.isScrap && component.itemProperties.itemId != 123984 && component.itemProperties.itemId != 819501)))
                        {
                            return true;
                        }
                        if (PluginConfig.GrabObject_SendLog.Value)
                        {
                            ShowMessage(locale.Msg_GetString("GrabObject_BeltBag", new Dictionary<string, string>()
                            {
                                { "{player}", p.playerUsername },
                                { "{itemName}", component.itemProperties.itemName }
                            }));
                        }

                        if (PluginConfig.GrabObject_BeltBag.Value)
                        {
                            ((BeltBagItem)target).CancelAddObjectToBagClientRpc(playerWhoAdded);
                            return false;
                        }
                    }
                }
            }
            else if (p == null)
            {
                return false;
            }
            return true;
        }

        [HarmonyPatch("__rpc_handler_4159001947")]
        [HarmonyPrefix]
        [HarmonyWrapSafe]
        public static bool RemoveFromBagServerRpc(NetworkBehaviour target, FastBufferReader reader, __RpcParams rpcParams)
        {
            if (!Check(rpcParams, out var p)) return p != null;
            var bag = target as BeltBagItem;
            if (bag == null || (bag.isHeld && bag.playerHeldBy != null && bag.playerHeldBy != p) ||
                (!bag.isHeld && (p.transform.position - bag.transform.position).sqrMagnitude > 64f))
            {
                LogInfo(p, "BeltBagItem.RemoveFromBagServerRpc rejected", $"heldBy={bag?.playerHeldBy?.playerUsername}");
                return false;
            }
            return true;
        }

        [HarmonyPatch("__rpc_handler_622177509")]
        [HarmonyPrefix]
        [HarmonyWrapSafe]
        public static bool GrabItemInBagServerRpc(NetworkBehaviour target, FastBufferReader reader, __RpcParams rpcParams)
        {
            if (!Check(rpcParams, out var p)) return p != null;
            var bag = target as BeltBagItem;
            if (bag == null || (bag.isHeld && bag.playerHeldBy != null && bag.playerHeldBy != p) ||
                (!bag.isHeld && (p.transform.position - bag.transform.position).sqrMagnitude > 64f))
            {
                LogInfo(p, "BeltBagItem.GrabItemInBagServerRpc rejected", $"heldBy={bag?.playerHeldBy?.playerUsername}");
                return false;
            }
            return true;
        }
    }
}
