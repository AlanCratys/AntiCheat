using HarmonyLib;

using Unity.Netcode;

using static AntiCheat.Patches.PatchHelper;

namespace AntiCheat.Patches
{
    [HarmonyPatch(typeof(StartMatchLever))]
    [HarmonyWrapSafe]
    public static class StartMatchLeverPatch
    {
        [HarmonyPatch("__rpc_handler_2406447821")]
        [HarmonyPrefix]
        [HarmonyWrapSafe]
        public static bool PlayLeverPullEffectsServerRpc(NetworkBehaviour target, FastBufferReader reader, __RpcParams rpcParams)
        {
            var lever = target as StartMatchLever ?? startMatchLever;
            if (Check(rpcParams, out var player))
            {
                if (!StartOfRoundShipFlowPatch.IsNearLever(player, lever))
                {
                    LogInfo(player, "StartMatchLever.PlayLeverPullEffectsServerRpc rejected", "far/dead lever");
                    if (lever != null) lever.triggerScript.interactable = true;
                    return false;
                }
                if (lever != null && lever.leverHasBeenPulled &&
                    !StartOfRound.Instance.shipHasLanded)
                {
                    return StartOfRoundShipFlowPatch.CanRemoteStartGame(player, lever);
                }

                return StartOfRoundShipFlowPatch.CanRemoteEndGame(player);
            }
            else if (player == null)
            {
                if (lever != null)
                {
                    lever.triggerScript.interactable = true;
                }
                return false;
            }
            return true;
        }
    }
}
