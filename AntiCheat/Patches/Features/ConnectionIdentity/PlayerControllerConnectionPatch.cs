using GameNetcodeStuff;

using HarmonyLib;

using Steamworks;
using Steamworks.Data;

using Unity.Netcode;

namespace AntiCheat.Patches
{
    [HarmonyPatch(typeof(PlayerControllerB))]
    [HarmonyWrapSafe]
    public static class PlayerControllerConnectionPatch
    {
        [HarmonyPatch("__rpc_handler_2504133785")]
        [HarmonyPrefix]
        public static bool SendNewPlayerValuesServerRpc(NetworkBehaviour target, FastBufferReader reader, __RpcParams rpcParams)
        {
            ulong senderClientId = PatchHelper.GetSenderClientId(rpcParams);
            if (GameNetworkManager.Instance.disableSteam || StartOfRound.Instance?.localPlayerController == null || !StartOfRound.Instance.localPlayerController.IsHost || senderClientId == 0)
            {
                return true;
            }

            ByteUnpacker.ReadValueBitPacked(reader, out ulong newPlayerSteamId);
            reader.Seek(0);

            uint transportId = PatchHelper.ClientIdToTransportId(senderClientId);
            if (!PatchHelper.TryResolveClientSteamId(senderClientId, out ulong steamId))
            {
                if (PatchHelper.IsValidSteamId(newPlayerSteamId) &&
                    PatchHelper.IsSteamLobbyMember(newPlayerSteamId) &&
                    !PatchHelper.IsKickedSteamId(newPlayerSteamId))
                {
                    PatchHelper.BindClientSteamId(senderClientId, transportId, newPlayerSteamId);
                    steamId = newPlayerSteamId;
                    AntiCheatPlugin.LogInfo($"Recovered Steam lobby identity {steamId} for client {senderClientId} (transport {transportId}) during SendNewPlayerValuesServerRpc.");
                }
                else
                {
                    NetworkManager.Singleton.DisconnectClient(senderClientId);
                    AntiCheatPlugin.LogInfo($"Unmapped client {senderClientId} (transport {transportId}) sent SendNewPlayerValuesServerRpc; disconnected.");
                    return false;
                }
            }
            if (PatchHelper.IsKickedSteamId(steamId))
            {
                NetworkManager.Singleton.DisconnectClient(senderClientId);
                AntiCheatPlugin.LogInfo($"Disconnected kicked SteamID {steamId} during SendNewPlayerValuesServerRpc.");
                return false;
            }
            var friend = new Friend(steamId);

            if (newPlayerSteamId != steamId)
            {
                NetworkManager.Singleton.DisconnectClient(senderClientId);
                AntiCheatPlugin.LogInfo($"Player {friend.Name}({steamId}) spoofed SteamID({newPlayerSteamId}) while joining");
                return false;
            }

            PatchHelper.ClearClientJoinGrace(senderClientId);

            bool suppressMidRoundWelcome =
                PluginConfig.CoordinateJoin != null && PluginConfig.CoordinateJoin.Value &&
                AntiCheatPlugin.IsPluginInstalled("ALAN_TEAM.StayLobby") &&
                StartOfRound.Instance != null && !StartOfRound.Instance.inShipPhase;
            if (!suppressMidRoundWelcome)
            {
                var msg = PluginConfig.PlayerJoin.Value.Replace("{player}", friend.Name);
                PatchHelper.AddTextMessageClientRpc(msg);
            }
            return true;
        }
    }
}
