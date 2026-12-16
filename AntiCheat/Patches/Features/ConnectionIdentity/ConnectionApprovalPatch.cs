using HarmonyLib;

using Unity.Netcode;

namespace AntiCheat.Patches
{
    [HarmonyPatch(typeof(GameNetworkManager))]
    [HarmonyWrapSafe]
    public static class ConnectionApprovalPatch
    {
        [HarmonyPatch("ConnectionApproval")]
        [HarmonyPostfix]
        [HarmonyWrapSafe]
        public static void ConnectionApprovalPostfix(
            NetworkManager.ConnectionApprovalRequest request,
            NetworkManager.ConnectionApprovalResponse response)
        {
            if (response == null || !response.Approved)
            {
                return;
            }
            if (GameNetworkManager.Instance == null || GameNetworkManager.Instance.disableSteam ||
                StartOfRound.Instance == null || !StartOfRound.Instance.IsHost)
            {
                return;
            }
            ulong clientId = request.ClientNetworkId;
            if (clientId == 0)
            {
                return;
            }

            PatchHelper.MarkClientJoinApproved(clientId);

            uint transportId = PatchHelper.ClientIdToTransportId(clientId);
            bool hasPayload = PatchHelper.TryParseApprovalSteamId(request.Payload, out ulong payloadSteamId);
            ulong transportSteamId = 0;
            bool hasTransport = transportId != 0 && PatchHelper.TryResolveTransportSteamId(transportId, out transportSteamId);

            if (hasTransport)
            {
                if (PatchHelper.IsKickedSteamId(transportSteamId))
                {
                    response.Approved = false;
                    response.Reason = "Kicked";
                    PatchHelper.LogInfo($"Refused connecting kicked SteamID {transportSteamId} in ConnectionApproval.");
                    return;
                }
                if (hasPayload && payloadSteamId != transportSteamId)
                {
                    response.Approved = false;
                    response.Reason = "Invalid SteamID";
                    PatchHelper.LogInfo($"ConnectionApproval rejected client {clientId}: transport SteamID {transportSteamId} != payload SteamID {payloadSteamId}.");
                    return;
                }
                PatchHelper.BindClientSteamId(clientId, transportId, transportSteamId);
                return;
            }

            if (!hasPayload)
            {
                return;
            }

            bool lobbyPresent = GameNetworkManager.Instance.currentLobby.HasValue;
            if (lobbyPresent && !PatchHelper.IsSteamLobbyMember(payloadSteamId))
            {
                response.Approved = false;
                response.Reason = "Not in lobby";
                PatchHelper.LogInfo($"ConnectionApproval rejected client {clientId}: payload SteamID {payloadSteamId} is not a Steam lobby member.");
                return;
            }

            if (PatchHelper.IsKickedSteamId(payloadSteamId))
            {
                response.Approved = false;
                response.Reason = "Kicked";
                PatchHelper.LogInfo($"Refused connecting kicked SteamID {payloadSteamId} in ConnectionApproval.");
                return;
            }

            var players = StartOfRound.Instance?.allPlayerScripts;
            if (players != null)
            {
                for (int i = 0; i < players.Length; i++)
                {
                    var p = players[i];
                    if (p != null && p.isPlayerControlled && p.playerSteamId == payloadSteamId)
                    {
                        response.Approved = false;
                        response.Reason = "Already in game";
                        PatchHelper.LogInfo($"{payloadSteamId} repeatedly joins the game.");
                        return;
                    }
                }
            }

            PatchHelper.BindClientSteamId(clientId, transportId, payloadSteamId);
            PatchHelper.LogInfo($"Bound verified Steam identity {payloadSteamId} for client {clientId} (transport {transportId}) via ConnectionApproval.");
        }
    }
}
