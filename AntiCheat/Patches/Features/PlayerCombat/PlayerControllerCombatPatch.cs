using GameNetcodeStuff;

using HarmonyLib;

using System.Collections.Generic;

using Unity.Netcode;
using UnityEngine;

using static AntiCheat.Patches.PatchHelper;

namespace AntiCheat.Patches
{
    [HarmonyPatch(typeof(PlayerControllerB))]
    [HarmonyWrapSafe]
    public static class PlayerControllerCombatPatch
    {
        [HarmonyPatch("__rpc_handler_1583426973")]
        [HarmonyPrefix]
        [HarmonyWrapSafe]
        public static bool KillPlayerServerRpc(NetworkBehaviour target, FastBufferReader reader, __RpcParams rpcParams)
        {
            if (Check(rpcParams, out var player))
            {
                ByteUnpacker.ReadValueBitPacked(reader, out int playerId);
                reader.ReadValueSafe(out bool spawnBody, default);
                reader.ReadValueSafe(out Vector3 bodyVelocity);
                ByteUnpacker.ReadValueBitPacked(reader, out int num);
                reader.Seek(0);
                var players = StartOfRound.Instance.allPlayerScripts;
                if (players == null || (uint)playerId >= (uint)players.Length ||
                    players[playerId] != player || target != player)
                {
                    LogInfo(player, "KillPlayerServerRpc rejected", $"invalid victim {playerId}");
                    return false;
                }
                CancelDeathCheck(player.actualClientId);
                if (AntiCheatPlugin.IsLogEnabled)
                    LogInfo(player, "PlayerControllerB.KillPlayerServerRpc", $"playerId:{PlayerClientIdConvertName(playerId)}({playerId})", $"spawnBody:{spawnBody}", $"bodyVelocity:{bodyVelocity}", $"num:{(CauseOfDeath)num}({num})");
                if (player.isPlayerDead)
                {
                    LogInfo("KillPlayerServerRpc:Player death can't kill!");
                    return false;
                }
                HauntedMaskItemPatch.RecordDeath(player, (CauseOfDeath)num, spawnBody);
                if ((CauseOfDeath)num == CauseOfDeath.Abandoned)
                {
                    string msg = locale.Msg_GetString("behind_player", new Dictionary<string, string>()
                    {
                        { "{player}", player.playerUsername }
                    });
                    LogInfo(msg);
                    AddTextMessageClientRpc(msg);
                }
            }
            else if (player == null)
            {
                return false;
            }
            return true;
        }

        [HarmonyPatch("__rpc_handler_638895557")]
        [HarmonyPrefix]
        [HarmonyWrapSafe]
        public static bool DamagePlayerFromOtherClientServerRpc(NetworkBehaviour target, FastBufferReader reader, __RpcParams rpcParams)
        {
            if (Check(rpcParams, out var player))
            {
                ByteUnpacker.ReadValueBitPacked(reader, out int damageAmount);
                reader.ReadValueSafe(out Vector3 hitDirection);
                ByteUnpacker.ReadValueBitPacked(reader, out int playerWhoHit);
                reader.Seek(0);
                LogInfo(player, "PlayerControllerB.DamagePlayerFromOtherClientServerRpc", $"damageAmount:{damageAmount}", $"hitDirection:{hitDirection}", $"playerWhoHit:{PlayerClientIdConvertName(playerWhoHit)}({playerWhoHit})");
                if (!IsFinite(hitDirection))
                {
                    LogInfo(player, "DamagePlayerFromOtherClientServerRpc rejected", "non-finite hitDirection");
                    return false;
                }
                var players = StartOfRound.Instance?.allPlayerScripts;
                if (playerWhoHit != -1 && (players == null || playerWhoHit < 0 || playerWhoHit >= players.Length || players[playerWhoHit] != player))
                {
                    LogInfo(player, "DamagePlayerFromOtherClientServerRpc rejected", $"spoofed playerWhoHit {playerWhoHit}");
                    return false;
                }
                var targetPlayer = target as PlayerControllerB;
                if (targetPlayer == null) return false;
                if (PluginConfig.DisableShipPvP != null && PluginConfig.DisableShipPvP.Value &&
                    (targetPlayer.isInHangarShipRoom || player.isInHangarShipRoom))
                {
                    LogInfo(player, "DamagePlayerFromOtherClientServerRpc rejected", "DisableShipPvP");
                    return false;
                }
                if (!CheckRateLimit(pvpRateLimits, GetPlayerKey(player), 5))
                {
                    LogInfo(player, "DamagePlayerFromOtherClientServerRpc rejected", "pvp rate limit");
                    return false;
                }
                return CheckDamage(targetPlayer, player, ref damageAmount);
            }
            else if (player == null)
            {
                return false;
            }
            return true;
        }

        [HarmonyPatch("__rpc_handler_2585603452")]
        [HarmonyPrefix]
        [HarmonyWrapSafe]
        public static bool HealServerRpc(NetworkBehaviour target, FastBufferReader reader, __RpcParams rpcParams)
        {
            if (Check(rpcParams, out var player))
            {
                if (target != player || player.isPlayerDead)
                {
                    LogInfo(player, "HealServerRpc rejected", $"target={target?.name} dead={player.isPlayerDead}");
                    return false;
                }
                LogInfo(player, "PlayerControllerB.HealServerRpc", $"health:{player.health}", "newHealth:20");
                player.health = 20;
            }
            else if (player == null)
            {
                return false;
            }
            return true;
        }

        [HarmonyPatch("__rpc_handler_1084949295")]
        [HarmonyPrefix]
        [HarmonyWrapSafe]
        public static bool DamagePlayerServerRpc(NetworkBehaviour target, FastBufferReader reader, __RpcParams rpcParams)
        {
            if (Check(rpcParams, out var player))
            {
                if (rpcs.ContainsKey("Hit"))
                {
                    rpcs["Hit"].Remove(player.playerClientId);
                }
                ByteUnpacker.ReadValueBitPacked(reader, out int damageNumber);
                ByteUnpacker.ReadValueBitPacked(reader, out int newHealthAmount);
                reader.Seek(0);
                LogInfo(player, "PlayerControllerB.DamagePlayerServerRpc", $"damageNumber:{damageNumber}", $"newHealthAmount:{newHealthAmount}");
                var targetPlayer = target as PlayerControllerB;
                if (targetPlayer == null || targetPlayer != player)
                {
                    LogInfo(player, "DamagePlayerServerRpc rejected", $"wrong target {targetPlayer?.playerUsername}");
                    return false;
                }
                if (PluginConfig.Health_Recover.Value && damageNumber < 0)
                {
                    string msg = locale.Msg_GetString("Health_Recover", new Dictionary<string, string>()
                    {
                        { "{player}", player.playerUsername },
                        { "{hp}", (damageNumber * -1).ToString() }
                    });
                    ShowMessage(msg);
                    if (PluginConfig.Health_Kick.Value)
                    {
                        KickPlayer(player);
                    }
                    return false;
                }
                return true;
            }
            else if (player == null)
            {
                return false;
            }
            return true;
        }
    }
}
