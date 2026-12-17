using GameNetcodeStuff;

using HarmonyLib;

namespace AntiCheat.Patches
{
    [HarmonyPatch(typeof(StartOfRound))]
    [HarmonyWrapSafe]
    public static class StartOfRoundConnectionPatch
    {
        [HarmonyPatch("OnPlayerDC")]
        [HarmonyPostfix]
        [HarmonyWrapSafe]
        public static void OnPlayerDC(int playerObjectNumber, ulong clientId)
        {
            PatchHelper.CancelDeathCheck(clientId);
            AntiCheat.Patches.Features.KeepItemTp.ShipTeleporterPatch.Remove(clientId);
            var objs = StartOfRound.Instance?.allPlayerObjects;
            if (objs == null || playerObjectNumber < 0 || playerObjectNumber >= objs.Length || objs[playerObjectNumber] == null)
            {
                return;
            }
            PlayerControllerB component = objs[playerObjectNumber].GetComponent<PlayerControllerB>();
            if (component == null)
            {
                return;
            }
            if (PatchHelper.whoUseTerminal == component)
                PatchHelper.whoUseTerminal = null;
            if (PatchHelper.lastWhoUseTerminal.Value == clientId)
                PatchHelper.lastWhoUseTerminal = default;
            ulong key = PatchHelper.GetPlayerKey(component);
            HUDManagerRoundSyncPatch.SyncAllPlayerLevelsServerRpcCalls.Remove(key);
            HUDManagerRoundSyncPatch.SyncAllPlayerLevelsServerRpcCalls.Remove(clientId);
            StartOfRoundPatch.SyncShipUnlockablesServerRpcCalls.Remove(key);
            StartOfRoundPatch.SyncShipUnlockablesServerRpcCalls.Remove(clientId);
            StartOfRoundPatch.SyncAlreadyHeldObjectsServerRpcCalls.Remove(key);
            StartOfRoundPatch.SyncAlreadyHeldObjectsServerRpcCalls.Remove(clientId);
            StartOfRoundPatch.CallPlayerHasRevivedServerRpc.Remove(key);
            StartOfRoundPatch.CallPlayerHasRevivedServerRpc.Remove(clientId);
            StartOfRoundPatch.CallPlayerLoadedServerRpc.Remove(key);
            StartOfRoundPatch.CallPlayerLoadedServerRpc.Remove(clientId);
            RoundManagerPatch.CallFinishedGeneratingLevelServerRpc.Remove(key);
            RoundManagerPatch.CallFinishedGeneratingLevelServerRpc.Remove(clientId);
            PatchHelper.InvalidatePlayerCache(clientId);
            PatchHelper.ClearClientIdentity(clientId);
            component.playerSteamId = 0;
        }
    }
}
