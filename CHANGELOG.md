# Changelog / 更新日志

## 0.9.2

### 中文
- 修复怪物普通攻击、巨人抓取和假面人处决被打断时，由于过早等待死亡上报而误踢玩家的问题。玩家离线或回合结束后会清理待确认记录。
- 减少无眼狗和红衣女孩切换目标时的重复仇恨告警。兼容戴面具死亡后生成假面人的正常顺序。
- 修复原版逆向传送被一律拦截的问题。传送后等待背包同步，并排除已经丢下又捡回的物品。
- 为房主端喷漆贴花列表增加越界保护。批量写入日志，减少频繁唤醒写入线程的开销。
- 蓝色盾牌图标改用系列编号 V81.05，与 BetterEmotes 的 V81.04 区分。

### English
- Stop treating ordinary hits or interrupted grabs as confirmed deaths. Clear pending checks on disconnect and at round end.
- Reduce repeated ownership warnings for eyeless dogs and ghost girls. Account for the order of death and mimic spawning when wearing a mask.
- Validate vanilla inverse teleports and wait for inventory sync before checking retained items. Exclude items dropped and picked up again.
- Guard against stale spray decal indices on the host and batch log writes.
- Move the shield icon to series number V81.05 so BetterEmotes keeps V81.04.

## 0.9.1

### 中文
- 精简安装包，源码和构建工具移至 GitHub。
- **修复 V81 正常玩家入房被误踢与全房拒连问题**：
  - 修复 `FacepunchTransport.OnConnecting` 使用 `ref ConnectionInfo` 且未过滤 `SteamID = 0` 导致映射表写入 `0`，进而将正常玩家误判为“伪造 SteamID”并连锁触发“使用 AntiKick 功能”把 `0` 拉黑、封死后续所有新玩家入房的问题。
  - 改为按值接收 `Connection` / `ConnectionInfo`，新增 `OnConnected` 与 `GameNetworkManager.ConnectionApproval` 权威 Steam 大厅成员交叉校验回退绑定，并严格禁止 `SteamID = 0` 写入身份映射或 `KickedClientIds` 黑名单。
  - 新增短暂入房身份同步宽限窗口（`SendNewPlayerValuesServerRpc` 完成后即刻关闭），避免正常客机早到的同步 RPC 被误判为 AntiKick，同时保留入房后的完整防伪与 AntiKick 拦截能力。

### English
- Reduced installed files. Source and build tools are available on GitHub.
- **Fixed V81 False-Positive Join Kick & Lobby Lockout**:
  - Fixed `FacepunchTransport.OnConnecting` passing `ConnectionInfo` by `ref` without guarding against `SteamID == 0`, which previously bound `0`, falsely kicked legitimate players for "spoofed SteamID" / "AntiKick", and added `0` to `KickedClientIds` (blocking all subsequent joiners).
  - Switched transport callbacks to by-value parameters, added `OnConnected` and `GameNetworkManager.ConnectionApproval` Steam lobby-verified fallback identity binding, and blocked `SteamID == 0` from ever entering identity maps or `KickedClientIds`.
  - Added a brief pre-identity join grace window (cleared immediately once `SendNewPlayerValuesServerRpc` succeeds) so early sync RPCs during normal joining do not trigger false AntiKick bans.

---

## 0.9.0

### 中文
- **全面适配 Lethal Company V81**：更新全套 V81 网络同步校验，兼容 V81 专属工具栏槽位（50 号槽）与 5 人以上房间（`MoreCompany`），内置修复 5 号及以后玩家死亡触发的 `PlayerRagdoll4` 标签报错。
- **全面增强防炸房与防作弊能力**：
  - 覆盖 V81 全怪物处决、抓捕与假爆炸防护，拦截远程跨人处决、怪物控怪与非法状态切换。
  - 加固公司柜台、飞船门、飞船磁铁、巡航车、喇叭、地雷、炮塔、尖刺、桥梁、终端与语音/噪音道具的远程恶意触发与刷屏拦截。
  - 新增聊天富文本防卡顿炸弹过滤、PvP 高频刷伤限流、可选飞船内禁 PvP（`DisableShipPvP`，默认关闭）、丢弃/放置物品防红字刷屏与已踢玩家传输层拒连。
- **默认兼顾常用便利与观战 Mod**：
  - 新增 `[BossSetting].AllowRemoteSell`（默认 `true`），允许客机使用远程出售 Mod，同时仍拦截死亡玩家、抢夺他人手中物品与恶意招老板。
  - 新增 `[ChatRealSettings].AllowDeadPlayerChat`（默认 `true`），兼容 `AdvancedSpectator` / `Enhanced-Spectator` 等增强观战与死亡聊天 Mod，同时保留发言者身份防伪、限长、富文本过滤与冷却。
  - 内置协同与软兼容：`StayLobby`（断线同步清理、发车队列协同与回合中混装隐身观战隔离）、`GrabToSellUpdated`、`MoreTerminalCommands`、`MagnetLock`、`BagConfig`、`GeneralImprovements`、`HotbarPlus`、`LostEnemyFix`。
- **热路径性能优化与日志治理**：重构冷却、限频、玩家查询与距离判定，实机 60 FPS 下帧耗时增幅可忽略（0 GC 压力）；新增自动日志轮转（`LogSizeMB`）、重复日志/告警合并静默窗口与可选兼容性诊断报告（`AntiCheat.compat.txt`）。

### English
- **Full Lethal Company V81 Support**: Updated V81 network validation, added support for V81's dedicated utility slot (slot 50), and included a built-in fix for `PlayerRagdoll4+` Unity tag errors in 5+ player (`MoreCompany`) lobbies.
- **Expanded Anti-Grief & Anti-Exploit Defense**:
  - Added full V81 enemy fatality, grab, and fake-explosion protection alongside enemy takeover and invalid state-switch blocking.
  - Hardened Company Desk, ship doors, ship magnet, Cruiser vehicle, ship horn, landmines, turrets, spike traps, bridges, terminal access, and noisemaker/sound spam guards.
  - Added chat rich-text anti-lag filtering, PvP rate limiting, optional in-ship PvP toggle (`DisableShipPvP`, default `false`), throw/place mismatch spam protection, and transport-level kicked-player rejection.
- **QoL & Modpack Compatibility**:
  - Added `[BossSetting].AllowRemoteSell` (default `true`) for remote-selling mods while still blocking dead players, stealing others' held items, and desk attacks.
  - Added `[ChatRealSettings].AllowDeadPlayerChat` (default `true`) for `AdvancedSpectator` / `Enhanced-Spectator` and dead-chat mods while keeping anti-impersonation, length, rich-text, and cooldown checks.
  - Added built-in soft compatibility for `StayLobby`, `GrabToSellUpdated`, `MoreTerminalCommands`, `MagnetLock`, `BagConfig`, `GeneralImprovements`, `HotbarPlus`, and `LostEnemyFix`.
- **Performance & Logging Improvements**: Optimized cooldowns, rate limiting, player lookup, and distance checks for near-zero GC/frame-time overhead; added log rotation (`LogSizeMB`), duplicate log/notice suppression, and optional `AntiCheat.compat.txt` diagnostics.

---

## 0.8.8 – 0.8.9 (Upstream)
- 上游 `chuxiaaaa/AntiCheat` 重构补丁结构并初步适配 V80/V81 分支（详见上游仓库提交历史）。
- Upstream `chuxiaaaa/AntiCheat` patch refactor and initial V80/V81 branch updates.

## 0.8.7 and earlier (Upstream)
- 历史版本更新记录见上游仓库 [chuxiaaaa/AntiCheat](https://github.com/chuxiaaaa/AntiCheat)（含 0.7.4 – 0.8.7 完整历史，累计 100k+ 下载）。
