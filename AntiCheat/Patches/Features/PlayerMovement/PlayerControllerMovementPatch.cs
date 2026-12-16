using GameNetcodeStuff;

using HarmonyLib;

using System.Collections.Generic;
using System.Linq;

using Unity.Netcode;
using UnityEngine;

using static AntiCheat.Patches.PatchHelper;

namespace AntiCheat.Patches
{
    [HarmonyPatch(typeof(PlayerControllerB))]
    [HarmonyWrapSafe]
    public static class PlayerControllerMovementPatch
    {
        private static readonly Dictionary<ulong, float> _lastPositionSampleTime = new Dictionary<ulong, float>(16);

        internal static void Reset() => _lastPositionSampleTime.Clear();

        [HarmonyPatch(typeof(PlayerControllerB), "__rpc_handler_890924887")]
        [HarmonyPrefix]
        [HarmonyWrapSafe]
        public static bool UpdatePlayerPositionServerRpc(NetworkBehaviour target, FastBufferReader reader, __RpcParams rpcParams)
        {
            reader.ReadValueSafe(out Vector3 newPos);
            reader.Seek(0);
            if (Check(rpcParams, out var player))
            {
                if (target != player || !IsFinite(newPos))
                {
                    LogInfo(player, "PlayerControllerB.UpdatePlayerPositionRpc rejected", $"non-finite/wrong target pos={newPos}");
                    if (PluginConfig.Invisibility.Value)
                    {
                        ShowMessage(locale.Msg_GetString("Invisibility", new Dictionary<string, string>()
                        {
                            { "{player}", player.playerUsername },
                            { "{player_position}", newPos.ToString() }
                        }));
                        if (PluginConfig.Invisibility2.Value) KickPlayer(player);
                    }
                    return false;
                }
                if (PluginConfig.Invisibility.Value)
                {
                    var currentLevel = StartOfRound.Instance.currentLevel;
                    if (currentLevel != null && currentLevel.spawnEnemiesAndScrap)
                    {
                        ulong key = GetPlayerKey(player);
                        float now = Time.time;
                        if (!_lastPositionSampleTime.TryGetValue(key, out float lastSample) || now - lastSample >= 0.1f || now < lastSample)
                        {
                            _lastPositionSampleTime[key] = now;
                            if (!recentPlayerPositions.TryGetValue(key, out var history))
                            {
                                history = new Queue<(Vector3, float)>(32);
                                recentPlayerPositions[key] = history;
                            }
                            while (history.Count > 0 && (now - history.Peek().time > 5f || history.Count >= 64))
                            {
                                history.Dequeue();
                            }
                            history.Enqueue((newPos, now));
                        }
                    }
                    var oldPos = player.serverPlayerPosition;
                    if (player.teleportedLastFrame)
                    {
                        return true;
                    }
                    if ((oldPos - newPos).sqrMagnitude > 10000f && newPos.sqrMagnitude > 100f)
                    {
                        ShowMessage(locale.Msg_GetString("Invisibility", new Dictionary<string, string>()
                        {
                            { "{player}", player.playerUsername },
                            { "{player_position}", newPos.ToString() }
                        }));
                        if (PluginConfig.Invisibility2.Value)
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
