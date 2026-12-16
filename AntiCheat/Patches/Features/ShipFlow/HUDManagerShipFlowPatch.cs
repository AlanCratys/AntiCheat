using HarmonyLib;

using System;

namespace AntiCheat.Patches
{
    [HarmonyPatch(typeof(HUDManager))]
    [HarmonyWrapSafe]
    public static class HUDManagerShipFlowPatch
    {
        [HarmonyPatch("Update")]
        [HarmonyPostfix]
        [HarmonyWrapSafe]
        public static void Update()
        {
            var sor = StartOfRound.Instance;
            if (sor == null || !sor.IsHost)
            {
                return;
            }
            var gnm = GameNetworkManager.Instance;
            if (gnm == null || gnm.localPlayerController == null || !gnm.localPlayerController.isPlayerDead)
            {
                return;
            }
            if (sor.shipIsLeaving || sor.currentLevel == null || !sor.currentLevel.planetHasTime)
            {
                return;
            }
            if (!PluginConfig.ShipSetting_OnlyOneVote.Value ||
                TimeOfDay.Instance == null ||
                TimeOfDay.Instance.shipLeavingAlertCalled ||
                HUDManager.Instance == null ||
                HUDManager.Instance.holdButtonToEndGameEarlyVotesText == null)
            {
                return;
            }

            var currentText = HUDManager.Instance.holdButtonToEndGameEarlyVotesText.text;
            if (string.IsNullOrEmpty(currentText))
            {
                return;
            }

            var voteSuffix = PatchHelper.locale.Msg_GetString("vote");
            if (!string.IsNullOrEmpty(voteSuffix) && !currentText.Contains(voteSuffix))
            {
                HUDManager.Instance.holdButtonToEndGameEarlyVotesText.text =
                    currentText + Environment.NewLine + voteSuffix;
            }
        }
    }
}
