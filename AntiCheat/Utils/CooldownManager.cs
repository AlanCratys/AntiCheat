using GameNetcodeStuff;

using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace AntiCheat.Utils
{
    public static class CooldownManager
    {
        private static readonly Dictionary<string, CooldownData> cooldownGroups = new Dictionary<string, CooldownData>();
        private static readonly double InvFrequency = 1.0 / Stopwatch.Frequency;

        internal static Func<double> Clock = () => Stopwatch.GetTimestamp() * InvFrequency;

        public static void Reset()
        {
            cooldownGroups.Clear();
        }

        public static void ClearExpirations()
        {
            foreach (var kv in cooldownGroups)
            {
                kv.Value.Expirations.Clear();
            }
        }

        public static void RegisterCooldownGroup(string groupName, Func<bool> isEnabled, Func<float> getCooldown)
        {
            cooldownGroups[groupName] = new CooldownData
            {
                IsEnabled = isEnabled,
                GetCooldown = getCooldown,
                Expirations = new Dictionary<ulong, double>(8)
            };
        }

        public static bool CheckCooldown(string groupName, PlayerControllerB player)
        {
            if (!cooldownGroups.TryGetValue(groupName, out var data))
            {
                return true;
            }
            if (!data.IsEnabled())
            {
                return true;
            }
            float cooldown = data.GetCooldown();
            if (cooldown <= 0f)
            {
                return true;
            }
            var id = AntiCheat.Patches.PatchHelper.GetPlayerKey(player);
            double now = Clock();
            if (data.Expirations.TryGetValue(id, out double expiresAt) && now < expiresAt)
            {
                return false;
            }
            data.Expirations[id] = now + cooldown;
            return true;
        }

        private struct CooldownData
        {
            public Func<bool> IsEnabled;
            public Func<float> GetCooldown;
            public Dictionary<ulong, double> Expirations;
        }
    }
}
