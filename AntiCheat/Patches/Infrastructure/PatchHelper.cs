using AntiCheat.Utils;

using BepInEx;
using BepInEx.Configuration;

using GameNetcodeStuff;

using HarmonyLib;

using Netcode.Transports.Facepunch;

using Steamworks;
using Steamworks.Data;
using Steamworks.ServerList;

using System;
using System.CodeDom;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Configuration;
using System.IO;
using System.Linq;
using System.Net.Http.Headers;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

using TMPro;

using Unity.Collections.LowLevel.Unsafe;
using Unity.Netcode;

using UnityEngine;
using UnityEngine.Events;

using static UnityEngine.GraphicsBuffer;

namespace AntiCheat.Patches
{
    public static class PatchHelper
    {
        public static Locale.LocalizationManager locale { get => AntiCheatPlugin.localizationManager; }

        public static List<ulong> jcs = new List<ulong>();

        public struct RateCounter
        {
            public long Second;
            public int Count;
        }

        public static Dictionary<ulong, RateCounter> weaponRateLimits = new Dictionary<ulong, RateCounter>(8);
        public static Dictionary<ulong, RateCounter> shotgunRateLimits = new Dictionary<ulong, RateCounter>(8);
        public static Dictionary<ulong, RateCounter> pvpRateLimits = new Dictionary<ulong, RateCounter>(8);
        private static readonly Dictionary<ulong, PlayerControllerB> _playerByClientId = new Dictionary<ulong, PlayerControllerB>(16);
        private static VehicleController _cachedVehicle;
        private static float _nextVehicleLookupTime;

        public const ulong MinValidSteamId64 = 76561197960265728UL;
        public const long JoinIdentityGraceMs = 8000L;

        public static Dictionary<uint, ulong> ConnectionIdtoSteamIdMap { get; set; } = new Dictionary<uint, ulong>();
        public static Dictionary<ulong, ulong> ClientIdToSteamIdMap { get; set; } = new Dictionary<ulong, ulong>();
        private static readonly Dictionary<ulong, long> _joinApprovedAtMs = new Dictionary<ulong, long>();
        private static long NowMs => System.Diagnostics.Stopwatch.GetTimestamp() * 1000L / System.Diagnostics.Stopwatch.Frequency;

        public static bool IsValidSteamId(ulong steamId) => steamId >= MinValidSteamId64;

        public static bool IsKickedSteamId(ulong steamId)
        {
            if (steamId == 0)
            {
                return false;
            }
            var kicked = StartOfRound.Instance?.KickedClientIds;
            return kicked != null && kicked.Contains(steamId);
        }

        public static bool TryAddKickedSteamId(ulong steamId)
        {
            if (steamId == 0)
            {
                return false;
            }
            var kicked = StartOfRound.Instance?.KickedClientIds;
            if (kicked == null || kicked.Contains(steamId))
            {
                return false;
            }
            kicked.Add(steamId);
            return true;
        }

        public static bool TryParseApprovalSteamId(byte[] payload, out ulong steamId)
        {
            steamId = 0;
            if (payload == null || payload.Length == 0)
            {
                return false;
            }
            string text;
            try
            {
                text = Encoding.UTF8.GetString(payload);
            }
            catch
            {
                return false;
            }
            if (string.IsNullOrWhiteSpace(text))
            {
                return false;
            }
            int firstComma = text.IndexOf(',');
            if (firstComma < 0 || firstComma + 1 >= text.Length)
            {
                return false;
            }
            int secondComma = text.IndexOf(',', firstComma + 1);
            string token = secondComma >= 0
                ? text.Substring(firstComma + 1, secondComma - firstComma - 1).Trim()
                : text.Substring(firstComma + 1).Trim();
            if (ulong.TryParse(token, out ulong parsed) && IsValidSteamId(parsed))
            {
                steamId = parsed;
                return true;
            }
            return false;
        }

        public static bool IsSteamLobbyMember(ulong steamId)
        {
            if (!IsValidSteamId(steamId))
            {
                return false;
            }
            var lobby = GameNetworkManager.Instance?.currentLobby;
            if (!lobby.HasValue)
            {
                return false;
            }
            try
            {
                foreach (var member in lobby.Value.Members)
                {
                    if (member.Id.Value == steamId)
                    {
                        return true;
                    }
                }
            }
            catch
            {
                return false;
            }
            return false;
        }

        public static void BindClientSteamId(ulong clientId, uint transportId, ulong steamId)
        {
            if (steamId == 0)
            {
                return;
            }
            if (transportId != 0)
            {
                ConnectionIdtoSteamIdMap[transportId] = steamId;
            }
            if (clientId != 0)
            {
                ClientIdToSteamIdMap[clientId] = steamId;
            }
        }

        public static void MarkClientJoinApproved(ulong clientId)
        {
            if (clientId != 0)
            {
                _joinApprovedAtMs[clientId] = NowMs;
            }
        }

        public static void ClearClientJoinGrace(ulong clientId)
        {
            _joinApprovedAtMs.Remove(clientId);
        }

        public static bool IsWithinJoinIdentityGrace(ulong clientId, long? nowMs = null)
        {
            return _joinApprovedAtMs.TryGetValue(clientId, out long at) && ((nowMs ?? NowMs) - at) <= JoinIdentityGraceMs;
        }

        public static void ClearClientIdentity(ulong clientId)
        {
            _joinApprovedAtMs.Remove(clientId);
            ClientIdToSteamIdMap.Remove(clientId);
        }

        public static bool TryResolveTransportSteamId(uint transportId, out ulong steamId)
        {
            if (transportId != 0 && ConnectionIdtoSteamIdMap.TryGetValue(transportId, out steamId) && steamId != 0)
            {
                return true;
            }
            if (transportId != 0 &&
                NetworkManager.Singleton?.NetworkConfig?.NetworkTransport is FacepunchTransport ft &&
                ft.connectedClients != null &&
                ft.connectedClients.TryGetValue(transportId, out var client) &&
                client.steamId.Value != 0)
            {
                steamId = client.steamId.Value;
                ConnectionIdtoSteamIdMap[transportId] = steamId;
                return true;
            }
            steamId = 0;
            return false;
        }

        public static bool TryResolveClientSteamId(ulong clientId, out ulong steamId)
        {
            if (clientId == 0)
            {
                steamId = ConnectionIdtoSteamIdMap.TryGetValue(0, out var hostId) ? hostId : 0;
                return steamId != 0;
            }
            uint transportId = ClientIdToTransportId(clientId);
            if (transportId != 0 && TryResolveTransportSteamId(transportId, out steamId))
            {
                ClientIdToSteamIdMap[clientId] = steamId;
                return true;
            }
            if (ClientIdToSteamIdMap.TryGetValue(clientId, out steamId) && steamId != 0)
            {
                if (transportId != 0)
                {
                    ConnectionIdtoSteamIdMap[transportId] = steamId;
                }
                return true;
            }
            steamId = 0;
            return false;
        }

        //public static Dictionary<int, Dictionary<ulong, List<DateTime>>> chcs = new Dictionary<int, Dictionary<ulong, List<DateTime>>>();

        public static List<long> mjs { get; set; } = new List<long>();

        public static List<int> landMines { get; set; }

        public static Dictionary<string, List<ulong>> rpcs { get; set; } = new Dictionary<string, List<ulong>>();

        internal static Dictionary<ulong, Queue<(Vector3 pos, float time)>> recentPlayerPositions = new Dictionary<ulong, Queue<(Vector3 pos, float time)>>();

        public static void LogInfo(string info) => AntiCheatPlugin.LogInfo(info);

        public static void LogInfo(PlayerControllerB p, string rpc) => AntiCheatPlugin.LogInfo(p, rpc);

        public static void LogInfo(PlayerControllerB p, string rpc, string a1) => AntiCheatPlugin.LogInfo(p, rpc, a1);

        public static void LogInfo(PlayerControllerB p, string rpc, string a1, string a2) => AntiCheatPlugin.LogInfo(p, rpc, a1, a2);

        public static void LogInfo(PlayerControllerB p, string rpc, params object[] param) => AntiCheatPlugin.LogInfo(p, rpc, param);

        public static void InvalidatePlayerCache(ulong clientId)
        {
            _playerByClientId.Remove(clientId);
            HauntedMaskItemPatch.ForgetDeath(clientId);
        }

        public static void ResetSessionCaches()
        {
            _playerByClientId.Clear();
            ClearDeathChecks();
            explosions.Clear();
            recentPlayerPositions.Clear();
            whoUseTerminal = null;
            lastWhoUseTerminal = default;
            ConnectionIdtoSteamIdMap.Clear();
            ClientIdToSteamIdMap.Clear();
            _joinApprovedAtMs.Clear();
            jcs.Clear();
            weaponRateLimits.Clear();
            shotgunRateLimits.Clear();
            pvpRateLimits.Clear();
            ClingTime.Clear();
            ReloadGun.Clear();
            mjs.Clear();
            HauntedMaskItemPatch.ResetDeaths();
            bypassHit.Clear();
            bypassKill.Clear();
            lastDriver = null;
            _cachedVehicle = null;
            _nextVehicleLookupTime = 0f;
            PlayerControllerMovementPatch.Reset();
            PlayerControllerThrowObjectPatch.Reset();
            CooldownManager.ClearExpirations();
        }

        internal static bool HasInventoryWeapon(PlayerControllerB player, bool includeKnife)
        {
            if (player == null) return false;
            var slots = player.ItemSlots;
            if (slots != null)
            {
                for (int i = 0; i < slots.Length; i++)
                {
                    var item = slots[i];
                    if (item != null && (item is Shovel || (includeKnife && item is KnifeItem)))
                        return true;
                }
            }
            var only = player.ItemOnlySlot;
            return only != null && (only is Shovel || (includeKnife && only is KnifeItem));
        }

        internal static VehicleController GetVehicleController()
        {
            var attached = StartOfRound.Instance?.attachedVehicle;
            if (attached != null)
            {
                _cachedVehicle = attached;
                return attached;
            }
            if (_cachedVehicle != null)
            {
                return _cachedVehicle;
            }
            float now = Time.realtimeSinceStartup;
            if (now >= _nextVehicleLookupTime)
            {
                _nextVehicleLookupTime = now + 2f;
                _cachedVehicle = UnityEngine.Object.FindFirstObjectByType<VehicleController>(FindObjectsInactive.Exclude);
            }
            return _cachedVehicle;
        }

        internal static bool CheckRateLimit(Dictionary<ulong, RateCounter> table, ulong id, int maxPerSecond)
        {
            long sec = System.Diagnostics.Stopwatch.GetTimestamp() / System.Diagnostics.Stopwatch.Frequency;
            if (table.TryGetValue(id, out var rc) && rc.Second == sec)
            {
                if (rc.Count >= maxPerSecond)
                {
                    return false;
                }
                rc.Count++;
                table[id] = rc;
                return true;
            }
            table[id] = new RateCounter { Second = sec, Count = 1 };
            return true;
        }

        public static void LogError(string info)
        {
            if (PluginConfig.Log.Value)
            {
                AntiCheatPlugin.Log.LogError($"{info}");
            }
        }
        public static ulong GetPlayerKey(PlayerControllerB p)
        {
            if (p == null) return 0;
            if (GameNetworkManager.Instance == null || GameNetworkManager.Instance.disableSteam || p.playerSteamId == 0)
            {
                return p.actualClientId;
            }
            return p.playerSteamId;
        }

        public static bool IsFinite(Vector3 v)
        {
            return !float.IsNaN(v.x) && !float.IsInfinity(v.x)
                && !float.IsNaN(v.y) && !float.IsInfinity(v.y)
                && !float.IsNaN(v.z) && !float.IsInfinity(v.z);
        }

        public static bool IsFinite(Quaternion q)
        {
            return !float.IsNaN(q.x) && !float.IsInfinity(q.x)
                && !float.IsNaN(q.y) && !float.IsInfinity(q.y)
                && !float.IsNaN(q.z) && !float.IsInfinity(q.z)
                && !float.IsNaN(q.w) && !float.IsInfinity(q.w);
        }

        internal static bool CheckDamage(PlayerControllerB p2, PlayerControllerB p, ref int damageAmount)
        {
            if (p == null || p2 == null)
            {
                return false;
            }
            if (damageAmount == 0)
            {
                return true;
            }
            LogInfo($"{p.playerUsername} hit {p2.playerUsername} damageAmount:{damageAmount}|p2:{p2.playerUsername}");
            try
            {
                if (PluginConfig.Shovel.Value)
                {
                    ulong key = GetPlayerKey(p);
                    float distSq = (p.transform.position - p2.transform.position).sqrMagnitude;
                    var obj = GetCurrentSlotItem(p);
                    if (p.isPlayerDead || damageAmount < 0 || damageAmount > 100)
                    {
                        LogInfo(p, "CheckDamage rejected", $"dead={p.isPlayerDead}", $"dmg={damageAmount}");
                        ShowMessage(locale.Msg_GetString("Shovel3", new Dictionary<string, string>() {
                            { "{player}", p.playerUsername },
                            { "{player2}", p2.playerUsername },
                            { "{damageAmount}", damageAmount.ToString() }
                        }));
                        if (PluginConfig.Shovel2.Value) KickPlayer(p);
                        damageAmount = 0;
                        return false;
                    }
                    if (jcs.Contains(key))
                    {
                        damageAmount = 0;
                        return false;
                    }
                    if (obj != null && (isShovel(obj) || isKnife(obj)))
                    {
                        if (damageAmount != 20)
                        {
                            ShowMessage(locale.Msg_GetString("Shovel", new Dictionary<string, string>() {
                                { "{player}", p.playerUsername },
                                { "{player2}", p2.playerUsername },
                                { "{damageAmount}", damageAmount.ToString() },
                                { "{item}", isShovel(obj) ? locale.Item_GetString("Shovel") : locale.Item_GetString("Knife") }
                            }));
                            jcs.Add(key);
                            if (PluginConfig.Shovel2.Value)
                            {
                                KickPlayer(p);
                            }
                            damageAmount = 0;
                            return false;
                        }
                        if (distSq > 121f)
                        {
                            if (p2.isPlayerDead)
                            {
                                return true;
                            }
                            float distance = Mathf.Sqrt(distSq);
                            ShowMessage(locale.Msg_GetString("Shovel2", new Dictionary<string, string>() {
                                { "{player}", p.playerUsername },
                                { "{player2}", p2.playerUsername },
                                { "{distance}", distance.ToString() },
                                { "{damageAmount}", damageAmount.ToString() },
                                { "{item}", isShovel(obj) ? locale.Item_GetString("Shovel") : locale.Item_GetString("Knife") }
                            }));
                            jcs.Add(key);
                            if (PluginConfig.Shovel2.Value)
                            {
                                KickPlayer(p);
                            }
                            damageAmount = 0;
                            return false;
                        }
                        return true;
                    }
                    if (obj != null && isGun(obj))
                    {
                        if (distSq <= 1225f && damageAmount > 0 && damageAmount <= 100)
                        {
                            return true;
                        }
                        float distance = Mathf.Sqrt(distSq);
                        ShowMessage(locale.Msg_GetString("Shovel2", new Dictionary<string, string>() {
                            { "{player}", p.playerUsername },
                            { "{player2}", p2.playerUsername },
                            { "{distance}", distance.ToString() },
                            { "{damageAmount}", damageAmount.ToString() },
                            { "{item}", locale.Item_GetString("Shotgun") }
                        }));
                        jcs.Add(key);
                        if (PluginConfig.Shovel2.Value) KickPlayer(p);
                        damageAmount = 0;
                        return false;
                    }

                    // Empty-handed or non-weapon held item
                    if (ClingTime.TryGetValue(key, out var clingAt) && clingAt.AddSeconds(5) > DateTime.Now && distSq <= 121f)
                    {
                        return true;
                    }
                    if (HasInventoryWeapon(p, includeKnife: false) && damageAmount == 10 && distSq <= 121f)
                    {
                        return true;
                    }
                    if (PluginConfig.Shovel3.Value && (damageAmount == 10 || damageAmount == 20) && distSq <= 121f)
                    {
                        ShowMessage(locale.Msg_GetString("Shovel3", new Dictionary<string, string>() {
                            { "{player}", p.playerUsername },
                            { "{player2}", p2.playerUsername },
                            { "{damageAmount}", damageAmount.ToString() }
                        }));
                        return true;
                    }

                    ShowMessage(locale.Msg_GetString("Shovel3", new Dictionary<string, string>() {
                        { "{player}", p.playerUsername },
                        { "{player2}", p2.playerUsername },
                        { "{damageAmount}", damageAmount.ToString() }
                    }));
                    jcs.Add(key);
                    if (PluginConfig.Shovel2.Value)
                    {
                        KickPlayer(p);
                    }
                    damageAmount = 0;
                    return false;
                }
            }
            catch (Exception ex)
            {
                LogInfo($"{ex.ToString()}");
                return false;
            }
            return true;
        }
        public static bool isGun(GrabbableObject item)
        {
            return item is ShotgunItem;
        }

        public static bool isShovel(GrabbableObject item)
        {
            return item is Shovel;
        }

        public static bool isKnife(GrabbableObject item)
        {
            return item is KnifeItem;
        }

        public static bool isJetpack(GrabbableObject item)
        {
            return item is JetpackItem;
        }

        /// <summary>
        /// V81 utility slot index (PlayerControllerB.ItemOnlySlot).
        /// </summary>
        public const int UtilitySlotIndex = 50;

        /// <summary>
        /// Safely resolves the player's currently selected item, supporting both ItemSlots[0..3]
        /// and V81's dedicated utility slot (currentItemSlot == 50 -> ItemOnlySlot).
        /// </summary>
        public static GrabbableObject GetCurrentSlotItem(PlayerControllerB player)
        {
            if (player == null)
            {
                return null;
            }
            if (player.currentItemSlot == UtilitySlotIndex)
            {
                return player.ItemOnlySlot;
            }
            if (player.ItemSlots != null && player.currentItemSlot >= 0 && player.currentItemSlot < player.ItemSlots.Length)
            {
                return player.ItemSlots[player.currentItemSlot];
            }
            return player.currentlyHeldObjectServer;
        }

        /// <summary>
        /// Enumerates all items held by the player across ItemSlots and V81's ItemOnlySlot.
        /// </summary>
        public static IEnumerable<GrabbableObject> GetAllInventoryItems(PlayerControllerB player)
        {
            if (player == null)
            {
                yield break;
            }
            if (player.ItemSlots != null)
            {
                foreach (var item in player.ItemSlots)
                {
                    if (item != null)
                    {
                        yield return item;
                    }
                }
            }
            if (player.ItemOnlySlot != null)
            {
                yield return player.ItemOnlySlot;
            }
        }

        public static ulong lastClientId { get; set; }
        public static Terminal terminal
        {
            get
            {
                if (_terminal == null)
                {
                    _terminal = UnityEngine.Object.FindObjectOfType<Terminal>();
                }
                return _terminal;
            }
        }

        internal static Terminal _terminal { get; set; }

        public static StartMatchLever startMatchLever
        {
            get
            {
                if (_startMatchLever == null)
                {
                    _startMatchLever = UnityEngine.Object.FindAnyObjectByType<StartMatchLever>();
                }
                return _startMatchLever;
            }
        }

        internal static StartMatchLever _startMatchLever { get; set; }

        public static ShipLights shipLights
        {
            get
            {
                if (_shipLights == null)
                {
                    _shipLights = UnityEngine.Object.FindFirstObjectByType<ShipLights>();
                }
                return _shipLights;
            }
        }

        internal static ShipLights _shipLights { get; set; }
        public static int Money = -1;

        // A stale coroutine must never consume a later attack or a reused player slot.
        private static readonly Dictionary<ulong, long> PendingDeaths = new();
        private static long deathSerial;

        internal static void ClearDeathChecks() => PendingDeaths.Clear();
        internal static void CancelDeathCheck(ulong id) => PendingDeaths.Remove(id);

        internal static void BeginDeathCheck(PlayerControllerB player)
        {
            if (!PluginConfig.RPCReport_KillPlayer.Value || player.isPlayerDead ||
                !player.isPlayerControlled || !player.AllowPlayerDeath()) return;
            ulong id = player.actualClientId;
            if (PendingDeaths.ContainsKey(id)) return;
            long serial = ++deathSerial;
            PendingDeaths.Add(id, serial);
            // Run on the round manager so disabling a player object cannot strand a check.
            StartOfRound.Instance.StartCoroutine(CheckDeathReport(player, id, serial));
        }

        private static IEnumerator CheckDeathReport(PlayerControllerB player, ulong id, long serial)
        {
            yield return new WaitForSeconds(PluginConfig.RPCReport_Delay.Value / 1000f);
            if (!PendingDeaths.TryGetValue(id, out var current) || current != serial) yield break;
            PendingDeaths.Remove(id);
            var round = StartOfRound.Instance;
            if (round == null || !round.IsHost || round.inShipPhase || round.shipIsLeaving ||
                player == null || player.actualClientId != id || !player.isPlayerControlled ||
                player.isPlayerDead || !PluginConfig.RPCReport_KillPlayer.Value ||
                !player.AllowPlayerDeath()) yield break;

            ShowMessage(locale.Msg_GetString("RPCReport", new Dictionary<string, string> {
                { "{player}", player.playerUsername }, { "{RPC}", "KillPlayer" }
            }));
            if (PluginConfig.RPCReport_Kick.Value) KickPlayer(player);
        }
        #region Enemy Kill Player(Only Player Self)

        public static Dictionary<ulong, DateTime> ClingTime { get; set; } = new Dictionary<ulong, DateTime>();



        internal static bool KillPlayerServerRpc(NetworkBehaviour target, FastBufferReader reader, __RpcParams rpcParams, string call)
        {
            if (Check(rpcParams, out var p))
            {
                var e = target as EnemyAI;
                ByteUnpacker.ReadValueBitPacked(reader, out int playerId);
                reader.Seek(0);
                LogInfo(p, $"{call}", $"playerId:{playerId}");
                var players = StartOfRound.Instance?.allPlayerScripts;
                if (e == null || players == null || playerId < 0 || playerId >= players.Length || players[playerId] != p)
                {
                    LogInfo(p, $"{call} rejected", $"spoofed/invalid victim {playerId}");
                    if (PluginConfig.Enemy.Value)
                    {
                        ShowMessage(locale.Msg_GetString("Enemy_SwitchToBehaviour", new Dictionary<string, string>()
                        {
                            { "{player}", p.playerUsername }
                        }));
                    }
                    return false;
                }
                if (e.isEnemyDead || (p.transform.position - e.transform.position).sqrMagnitude > 400f)
                {
                    if (AntiCheatPlugin.IsLogEnabled)
                    {
                        LogInfo(p, $"{call} rejected", $"dead={e.isEnemyDead}", $"dist={Vector3.Distance(p.transform.position, e.transform.position):F1}");
                    }
                    return false;
                }
                // V81 also uses these handlers for nonlethal hits, interrupted grabs
                // and cosmetic effects. Only direct lethal calls start a timer here.
                if (IsDirectFatality(e)) BeginDeathCheck(p);
            }
            else if (p == null)
            {
                return false;
            }
            return true;
        }

        internal static bool IsDirectFatality(EnemyAI enemy) =>
            enemy is BushWolfEnemy || enemy is NutcrackerEnemyAI || enemy is RedLocustBees;

        #endregion
        public static List<HitData> bypassHit = new List<HitData>();
        public static List<HitData> bypassKill = new List<HitData>();
        public static List<ExplosionData> explosions { get; set; } = new List<ExplosionData>();

        public class ExplosionData
        {
            public List<ulong> CalledClient { get; set; }

            public Vector3 ExplosionPostion { get; set; }

            public DateTime CreateDateTime { get; set; }
        }

        public class HitData
        {
            public int EnemyInstanceId { get; set; }

            public int force { get; set; }

            public float CreatedTime { get; set; }

            public List<ulong> CalledClient { get; set; }
        }

        public static PlayerControllerB lastDriver { get; set; }
        //public static void HitEnemy(int force = 1, PlayerControllerB playerWhoHit = null, bool playHitSFX = false, int hitID = -1)
        //{
        //    LogInfo($"force:{force}|playerWhoHit:{playerWhoHit?.playerUsername}|playHitSFX:{playHitSFX}|hitID:{hitID}");
        //}

        public static string PlayerClientIdConvertName(int index)
        {
            if (index < 0 || index >= StartOfRound.Instance.allPlayerScripts.Length)
            {
                return "Unknown";
            }
            return StartOfRound.Instance.allPlayerScripts[index].playerUsername;
        }
        /// <summary>
        /// Broadcast a formatted anti-cheat message.
        /// </summary>
        public static void ShowMessage(string msg, string lastmsg = null)
        {
            AntiCheatPlugin.ShowMessage(msg, lastmsg ?? msg);
        }

        public static void AddTextMessageClientRpc(string showmsg)
        {
            AntiCheatPlugin.AddTextMessageClientRpc(showmsg);
        }

        public static IEnumerator DestroySelf(GameObject self)
        {
            yield return new WaitForSeconds(5f);
            UnityEngine.Object.Destroy(self);
        }
        /// <summary>
        /// Resolve sender client ID for both legacy [ServerRpc] (rpcParams.Server) and
        /// V80/V81 universal [Rpc] (rpcParams.Ext) handlers.
        /// </summary>
        internal static ulong GetSenderClientId(__RpcParams rpcParams)
        {
            ulong serverSenderId = rpcParams.Server.Receive.SenderClientId;
            return serverSenderId != 0 ? serverSenderId : rpcParams.Ext.Receive.SenderClientId;
        }

        /// <summary>
        /// 检测是否需要处理事件(顺带处理掉SteamID为0的玩家)
        /// </summary>
        public static bool Check(__RpcParams rpcParams, out PlayerControllerB p)
        {
            if (StartOfRound.Instance.localPlayerController == null)
            {
                p = default;
                return false;
            }
            else if (!StartOfRound.Instance.localPlayerController.IsHost)//非主机
            {
                p = StartOfRound.Instance.localPlayerController;
                return false;
            }
            ulong senderClientId = GetSenderClientId(rpcParams);
            var tmp = GetPlayer(rpcParams);
            p = tmp;
            if (p == null)//没玩家
            {
                NetworkManager.Singleton.DisconnectClient(senderClientId);
                return false;
            }
            else if (senderClientId == GameNetworkManager.Instance.localPlayerController.actualClientId)//非本地
            {
                p = StartOfRound.Instance.localPlayerController;
                return false;
            }
            else if (GameNetworkManager.Instance.disableSteam)
            {
                // LAN has no Steam identity. The sender was resolved by NGO client ID above.
                return true;
            }
            else if (IsKickedSteamId(p.playerSteamId))//如果被踢
            {
                NetworkManager.Singleton.DisconnectClient(senderClientId);
                return false;
            }
            else if (p.playerSteamId == 0)
            {
                if (!TryResolveClientSteamId(senderClientId, out ulong steamId))
                {
                    if (IsWithinJoinIdentityGrace(senderClientId))
                    {
                        LogInfo($"Ignored early RPC before SteamID sync for client {senderClientId} (unresolved SteamID).");
                        return false;
                    }
                    uint transportId = ClientIdToTransportId(senderClientId);
                    NetworkManager.Singleton.DisconnectClient(senderClientId);
                    LogInfo($"Unmapped SteamID=0 client {senderClientId} (transport {transportId}) disconnected.");
                    return false;
                }
                if (IsKickedSteamId(steamId))
                {
                    NetworkManager.Singleton.DisconnectClient(senderClientId);
                    return false;
                }
                if (IsWithinJoinIdentityGrace(senderClientId))
                {
                    LogInfo($"Ignored early RPC before SteamID sync for client {senderClientId} ({steamId}).");
                    return false;
                }
                Friend f = new Steamworks.Friend(steamId);
                NetworkManager.Singleton.DisconnectClient(senderClientId);
                TryAddKickedSteamId(steamId);
                LogInfo($"检测玩家 {f.Name}({steamId}) 使用AntiKick功能，已自动踢出！");
                return false;
            }
            return true;
        }

        public static uint ClientIdToTransportId(ulong SenderClientId)
        {
            if (SenderClientId == 0)
            {
                return 0;
            }
            var connectionManager = NetworkManager.Singleton?.ConnectionManager;
            if (connectionManager == null)
            {
                return 0;
            }
            return (uint)connectionManager.ClientIdToTransportId(SenderClientId);
        }

        public static bool CheckRemoteTerminal(PlayerControllerB p, string call)
        {
            LogInfo(p, "CheckRemoteTerminal", $"Call:{call}");
            if (whoUseTerminal == null && lastWhoUseTerminal.Value == p.actualClientId)
            {
                LogInfo($"whoUseTerminal == null && lastWhoUseTerminal == {p.actualClientId}||Time:{Math.Round((DateTime.Now - lastWhoUseTerminal.Key).TotalSeconds, 2)}s");
                if (lastWhoUseTerminal.Key.AddSeconds(10) > DateTime.Now)
                {
                    return true;
                }
            }
            if (whoUseTerminal != p)
            {
                if (whoUseTerminal == null)
                {
                    LogInfo($"no player use terminal|request player:{p.playerUsername}|call:{call}");
                }
                else
                {
                    LogInfo($"whoUseTerminal:{whoUseTerminal.playerUsername}|p:{p.playerUsername}|call:{call}");
                }
                ShowMessage(locale.Msg_GetString("RemoteTerminal", new Dictionary<string, string>() {
                    { "{player}",p.playerUsername }
                }));
                if (PluginConfig.RemoteTerminal2.Value)
                {
                    KickPlayer(p);
                }
                return false;
            }
            return true;
        }
        /// <summary>
        /// 通过ClientId找到调用RPC的玩家
        /// </summary>
        /// <param name="rpcParams"></param>
        /// <returns></returns>
        internal static PlayerControllerB GetPlayer(__RpcParams rpcParams)
        {
            ulong senderClientId = GetSenderClientId(rpcParams);
            if (_playerByClientId.TryGetValue(senderClientId, out var cached))
            {
                if (cached != null && cached.actualClientId == senderClientId)
                {
                    return cached;
                }
                _playerByClientId.Remove(senderClientId);
            }
            var players = StartOfRound.Instance?.allPlayerScripts;
            if (players != null)
            {
                for (int i = 0; i < players.Length; i++)
                {
                    var item = players[i];
                    if (item != null && item.actualClientId == senderClientId)
                    {
                        _playerByClientId[senderClientId] = item;
                        return item;
                    }
                }
            }
            return null;
        }

        public static Dictionary<ulong, bool> ReloadGun = new Dictionary<ulong, bool>();
        public static IEnumerator CheckAmmo(PlayerControllerB p, ShotgunItem shot, GrabbableObject ammo)
        {
            yield return new WaitForSeconds(0.95f + 0.3f);
            yield return new WaitForSeconds(3f);//delay
            ulong key = GetPlayerKey(p);
            if (ReloadGun.ContainsKey(key) && !ReloadGun[key])
            {
                if (ammo != null && ammo.NetworkObject != null && ammo.NetworkObject.IsSpawned)
                {
                    ShowMessage(locale.Msg_GetString("InfiniteAmmo", new Dictionary<string, string>() {
                        { "{player}",p.playerUsername }
                    }));
                    if (PluginConfig.InfiniteAmmo2.Value)
                    {
                        KickPlayer(p);
                    }
                }
            }
        }
        internal static bool CheckCoolDownMethod(__RpcParams rpcParams, int cd)
        {
            if (Check(rpcParams, out var p))
            {
                if (PluginConfig.ItemCooldown.Value)
                {
                    var id = GetPlayerKey(p);
                    if (!CheckRateLimit(weaponRateLimits, id, cd))
                    {
                        ShowMessage(locale.Msg_GetString("ItemCooldown", new Dictionary<string, string>() {
                            { "{player}", p.playerUsername },
                            { "{item}", locale.Item_GetString("Shovel") }
                        }));
                        if (PluginConfig.ItemCooldown2.Value)
                        {
                            KickPlayer(p);
                        }
                        return false;
                    }
                }
            }
            else if (p == null)
            {
                return false;
            }
            return true;
        }
        public static KeyValuePair<DateTime, ulong> lastWhoUseTerminal { get; set; }
        public static PlayerControllerB whoUseTerminal { get; set; }

        /// <summary>
        /// 踢出玩家
        /// </summary>
        /// <param name="kick">玩家</param>
        /// <param name="canJoin">重新加入</param>
        public static void KickPlayer(PlayerControllerB kick, bool canJoin = false, string Reason = null)
        {
            if (kick == null || kick.playerClientId == 0 || kick.actualClientId == 0 || !kick.isPlayerControlled)
            {
                return;
            }
            NetworkManager.Singleton.DisconnectClient(kick.actualClientId, $"[{locale.Prefix()}] {locale.Msg_GetString("KickPlayer")}！");
            ulong playerSteamId = kick.playerSteamId;
            if (!canJoin)
            {
                TryAddKickedSteamId(playerSteamId);
            }
            var term = terminal;
            if (term != null)
            {
                LogInfo("terminalInUse" + term.placeableObject.inUse);
                LogInfo("whoUseTerminal:" + whoUseTerminal?.playerUsername);
                LogInfo("playerUsername:" + kick?.playerUsername);
                if (whoUseTerminal == kick && term.placeableObject.inUse)
                {
                    LogInfo("SetTerminalInUseServerRpc");
                    term.SetTerminalInUseClientRpc(false);
                    term.terminalInUse = false;
                }
                if (whoUseTerminal == kick)
                {
                    whoUseTerminal = null;
                }
            }
            ShowMessage(locale.Msg_GetString("Kick", new Dictionary<string, string>() {
                { "{player}",kick.playerUsername }
            }));
        }
        public static void ShowMessageHostOnly(string msg)
        {
            AntiCheatPlugin.ShowMessageHostOnly(msg);
        }
    }
}
