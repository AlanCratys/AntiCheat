using HarmonyLib;

using Unity.Netcode;

namespace AntiCheat.Patches
{
    [HarmonyPatch(typeof(GrabbableObject))]
    [HarmonyWrapSafe]
    public static class GrabbableObjectItemUsePatch
    {
        [HarmonyPrefix]
        [HarmonyPatch("__rpc_handler_3484508350")]
        public static bool SyncBatteryServerRpc(NetworkBehaviour target, FastBufferReader reader, __RpcParams rpcParams)
        {
            if (!PatchHelper.Check(rpcParams, out var player))
            {
                return player != null;
            }

            ByteUnpacker.ReadValueBitPacked(reader, out int num);
            reader.Seek(0);

            var grabbable = target as GrabbableObject;
            if (grabbable == null || num < 0 || num > 100)
            {
                AntiCheatPlugin.LogInfo(player, $"({grabbable?.itemProperties?.itemName})GrabbableObject.SyncBatteryServerRpc rejected", $"num:{num}");
                return false;
            }
            if (grabbable.playerHeldBy != player)
            {
                bool allowAutoCharge =
                    grabbable.playerHeldBy == null &&
                    num == 100 &&
                    grabbable.isInShipRoom &&
                    (StartOfRound.Instance == null || StartOfRound.Instance.inShipPhase || StartOfRound.Instance.shipIsLeaving) &&
                    AntiCheatPlugin.IsPluginInstalled("ShaosilGaming.GeneralImprovements");
                if (!allowAutoCharge)
                {
                    AntiCheatPlugin.LogInfo(player, $"({grabbable.itemProperties?.itemName})GrabbableObject.SyncBatteryServerRpc rejected", $"num:{num} heldBy:{grabbable.playerHeldBy?.playerUsername}");
                    return false;
                }
            }

            return true;
        }

        [HarmonyPrefix]
        [HarmonyPatch("__rpc_handler_2025123357")]
        public static bool UseUpItemBatteriesServerRpc(NetworkBehaviour target, FastBufferReader reader, __RpcParams rpcParams)
        {
            if (!PatchHelper.Check(rpcParams, out var player))
            {
                return player != null;
            }
            var grabbable = target as GrabbableObject;
            if (grabbable == null || grabbable.playerHeldBy != player)
            {
                AntiCheatPlugin.LogInfo(player, "GrabbableObject.UseUpItemBatteriesServerRpc rejected", $"heldBy:{grabbable?.playerHeldBy?.playerUsername}");
                return false;
            }
            return true;
        }

        [HarmonyPrefix]
        [HarmonyPatch("__rpc_handler_1391130874")]
        public static bool ChangeOwnershipOfPropServerRpc(NetworkBehaviour target, FastBufferReader reader, __RpcParams rpcParams)
        {
            if (!PatchHelper.Check(rpcParams, out var player))
            {
                return player != null;
            }
            var grabbable = target as GrabbableObject;
            if (grabbable != null && grabbable.isHeld && grabbable.playerHeldBy != null && grabbable.playerHeldBy != player)
            {
                AntiCheatPlugin.LogInfo(player, "GrabbableObject.ChangeOwnershipOfPropServerRpc rejected", $"heldBy:{grabbable.playerHeldBy.playerUsername}");
                return false;
            }
            return true;
        }
    }
}
