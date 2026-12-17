using GameNetcodeStuff;
using HarmonyLib;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace AntiCheat.Patches.Features.KeepItemTp
{
    [HarmonyPatch(typeof(ShipTeleporter))]
    [HarmonyWrapSafe]
    public static class ShipTeleporterPatch
    {
        private sealed class Transit
        {
            internal PlayerControllerB Player;
            internal ShipTeleporter Device;
            internal readonly List<ulong> Items = new List<ulong>();
            internal float InverseDeadline = -1f;
            internal float ObservedAt;
            internal bool Checking;
        }

        private static readonly Dictionary<ulong, Transit> pending = new Dictionary<ulong, Transit>();
        private static ShipTeleporter charging;
        private static float chargeStarted;

        [HarmonyPatch("beamOutPlayer")]
        [HarmonyPrefix]
        public static void StartCharge(ShipTeleporter __instance)
        {
            if (StartOfRound.Instance == null || !StartOfRound.Instance.IsHost) return;
            charging = __instance;
            chargeStarted = Time.time;
        }

        internal static void Reset()
        {
            pending.Clear();
            charging = null;
        }
        internal static void Remove(ulong id) => pending.Remove(id);

        [HarmonyPatch("SetPlayerTeleporterId")]
        [HarmonyPrefix]
        public static void Track(ShipTeleporter __instance, PlayerControllerB playerScript, int teleporterId)
        {
            var player = playerScript;
            if (StartOfRound.Instance == null || !StartOfRound.Instance.IsHost || player == null ||
                !player.isPlayerControlled || player.isPlayerDead || player.IsOwner) return;
            ulong id = player.actualClientId;
            if (teleporterId == 1 || teleporterId == 2)
            {
                var trip = new Transit { Player = player, Device = __instance, ObservedAt = Time.time };
                pending[id] = trip;
                if (!PluginConfig.KeepItemTp.Enable || player.ItemSlots == null) return;
                foreach (var item in player.ItemSlots)
                    if (item != null) trip.Items.Add(item.NetworkObjectId);
                if (player.ItemOnlySlot != null) trip.Items.Add(player.ItemOnlySlot.NetworkObjectId);
                return;
            }
            if (teleporterId != -1 || !pending.TryGetValue(id, out var current) ||
                current.Device != __instance || current.Player != player || current.Checking) return;

            // V81 clears inverse IDs before the owning client reports its destination.
            if (__instance.isInverseTeleporter)
            {
                if (player.shipTeleporterId == 2 && current.InverseDeadline < 0f)
                    current.InverseDeadline = Time.unscaledTime + 2f;
                return;
            }
            BeginCheck(id, current);
        }

        internal static bool AcceptInverse(ShipTeleporter device, PlayerControllerB player, int slot, Vector3 position)
        {
            var round = StartOfRound.Instance;
            if (device == null || !device.isInverseTeleporter || round == null || round.inShipPhase ||
                player == null || player.isPlayerDead || !player.isPlayerControlled || slot < 0 ||
                (ulong)slot != player.playerClientId || round.allPlayerScripts == null ||
                slot >= round.allPlayerScripts.Length || round.allPlayerScripts[slot] != player ||
                !PatchHelper.IsFinite(position)) return false;
            ulong id = player.actualClientId;
            if (!pending.TryGetValue(id, out var trip) || trip.Player != player || trip.Device != device ||
                trip.Checking) return false;
            // Five one-second ticks in beamOutPlayer. A client can finish a few frames first.
            if (trip.InverseDeadline < 0f)
            {
                float elapsed = Time.time - chargeStarted;
                if (charging != device || trip.ObservedAt < chargeStarted || player.shipTeleporterId != 2 ||
                    elapsed < 4.75f || elapsed > 5.5f || Time.time - trip.ObservedAt > 1.5f) return false;
            }
            else if (Time.unscaledTime > trip.InverseDeadline) return false;

            // V81 samples around an interior AI node, then adjusts for clearance.
            var nodes = RoundManager.Instance?.insideAINodes;
            if (nodes == null) return false;
            foreach (var node in nodes)
            {
                if (node == null || !((node.transform.position - position).sqrMagnitude <= 20f * 20f)) continue;
                BeginCheck(id, trip);
                return true;
            }
            return false;
        }

        // A legitimate drop followed by a quick re-grab is not a retained item.
        [HarmonyPostfix]
        [HarmonyPatch(typeof(PlayerControllerB), nameof(PlayerControllerB.DropAllHeldItems))]
        public static void AfterDrop(PlayerControllerB __instance)
        {
            if (pending.Count == 0 || !pending.TryGetValue(__instance.actualClientId, out var trip) ||
                trip.Player != __instance || __instance.ItemSlots == null) return;
            for (int i = trip.Items.Count - 1; i >= 0; --i)
            {
                var only = __instance.ItemOnlySlot;
                bool held = only != null && only.NetworkObjectId == trip.Items[i];
                foreach (var item in __instance.ItemSlots)
                    if (item != null && item.NetworkObjectId == trip.Items[i]) { held = true; break; }
                if (!held) trip.Items.RemoveAt(i);
            }
        }

        private static void BeginCheck(ulong id, Transit trip)
        {
            trip.Checking = true;
            if (trip.Items.Count == 0) pending.Remove(id);
            else trip.Player.StartCoroutine(DelayedTeleportStateCheck(id, trip));
        }

        private static IEnumerator DelayedTeleportStateCheck(ulong id, Transit trip)
        {
            var player = trip.Player;
            float deadline = Time.unscaledTime + 3f;
            while (player != null && !player.teleportingThisFrame && !player.teleportedLastFrame)
            {
                if (!pending.TryGetValue(id, out var active) || active != trip) yield break;
                if (Time.unscaledTime >= deadline)
                {
                    pending.Remove(id);
                    yield break;
                }
                yield return null;
            }
            // A drop RPC can arrive well after two render frames. Recheck actual ownership.
            yield return new WaitForSecondsRealtime(1f);
            if (!pending.TryGetValue(id, out var current) || current != trip) yield break;
            pending.Remove(id);
            if (player == null || player.actualClientId != id || !player.isPlayerControlled ||
                player.isPlayerDead || player.ItemSlots == null) yield break;
            var items = new List<GrabbableObject>();
            void CheckItem(GrabbableObject item)
            {
                if (item != null && item.itemProperties != null && item.playerHeldBy == player &&
                    trip.Items.Contains(item.NetworkObjectId) && !items.Contains(item)) items.Add(item);
            }
            foreach (var item in player.ItemSlots) CheckItem(item);
            CheckItem(player.ItemOnlySlot);
            if (items.Count > 0 && PluginConfig.KeepItemTp.Enable)
            {
                AntiCheatPlugin.ShowMessage(
                    PatchHelper.locale.Msg_GetString("KeepItemTp",
                        new Dictionary<string, string>
                        {
                            ["{player}"] = player.playerUsername,
                            ["{itemNames}"] = string.Join(",", items.Select(x => x.itemProperties.itemName))
                        }
                    )
                );
                if (PluginConfig.KeepItemTp.Kick)
                {
                    PatchHelper.KickPlayer(player);
                }
            }
        }
    }
}
