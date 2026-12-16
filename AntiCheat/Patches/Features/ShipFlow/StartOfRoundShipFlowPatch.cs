using HarmonyLib;

using System;
using System.Collections.Generic;
using System.Linq;

using Unity.Netcode;
using UnityEngine;

using static AntiCheat.Patches.PatchHelper;

namespace AntiCheat.Patches
{
    [HarmonyPatch(typeof(StartOfRound))]
    [HarmonyWrapSafe]
    public static class StartOfRoundShipFlowPatch
    {
        private static string _cachedLeaveTimeStr;
        private static int _cachedLeaveHour = 18;
        private static int _cachedLeaveMin = 0;

        private static void GetLeaveTime(out int hour, out int min)
        {
            string raw = PluginConfig.ShipConfig3.Value;
            if (!string.Equals(raw, _cachedLeaveTimeStr, StringComparison.Ordinal))
            {
                _cachedLeaveTimeStr = raw;
                var parts = raw.Split(':');
                _cachedLeaveHour = int.Parse(parts[0]);
                _cachedLeaveMin = int.Parse(parts[1]);
            }
            hour = _cachedLeaveHour;
            min = _cachedLeaveMin;
        }

        internal static bool IsNearLever(GameNetcodeStuff.PlayerControllerB player, StartMatchLever lever)
        {
            if (player == null || player.isPlayerDead)
            {
                return false;
            }
            if (lever == null)
            {
                return true;
            }
            return (player.transform.position - lever.transform.position).sqrMagnitude <= 144f;
        }

        [HarmonyPatch("__rpc_handler_1089447320")]
        [HarmonyPrefix]
        [HarmonyWrapSafe]
        public static bool StartGameServerRpc(NetworkBehaviour target, FastBufferReader reader, __RpcParams rpcParams)
        {
            StartMatchLever lever = startMatchLever;
            if (Check(rpcParams, out var player))
            {
                if (!IsNearLever(player, lever))
                {
                    LogInfo(player, "StartOfRound.StartGameServerRpc rejected", "far/dead lever");
                    if (lever != null) lever.triggerScript.interactable = true;
                    return false;
                }
                return CanRemoteStartGame(player, lever);
            }
            else if (player == null)
            {
                if (lever != null) lever.triggerScript.interactable = true;
                return false;
            }
            return true;
        }

        internal static bool CanRemoteStartGame(GameNetcodeStuff.PlayerControllerB player, StartMatchLever lever)
        {
            if (PluginConfig.ShipConfig.Value && !GameNetworkManager.Instance.gameHasStarted)
            {
                ShowMessage(locale.Msg_GetString("ShipConfig5", new Dictionary<string, string>()
                {
                    { "{player}", player.playerUsername }
                }));
                if (lever != null) lever.triggerScript.interactable = true;
                if (PluginConfig.Ship_Kick.Value)
                {
                    KickPlayer(player);
                }
                return false;
            }
            int controlledCount = 0;
            var allPlayers = StartOfRound.Instance.allPlayerScripts;
            for (int i = 0; i < allPlayers.Length; i++)
            {
                if (allPlayers[i] != null && allPlayers[i].isPlayerControlled)
                    controlledCount++;
            }
            if (controlledCount >= PluginConfig.ShipConfig2.Value)
            {
                return true;
            }
            if (lever != null) lever.triggerScript.interactable = true;
            ShowMessage(locale.Msg_GetString("ShipConfig2", new Dictionary<string, string>()
            {
                { "{player}", player.playerUsername },
                { "{cfg}", PluginConfig.ShipConfig2.Value.ToString() }
            }));
            return false;
        }

        [HarmonyPatch("__rpc_handler_2028434619")]
        [HarmonyPrefix]
        [HarmonyWrapSafe]
        public static bool EndGameServerRpc(NetworkBehaviour target, FastBufferReader reader, __RpcParams rpcParams)
        {
            if (Check(rpcParams, out var player))
            {
                var lever = startMatchLever;
                if (!IsNearLever(player, lever))
                {
                    LogInfo(player, "StartOfRound.EndGameServerRpc rejected", "far/dead lever");
                    if (lever != null) lever.triggerScript.interactable = true;
                    return false;
                }
                ByteUnpacker.ReadValueBitPacked(reader, out int num);
                reader.Seek(0);
                LogInfo(player, "StartOfRound.EndGameServerRpc", $"num:{num}", $"shipHasLanded:{StartOfRound.Instance.shipHasLanded}");
                return CanRemoteEndGame(player, num);
            }
            else if (player == null)
            {
                if (startMatchLever != null) startMatchLever.triggerScript.interactable = true;
                return false;
            }
            return true;
        }

        internal static bool CanRemoteEndGame(GameNetcodeStuff.PlayerControllerB player, int num = -1)
        {
            if (player == null)
            {
                if (startMatchLever != null) startMatchLever.triggerScript.interactable = true;
                return false;
            }
            if (num == 0 && player.playerClientId != 0)
            {
                if (startMatchLever != null) startMatchLever.triggerScript.interactable = true;
                return false;
            }
            if (!StartOfRound.Instance.shipHasLanded)
            {
                if (startMatchLever != null) startMatchLever.triggerScript.interactable = true;
                return false;
            }
            if (TimeOfDay.Instance.shipLeavingAlertCalled)
            {
                return true;
            }
            GetLeaveTime(out int hour, out int min);
            var time = (int)(TimeOfDay.Instance.normalizedTimeOfDay * (60f * TimeOfDay.Instance.numberOfHours)) + 360;
            int timeHours = (int)Mathf.Floor((float)(time / 60));
            bool pm = false;
            if (timeHours > 12)
            {
                pm = true;
                timeHours %= 12;
            }
            time = time % 60;
            if (pm)
            {
                timeHours += 12;
            }
            int liveCount = 0;
            bool soleLiveInShip = false;
            int playersInShipCount = 0;
            var scripts = StartOfRound.Instance.allPlayerScripts;
            for (int i = 0; i < scripts.Length; i++)
            {
                var p = scripts[i];
                if (p == null || !p.isPlayerControlled) continue;
                if (p.isInHangarShipRoom) playersInShipCount++;
                if (!p.isPlayerDead)
                {
                    liveCount++;
                    soleLiveInShip = p.isInHangarShipRoom;
                }
            }

            if (liveCount == 1 && soleLiveInShip)
            {
                return true;
            }
            decimal minPlayers = Math.Round((decimal)liveCount * (decimal)(PluginConfig.ShipConfig4.Value / 100m), 2);
            decimal playersInShip = playersInShipCount;
            if (StartOfRound.Instance.currentLevel.PlanetName.Contains("Gordion"))
            {
                timeHours = hour;
                time = min;
            }
            if ((timeHours * 60 + time) >= (hour * 60 + min) && playersInShip >= minPlayers)
            {
                return true;
            }

            ShowMessage(locale.Msg_GetString("ShipConfig4", new Dictionary<string, string>()
            {
                { "{player}", player.playerUsername },
                { "{player_count}", minPlayers.ToString() },
                { "{cfg4}", PluginConfig.ShipConfig4.Value.ToString() },
                { "{cfg3}", $"{hour:00}:{min:00}" },
                { "{game_time}", $"{timeHours:00}:{time:00}" }
            }));
            if (startMatchLever != null) startMatchLever.triggerScript.interactable = true;
            return false;
        }
    }
}
