using AntiCheat.Utils;

using HarmonyLib;

using Unity.Netcode;

namespace AntiCheat.Patches
{
    [HarmonyPatch(typeof(Terminal))]
    [HarmonyWrapSafe]
    public static class TerminalAccessPatch
    {
        [HarmonyPatch("__rpc_handler_1713627637")]
        [HarmonyPrefix]
        [HarmonyWrapSafe]
        public static bool PlayTerminalAudioServerRpc(NetworkBehaviour target, FastBufferReader reader, __RpcParams rpcParams)
        {
            if (PatchHelper.Check(rpcParams, out var player))
            {
                if (PluginConfig.RemoteTerminal.Value &&
                    !PatchHelper.CheckRemoteTerminal(player, "Terminal.PlayTerminalAudioServerRpc"))
                {
                    return false;
                }
                return CooldownManager.CheckCooldown("TerminalNoise", player);
            }
            else if (player == null)
            {
                return false;
            }
            return true;
        }

        [HarmonyPatch("__rpc_handler_4047492032")]
        [HarmonyPrefix]
        [HarmonyWrapSafe]
        public static bool SetTerminalInUseServerRpc(NetworkBehaviour target, FastBufferReader reader, __RpcParams rpcParams)
        {
            if (!PatchHelper.Check(rpcParams, out var player))
            {
                return player != null;
            }
            var term = target as Terminal;
            if (term != null && PluginConfig.RemoteTerminal.Value)
            {
                float distSq = (player.transform.position - term.transform.position).sqrMagnitude;
                if (player.isPlayerDead || (distSq > 64f && PatchHelper.whoUseTerminal != player))
                {
                    PatchHelper.LogInfo(player, "Terminal.SetTerminalInUseServerRpc rejected", $"dead={player.isPlayerDead} dist={UnityEngine.Mathf.Sqrt(distSq):F1}");
                    return false;
                }
            }
            return true;
        }

        [HarmonyPatch("__rpc_handler_1261428289")]
        [HarmonyPrefix]
        [HarmonyWrapSafe]
        public static bool SyncTerminalValuesServerRpc(NetworkBehaviour target, FastBufferReader reader, __RpcParams rpcParams)
        {
            if (!PatchHelper.Check(rpcParams, out var player))
            {
                return player != null;
            }
            var term = target as Terminal;
            if (term != null && PluginConfig.RemoteTerminal.Value)
            {
                float distSq = (player.transform.position - term.transform.position).sqrMagnitude;
                if (player.isPlayerDead || (distSq > 64f && PatchHelper.whoUseTerminal != player))
                {
                    PatchHelper.LogInfo(player, "Terminal.SyncTerminalValuesServerRpc rejected", $"dead={player.isPlayerDead} dist={UnityEngine.Mathf.Sqrt(distSq):F1}");
                    return false;
                }
            }
            return true;
        }
    }
}
