using AntiCheat.Utils;
using HarmonyLib;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using static AntiCheat.Patches.PatchHelper;

namespace AntiCheat.Patches
{
    /// <summary>
    /// Guards ship systems, world hazards, Cruiser vehicle, and audio ServerRpcs against
    /// remote griefing & spam attacks (lc-hax /horn, /door, /noise, /explode, /cruiser, etc.).
    /// </summary>
    [HarmonyWrapSafe]
    public static class WorldGriefGuardPatch
    {
        private static bool IsNearShip(GameNetcodeStuff.PlayerControllerB player, float margin = 12f)
        {
            if (player == null || player.isPlayerDead) return false;
            if (player.isInHangarShipRoom) return true;
            var bounds = StartOfRound.Instance?.shipInnerRoomBounds;
            if (bounds != null)
            {
                Vector3 closest = bounds.bounds.ClosestPoint(player.transform.position);
                return (player.transform.position - closest).sqrMagnitude <= margin * margin;
            }
            return true;
        }

        [HarmonyPatch(typeof(ShipAlarmCord), "__rpc_handler_504098657")]
        [HarmonyPrefix]
        public static bool PullCordServerRpc(NetworkBehaviour target, FastBufferReader reader, __RpcParams rpcParams)
        {
            if (!Check(rpcParams, out var player)) return player != null;
            ByteUnpacker.ReadValueBitPacked(reader, out int playerPulling);
            reader.Seek(0);
            var cord = target as ShipAlarmCord;
            if (cord == null || player.isPlayerDead || playerPulling != (int)player.playerClientId ||
                (player.transform.position - cord.transform.position).sqrMagnitude > 64f)
            {
                LogInfo(player, "ShipAlarmCord.PullCordServerRpc rejected", $"puller={playerPulling}");
                return false;
            }
            if (!CooldownManager.CheckCooldown("ShipHorn", player))
            {
                LogInfo(player, "ShipAlarmCord.PullCordServerRpc rejected", "cooldown");
                return false;
            }
            return true;
        }

        [HarmonyPatch(typeof(ShipAlarmCord), "__rpc_handler_967408504")]
        [HarmonyPrefix]
        public static bool StopPullingCordServerRpc(NetworkBehaviour target, FastBufferReader reader, __RpcParams rpcParams)
        {
            if (!Check(rpcParams, out var player)) return player != null;
            ByteUnpacker.ReadValueBitPacked(reader, out int playerPulling);
            reader.Seek(0);
            if (playerPulling != (int)player.playerClientId)
            {
                LogInfo(player, "ShipAlarmCord.StopPullingCordServerRpc rejected", $"puller={playerPulling}");
                return false;
            }
            return true;
        }

        [HarmonyPatch(typeof(StartOfRound), "__rpc_handler_430165634")]
        [HarmonyPrefix]
        public static bool SetDoorsClosedServerRpc(NetworkBehaviour target, FastBufferReader reader, __RpcParams rpcParams)
        {
            if (!Check(rpcParams, out var player)) return player != null;
            if (!IsNearShip(player, 10f))
            {
                LogInfo(player, "StartOfRound.SetDoorsClosedServerRpc rejected", "far/dead");
                return false;
            }
            if (!CooldownManager.CheckCooldown("ShipDoor", player))
            {
                LogInfo(player, "StartOfRound.SetDoorsClosedServerRpc rejected", "cooldown");
                return false;
            }
            return true;
        }

        [HarmonyPatch(typeof(StartOfRound), "__rpc_handler_3212216718")]
        [HarmonyPrefix]
        public static bool SetMagnetOnServerRpc(NetworkBehaviour target, FastBufferReader reader, __RpcParams rpcParams)
        {
            if (!Check(rpcParams, out var player)) return player != null;
            reader.ReadValueSafe(out bool on, default);
            reader.Seek(0);
            if (StartOfRound.Instance != null && StartOfRound.Instance.inShipPhase && !on)
            {
                LogInfo(player, "StartOfRound.SetMagnetOnServerRpc rejected", "magnet off in space");
                return false;
            }
            if (!(on && AntiCheatPlugin.IsPluginInstalled("DarthLilo.MagnetLock")) && !IsNearShip(player, 10f))
            {
                LogInfo(player, "StartOfRound.SetMagnetOnServerRpc rejected", "far/dead");
                return false;
            }
            if (!CooldownManager.CheckCooldown("ShipDoor", player))
            {
                LogInfo(player, "StartOfRound.SetMagnetOnServerRpc rejected", "cooldown");
                return false;
            }
            return true;
        }

        [HarmonyPatch(typeof(SpikeRoofTrap), "__rpc_handler_4061245259")]
        [HarmonyPrefix]
        public static bool SpikeTrapSlamServerRpc(NetworkBehaviour target, FastBufferReader reader, __RpcParams rpcParams)
        {
            if (!Check(rpcParams, out var player)) return player != null;
            ByteUnpacker.ReadValueBitPacked(reader, out int playerWhoTriggered);
            reader.Seek(0);
            var trap = target as SpikeRoofTrap;
            if (trap == null || player.isPlayerDead ||
                (playerWhoTriggered != -1 && playerWhoTriggered != (int)player.playerClientId) ||
                (player.transform.position - trap.transform.position).sqrMagnitude > 144f)
            {
                LogInfo(player, "SpikeRoofTrap.SpikeTrapSlamServerRpc rejected", $"who={playerWhoTriggered}");
                return false;
            }
            return true;
        }

        [HarmonyPatch(typeof(SpikeRoofTrap), "__rpc_handler_1039429333")]
        [HarmonyPrefix]
        public static bool ToggleSpikesServerRpc(NetworkBehaviour target, FastBufferReader reader, __RpcParams rpcParams)
        {
            if (!Check(rpcParams, out var player)) return player != null;
            if (PluginConfig.RemoteTerminal.Enable && !CheckRemoteTerminal(player, "SpikeRoofTrap.ToggleSpikesServerRpc"))
            {
                return false;
            }
            return true;
        }

        [HarmonyPatch(typeof(BridgeTriggerType2), "__rpc_handler_1248555425")]
        [HarmonyPrefix]
        public static bool AddToBridgeInstabilityServerRpc(NetworkBehaviour target, FastBufferReader reader, __RpcParams rpcParams)
        {
            if (!Check(rpcParams, out var player)) return player != null;
            var bridge = target as BridgeTriggerType2;
            if (bridge == null || player.isPlayerDead || (player.transform.position - bridge.transform.position).sqrMagnitude > 400f)
            {
                LogInfo(player, "BridgeTriggerType2.AddToBridgeInstabilityServerRpc rejected", "far/dead");
                return false;
            }
            return true;
        }

        [HarmonyPatch(typeof(VehicleController), "__rpc_handler_4012624473")]
        [HarmonyPrefix]
        public static bool DestroyCarServerRpc(NetworkBehaviour target, FastBufferReader reader, __RpcParams rpcParams)
        {
            if (!Check(rpcParams, out var player)) return player != null;
            ByteUnpacker.ReadValueBitPacked(reader, out int sentByClient);
            reader.Seek(0);
            var car = target as VehicleController;
            if (car == null || player.isPlayerDead || (StartOfRound.Instance != null && StartOfRound.Instance.inShipPhase) ||
                sentByClient != (int)player.playerClientId ||
                (car.currentDriver != player && car.currentPassenger != player && (player.transform.position - car.transform.position).sqrMagnitude > 324f))
            {
                LogInfo(player, "VehicleController.DestroyCarServerRpc rejected", $"sentBy={sentByClient}");
                return false;
            }
            return true;
        }

        private static string VehicleBlockReason(VehicleController car, GameNetcodeStuff.PlayerControllerB player, float maxDistanceSquared)
        {
            if (car == null) return "missing vehicle";
            if (player.isPlayerDead) return "dead";
            if (StartOfRound.Instance != null && StartOfRound.Instance.inShipPhase) return "ship phase";
            return (player.transform.position - car.transform.position).sqrMagnitude > maxDistanceSquared ? "far" : null;
        }

        [HarmonyPatch(typeof(VehicleController), "__rpc_handler_46143233")]
        [HarmonyPrefix]
        public static bool SpringDriverSeatServerRpc(NetworkBehaviour target, FastBufferReader reader, __RpcParams rpcParams)
        {
            if (!Check(rpcParams, out var player)) return player != null;
            var car = target as VehicleController;
            var reason = VehicleBlockReason(car, player, 100f);
            if (reason != null)
            {
                LogInfo(player, "VehicleController.SpringDriverSeatServerRpc rejected", reason);
                return false;
            }
            return true;
        }

        [HarmonyPatch(typeof(VehicleController), "__rpc_handler_4058179333")]
        [HarmonyPrefix]
        public static bool PushTruckServerRpc(NetworkBehaviour target, FastBufferReader reader, __RpcParams rpcParams)
        {
            if (!Check(rpcParams, out var player)) return player != null;
            reader.ReadValueSafe(out Vector3 pos);
            reader.ReadValueSafe(out Vector3 dir);
            reader.Seek(0);
            var car = target as VehicleController;
            var reason = !IsFinite(pos) || !IsFinite(dir) ? "non-finite" : VehicleBlockReason(car, player, 144f);
            if (reason != null)
            {
                LogInfo(player, "VehicleController.PushTruckServerRpc rejected", reason);
                return false;
            }
            return true;
        }

        [HarmonyPatch(typeof(SoundManager), "__rpc_handler_2837950577")]
        [HarmonyPrefix]
        public static bool PlayAudio1AtPositionServerRpc(NetworkBehaviour target, FastBufferReader reader, __RpcParams rpcParams)
        {
            if (!Check(rpcParams, out var player)) return player != null;
            reader.ReadValueSafe(out Vector3 audioPos);
            ByteUnpacker.ReadValueBitPacked(reader, out int clipIndex);
            reader.Seek(0);
            if (!IsFinite(audioPos) || clipIndex < 0)
            {
                LogInfo(player, "SoundManager.PlayAudio1AtPositionServerRpc rejected", $"invalid clip={clipIndex}");
                return false;
            }
            if (!CooldownManager.CheckCooldown("SoundSpam", player))
            {
                LogInfo(player, "SoundManager.PlayAudio1AtPositionServerRpc rejected", "cooldown SoundSpam");
                return false;
            }
            return true;
        }

        [HarmonyPatch(typeof(SoundManager), "__rpc_handler_274078295")]
        [HarmonyPrefix]
        public static bool PlayAmbienceClipServerRpc(NetworkBehaviour target, FastBufferReader reader, __RpcParams rpcParams)
        {
            if (!Check(rpcParams, out var player)) return player != null;
            if (!CooldownManager.CheckCooldown("SoundSpam", player))
            {
                LogInfo(player, "SoundManager.PlayAmbienceClipServerRpc rejected", "cooldown SoundSpam");
                return false;
            }
            return true;
        }

        [HarmonyPatch(typeof(RadarBoosterItem), "__rpc_handler_3971038271")]
        [HarmonyPrefix]
        public static bool RadarBoosterFlashServerRpc(NetworkBehaviour target, FastBufferReader reader, __RpcParams rpcParams)
        {
            if (!Check(rpcParams, out var player)) return player != null;
            if (PluginConfig.RemoteTerminal.Enable && !CheckRemoteTerminal(player, "RadarBoosterItem.RadarBoosterFlashServerRpc"))
            {
                return false;
            }
            return true;
        }

        [HarmonyPatch(typeof(RadarBoosterItem), "__rpc_handler_577640837")]
        [HarmonyPrefix]
        public static bool PingRadarBoosterServerRpc(NetworkBehaviour target, FastBufferReader reader, __RpcParams rpcParams)
        {
            if (!Check(rpcParams, out var player)) return player != null;
            if (PluginConfig.RemoteTerminal.Enable && !CheckRemoteTerminal(player, "RadarBoosterItem.PingRadarBoosterServerRpc"))
            {
                return false;
            }
            return true;
        }

        [HarmonyPatch(typeof(StunGrenadeItem), "__rpc_handler_2106007416")]
        [HarmonyPrefix]
        public static bool SetExplodeOnThrowServerRpc(NetworkBehaviour target, FastBufferReader reader, __RpcParams rpcParams)
        {
            if (!Check(rpcParams, out var player)) return player != null;
            var sg = target as StunGrenadeItem;
            if (sg == null || sg.playerHeldBy != player)
            {
                LogInfo(player, "StunGrenadeItem.SetExplodeOnThrowServerRpc rejected", "not held by sender");
                return false;
            }
            return true;
        }
    }
}
