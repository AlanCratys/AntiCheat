using HarmonyLib;

using System.Collections.Generic;
using System.Linq;

using Unity.Netcode;

namespace AntiCheat.Patches
{
    [HarmonyPatch(typeof(Terminal))]
    [HarmonyWrapSafe]
    public static class TerminalTransactionPatch
    {
        [HarmonyPatch("__rpc_handler_4003509079")]
        [HarmonyPrefix]
        public static bool BuyItemsServerRpc(NetworkBehaviour target, FastBufferReader reader, __RpcParams rpcParams)
        {
            if (PatchHelper.Check(rpcParams, out var player))
            {
                if (PluginConfig.RemoteTerminal.Value &&
                    !PatchHelper.CheckRemoteTerminal(player, "Terminal.BuyItemsServerRpc"))
                {
                    return false;
                }
                reader.ReadValueSafe(out bool flag, default);
                int[] boughtItems = null;
                if (flag)
                {
                    reader.ReadValueSafe(out boughtItems, default);
                }
                ByteUnpacker.ReadValueBitPacked(reader, out int newGroupCredits);
                reader.Seek(0);
                var term = (Terminal)target;
                var catalog = term.buyableItemsList;
                if (boughtItems != null && boughtItems.Length == 0 &&
                    newGroupCredits >= 0 && newGroupCredits < PatchHelper.Money &&
                    AntiCheatPlugin.IsPluginInstalled("FlipMods.HotbarPlus"))
                {
                    return true;
                }
                if (newGroupCredits < 0 || catalog == null || boughtItems == null || boughtItems.Length == 0 || boughtItems.Length > 12 ||
                    boughtItems.Any(i => i < 0 || i >= catalog.Length || catalog[i] == null))
                    return false;
                if (PluginConfig.FreeBuy.Value)
                {
                    int expectedTotalCost = 0;
                    bool hasRealPrices = true;
                    foreach (var idx in boughtItems)
                    {
                        int baseCost = catalog[idx].creditsWorth;
                        if (baseCost <= 0) { hasRealPrices = false; break; }
                        int pct = (term.itemSalesPercentages != null && idx < term.itemSalesPercentages.Length && term.itemSalesPercentages[idx] > 0)
                            ? term.itemSalesPercentages[idx]
                            : 100;
                        expectedTotalCost += UnityEngine.Mathf.RoundToInt(baseCost * (pct / 100f));
                    }

                    if (PatchHelper.Money == newGroupCredits || PatchHelper.Money == 0 ||
                        (hasRealPrices && expectedTotalCost > 0 && (PatchHelper.Money < expectedTotalCost || newGroupCredits > PatchHelper.Money - expectedTotalCost)))
                    {
                        PatchHelper.ShowMessage(PatchHelper.locale.Msg_GetString("FreeBuy_Item", new Dictionary<string, string>()
                        {
                            { "{player}", player.playerUsername },
                            { "{items}", string.Join(",", boughtItems.GroupBy(x => catalog[x].itemName).Select(g => g.Count() == 1 ? g.Key : $"{g.Key}*{g.Count()}")) }
                        }));
                        if (PluginConfig.FreeBuy_Kick.Value)
                        {
                            PatchHelper.KickPlayer(player);
                        }
                        return false;
                    }
                    else if (newGroupCredits > PatchHelper.Money || PatchHelper.Money < 0)
                    {
                        PatchHelper.ShowMessage(PatchHelper.locale.Msg_GetString("FreeBuy_SetMoney", new Dictionary<string, string>()
                        {
                            { "{player}", player.playerUsername },
                            { "{Money}", (newGroupCredits - PatchHelper.Money).ToString() }
                        }));
                        if (PluginConfig.FreeBuy_Kick.Value)
                        {
                            PatchHelper.KickPlayer(player);
                        }
                        return false;
                    }
                }
                if (PluginConfig.OperationLog.Value)
                {
                    PatchHelper.ShowMessageHostOnly(PatchHelper.locale.OperationLog_GetString("BuyItem", new Dictionary<string, string>()
                    {
                        { "{player}", player.playerUsername },
                        { "{items}", string.Join(",", boughtItems.GroupBy(x => catalog[x].itemName).Select(g => g.Count() == 1 ? g.Key : $"{g.Key}*{g.Count()}")) }
                    }));
                }
            }
            else if (player == null)
            {
                return false;
            }
            return true;
        }

        [HarmonyPrefix]
        [HarmonyPatch("__rpc_handler_2452398197")]
        public static bool BuyVehicleServerRpc(NetworkBehaviour target, FastBufferReader reader, __RpcParams rpcParams)
        {
            if (PatchHelper.Check(rpcParams, out var player))
            {
                if (PluginConfig.RemoteTerminal.Value &&
                    !PatchHelper.CheckRemoteTerminal(player, "Terminal.BuyVehicleServerRpc"))
                {
                    return false;
                }
                ByteUnpacker.ReadValueBitPacked(reader, out int vehicleID);
                ByteUnpacker.ReadValueBitPacked(reader, out int newGroupCredits);
                reader.ReadValueSafe(out bool useWarranty, default);
                reader.Seek(0);
                var term = (Terminal)target;
                var vehicles = term.buyableVehicles;
                if (newGroupCredits < 0 || vehicles == null || vehicleID < 0 || vehicleID >= vehicles.Length)
                    return false;
                if (PluginConfig.FreeBuy.Value)
                {
                    if (!(useWarranty && term.hasWarrantyTicket))
                    {
                        int vehiclePrice = vehicles[vehicleID] != null ? vehicles[vehicleID].creditsWorth : 0;
                        if (PatchHelper.Money == newGroupCredits || PatchHelper.Money == 0 ||
                            (vehiclePrice > 0 && (PatchHelper.Money < vehiclePrice || newGroupCredits > PatchHelper.Money - vehiclePrice)))
                        {
                            PatchHelper.ShowMessage(PatchHelper.locale.Msg_GetString("FreeBuy_Item", new Dictionary<string, string>()
                            {
                                { "{player}", player.playerUsername },
                                { "{items}", PatchHelper.locale.Item_GetString("Cruiser") }
                            }));
                            if (PluginConfig.FreeBuy_Kick.Value)
                            {
                                PatchHelper.KickPlayer(player);
                            }
                            return false;
                        }
                        else if (newGroupCredits > PatchHelper.Money || PatchHelper.Money < 0)
                        {
                            PatchHelper.ShowMessage(PatchHelper.locale.Msg_GetString("FreeBuy_SetMoney", new Dictionary<string, string>()
                            {
                                { "{player}", player.playerUsername },
                                { "{Money}", (newGroupCredits - PatchHelper.Money).ToString() }
                            }));
                            if (PluginConfig.FreeBuy_Kick.Value)
                            {
                                PatchHelper.KickPlayer(player);
                            }
                            return false;
                        }
                    }
                }
                if (PluginConfig.OperationLog.Value)
                {
                    PatchHelper.ShowMessageHostOnly(PatchHelper.locale.OperationLog_GetString("BuyItem", new Dictionary<string, string>()
                    {
                        { "{player}", player.playerUsername },
                        { "{items}", PatchHelper.locale.Item_GetString("Cruiser") }
                    }));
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
