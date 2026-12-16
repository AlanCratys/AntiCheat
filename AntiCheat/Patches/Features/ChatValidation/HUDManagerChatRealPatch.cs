using AntiCheat.Utils;

using HarmonyLib;

using System;
using System.Collections.Generic;

using Unity.Netcode;

namespace AntiCheat.Patches
{
    [HarmonyPatch(typeof(HUDManager))]
    [HarmonyWrapSafe]
    public static class HUDManagerChatRealPatch
    {
        [HarmonyPatch(typeof(HUDManager), "__rpc_handler_2930587515")]
        [HarmonyPrefix]
        [HarmonyWrapSafe]
        public static bool AddPlayerChatMessageServerRpc(NetworkBehaviour target, FastBufferReader reader, __RpcParams rpcParams)
        {
            if (PatchHelper.Check(rpcParams, out var player))
            {
                if (PluginConfig.ChatReal.Value)
                {
                    try
                    {
                        reader.ReadValueSafe(out bool flag, default);
                        string chatMessage = null;
                        if (flag)
                        {
                            reader.ReadValueSafe(out chatMessage, false);
                        }
                        ByteUnpacker.ReadValueBitPacked(reader, out int playerId);
                        reader.Seek(0);
                        PatchHelper.LogInfo(player, "HUDManager.AddPlayerChatMessageServerRpc", $"chatMessage:{chatMessage}");
                        bool blockDead = PluginConfig.ChatReal_AllowDeadPlayerChat != null && !PluginConfig.ChatReal_AllowDeadPlayerChat.Value;
                        if (chatMessage == null || playerId < 0 || (blockDead && player.isPlayerDead))
                        {
                            if (blockDead && player.isPlayerDead)
                            {
                                PatchHelper.LogInfo(player, "HUDManager.AddPlayerChatMessageServerRpc rejected", "dead player");
                            }
                            return false;
                        }
                        if (chatMessage.Length > 64 ||
                            chatMessage.IndexOf('\n') >= 0 || chatMessage.IndexOf('\r') >= 0 ||
                            chatMessage.IndexOf("<size", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            chatMessage.IndexOf("<quad", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            chatMessage.IndexOf("<sprite", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            chatMessage.IndexOf("<material", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            chatMessage.IndexOf("<font", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            chatMessage.IndexOf("<voffset", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            chatMessage.IndexOf("<cspace", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            chatMessage.IndexOf("<line-height", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            chatMessage.IndexOf("<color", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            PatchHelper.LogInfo(player, "HUDManager.AddPlayerChatMessageServerRpc rejected", $"invalid/rich-text chat len={chatMessage.Length}");
                            return false;
                        }
                        if (playerId < StartOfRound.Instance.allPlayerScripts.Length && StartOfRound.Instance.allPlayerScripts[playerId] != null)
                        {
                            if (StartOfRound.Instance.allPlayerScripts[playerId] != player)
                            {
                                PatchHelper.ShowMessage(PatchHelper.locale.Msg_GetString("ChatReal", new Dictionary<string, string>()
                                {
                                    { "{player}", player.playerUsername },
                                    { "{player2}", StartOfRound.Instance.allPlayerScripts[playerId].playerUsername },
                                }));
                                if (PluginConfig.ChatReal2.Value)
                                {
                                    PatchHelper.KickPlayer(player);
                                }
                                return false;
                            }

                            bool allowed = CooldownManager.CheckCooldown("Chat", player);
                            if (allowed && PatchHelper.locale.current_language == "zh_CN")
                            {
                                HUDManager.Instance.AddPlayerChatMessageClientRpc(chatMessage, playerId);
                                return false;
                            }
                            return allowed;
                        }

                        return false;
                    }
                    catch (Exception ex)
                    {
                        PatchHelper.LogInfo(ex.ToString());
                        return false;
                    }
                }
            }
            else if (player == null)
            {
                return false;
            }

            return true;
        }
    }
}
