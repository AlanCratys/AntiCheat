using GameNetcodeStuff;

using HarmonyLib;

using System.Collections.Generic;

namespace AntiCheat.Patches
{
    [HarmonyPatch(typeof(PlayerControllerB))]
    [HarmonyWrapSafe]
    public static class PlayerControllerSessionPatch
    {
        [HarmonyPostfix]
        [HarmonyPatch("ConnectClientToPlayerObject")]
        public static void ConnectClientToPlayerObject(PlayerControllerB __instance)
        {
            if (__instance.isHostPlayerObject && StartOfRound.Instance.IsHost)
            {
                AntiCheatPlugin.EndWindow(newLobby: true);

                PatchHelper.ResetSessionCaches();
                if (GameNetworkManager.Instance != null && !GameNetworkManager.Instance.disableSteam && Steamworks.SteamClient.IsValid)
                {
                    PatchHelper.ConnectionIdtoSteamIdMap[0] = Steamworks.SteamClient.SteamId;
                }
                HUDManagerRoundSyncPatch.SyncAllPlayerLevelsServerRpcCalls.Clear();
                StartOfRoundPatch.SyncShipUnlockablesServerRpcCalls.Clear();
                StartOfRoundPatch.SyncAlreadyHeldObjectsServerRpcCalls.Clear();
                StartOfRoundPatch.CallPlayerHasRevivedServerRpc.Clear();
                StartOfRoundPatch.CallPlayerLoadedServerRpc.Clear();
                RoundManagerPatch.CallFinishedGeneratingLevelServerRpc.Clear();
                AntiCheat.Patches.Features.KeepItemTp.ShipTeleporterPatch.playerObjToItemIdsMap.Clear();
            }
        }
    }
}
