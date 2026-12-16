using HarmonyLib;

using System.Collections.Generic;

using Unity.Netcode;

using static AntiCheat.Patches.PatchHelper;

namespace AntiCheat.Patches
{
    [HarmonyPatch(typeof(DepositItemsDesk))]
    [HarmonyWrapSafe]
    public static class DepositItemsDeskHazardPatch
    {
        [HarmonyPatch("__rpc_handler_3230280218")]
        [HarmonyPrefix]
        [HarmonyWrapSafe]
        public static bool AttackPlayersServerRpc(NetworkBehaviour target, FastBufferReader reader, __RpcParams rpcParams)
        {
            if (Check(rpcParams, out var player))
            {
                if (PluginConfig.Boss.Value)
                {
                    ShowMessage(locale.Msg_GetString("Boss", new Dictionary<string, string>()
                    {
                        { "{player}", player.playerUsername }
                    }));
                    if (PluginConfig.Boss2.Value)
                    {
                        KickPlayer(player);
                    }
                }
                return false;
            }
            else if (player == null)
            {
                return false;
            }
            return true;
        }

        [HarmonyPatch("__rpc_handler_892728304")]
        [HarmonyPrefix]
        [HarmonyWrapSafe]
        public static bool SetPatienceServerRpc(NetworkBehaviour target, FastBufferReader reader, __RpcParams rpcParams)
        {
            if (!Check(rpcParams, out var player)) return player != null;
            reader.ReadValueSafe(out float valueChange, default);
            reader.Seek(0);
            var desk = target as DepositItemsDesk;
            if (desk == null || player.isPlayerDead || float.IsNaN(valueChange) || float.IsInfinity(valueChange) ||
                System.Math.Abs(valueChange) > 2.5f || (player.transform.position - desk.transform.position).sqrMagnitude > 225f)
            {
                LogInfo(player, "DepositItemsDesk.SetPatienceServerRpc rejected", $"delta={valueChange}");
                return false;
            }
            return true;
        }

        [HarmonyPatch("__rpc_handler_745684781")]
        [HarmonyPrefix]
        [HarmonyWrapSafe]
        public static bool SetTimesHeardNoiseServerRpc(NetworkBehaviour target, FastBufferReader reader, __RpcParams rpcParams)
        {
            if (!Check(rpcParams, out var player)) return player != null;
            reader.ReadValueSafe(out float valueChange, default);
            reader.Seek(0);
            var desk = target as DepositItemsDesk;
            if (desk == null || player.isPlayerDead || float.IsNaN(valueChange) || float.IsInfinity(valueChange) ||
                System.Math.Abs(valueChange) > 2.5f || (player.transform.position - desk.transform.position).sqrMagnitude > 225f)
            {
                LogInfo(player, "DepositItemsDesk.SetTimesHeardNoiseServerRpc rejected", $"delta={valueChange}");
                return false;
            }
            return true;
        }

        [HarmonyPatch("__rpc_handler_1392297385")]
        [HarmonyPrefix]
        [HarmonyWrapSafe]
        public static bool CheckAnimationGrabPlayerServerRpc(NetworkBehaviour target, FastBufferReader reader, __RpcParams rpcParams)
        {
            if (!Check(rpcParams, out var player)) return player != null;
            ByteUnpacker.ReadValueBitPacked(reader, out int monsterAnimationID);
            ByteUnpacker.ReadValueBitPacked(reader, out int playerID);
            reader.Seek(0);
            var desk = target as DepositItemsDesk;
            if (desk == null || playerID != (int)player.playerClientId ||
                (player.transform.position - desk.transform.position).sqrMagnitude > 225f)
            {
                LogInfo(player, "DepositItemsDesk.CheckAnimationGrabPlayerServerRpc rejected", $"playerID={playerID}");
                return false;
            }
            return true;
        }

        [HarmonyPatch("__rpc_handler_4150038830")]
        [HarmonyPrefix]
        [HarmonyWrapSafe]
        public static bool AddObjectToDeskServerRpc(NetworkBehaviour target, FastBufferReader reader, __RpcParams rpcParams)
        {
            if (!Check(rpcParams, out var player)) return player != null;
            reader.ReadValueSafe(out NetworkObjectReference itemRef, default);
            reader.Seek(0);
            var desk = target as DepositItemsDesk;
            bool allowRemote = PluginConfig.Boss_AllowRemoteSell == null || PluginConfig.Boss_AllowRemoteSell.Value;
            if (desk == null || player.isPlayerDead || desk.inSellingItemsAnimation || desk.attacking)
            {
                LogInfo(player, "DepositItemsDesk.AddObjectToDeskServerRpc rejected", $"dead={player.isPlayerDead} selling={desk?.inSellingItemsAnimation} attacking={desk?.attacking}");
                return false;
            }
            if (!allowRemote && (!desk.doorOpen ||
                (player.transform.position - desk.transform.position).sqrMagnitude > 225f ||
                (desk.itemsOnCounter != null && desk.itemsOnCounter.Count >= 16)))
            {
                LogInfo(player, "DepositItemsDesk.AddObjectToDeskServerRpc rejected", $"doorOpen={desk.doorOpen} count={desk.itemsOnCounter?.Count ?? -1}");
                return false;
            }
            if (!itemRef.TryGet(out var netObj, null) || netObj == null)
            {
                LogInfo(player, "DepositItemsDesk.AddObjectToDeskServerRpc rejected", "invalid NetworkObjectReference");
                return false;
            }
            var gr = netObj.GetComponentInChildren<GrabbableObject>();
            if (gr == null || (desk.itemsOnCounter != null && desk.itemsOnCounter.Contains(gr)))
            {
                LogInfo(player, "DepositItemsDesk.AddObjectToDeskServerRpc rejected", "null or duplicate counter item");
                return false;
            }
            if (allowRemote)
            {
                if (gr.isHeld && gr.playerHeldBy != null && gr.playerHeldBy != player)
                {
                    LogInfo(player, "DepositItemsDesk.AddObjectToDeskServerRpc rejected", $"heldBy={gr.playerHeldBy.playerUsername}");
                    return false;
                }
            }
            else if (gr.playerHeldBy != player)
            {
                LogInfo(player, "DepositItemsDesk.AddObjectToDeskServerRpc rejected", $"heldBy={gr.playerHeldBy?.playerUsername}");
                return false;
            }
            return true;
        }
    }
}
