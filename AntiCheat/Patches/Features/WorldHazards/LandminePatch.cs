using HarmonyLib;

using System;
using System.Collections.Generic;
using System.Linq;

using Unity.Netcode;

using UnityEngine;

namespace AntiCheat.Patches
{
    [HarmonyPatch(typeof(Landmine))]
    [HarmonyWrapSafe]
    public static class LandminePatch
    {
        private static readonly HashSet<int> LandMines = new HashSet<int>();
        private static readonly AccessTools.FieldRef<Landmine, bool> MineActivatedField =
            AccessTools.FieldRefAccess<Landmine, bool>("mineActivated");

        private const float MineTriggerDistance = 5f;

        [HarmonyPrefix]
        [HarmonyPatch("OnTriggerExit")]
        public static bool TriggerMineOnLocalClientByExiting(Landmine __instance, Collider other)
        {
            if (!StartOfRound.Instance.IsHost ||
                __instance.hasExploded ||
                !__instance.gameObject.activeSelf ||
                !MineActivatedField(__instance))
            {
                return true;
            }

            lock (LandMines)
            {
                LandMines.Add(__instance.GetInstanceID());
            }

            return true;
        }

        [HarmonyPrefix]
        [HarmonyPatch("SpawnExplosion")]
        public static void SpawnExplosion(Vector3 explosionPosition)
        {
            AntiCheatPlugin.LogInfo($"Landmine.SpawnExplosion -> {explosionPosition}");

            DateTime cutoff = DateTime.Now.AddSeconds(-10);
            PatchHelper.explosions.RemoveAll(x => x.CreateDateTime <= cutoff);

            PatchHelper.explosions.Add(new PatchHelper.ExplosionData
            {
                ExplosionPostion = explosionPosition,
                CalledClient = new List<ulong>(),
                CreateDateTime = DateTime.Now,
            });
        }

        [HarmonyPatch("__rpc_handler_3032666565")]
        [HarmonyPrefix]
        public static bool ExplodeMineServerRpc(NetworkBehaviour target, FastBufferReader reader, __RpcParams rpcParams)
        {
            if (!PluginConfig.Landmine.Enable)
            {
                return true;
            }

            if (!PatchHelper.Check(rpcParams, out var player))
            {
                return player != null;
            }

            var landmine = (Landmine)target;
            var instanceId = landmine.GetInstanceID();

            lock (LandMines)
            {
                if (LandMines.Contains(instanceId) || landmine.hasExploded)
                {
                    return true;
                }
            }

            const float triggerDistanceSq = MineTriggerDistance * MineTriggerDistance;
            var minePos = landmine.transform.position;
            bool wasNearMine = (player.transform.position - minePos).sqrMagnitude < triggerDistanceSq;
            if (!wasNearMine && PatchHelper.recentPlayerPositions.TryGetValue(PatchHelper.GetPlayerKey(player), out var positions))
            {
                foreach (var entry in positions)
                {
                    if ((entry.pos - minePos).sqrMagnitude < triggerDistanceSq)
                    {
                        wasNearMine = true;
                        break;
                    }
                }
            }
            if (!wasNearMine)
            {
                AntiCheatPlugin.ShowMessage(
                    PatchHelper.locale.Msg_GetString(
                        "Landmine",
                        new Dictionary<string, string>
                        {
                            ["{player}"] = player.playerUsername,
                        }));

                if (PluginConfig.Landmine.Kick)
                {
                    PatchHelper.KickPlayer(player);
                }
                return false;
            }

            return true;
        }

        [HarmonyPatch("__rpc_handler_4224840819")]
        [HarmonyPrefix]
        public static bool PressMineServerRpc(NetworkBehaviour target, FastBufferReader reader, __RpcParams rpcParams)
        {
            if (!PluginConfig.Landmine.Enable) return true;
            if (!PatchHelper.Check(rpcParams, out var player)) return player != null;
            var landmine = target as Landmine;
            if (landmine == null) return false;
            float dist = Vector3.Distance(player.transform.position, landmine.transform.position);
            if (player.isPlayerDead || dist > 6f)
            {
                PatchHelper.LogInfo(player, "Landmine.PressMineServerRpc rejected", $"dead={player.isPlayerDead} dist={dist:F1}");
                return false;
            }
            return true;
        }

        [HarmonyPatch("__rpc_handler_2763604698")]
        [HarmonyPrefix]
        public static bool ToggleMineServerRpc(NetworkBehaviour target, FastBufferReader reader, __RpcParams rpcParams)
        {
            if (!PatchHelper.Check(rpcParams, out var player)) return player != null;
            if (PluginConfig.RemoteTerminal.Enable &&
                !PatchHelper.CheckRemoteTerminal(player, "Landmine.ToggleMineServerRpc"))
            {
                return false;
            }
            return true;
        }
    }
}
