# AntiCheat (Lethal Company V81)

**简体中文 / English** | [**维护仓库 Repo**](https://github.com/AlanCratys/AntiCheat) | [**上游仓库 Upstream**](https://github.com/chuxiaaaa/AntiCheat)

**仅房主安装即可生效（客机无需安装）** 的《致命公司》V81 房主端反作弊与防炸房模组。在保留原版与主流联机 Mod 体验的前提下，拦截常见恶意炸房、伪造身份、隔空刷怪/秒杀、零元购与刷屏卡顿。

> **Host-side only** anti-cheat & anti-griefing mod for **Lethal Company V81** (clients do not need to install). Blocks common griefing and exploit vectors with minimal frame-time overhead and built-in compatibility for popular mods.

---

## 0.9.2 对房主有什么变化？ / What's new for hosts

- **队友被巨人抓住后获救，或挣脱假面人时**，房主不会再因为抓取动画开始就倒计时等候死亡上报。普通撕咬和受伤也不再直接触发这项检查。
- **使用传送器时**，房主会等物品同步后再核对背包。逆向传送会核对使用者、设备和室内落点，减少正常传送触发的坐标警报。
- **多人同时引起无眼狗注意时**，房主会过滤重复的控制权请求，减少聊天刷屏。未通过校验的请求仍会被拒绝。

Hosts now distinguish interrupted grabs from confirmed kills, allow time for inventory updates after teleporting, and see fewer repeated warnings when multiple players attract a dog. Existing configs are preserved.

## 安装 / Installation

- **房主（Host）**：安装 [BepInExPack](https://thunderstore.io/c/lethal-company/p/BepInEx/BepInExPack)，将 `AntiCheat.dll` 与同级 `locales/` 文件夹放入 `BepInEx/plugins/AntiCheat/` 目录并启动游戏。首次启动后在 `BepInEx/config/AntiCheat.cfg` 生成完整中英双语配置（兼容 `LethalConfig` 实时调整）。
- **原有队友与后来者（Clients）**：**无需安装**本模组；装有原版或常规辅助 Mod 的客机均可直接加入。
- **多语言提示**：编辑 `locales/localization_cfg.json` 的 `current_language`（留空自动跟随系统语言，可手动指定 `zh_CN` / `en_US` / `ko_KR`）。

---

## 核心防护能力 / Core Protections

1. **连接与身份防护**：拦截防踢（Anti-Kick）、伪造 SteamID、已踢玩家重连与重复入房；房间名默认自动标注 `[AC]` 前缀（可留空关闭）。
2. **飞船发车与流程控制**：限制远程/死亡/未达条件强行拉杆降落或起飞、防提前投票刷票、限制飞船家具越界放置与远程收纳。
3. **战斗、武器与无敌检测**：校验铲子/小刀/霰弹枪伤害、射程、攻速与真实弹药消耗；拦截负数回血、跨玩家伪造受伤/击杀与高频 PvP 刷伤（可选开启船内禁 PvP）。
4. **怪物控怪与秒杀防护**：校验怪物处决、抓捕与爆炸请求（防跨人远程处决与假爆炸），拦截远程控怪、非法切换怪物状态、隔空秒杀与刷蜘蛛网。
5. **世界机关、巡航车与飞船系统**：防护公司柜台防强招老板与挑衅、地雷/炮塔/尖刺/桥梁防远程触发、巡航车在轨/远距破坏与弹射、飞船门/喇叭/灯光/噪音道具防刷屏。
6. **终端与经济安全**：拦截远程偷用终端、零元购（商品/载具/装饰/付费星球）与改钱，记录关键操作（入房/买物/换星/拔电）。
7. **聊天防伪与防卡顿**：拦截伪造他人发言、超长消息与富文本卡顿炸弹（`<size>`/`<quad>`/`<color>` 等），并带聊天冷却与告警合并防刷屏。
8. **物品与多槽位/多人兼容**：拦截隔空取物、双持/越槽违规拾取、伪造丢弃/放置、销毁关键物品、带物传送与面具/礼物盒多次刷取；内置 5 人以上房间（`MoreCompany`）尸体标签崩溃修复。

---

## 常用默认配置与兼容开关 / Key Defaults & Compatibility

| 配置项 | 默认值 | 说明 |
|---|---|---|
| `[BossSetting].AllowRemoteSell` | `true` | 允许远程出售 Mod（如 `GrabToSellUpdated`、终端出售指令）从飞船或远处向公司柜台放货；仍拦截死亡玩家、抢夺他人手中物品与柜台攻击。 |
| `[ChatRealSettings].AllowDeadPlayerChat` | `true` | 允许死亡/观战玩家发送聊天消息（兼容 `AdvancedSpectator` / `Enhanced-Spectator` 与死亡聊天指令）；仍拦截伪造身份、富文本炸弹与刷屏。 |
| `[ShovelSettings].DisableShipPvP` | `false` | 开启后禁止玩家在飞船内互相造成伤害。 |
| `[CompatibilitySetting].FixPlayerRagdollTagOver4` | `true` | 修复 5 人以上房间（`MoreCompany`）5 号及以后玩家死亡触发的 `PlayerRagdoll4` 未定义标签报错。 |
| `[ThrowObjectSetting].AllowInShipUnheldSort` | `false` | 开启后允许客机整理船内地上无人持有的物品（适配客机理货 Mod）。 |
| `[LogSetting].LogSizeMB` / `RepeatLogMs` / `RepeatNoticeMs` | `8` / `750` / `3000` | 自动日志轮转（保留 3 份旧日志）与重复日志/聊天告警合并静默窗口（设为 `0` 关闭合并）。 |
| `[LogSetting].CoordinateJoin` / `AnnounceStart` / `SessionSummary` / `CompatibilityReport` | `true` / `true` / `true` / `false` | 自动协同 `StayLobby` 入房通知与混装观战隔离；每房首局播报一次版本；按需生成 `BepInEx/config/AntiCheat.compat.txt` 共享补丁诊断报告。 |

### 已内置软兼容的主流 Mod
`StayLobby`、`AdvancedSpectator` / `Enhanced-Spectator`、`GrabToSellUpdated`、`MoreTerminalCommands`、`MagnetLock`、`BagConfig`、`GeneralImprovements`、`HotbarPlus`、`LostEnemyFix`、`MoreCompany`。

> 如遇到疑似误检测，请先在仅保留 `BepInExPack + AntiCheat` 的环境中复现，或在反馈时附上 `BepInEx/config/AntiCheat.compat.txt`（不含玩家隐私）。

---

## 已知限制与待实机确认项 / Known Limitations

- **移速与飞行外挂**：由于游戏位置由客机权威同步，房主端暂未内置通用速度/飞行误判拦截。
- **待进一步线上实机确认**：双真实 Steam 账号外网联机（当前已完成单账号 Steam 好友房大厅验证与双端本机隔离 LAN 全流程验证）以及 `Artifice` 星球 `RadMechAI` 爆炸实战触发仍在持续补充验证中。

- **0.9.2 验证范围**：已进行离线回归。多人同时逆向传送、自定义地图落点和高延迟房间仍需实机验证。

## 源码构建 / Build from source

在对应版本的源码目录中，使用 .NET 8 SDK 和本机 V81 游戏文件构建。将 GameDir 指向游戏根目录，BepInExCoreDir 指向 BepInEx 的 core 目录。发布包另需 Python 3.11+ 和 tcli。

```powershell
dotnet build AntiCheat/AntiCheat.csproj -c Release -p:GameDir="<game directory>" -p:BepInExCoreDir="<BepInEx core directory>"
```

## 灵感来源与致谢 / Inspiration & Credits

- **原作者 / Original Author**：感谢 **[chuxiaaaa](https://github.com/chuxiaaaa/AntiCheat)** 创建并长期维护原版 `AntiCheat` 模组，本 V81 维护版基于上游 `chuxiaaaa/AntiCheat` 构建并延续 Apache License 2.0 精神与署名。
- **防护参考 / Inspiration**：部分房主端联机安全边界参考了 [CharlesE2/HostFixes](https://thunderstore.io/c/lethal-company/p/CharlesE2/HostFixes/) 的社区已知漏洞清单，所有 V81 兼容、性能优化与跨 Mod 兼容逻辑均为独立实现（`FacepunchTransport` SteamID 映射保留上游原有署名）。
- **上游贡献者、翻译与测试人员**：
  - 游戏语言：中文 (`chuxiaaaa` & `CoolLKKPS`)、英文 (`DeathWrench` & `CoolLKKPS` & `glyphical`)、韩文 (`P-Asta`)
  - 文档翻译：中文 (`chuxiaaaa` & `CoolLKKPS`)、英文 (`NilaierMusic` & `CoolLKKPS`)、俄文 (`NilaierMusic`)、韩文 (`P-Asta`)
  - 测试人员：超级骇人鲸、Alan Backer、沈阳最速傳說疾走の猛虎！貴物刀一郎、柒小鸭 yz、喜欢睡觉の极茶龙、东南枝、Melissa、我不吃牛肉、Aueser
- **AI 辅助开发声明 / AI Assistance Disclosure**：本项目使用 AI 辅助编写兼容性修复、文档和测试脚本；公开发布至 Thunderstore 时已勾选 `AI Generated`（`ai-generated`）标签，并在随包附带的 `NOTICE.md` 中完整披露。图标由项目内开源矢量脚本 `thunderstore/icon.ps1` 生成。

[完整对应源码与构建文件 · Corresponding source and build files · v0.9.2](https://github.com/AlanCratys/AntiCheat/tree/v0.9.2)
