using GameNetcodeStuff;

using HarmonyLib;

using Unity.Netcode;

using static AntiCheat.Patches.PatchHelper;

namespace AntiCheat.Patches
{
    [HarmonyPatch(typeof(PlayerControllerB))]
    [HarmonyWrapSafe]
    public static class PlayerControllerItemUsePatch
    {
        [HarmonyPatch("__rpc_handler_1786952262")]
        [HarmonyPrefix]
        [HarmonyWrapSafe]
        public static bool DespawnHeldObjectServerRpc(NetworkBehaviour target, FastBufferReader reader, __RpcParams rpcParams)
        {
            if (Check(rpcParams, out var player))
            {
                if (target != player)
                {
                    LogInfo(player, "PlayerControllerB.DespawnHeldObjectServerRpc rejected", "target != sender");
                    return false;
                }
                if (PluginConfig.DespawnItem.Value)
                {
                    var held = player.currentlyHeldObjectServer;
                    if (held == null)
                    {
                        LogInfo(player, "PlayerControllerB.DespawnHeldObjectServerRpc rejected", "no held item");
                        return false;
                    }
                    LogInfo(player, "PlayerControllerB.DespawnHeldObjectServerRpc", $"itemName:{held.itemProperties?.itemName}");
                    if (!(held is GiftBoxItem) && !(held is KeyItem))
                    {
                        ShowMessage(locale.Msg_GetString("DespawnItem", new System.Collections.Generic.Dictionary<string, string>()
                        {
                            { "{player}", player.playerUsername },
                            { "{item}", held.itemProperties?.itemName ?? held.name }
                        }));
                        if (PluginConfig.DespawnItem2.Value)
                        {
                            KickPlayer(player);
                        }
                        return false;
                    }
                }
            }
            else if (player == null)
            {
                return false;
            }
            return true;
        }
    }
}
