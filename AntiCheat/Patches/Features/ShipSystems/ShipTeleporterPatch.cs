using HarmonyLib;

using System;
using System.Collections.Generic;
using System.Text;

using Unity.Netcode;

namespace AntiCheat.Patches
{
    [HarmonyPatch(typeof(ShipTeleporter))]
    [HarmonyWrapSafe]
    public static class ShipTeleporterPatch
    {
        /// <summary>
        /// PressTeleportButtonServerRpc
        /// </summary>
        [HarmonyPrefix]
        [HarmonyPatch("__rpc_handler_389447712")]
        public static bool PressTeleportButtonServerRpc(NetworkBehaviour target, FastBufferReader reader, __RpcParams rpcParams)
        {
            if (PatchHelper.Check(rpcParams, out var p))
            {
                var shiptp = (ShipTeleporter)target;
                AntiCheatPlugin.LogInfo(p, "ShipTeleporter.PressTeleportButtonServerRpc", $"isInverseTeleporter:{shiptp.isInverseTeleporter}");
                float distSq = (p.transform.position - shiptp.transform.position).sqrMagnitude;
                if (p.isPlayerDead || (!p.isInHangarShipRoom && distSq > 64f))
                {
                    AntiCheatPlugin.LogInfo(p, "ShipTeleporter.PressTeleportButtonServerRpc rejected", $"dead={p.isPlayerDead} inShip={p.isInHangarShipRoom} dist={UnityEngine.Mathf.Sqrt(distSq):F1}");
                    return false;
                }
                if (!AntiCheat.Utils.CooldownManager.CheckCooldown("ShipDoor", p))
                {
                    AntiCheatPlugin.LogInfo(p, "ShipTeleporter.PressTeleportButtonServerRpc rejected", "cooldown");
                    return false;
                }
                if (shiptp.isInverseTeleporter && !shiptp.CanUseInverseTeleporter())
                {
                    return false;
                }
                var cooldownTime = shiptp.cooldownTime;
                if (cooldownTime > 0)
                {
                    AntiCheatPlugin.LogInfo(p, "ShipTeleporter.PressTeleportButtonServerRpc", $"cooldownAmount:{cooldownTime}");
                    return false;
                }
                return true;
            }
            else if (p == null)
            {
                return false;
            }
            return true;
        }

        [HarmonyPrefix]
        [HarmonyPatch("__rpc_handler_3033548568")]
        public static bool TeleportPlayerOutServerRpc(NetworkBehaviour target, FastBufferReader reader, __RpcParams rpcParams)
        {
            if (PatchHelper.Check(rpcParams, out var p))
            {
                AntiCheatPlugin.LogInfo(p, "ShipTeleporter.TeleportPlayerOutServerRpc rejected", "unauthorized direct teleport");
                if (PluginConfig.Invisibility.Value)
                {
                    PatchHelper.ShowMessage(PatchHelper.locale.Msg_GetString("Invisibility", new Dictionary<string, string>()
                    {
                        { "{player}", p.playerUsername },
                        { "{player_position}", "TeleportPlayerOutServerRpc" }
                    }));
                    if (PluginConfig.Invisibility2.Value) PatchHelper.KickPlayer(p);
                }
                return false;
            }
            return p != null;
        }

        [HarmonyPrefix]
        [HarmonyPatch("__rpc_handler_660932683")]
        public static bool TeleportPlayerBodyOutServerRpc(NetworkBehaviour target, FastBufferReader reader, __RpcParams rpcParams)
        {
            if (PatchHelper.Check(rpcParams, out var p))
            {
                AntiCheatPlugin.LogInfo(p, "ShipTeleporter.TeleportPlayerBodyOutServerRpc rejected", "unauthorized direct body teleport");
                return false;
            }
            return p != null;
        }
    }
}
