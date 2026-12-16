using GameNetcodeStuff;

using HarmonyLib;

using System;
using System.Collections.Generic;
using System.Linq;

using Unity.Netcode;
using UnityEngine;

using static AntiCheat.Patches.PatchHelper;

namespace AntiCheat.Patches
{
    [HarmonyPatch(typeof(EnemyAI))]
    [HarmonyWrapSafe]
    public static class EnemyAICombatPatch
    {
        [HarmonyPatch("HitEnemyOnLocalClient")]
        [HarmonyPrefix]
        [HarmonyWrapSafe]
        public static void HitEnemyOnLocalClient(EnemyAI __instance, int force, Vector3 hitDirection, PlayerControllerB playerWhoHit, bool playHitSFX, int hitID)
        {
            if (StartOfRound.Instance.localPlayerController.IsHost)
            {
                float now = Time.realtimeSinceStartup;
                if (bypassHit.Count > 32)
                {
                    bypassHit.RemoveAll(x => now - x.CreatedTime > 15f);
                    if (bypassHit.Count > 64)
                    {
                        bypassHit.RemoveRange(0, bypassHit.Count - 64);
                    }
                }
                bypassHit.Add(new HitData()
                {
                    EnemyInstanceId = __instance.GetInstanceID(),
                    force = force,
                    CreatedTime = now,
                    CalledClient = new List<ulong>()
                });
            }
        }

        [HarmonyPatch(typeof(EnemyAI), "__rpc_handler_3538577804")]
        [HarmonyPrefix]
        [HarmonyWrapSafe]
        public static bool HitEnemyServerRpc(NetworkBehaviour target, FastBufferReader reader, __RpcParams rpcParams)
        {
            if (!Check(rpcParams, out var player))
            {
                return player != null;
            }
            ByteUnpacker.ReadValueBitPacked(reader, out int force);
            ByteUnpacker.ReadValueBitPacked(reader, out int playerWhoHit);
            reader.ReadValueSafe(out bool playHitSFX, default);
            reader.Seek(0);
            var enemy = target as EnemyAI;
            if (enemy == null) return false;
            if (AntiCheatPlugin.IsLogEnabled)
            {
                LogInfo(player, $"({enemy.enemyType.enemyName})EnemyAI.HitEnemyServerRpc", $"EnemyId:{enemy.GetInstanceID()}", $"HP:{enemy.enemyHP}", $"force:{force}", $"playerWhoHit:{PlayerClientIdConvertName(playerWhoHit)}({playerWhoHit})");
            }
            if (player.isHostPlayerObject)
            {
                return true;
            }
            var players = StartOfRound.Instance?.allPlayerScripts;
            if (playerWhoHit != -1 && (players == null || playerWhoHit < 0 || playerWhoHit >= players.Length || players[playerWhoHit] != player))
            {
                LogInfo(player, "HitEnemyServerRpc rejected", $"spoofed playerWhoHit:{playerWhoHit}");
                return false;
            }
            VehicleController vehicleController = GetVehicleController();
            if (vehicleController != null)
            {
                PlayerControllerB currentDriver = vehicleController.currentDriver;
                if (force == 2 && currentDriver != null && currentDriver.playerClientId == player.playerClientId)
                {
                    lastDriver = currentDriver;
                    return true;
                }
                if (force == 2 && currentDriver == null && lastDriver != null && lastDriver.playerClientId == player.playerClientId)
                {
                    return true;
                }
            }
            foreach (var item in bypassHit)
            {
                if (item.EnemyInstanceId == enemy.GetInstanceID() &&
                    item.force == force &&
                    !item.CalledClient.Contains(player.playerClientId))
                {
                    LogInfo($"{enemy.GetInstanceID()} bypass|playerClientId:{player.playerClientId}");
                    item.CalledClient.Add(player.playerClientId);
                    return true;
                }
            }
            if (PluginConfig.Shovel.Value)
            {
                ulong key = GetPlayerKey(player);
                if (jcs.Contains(key))
                {
                    return false;
                }
                var heldItem = GetCurrentSlotItem(player);
                if (force == 6 && playerWhoHit == -1)
                {
                    LogInfo($"force = 6||enemyPostion:{enemy.transform.position}");
                    DateTime cutoff = DateTime.Now.AddSeconds(-10);
                    explosions.RemoveAll(x => x.CreateDateTime <= cutoff);
                    for (int i = explosions.Count - 1; i >= 0; i--)
                    {
                        var explosion = explosions[i];
                        if (explosion.CalledClient.Contains(key))
                        {
                            continue;
                        }
                        float explosionDistSq = (explosion.ExplosionPostion - enemy.transform.position).sqrMagnitude;
                        if (AntiCheatPlugin.IsLogEnabled)
                        {
                            LogInfo($"ExplosionPostion:{explosion.ExplosionPostion}||Distance:{Mathf.Sqrt(explosionDistSq)}");
                        }
                        if (explosionDistSq < 36f)
                        {
                            explosion.CalledClient.Add(key);
                            return true;
                        }
                    }
                    LogInfo(player, "HitEnemyServerRpc rejected", "unmatched fake explosion force=6");
                    ShowMessage(locale.Msg_GetString("Shovel6", new Dictionary<string, string>()
                    {
                        { "{player}", player.playerUsername },
                        { "{enemyName}", enemy.enemyType.enemyName },
                        { "{damageAmount}", force.ToString() }
                    }));
                    if (PluginConfig.Shovel2.Value) KickPlayer(player);
                    return false;
                }
                if (heldItem != null && (isShovel(heldItem) || isKnife(heldItem)))
                {
                    float distSq = (player.transform.position - enemy.transform.position).sqrMagnitude;
                    if (force != 1 || distSq > 225f)
                    {
                        ShowMessage(locale.Msg_GetString("Shovel4", new Dictionary<string, string>()
                        {
                            { "{player}", player.playerUsername },
                            { "{enemyName}", enemy.enemyType.enemyName },
                            { "{damageAmount}", force.ToString() },
                            { "{item}", isShovel(heldItem) ? locale.Item_GetString("Shovel") : locale.Item_GetString("Knife") }
                        }));
                        jcs.Add(key);
                        if (PluginConfig.Shovel2.Value) KickPlayer(player);
                        return false;
                    }
                    return true;
                }
                if (heldItem != null && isGun(heldItem))
                {
                    float distSq = (player.transform.position - enemy.transform.position).sqrMagnitude;
                    if (force <= 0 || force > 5 || distSq > 2025f)
                    {
                        ShowMessage(locale.Msg_GetString("Shovel4", new Dictionary<string, string>()
                        {
                            { "{player}", player.playerUsername },
                            { "{enemyName}", enemy.enemyType.enemyName },
                            { "{damageAmount}", force.ToString() },
                            { "{item}", locale.Item_GetString("Shotgun") }
                        }));
                        jcs.Add(key);
                        if (PluginConfig.Shovel2.Value) KickPlayer(player);
                        return false;
                    }
                    return true;
                }
                // Empty-handed or holding a non-weapon item
                if (ClingTime.TryGetValue(key, out var clingAt) && clingAt.AddSeconds(5) > DateTime.Now && force == 1)
                {
                    return true;
                }
                if (HasInventoryWeapon(player, includeKnife: true) && force == 1 &&
                    (player.transform.position - enemy.transform.position).sqrMagnitude <= 225f)
                {
                    return true;
                }
                ShowMessage(locale.Msg_GetString("Shovel6", new Dictionary<string, string>()
                {
                    { "{player}", player.playerUsername },
                    { "{enemyName}", enemy.enemyType.enemyName },
                    { "{damageAmount}", force.ToString() }
                }));
                if (!PluginConfig.Shovel3.Value)
                {
                    jcs.Add(key);
                    if (PluginConfig.Shovel2.Value) KickPlayer(player);
                }
                return false;
            }

            return true;
        }
    }
}
