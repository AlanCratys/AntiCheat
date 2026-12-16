using AntiCheat.Utils;

using BepInEx;
using BepInEx.Configuration;

namespace AntiCheat
{
    internal static class PluginConfig
    {
        public enum MessageType
        {
            GUI,
            HostChat,
            PublicChat,
        }

        public static FeatureConfig Shovel = null!;
        public static FeatureConfig ShipBuild = null!;
        public static FeatureConfig Landmine = null!;
        public static FeatureConfig InfiniteAmmo = null!;
        public static FeatureConfig Mask = null!;
        public static FeatureConfig Gift = null!;
        public static FeatureConfig Turret = null!;
        public static FeatureConfig Invisibility = null!;
        public static FeatureConfig KillEnemy = null!;
        public static FeatureConfig SpawnWebTrap = null!;
        public static FeatureConfig Map = null!;
        public static FeatureConfig FreeBuy = null!;
        public static FeatureConfig RemoteTerminal = null!;
        public static FeatureConfig Nameless = null!;
        public static FeatureConfig DespawnItem = null!;
        public static FeatureConfig ChatReal = null!;
        public static FeatureConfig ShipLight = null!;
        public static FeatureConfig TerminalNoise = null!;
        public static FeatureConfig ItemCooldown = null!;
        public static FeatureConfig Health = null!;
        public static FeatureConfig RPCReport = null!;
        public static FeatureConfig Boss = null!;
        public static FeatureConfig GrabObject = null!;
        public static FeatureConfig Jetpack = null!;
        public static FeatureConfig Enemy = null!;
        public static FeatureConfig KeepItemTp = null!;

        public static ConfigEntry<bool> IgnoreClientConfig = null!;
        public static ConfigEntry<string> Prefix = null!;
        public static ConfigEntry<string> PlayerJoin = null!;
        public static ConfigEntry<bool> Log = null!;
        public static ConfigEntry<int> LogSizeMB, RepeatLogMs, RepeatNoticeMs;
        public static ConfigEntry<bool> CoordinateJoin, AnnounceStart, SessionSummary, CompatibilityReport;
        public static ConfigEntry<bool> OperationLog = null!;
        public static ConfigEntry<bool> ShipConfig = null!;
        public static ConfigEntry<int> ShipConfig2 = null!;
        public static ConfigEntry<string> ShipConfig3 = null!;
        public static ConfigEntry<int> ShipConfig4 = null!;
        public static ConfigEntry<bool> Ship_Kick = null!;
        public static ConfigEntry<bool> ShipSetting_OnlyOneVote = null!;
        public static ConfigEntry<bool> ShipSetting_ChangToFreeMoon = null!;
        public static ConfigEntry<int> ShipLight_Cooldown = null!;
        public static ConfigEntry<int> TerminalNoise_Cooldown = null!;
        public static ConfigEntry<int> ChatReal_Cooldown = null!;
        public static ConfigEntry<bool> ChatReal_AllowDeadPlayerChat = null!;
        public static ConfigEntry<bool> Boss_AllowRemoteSell = null!;
        public static ConfigEntry<int> RPCReport_Delay = null!;
        public static ConfigEntry<bool> RPCReport_Hit = null!;
        public static ConfigEntry<bool> RPCReport_KillPlayer = null!;
        public static ConfigEntry<bool> Shovel3 = null!;
        public static ConfigEntry<bool> DisableShipPvP = null!;
        public static ConfigEntry<bool> GrabObject_SendLog = null!;
        public static ConfigEntry<bool> GrabObject_MoreSlot = null!;
        public static ConfigEntry<bool> GrabObject_TwoHand = null!;
        public static ConfigEntry<bool> GrabObject_BeltBag = null!;
        public static ConfigEntry<bool> ThrowObjectGuard_Enable = null!;
        public static ConfigEntry<bool> ThrowObjectGuard_AllowInShipUnheldSort = null!;
        public static ConfigEntry<bool> RagdollTagFix_Enable = null!;
        public static ConfigEntry<MessageType> DetectedMessageType = null!;

        public static ConfigEntry<bool> Shovel2 => Shovel.KickEntry!;
        public static ConfigEntry<bool> ShipBuild2 => ShipBuild.KickEntry!;
        public static ConfigEntry<bool> ItemCooldown2 => ItemCooldown.KickEntry!;
        public static ConfigEntry<bool> DespawnItem2 => DespawnItem.KickEntry!;
        public static ConfigEntry<bool> ChatReal2 => ChatReal.KickEntry!;
        public static ConfigEntry<bool> Mask2 => Mask.KickEntry!;
        public static ConfigEntry<bool> Gift2 => Gift.KickEntry!;
        public static ConfigEntry<bool> Turret2 => Turret.KickEntry!;
        public static ConfigEntry<bool> InfiniteAmmo2 => InfiniteAmmo.KickEntry!;
        public static ConfigEntry<bool> Invisibility2 => Invisibility.KickEntry!;
        public static ConfigEntry<bool> Boss2 => Boss.KickEntry!;
        public static ConfigEntry<bool> Jetpack2 => Jetpack.KickEntry!;
        public static ConfigEntry<bool> Landmine2 => Landmine.KickEntry!;
        public static ConfigEntry<bool> SpawnWebTrap2 => SpawnWebTrap.KickEntry!;
        public static ConfigEntry<bool> KillEnemy2 => KillEnemy.KickEntry!;
        public static ConfigEntry<bool> Map2 => Map.KickEntry!;
        public static ConfigEntry<bool> FreeBuy2 => FreeBuy.KickEntry!;
        public static ConfigEntry<bool> FreeBuy_Kick => FreeBuy.KickEntry!;
        public static ConfigEntry<bool> RemoteTerminal2 => RemoteTerminal.KickEntry!;
        public static ConfigEntry<bool> Nameless2 => Nameless.KickEntry!;
        public static ConfigEntry<bool> GrabObject_Kick => GrabObject.KickEntry!;
        public static ConfigEntry<bool> Health_Recover => Health.EnableEntry;
        public static ConfigEntry<bool> Health_Kick => Health.KickEntry!;
        public static ConfigEntry<bool> RPCReport_Kick => RPCReport.KickEntry!;

        internal static void Init(BaseUnityPlugin plugin)
        {
            var config = plugin.Config;
            var localizationManager = AntiCheatPlugin.localizationManager;

            IgnoreClientConfig = config.Bind(
                "VersionSetting",
                "NetworkSetting",
                false,
                localizationManager.Cfg_GetString("NetworkSetting"));

            Prefix = config.Bind(
                "ServerNameSetting",
                "Prefix",
                "AC",
                localizationManager.Cfg_GetString("Prefix"));

            Log = config.Bind(
                "LogSetting",
                "Log",
                true,
                localizationManager.Cfg_GetString("Log"));

            LogSizeMB = config.Bind("LogSetting", "LogSizeMB", 8, new ConfigDescription("（仅房主生效，范围 1~128 MB，默认 8）单份 AntiCheat.log 体积上限，超出自动轮转并额外保留 3 份旧日志。\nMB per AntiCheat.log file before rotation (keeps three backups).", new AcceptableValueRange<int>(1, 128)));
            RepeatLogMs = config.Bind("LogSetting", "RepeatLogMs", 750, new ConfigDescription("（仅房主生效，范围 0~10000 毫秒，默认 750）相同反作弊日志的合并静默窗口；设为 0 关闭合并，逐条写入。\nCooldown window (ms) for suppressing duplicate log lines (0 disables).", new AcceptableValueRange<int>(0, 10000)));
            RepeatNoticeMs = config.Bind("LogSetting", "RepeatNoticeMs", 3000, new ConfigDescription("（仅房主生效，范围 0~30000 毫秒，默认 3000）相同聊天告警播报的合并冷却窗口；设为 0 关闭合并。\nCooldown window (ms) for suppressing duplicate chat notices (0 disables).", new AcceptableValueRange<int>(0, 30000)));
            CoordinateJoin = config.Bind("LogSetting", "CoordinateJoin", true, "（仅房主生效，默认 true）开启后检测到 StayLobby 独立入房通知已启用时优先交由其播报，避免重复提示；关闭后始终由 AntiCheat 播报。\nPrefer active StayLobby join notices when co-installed to avoid duplicates.");
            AnnounceStart = config.Bind("LogSetting", "AnnounceStart", true, "（仅房主生效，默认 true）开启后每个房间仅在首次开局时播报反作弊版本提示；关闭后取消开局版本播报。\nAnnounce AntiCheat version once per lobby on first round start.");
            SessionSummary = config.Bind("LogSetting", "SessionSummary", true, "（仅房主生效，默认 true）开启后在回合切换或退出时于日志汇总本轮告警与合并次数；关闭后不输出汇总。\nLog alert and duplicate-suppression summary counts at round boundaries.");
            CompatibilityReport = config.Bind("LogSetting", "CompatibilityReport", false, "（本地诊断，默认 false，修改后重启生效）开启后启动时将与其他 Mod 共用的 Harmony 补丁目标输出至 BepInEx/config/AntiCheat.compat.txt；关闭后不生成。\nWrite local shared Harmony patch overlap report to BepInEx/config/AntiCheat.compat.txt on startup (requires restart).");
            OperationLog = config.Bind(
                "LogSetting",
                "OperationLog",
                true,
                localizationManager.Cfg_GetString("OperationLog"));

            ShipConfig = config.Bind(
                "ShipSetting",
                "StartGameOnlyHost",
                true,
                localizationManager.Cfg_GetString("ShipSetting"));

            Ship_Kick = config.Bind(
                "ShipSetting",
                "Kick",
                false,
                localizationManager.Cfg_GetString("ShipConfig5"));

            ShipConfig2 = config.Bind(
                "ShipSetting",
                "StartGamePlayerCount",
                8,
                localizationManager.Cfg_GetString("ShipConfig2"));

            ShipConfig3 = config.Bind(
                "ShipSetting",
                "EndGamePlayerTime",
                "14:00",
                localizationManager.Cfg_GetString("ShipConfig3"));

            ShipConfig4 = config.Bind(
                "ShipSetting",
                "EndGamePlayerCount",
                50,
                localizationManager.Cfg_GetString("ShipConfig4"));

            ShipSetting_OnlyOneVote = config.Bind(
                "ShipSetting",
                "OnlyOneVote",
                true,
                localizationManager.Cfg_GetString("ShipConfig6"));

            ShipSetting_ChangToFreeMoon = config.Bind(
                "ShipSetting",
                "ChangToFreeMoon",
                false,
                localizationManager.Cfg_GetString("ChangToFreeMoon"));

            ShipBuild = new FeatureConfig(config, "ShipBuildSetting", localizationManager.Cfg_GetString("ShipBuild"));
            ItemCooldown = new FeatureConfig(config, "ItemCooldownSetting", localizationManager.Cfg_GetString("ItemCooldown"));
            ShipLight = new FeatureConfig(config, "ShipLightSettings", localizationManager.Cfg_GetString("ShipLight"), hasKick: false);
            TerminalNoise = new FeatureConfig(config, "TerminalNoiseSettings", localizationManager.Cfg_GetString("ShipTerminal"), hasKick: false);
            DespawnItem = new FeatureConfig(config, "DespawnItemSettings", localizationManager.Cfg_GetString("DespawnItem"));
            ChatReal = new FeatureConfig(config, "ChatRealSettings", localizationManager.Cfg_GetString("ChatReal"));
            Mask = new FeatureConfig(config, "MaskSettings", localizationManager.Cfg_GetString("Mask"));
            Gift = new FeatureConfig(config, "GiftSettings", localizationManager.Cfg_GetString("Gift"));
            Turret = new FeatureConfig(config, "TurretSettings", localizationManager.Cfg_GetString("Turret"));
            InfiniteAmmo = new FeatureConfig(config, "InfiniteAmmoSettings", localizationManager.Cfg_GetString("InfiniteAmmo"));
            Invisibility = new FeatureConfig(config, "InvisibilitySettings", localizationManager.Cfg_GetString("Invisibility"));
            Boss = new FeatureConfig(config, "BossSetting", localizationManager.Cfg_GetString("Boss"));
            Jetpack = new FeatureConfig(config, "JetpackSetting", localizationManager.Cfg_GetString("Jetpack"));
            Landmine = new FeatureConfig(config, "LandmineSetting", localizationManager.Cfg_GetString("Landmine"));
            SpawnWebTrap = new FeatureConfig(config, "SpawnWebTrapSetting", localizationManager.Cfg_GetString("SpawnWebTrap"));
            Enemy = new FeatureConfig(config, "EnemySetting", localizationManager.Cfg_GetString("Enemy"), hasKick: false);
            KeepItemTp = new FeatureConfig(config, "KeepItemTpSetting", localizationManager.Cfg_GetString("KeepItemTp"), hasKick: true);
            KillEnemy = new FeatureConfig(config, "KillEnemySetting", localizationManager.Cfg_GetString("KillEnemy"));
            Map = new FeatureConfig(config, "MapSetting", localizationManager.Cfg_GetString("Map"));
            FreeBuy = new FeatureConfig(config, "FreeBuySettings", localizationManager.Cfg_GetString("FreeBuy"));
            RemoteTerminal = new FeatureConfig(config, "RemoteTerminalSettings", localizationManager.Cfg_GetString("RemoteTerminal"));
            Nameless = new FeatureConfig(config, "NamelessSettings", localizationManager.Cfg_GetString("Nameless"));
            Health = new FeatureConfig(config, "HealthSetting", localizationManager.Cfg_GetString("Health_Recover"));
            RPCReport = new FeatureConfig(config, "RPCReportSetting", localizationManager.Cfg_GetString("RPCReport"));
            Shovel = new FeatureConfig(config, "ShovelSettings", localizationManager.Cfg_GetString("Shovel"));
            GrabObject = new FeatureConfig(config, "GrabObjectSetting", localizationManager.Cfg_GetString("GrabObject"));

            ShipLight_Cooldown = config.Bind(
                "ShipLightSettings",
                "Cooldown",
                2000,
                localizationManager.Cfg_GetString("Cooldown"));

            TerminalNoise_Cooldown = config.Bind(
                "TerminalNoiseSettings",
                "Cooldown",
                1000,
                localizationManager.Cfg_GetString("Cooldown"));

            ChatReal_Cooldown = config.Bind(
                "ChatRealSettings",
                "Cooldown",
                100,
                localizationManager.Cfg_GetString("Cooldown"));

            ChatReal_AllowDeadPlayerChat = config.Bind(
                "ChatRealSettings",
                "AllowDeadPlayerChat",
                true,
                "When true, allows dead/spectator players to send chat messages (compatible with AdvancedSpectator / Enhanced-Spectator and dead-chat/command mods) while still enforcing sender identity, length limit, rich-text anti-lag filtering, and chat cooldown.\n[中文] （仅房主生效，默认 true）开启后允许死亡/观战玩家发送聊天消息（兼容增强观战 AdvancedSpectator / Enhanced-Spectator 及聊天指令 Mod），同时仍校验发言者身份、长度上限、富文本防卡顿和聊天冷却；关闭后禁止死亡玩家通过原版聊天 RPC 发言。");

            Boss_AllowRemoteSell = config.Bind(
                "BossSetting",
                "AllowRemoteSell",
                true,
                "When true, allows remote selling mods (e.g. GrabToSellUpdated, terminal sell commands) to place items on the company desk from afar or from ship floor, while still blocking dead players, stealing items held by other players, invalid objects, and duplicate desk entries.\n[中文] （仅房主生效，默认 true）开启后允许客机使用远程出售 Mod（如 GrabToSellUpdated、终端出售指令）从飞船或远处向公司柜台放货，同时仍拦截死亡玩家、无效物品、抢夺他人手中物品和重复入柜；关闭后恢复严格近距手持校验。");

            RPCReport_Delay = config.Bind(
                "RPCReportSetting",
                "Delay",
                1000,
                localizationManager.Cfg_GetString("RPCReport_Delay"));

            RPCReport_Hit = config.Bind(
                "RPCReportSetting",
                "Hit",
                true,
                localizationManager.Cfg_GetString("RPCReport_Hit"));

            RPCReport_KillPlayer = config.Bind(
                "RPCReportSetting",
                "KillPlayer",
                true,
                localizationManager.Cfg_GetString("RPCReport_KillPlayer"));

            DetectedMessageType = config.Bind(
                "DetectedMessageType",
                "Type",
                MessageType.PublicChat,
                localizationManager.Cfg_GetString("DetectedMessageType"));

            PlayerJoin = config.Bind(
                "MsgSettings",
                "PlayerJoinShip",
                localizationManager.Msg_GetString("wlc_player"),
                localizationManager.Cfg_GetString("PlayerJoinShip"));

            Shovel3 = config.Bind(
                "ShovelSettings",
                "EmptyHand",
                false,
                localizationManager.Cfg_GetString("Shovel2"));

            DisableShipPvP = config.Bind(
                "ShovelSettings",
                "DisableShipPvP",
                false,
                "When true, blocks player-vs-player melee/weapon damage while either player is inside the ship.\n[中文] （仅房主生效，默认 false）开启后禁止玩家在飞船内互相造成伤害。");

            GrabObject_SendLog = config.Bind(
                "GrabObjectSetting",
                "SendLog",
                true,
                localizationManager.Cfg_GetString("GrabObject_SendLog"));

            GrabObject_MoreSlot = config.Bind(
                "GrabObjectSetting",
                "MoreSlot",
                true,
                localizationManager.Cfg_GetString("GrabObject_MoreSlot"));

            GrabObject_TwoHand = config.Bind(
                "GrabObjectSetting",
                "TwoHand",
                true,
                localizationManager.Cfg_GetString("GrabObject_TwoHand"));

            GrabObject_BeltBag = config.Bind(
                "GrabObjectSetting",
                "BeltBag",
                true,
                localizationManager.Cfg_GetString("GrabObject_BeltBag"));

            ThrowObjectGuard_Enable = config.Bind(
                "ThrowObjectSetting",
                "Enable",
                true,
                "Block invalid/unheld ThrowObjectServerRpc & PlaceObjectServerRpc calls on host and suppress redundant vanilla ThrowObjectClientRpc mismatch error spam.\n[中文] （仅房主生效，默认 true）开启后拦截无效或未持有物品的丢弃/放置 RPC，并抑制多槽位掉落时的原版 ThrowObjectClientRpc 报错刷屏；关闭后恢复原版放行。");

            ThrowObjectGuard_AllowInShipUnheldSort = config.Bind(
                "ThrowObjectSetting",
                "AllowInShipUnheldSort",
                false,
                "When true, allows clients to throw/place unheld loose items inside the ship (e.g. client-side ship-sorting mods) while still suppressing mismatch LogError spam. When false, blocks unheld throw/place RPCs completely.\n[中文] （仅房主且 ThrowObjectSetting.Enable 开启时生效，默认 false）开启后允许客机整理船内无人持有的地上物品（兼容客机理货模组）并继续过滤红字刷屏；关闭后一律拦截未持有物品的丢弃/放置 RPC。");

            RagdollTagFix_Enable = config.Bind(
                "CompatibilitySetting",
                "FixPlayerRagdollTagOver4",
                true,
                "Prevents Unity 'Tag: PlayerRagdoll4 is not defined.' errors in 5+ player lobbies (MoreCompany) when player index >= 4 dies, and fixes PlayerPhysicsRegion parenting for 5+ player corpses.\n[中文] （本地兼容补丁，默认 true）开启后修复 5 人以上房间（MoreCompany）中 5 号及以后玩家死亡触发的 Unity 'Tag: PlayerRagdoll4 is not defined.' 报错，并同步修复其尸体在载具/电梯物理区域中的挂载；关闭后恢复原版逻辑。");

         

            CooldownManager.Reset();
            RegisterCooldown("TerminalNoise", TerminalNoise.EnableEntry, TerminalNoise_Cooldown);
            RegisterCooldown("ShipLight", ShipLight.EnableEntry, ShipLight_Cooldown);
            RegisterCooldown("Chat", ChatReal.EnableEntry, ChatReal_Cooldown);
            CooldownManager.RegisterCooldownGroup("ShipDoor", () => ShipLight.EnableEntry.Value, () => 0.4f);
            CooldownManager.RegisterCooldownGroup("ShipHorn", () => TerminalNoise.EnableEntry.Value, () => 0.5f);
            CooldownManager.RegisterCooldownGroup("SoundSpam", () => TerminalNoise.EnableEntry.Value, () => 0.25f);
            CooldownManager.RegisterCooldownGroup("ShipBuild", () => ShipBuild.EnableEntry.Value, () => 0.5f);

            AntiCheatPlugin.LogInfo(localizationManager.Log_GetString("load"));
        }

        private static void RegisterCooldown(string name, ConfigEntry<bool> enable, ConfigEntry<int> cooldownMs)
        {
            CooldownManager.RegisterCooldownGroup(
                name,
                () => enable.Value,
                () => cooldownMs.Value / 1000f);
        }
    }
}
