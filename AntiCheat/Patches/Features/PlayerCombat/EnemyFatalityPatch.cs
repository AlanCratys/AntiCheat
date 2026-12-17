using GameNetcodeStuff;
using HarmonyLib;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using static AntiCheat.Patches.PatchHelper;

namespace AntiCheat.Patches
{
    /// <summary>
    /// Guards all V81 RequireOwnership=false enemy fatality, grab, hit, and explosion ServerRpcs
    /// against remote cross-player /fatality and explosion spoofing (e.g. lc-hax).
    /// </summary>
    [HarmonyWrapSafe]
    public static class EnemyFatalityPatch
    {
        private static bool CheckNoArgEnemyAttack(NetworkBehaviour target, __RpcParams rpcParams, string call, float maxDist = 20f)
        {
            if (!Check(rpcParams, out var player))
            {
                return player != null;
            }
            var enemy = target as EnemyAI;
            if (enemy == null || enemy.isEnemyDead || player.isPlayerDead)
            {
                LogInfo(player, $"{call} rejected", "dead enemy/player");
                return false;
            }
            float distSq = (player.transform.position - enemy.transform.position).sqrMagnitude;
            if (distSq > maxDist * maxDist)
            {
                if (AntiCheatPlugin.IsLogEnabled)
                {
                    LogInfo(player, $"{call} rejected", $"dist={Mathf.Sqrt(distSq):F1}");
                }
                if (PluginConfig.Enemy.Value)
                {
                    ShowMessage(locale.Msg_GetString("Enemy_SwitchToBehaviour", new Dictionary<string, string>
                    {
                        { "{player}", player.playerUsername }
                    }));
                }
                return false;
            }
            return true;
        }

        [HarmonyPatch(typeof(FlowermanAI), "__rpc_handler_2920701539")]
        [HarmonyPrefix]
        public static bool FlowermanKill(NetworkBehaviour target, FastBufferReader reader, __RpcParams rpcParams)
            => KillPlayerServerRpc(target, reader, rpcParams, "FlowermanAI.KillPlayerAnimationServerRpc");

        [HarmonyPatch(typeof(ForestGiantAI), "__rpc_handler_2965927486")]
        [HarmonyPrefix]
        public static bool ForestGiantGrab(NetworkBehaviour target, FastBufferReader reader, __RpcParams rpcParams)
            => KillPlayerServerRpc(target, reader, rpcParams, "ForestGiantAI.GrabPlayerServerRpc");

        [HarmonyPatch(typeof(MaskedPlayerEnemy), "__rpc_handler_3192502457")]
        [HarmonyPrefix]
        public static bool MaskedKill(NetworkBehaviour target, FastBufferReader reader, __RpcParams rpcParams)
            => KillPlayerServerRpc(target, reader, rpcParams, "MaskedPlayerEnemy.KillPlayerAnimationServerRpc");

        // V81 calls this on the host after KillPlayer, never on the cancelled animation path.
        [HarmonyPatch(typeof(MaskedPlayerEnemy), "CreateMimicClientRpc")]
        [HarmonyPrefix]
        [HarmonyWrapSafe]
        public static void MaskedKillCompleted(MaskedPlayerEnemy __instance, int playerKilled)
        {
            if (!__instance.IsHost || playerKilled < 0) return;
            var victim = __instance.inSpecialAnimationWithPlayer;
            if (victim == null || victim.playerClientId != (ulong)playerKilled || victim.IsOwner) return;
            BeginDeathCheck(victim);
        }

        // V81's giant clears its own victim field immediately before calling KillPlayer.
        // The player's animation reference still identifies the executing enemy.
        [HarmonyPatch(typeof(PlayerControllerB), nameof(PlayerControllerB.KillPlayer))]
        [HarmonyPrefix]
        [HarmonyWrapSafe]
        public static void HostObservedKill(PlayerControllerB __instance, CauseOfDeath causeOfDeath)
        {
            if (!__instance.IsHost || __instance.IsOwner || __instance.isPlayerDead) return;
            var enemy = __instance.inAnimationWithEnemy;
            if (enemy == null || enemy.isEnemyDead) return;
            if ((enemy is ForestGiantAI && causeOfDeath == CauseOfDeath.Crushing) ||
                enemy is FlowermanAI || enemy is RadMechAI || enemy is MouthDogAI)
                BeginDeathCheck(__instance);
        }

        [HarmonyPatch(typeof(MouthDogAI), "__rpc_handler_998670557")]
        [HarmonyPrefix]
        public static bool MouthDogKill(NetworkBehaviour target, FastBufferReader reader, __RpcParams rpcParams)
            => KillPlayerServerRpc(target, reader, rpcParams, "MouthDogAI.KillPlayerServerRpc");

        [HarmonyPatch(typeof(BaboonBirdAI), "__rpc_handler_2476579270")]
        [HarmonyPrefix]
        public static bool BaboonStab(NetworkBehaviour target, FastBufferReader reader, __RpcParams rpcParams)
            => KillPlayerServerRpc(target, reader, rpcParams, "BaboonBirdAI.StabPlayerDeathAnimServerRpc");

        [HarmonyPatch(typeof(BlobAI), "__rpc_handler_3848306567")]
        [HarmonyPrefix]
        public static bool BlobSlimeKill(NetworkBehaviour target, FastBufferReader reader, __RpcParams rpcParams)
            => KillPlayerServerRpc(target, reader, rpcParams, "BlobAI.SlimeKillPlayerEffectServerRpc");

        [HarmonyPatch(typeof(BushWolfEnemy), "__rpc_handler_3798199556")]
        [HarmonyPrefix]
        public static bool BushWolfKill(NetworkBehaviour target, FastBufferReader reader, __RpcParams rpcParams)
            => KillPlayerServerRpc(target, reader, rpcParams, "BushWolfEnemy.DoKillPlayerAnimationServerRpc");

        [HarmonyPatch(typeof(ButlerEnemyAI), "__rpc_handler_939171591")]
        [HarmonyPrefix]
        public static bool ButlerStab(NetworkBehaviour target, FastBufferReader reader, __RpcParams rpcParams)
            => KillPlayerServerRpc(target, reader, rpcParams, "ButlerEnemyAI.StabPlayerServerRpc");

        [HarmonyPatch(typeof(CaveDwellerAI), "__rpc_handler_3591556954")]
        [HarmonyPrefix]
        public static bool CaveDwellerKill(NetworkBehaviour target, FastBufferReader reader, __RpcParams rpcParams)
            => KillPlayerServerRpc(target, reader, rpcParams, "CaveDwellerAI.KillPlayerAnimationServerRpc");

        [HarmonyPatch(typeof(CrawlerAI), "__rpc_handler_3352518565")]
        [HarmonyPrefix]
        public static bool CrawlerHit(NetworkBehaviour target, FastBufferReader reader, __RpcParams rpcParams)
            => KillPlayerServerRpc(target, reader, rpcParams, "CrawlerAI.HitPlayerServerRpc");

        [HarmonyPatch(typeof(FlowerSnakeEnemy), "__rpc_handler_963676545")]
        [HarmonyPrefix]
        public static bool FlowerSnakeHit(NetworkBehaviour target, FastBufferReader reader, __RpcParams rpcParams)
            => KillPlayerServerRpc(target, reader, rpcParams, "FlowerSnakeEnemy.FSHitPlayerServerRpc");

        [HarmonyPatch(typeof(PufferAI), "__rpc_handler_3361827964")]
        [HarmonyPrefix]
        public static bool PufferBite(NetworkBehaviour target, FastBufferReader reader, __RpcParams rpcParams)
            => KillPlayerServerRpc(target, reader, rpcParams, "PufferAI.BitePlayerServerRpc");

        [HarmonyPatch(typeof(RadMechAI), "__rpc_handler_3707286996")]
        [HarmonyPrefix]
        public static bool RadMechGrab(NetworkBehaviour target, FastBufferReader reader, __RpcParams rpcParams)
            => KillPlayerServerRpc(target, reader, rpcParams, "RadMechAI.GrabPlayerServerRpc");

        [HarmonyPatch(typeof(SandSpiderAI), "__rpc_handler_1418960684")]
        [HarmonyPrefix]
        public static bool SandSpiderHit(NetworkBehaviour target, FastBufferReader reader, __RpcParams rpcParams)
            => KillPlayerServerRpc(target, reader, rpcParams, "SandSpiderAI.HitPlayerServerRpc");

        [HarmonyPatch(typeof(ClaySurgeonAI), "__rpc_handler_4262444463")]
        [HarmonyPrefix]
        public static bool ClaySurgeonKill(NetworkBehaviour target, FastBufferReader reader, __RpcParams rpcParams)
            => CheckNoArgEnemyAttack(target, rpcParams, "ClaySurgeonAI.KillPlayerServerRpc");

        [HarmonyPatch(typeof(HoarderBugAI), "__rpc_handler_1884379629")]
        [HarmonyPrefix]
        public static bool HoarderBugHit(NetworkBehaviour target, FastBufferReader reader, __RpcParams rpcParams)
            => CheckNoArgEnemyAttack(target, rpcParams, "HoarderBugAI.HitPlayerServerRpc");

        [HarmonyPatch(typeof(StingrayAI), "__rpc_handler_746352033")]
        [HarmonyPrefix]
        public static bool StingraySpit(NetworkBehaviour target, FastBufferReader reader, __RpcParams rpcParams)
        {
            if (!Check(rpcParams, out var player)) return player != null;
            ByteUnpacker.ReadValueBitPacked(reader, out int playerId);
            reader.Seek(0);
            var enemy = target as EnemyAI;
            var players = StartOfRound.Instance?.allPlayerScripts;
            if (enemy == null || enemy.isEnemyDead || players == null || playerId < 0 || playerId >= players.Length)
                return false;
            var victim = players[playerId];
            bool isSelf = victim == player;
            bool isOwner = enemy.OwnerClientId == GetSenderClientId(rpcParams);
            if ((!isSelf && !isOwner) || victim == null || (victim.transform.position - enemy.transform.position).sqrMagnitude > 625f)
            {
                LogInfo(player, "StingrayAI.ShowSpitOnPlayerServerRpc rejected", $"victim={playerId}");
                return false;
            }
            return true;
        }

        [HarmonyPatch(typeof(RadMechAI), "__rpc_handler_4127084456")]
        [HarmonyPrefix]
        public static bool RadMechExplosion(NetworkBehaviour target, FastBufferReader reader, __RpcParams rpcParams)
        {
            if (!Check(rpcParams, out var player)) return player != null;
            reader.ReadValueSafe(out Vector3 pos);
            reader.ReadValueSafe(out Vector3 rot);
            reader.Seek(0);
            var enemy = target as EnemyAI;
            if (enemy == null || enemy.isEnemyDead || !IsFinite(pos) || !IsFinite(rot) || enemy.OwnerClientId != GetSenderClientId(rpcParams))
            {
                LogInfo(player, "RadMechAI.SetExplosionServerRpc rejected", $"owner={enemy?.OwnerClientId}");
                if (PluginConfig.Enemy.Value)
                {
                    ShowMessage(locale.Msg_GetString("Enemy_SwitchToBehaviour", new Dictionary<string, string>
                    {
                        { "{player}", player.playerUsername }
                    }));
                }
                return false;
            }
            return true;
        }

        [HarmonyPatch(typeof(GiantKiwiAI), "__rpc_handler_3238921108")]
        [HarmonyPrefix]
        public static bool GiantKiwiExplosion(NetworkBehaviour target, FastBufferReader reader, __RpcParams rpcParams)
        {
            if (!Check(rpcParams, out var player)) return player != null;
            reader.ReadValueSafe(out Vector3 pos);
            reader.ReadValueSafe(out Quaternion rot);
            ByteUnpacker.ReadValueBitPacked(reader, out int playerWhoSent);
            ByteUnpacker.ReadValueBitPacked(reader, out int deactivateBody);
            reader.Seek(0);
            var enemy = target as EnemyAI;
            if (enemy == null || enemy.isEnemyDead || enemy.currentBehaviourStateIndex == 0 ||
                !IsFinite(pos) || !IsFinite(rot) || playerWhoSent != (int)player.playerClientId)
            {
                LogInfo(player, "GiantKiwiAI.SpawnExplosionAtPlayerBodyServerRpc rejected", $"sent={playerWhoSent} state={enemy?.currentBehaviourStateIndex ?? -1}");
                return false;
            }
            if (enemy.OwnerClientId != GetSenderClientId(rpcParams) && (pos - player.transform.position).sqrMagnitude > 625f)
            {
                LogInfo(player, "GiantKiwiAI.SpawnExplosionAtPlayerBodyServerRpc rejected", "far non-owner");
                return false;
            }
            return true;
        }

        [HarmonyPatch(typeof(SandSpiderAI), "__rpc_handler_3159704048")]
        [HarmonyPrefix]
        public static bool SpawnWebTrapServerRpc(NetworkBehaviour target, FastBufferReader reader, __RpcParams rpcParams)
        {
            if (!Check(rpcParams, out var player)) return player != null;
            if (PluginConfig.SpawnWebTrap.Value)
            {
                reader.ReadValueSafe(out Vector3 startPos);
                reader.ReadValueSafe(out Vector3 endPos);
                reader.Seek(0);
                var spider = target as SandSpiderAI;
                if (spider == null || spider.isEnemyDead || !IsFinite(startPos) || !IsFinite(endPos) ||
                    target.OwnerClientId != GetSenderClientId(rpcParams) ||
                    (spider.webTraps != null && spider.webTraps.Count >= 12))
                {
                    LogInfo(player, "SandSpiderAI.SpawnWebTrapServerRpc rejected", $"owner={target.OwnerClientId} webs={spider?.webTraps?.Count}");
                    ShowMessage(locale.Msg_GetString("Enemy_SwitchToBehaviour", new Dictionary<string, string>()
                    {
                        { "{player}", player.playerUsername }
                    }));
                    if (PluginConfig.SpawnWebTrap2.Value) KickPlayer(player);
                    return false;
                }
            }
            return true;
        }
    }
}
