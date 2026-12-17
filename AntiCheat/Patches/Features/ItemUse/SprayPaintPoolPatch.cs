using HarmonyLib;

namespace AntiCheat.Patches
{
    [HarmonyPatch(typeof(SprayPaintItem), "AddSprayPaintLocal")]
    internal static class SprayPaintPoolPatch
    {
        // V81 grows the shared pool by at most 200 entries per call, then indexes it.
        // A previous map's cursor may be further ahead than that after a pool clear.
        [HarmonyPrefix]
        internal static bool BeforeSpray(SprayPaintItem __instance)
        {
            if (StartOfRound.Instance == null || !StartOfRound.Instance.IsHost) return true;
            var decals = SprayPaintItem.sprayPaintDecals;
            int limit = __instance.maxSprayPaintDecals;
            if (decals == null || limit <= 0) return false;
            int cursor = SprayPaintItem.sprayPaintDecalsIndex;
            if (cursor < -1 || cursor == int.MaxValue || (cursor + 1) % limit - decals.Count >= 200)
                SprayPaintItem.sprayPaintDecalsIndex = -1;
            return true;
        }
    }
}
