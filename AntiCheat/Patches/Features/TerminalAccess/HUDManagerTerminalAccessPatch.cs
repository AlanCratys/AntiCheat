using HarmonyLib;

using Unity.Netcode;

namespace AntiCheat.Patches
{
    [HarmonyPatch(typeof(HUDManager))]
    [HarmonyWrapSafe]
    public static class HUDManagerTerminalAccessPatch
    {
        [HarmonyPatch("__rpc_handler_2436660286")]
        [HarmonyPrefix]
        public static bool UseSignalTranslatorServerRpc(NetworkBehaviour target, FastBufferReader reader, __RpcParams rpcParams)
        {
            if (!PatchHelper.Check(rpcParams, out var player))
            {
                return player != null;
            }
            if (player.isPlayerDead)
            {
                PatchHelper.LogInfo(player, "HUDManager.UseSignalTranslatorServerRpc rejected", "dead player");
                return false;
            }

            if (PluginConfig.RemoteTerminal.Enable &&
                !PatchHelper.CheckRemoteTerminal(player, "HUDManager.UseSignalTranslatorServerRpc"))
            {
                return false;
            }

            reader.ReadValueSafe(out bool hasMsg, default);
            string msg = null;
            if (hasMsg)
            {
                reader.ReadValueSafe(out msg, false);
            }
            reader.Seek(0);
            if (string.IsNullOrEmpty(msg) || msg.Length > 24 || msg.Contains("<") || msg.Contains("\n") || msg.Contains("\r"))
            {
                PatchHelper.LogInfo(player, "HUDManager.UseSignalTranslatorServerRpc rejected", $"invalid msg len={msg?.Length ?? 0}");
                return false;
            }

            return true;
        }
    }
}
