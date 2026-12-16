using HarmonyLib;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

using static AntiCheat.Patches.PatchHelper;

namespace AntiCheat.Patches
{
    [HarmonyPatch(typeof(EnemyAI))]
    [HarmonyWrapSafe]
    public static class EnemyAIControlPatch
    {
        private static bool CanNonOwnerSelfTakeover(EnemyAI enemy, GameNetcodeStuff.PlayerControllerB player)
        {
            if (enemy == null || player == null || player.isPlayerDead || enemy.isEnemyDead) return false;
            string typeName = enemy.GetType().Name;
            if (typeName == "DressGirlAI")
            {
                return true;
            }
            float distSq = (player.transform.position - enemy.transform.position).sqrMagnitude;
            if (typeName == "MouthDogAI") return distSq <= 3025f;
            if (typeName == "CaveDwellerAI" || typeName == "CadaverBloomAI" || typeName == "CrawlerAI" ||
                typeName == "PufferAI" || typeName == "PumaAI" || typeName == "RedLocustBees" ||
                typeName == "FlowermanAI" || typeName == "StingrayAI")
            {
                return distSq <= 900f;
            }
            return false;
        }

        [HarmonyPatch("__rpc_handler_2081148948")]
        [HarmonyPrefix]
        [HarmonyWrapSafe]
        public static bool SwitchToBehaviourServerRpc(NetworkBehaviour target, FastBufferReader reader, __RpcParams rpcParams)
        {
            if (Check(rpcParams, out var player))
            {
                ByteUnpacker.ReadValueBitPacked(reader, out int stateIndex);
                reader.Seek(0);
                var enemy = target as EnemyAI;
                if (enemy == null) return false;
                if (PluginConfig.Enemy.Value)
                {
                    if (stateIndex < 0 || (enemy.enemyBehaviourStates != null && stateIndex >= enemy.enemyBehaviourStates.Length))
                    {
                        LogInfo(player, "EnemyAI rejected invalid behaviour", $"state={stateIndex}");
                        return false;
                    }
                    if (target.OwnerClientId != GetSenderClientId(rpcParams))
                    {
                        LogInfo(player, "EnemyAI.SwitchToBehaviourServerRpc rejected", $"non-owner state={stateIndex} owner={target.OwnerClientId}");
                        ShowMessage(locale.Msg_GetString("Enemy_SwitchToBehaviour", new Dictionary<string, string>()
                        {
                            { "{player}", player.playerUsername }
                        }));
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

        /// <summary>
        /// Prefix EnemyAI.UpdateEnemyPositionRpc
        /// </summary>
        [HarmonyPatch("__rpc_handler_1277166335")]
        [HarmonyPrefix]
        [HarmonyWrapSafe]
        public static bool UpdateEnemyPositionServerRpc(NetworkBehaviour target, FastBufferReader reader, __RpcParams rpcParams)
        {
            if (!object.ReferenceEquals(reader, null))
            {
                reader.ReadValueSafe(out Vector3 newPos);
                reader.Seek(0);
                if (!IsFinite(newPos)) return false;
            }
            return AllowMovement(target, rpcParams);
        }

        private static bool AllowMovement(NetworkBehaviour target, __RpcParams rpcParams)
        {
            if (!Check(rpcParams, out var player)) return player != null;
            if (!PluginConfig.Enemy.Value || target.OwnerClientId == GetSenderClientId(rpcParams)) return true;
            // In-flight updates can arrive after ownership changes. Drop without penalizing the player.
            return false;
        }

        [HarmonyPatch("__rpc_handler_3079913705")]
        [HarmonyPrefix]
        [HarmonyWrapSafe]
        public static bool UpdateEnemyRotationServerRpc(NetworkBehaviour target, FastBufferReader reader, __RpcParams rpcParams)
        {
            return AllowMovement(target, rpcParams);
        }

        [HarmonyPatch(typeof(EnemyAI), "__rpc_handler_3587030867")]
        [HarmonyPrefix]
        [HarmonyWrapSafe]
        public static bool ChangeEnemyOwnerServerRpc(NetworkBehaviour target, FastBufferReader reader, __RpcParams rpcParams)
        {
            if (Check(rpcParams, out var player))
            {
                if (PluginConfig.Enemy.Value)
                {
                    ByteUnpacker.ReadValueBitPacked(reader, out ulong clientId);
                    reader.Seek(0);
                    if (!NetworkManager.Singleton.ConnectedClients.ContainsKey(clientId))
                    {
                        LogInfo(player, "EnemyAI rejected disconnected owner", $"client={clientId}");
                        return false;
                    }
                    ulong senderId = GetSenderClientId(rpcParams);
                    if (target.OwnerClientId != senderId)
                    {
                        var enemy = target as EnemyAI;
                        if (clientId != senderId || !CanNonOwnerSelfTakeover(enemy, player))
                        {
                            LogInfo(player, "EnemyAI.ChangeEnemyOwnerServerRpc rejected", $"non-owner steal target={enemy?.GetType().Name} requested={clientId} currentOwner={target.OwnerClientId}");
                            ShowMessage(locale.Msg_GetString("Enemy_ChangeOwnershipOfEnemy", new Dictionary<string, string>()
                            {
                                { "{player}", player.playerUsername }
                            }));
                            return false;
                        }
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
