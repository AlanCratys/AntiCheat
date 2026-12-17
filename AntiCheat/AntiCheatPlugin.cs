using AntiCheat;
using AntiCheat.Locale;

using System.Linq;
using BepInEx.Bootstrap;
using BepInEx;
using BepInEx.Logging;

using GameNetcodeStuff;

using HarmonyLib;

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Threading;

[BepInPlugin(LCMPluginInfo.PLUGIN_GUID, LCMPluginInfo.PLUGIN_NAME, LCMPluginInfo.PLUGIN_VERSION)]
public class AntiCheatPlugin : BaseUnityPlugin
{
    internal static ManualLogSource Log = null!;
    internal static LocalizationManager localizationManager = null!;

    private static readonly EventWindow Notices = new EventWindow();
    private static readonly EventWindow Logs = new EventWindow();
    private static int alerts;
    private static bool announced;
    private static bool warnedAboutFile;
    private static long Now => System.Diagnostics.Stopwatch.GetTimestamp() * 1000L / System.Diagnostics.Stopwatch.Frequency;

    private void Start()
    {
        if (PluginConfig.CompatibilityReport?.Value != true) return;
        try
        {
            var rows = new List<string> { "Shared Harmony targets (method and plugin IDs only)" };
            foreach (var method in Harmony.GetAllPatchedMethods())
            {
                var owners = Harmony.GetPatchInfo(method)?.Owners;
                if (owners == null || owners.Count < 2) continue;
                if (!owners.Any(id => id == LCMPluginInfo.PLUGIN_GUID || id.StartsWith("ALAN_TEAM.", StringComparison.Ordinal))) continue;
                rows.Add($"{method.DeclaringType?.Name}.{method.Name} {string.Join(",", owners.OrderBy(id => id))}");
            }
            File.WriteAllLines(Path.Combine(Paths.ConfigPath, "AntiCheat.compat.txt"), rows);
        }
        catch (Exception ex)
        {
            Log.LogWarning($"[Compat] Report failed ({ex.GetType().Name})");
        }
    }

    internal static bool IsPluginInstalled(string guid)
    {
        return !string.IsNullOrEmpty(guid) &&
               Chainloader.PluginInfos != null &&
               Chainloader.PluginInfos.ContainsKey(guid);
    }

    internal static bool HasJoinNotifier()
    {
        if (PluginConfig.CoordinateJoin?.Value != true || !GameNetworkManager.Instance || !GameNetworkManager.Instance.currentLobby.HasValue) return false;
        if (!Chainloader.PluginInfos.TryGetValue("ALAN_TEAM.StayLobby", out var plugin) || !plugin.Instance) return false;
        if (Chainloader.PluginInfos.ContainsKey("mattymatty.LobbyControl")) return false;
        if (!plugin.Instance.Config.TryGetEntry<bool>("Lobby", "ShowJoinNotifications", out var enabled) || !enabled.Value) return false;
        var approval = AccessTools.Method(typeof(GameNetworkManager), "ConnectionApproval");
        return approval != null && Harmony.GetPatchInfo(approval)?.Finalizers.Any(p => p.owner == "ALAN_TEAM.StayLobby") == true;
    }

    internal static bool ShouldAnnounce()
    {
        if (announced || PluginConfig.AnnounceStart?.Value != true) return false;
        announced = true;
        return true;
    }

    private static readonly ConcurrentQueue<string> PendingLogLines = new ConcurrentQueue<string>();
    private static readonly AutoResetEvent LogFlushSignal = new AutoResetEvent(false);
    private static Thread _logWriterThread;
    private static volatile bool _logWriterRunning;

    private static readonly MethodInfo AddChatMessageMethod =
        AccessTools.DeclaredMethod(typeof(HUDManager), "AddChatMessage");

    private static readonly MethodInfo AddTextMessageClientRpcMethod =
        AccessTools.DeclaredMethod(typeof(HUDManager), "AddTextMessageClientRpc");

    private static readonly Action<HUDManager, string, string, int, bool> AddChatMessageDelegate =
        CreateSafeDelegate<Action<HUDManager, string, string, int, bool>>(AddChatMessageMethod);

    private static readonly Action<HUDManager, string> AddTextMessageClientRpcDelegate =
        CreateSafeDelegate<Action<HUDManager, string>>(AddTextMessageClientRpcMethod);

    private static T CreateSafeDelegate<T>(MethodInfo method) where T : Delegate
    {
        if (method == null) return null;
        try { return (T)Delegate.CreateDelegate(typeof(T), method); }
        catch { return null; }
    }

    internal static bool IsLogEnabled =>
        (PluginConfig.Log == null || PluginConfig.Log.Value) &&
        (StartOfRound.Instance == null || StartOfRound.Instance.IsHost);

    private void Awake()
    {
        Log = Logger;

        localizationManager = new LocalizationManager();

        PluginConfig.Init(this);
        StartLogWriter();

        var harmony = new Harmony(LCMPluginInfo.PLUGIN_GUID);
        harmony.PatchAll(Assembly.GetExecutingAssembly());
    }

    private void OnApplicationQuit()
    {
        EndWindow();
        StopLogWriter();
    }

    private static void StartLogWriter()
    {
        if (_logWriterRunning)
        {
            return;
        }
        _logWriterRunning = true;
        _logWriterThread = new Thread(LogWriterLoop)
        {
            IsBackground = true,
            Name = "AntiCheat-LogWriter"
        };
        _logWriterThread.Start();
    }

    private static void StopLogWriter()
    {
        _logWriterRunning = false;
        LogFlushSignal.Set();
        _logWriterThread?.Join(1500);
    }

    private static void LogWriterLoop()
    {
        // Coalesce bursts without signalling a kernel event for every RPC.
        while (_logWriterRunning)
        {
            LogFlushSignal.WaitOne(100);
            while (!PendingLogLines.IsEmpty) FlushPendingLogs();
        }
        while (!PendingLogLines.IsEmpty) FlushPendingLogs();
    }

    private static void FlushPendingLogs()
    {
        if (PendingLogLines.IsEmpty)
        {
            return;
        }

        var batch = new List<string>(32);
        while (batch.Count < 256 && PendingLogLines.TryDequeue(out var line))
        {
            batch.Add(line);
        }

        if (batch.Count == 0)
        {
            return;
        }

        try
        {
            LogArchive.Append("AntiCheat.log", batch, (PluginConfig.LogSizeMB?.Value ?? 8) * 1024L * 1024L);
            warnedAboutFile = false;
        }
        catch (Exception ex)
        {
            if (!warnedAboutFile) Log.LogWarning($"AntiCheat.log write failed ({ex.GetType().Name}), see BepInEx log.");
            warnedAboutFile = true;
        }
    }

    internal static void EndWindow(bool newLobby = false)
    {
        if (newLobby) announced = false;
        long logs;
        lock (Logs) logs = Logs.Reset();
        long notices = Notices.Reset();
        if ((PluginConfig.SessionSummary?.Value ?? false) && logs + notices + alerts > 0)
            LogInfo($"[Summary] 告警请求 / Alerts={alerts}, 合并重复项 / Suppressed logs={logs}, notices={notices}");
        alerts = 0;
    }

    public static void LogInfo(string info)
    {
        if (StartOfRound.Instance != null && !StartOfRound.Instance.IsHost)
        {
            return;
        }

        if (PluginConfig.Log == null || PluginConfig.Log.Value)
        {
            lock (Logs)
            {
                if (!Logs.Allow(info ?? "", Now, PluginConfig.RepeatLogMs?.Value ?? 750)) return;
            }
            Log.LogInfo(info);
            PendingLogLines.Enqueue($"[{DateTime.Now:MM-dd HH:mm:ss:ff}] {info}");
        }
    }

    public static void LogInfo(PlayerControllerB player, string rpc)
    {
        if (!IsLogEnabled) return;
        LogInfo($"{player.playerUsername}({player.playerClientId}) -> {rpc};");
    }

    public static void LogInfo(PlayerControllerB player, string rpc, string a1)
    {
        if (!IsLogEnabled) return;
        LogInfo($"{player.playerUsername}({player.playerClientId}) -> {rpc};{a1}");
    }

    public static void LogInfo(PlayerControllerB player, string rpc, string a1, string a2)
    {
        if (!IsLogEnabled) return;
        LogInfo($"{player.playerUsername}({player.playerClientId}) -> {rpc};{a1}|{a2}");
    }

    public static void LogInfo(PlayerControllerB player, string rpc, params object[] param)
    {
        if (!IsLogEnabled) return;
        LogInfo($"{player.playerUsername}({player.playerClientId}) -> {rpc};{string.Join("|", param)}");
    }

    public static void ShowMessage(string msg, string dedupeKey = null)
    {
        alerts++;
        var showMessage = localizationManager
            .MessageFormat()
            .Replace("{Prefix}", localizationManager.Prefix())
            .Replace("{msg}", msg);

        if (HUDManager.Instance == null) return;
        if (dedupeKey != null && dedupeKey != msg && !Notices.Allow("key:" + dedupeKey, Now, PluginConfig.RepeatNoticeMs?.Value ?? 3000)) return;

        switch (PluginConfig.DetectedMessageType.Value)
        {
            case PluginConfig.MessageType.PublicChat:
                AddTextMessageClientRpc(showMessage);
                break;
            case PluginConfig.MessageType.HostChat:
                ShowMessageHostOnly(showMessage);
                break;
            default:
                LogInfo($"ShowGUI|{showMessage}");
                break;
        }
    }

    public static void ShowMessageHostOnly(string msg)
    {
        if (HUDManager.Instance == null)
        {
            return;
        }

        if (!Notices.Allow("host:" + msg, Now, PluginConfig.RepeatNoticeMs?.Value ?? 3000)) return;
        LogInfo($"ShowMessageHostOnly -> {msg}");
        if (AddChatMessageDelegate != null)
            AddChatMessageDelegate(HUDManager.Instance, msg, "", -1, false);
        else
            AddChatMessageMethod?.Invoke(HUDManager.Instance, new object[] { msg, "", -1, false });
    }

    public static void AddTextMessageClientRpc(string showMessage)
    {
        if (HUDManager.Instance == null)
        {
            return;
        }

        if (!Notices.Allow("public:" + showMessage, Now, PluginConfig.RepeatNoticeMs?.Value ?? 3000)) return;
        if (AddTextMessageClientRpcDelegate != null)
            AddTextMessageClientRpcDelegate(HUDManager.Instance, showMessage);
        else
            AddTextMessageClientRpcMethod?.Invoke(HUDManager.Instance, new object[] { showMessage });
    }
}
