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
        private static float nextStateDiagnostic;
        private static float nextDogDiagnostic;
        private static float nextGirlDiagnostic;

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
                        // Ownership is checked on receipt. An in-flight transition is not
                        // proof of cheating. Drop it like stale movement and log locally.
                        float now = Time.unscaledTime;
                        if (now >= nextStateDiagnostic)
                        {
                            nextStateDiagnostic = now + 1f;
                            LogInfo(player, "EnemyAI.SwitchToBehaviourServerRpc ignored",
                                $"ownership mismatch enemy={enemy.GetType().Name} current={enemy.currentBehaviourStateIndex} requested={stateIndex} owner={target.OwnerClientId}");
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
                        // ChoosePlayerToHaunt and Update request the haunted client,
                        // who can differ from both the sender and the previous owner.
                        if (enemy is DressGirlAI girl && clientId != senderId)
                        {
                            var haunted = girl.hauntingPlayer;
                            if (!girl.isEnemyDead && haunted != null && haunted.isPlayerControlled &&
                                !haunted.isPlayerDead && haunted.actualClientId == clientId) return true;
                            if (Time.unscaledTime >= nextGirlDiagnostic && AntiCheatPlugin.IsLogEnabled)
                            {
                                nextGirlDiagnostic = Time.unscaledTime + 5f;
                                LogInfo(player, "DressGirlAI ownership ignored", "host target mismatch");
                            }
                            return false;
                        }
                        if (clientId != senderId || !CanNonOwnerSelfTakeover(enemy, player))
                        {
                            // Noise, lunges and chase can independently request local ownership.
                            // Keep the distance guard, but a stale self-request isn't proof of abuse.
                            if (enemy is MouthDogAI)
                            {
                                if (Time.unscaledTime >= nextDogDiagnostic && AntiCheatPlugin.IsLogEnabled)
                                {
                                    nextDogDiagnostic = Time.unscaledTime + 5f;
                                    LogInfo(player, "MouthDogAI ownership ignored",
                                        $"self={clientId == senderId} distance={Vector3.Distance(player.transform.position, enemy.transform.position):F1} playerDead={player.isPlayerDead} enemyDead={enemy.isEnemyDead}");
                                }
                                return false;
                            }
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
