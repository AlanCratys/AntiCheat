# AntiCheat (Lethal Company V81)

[**简体中文**](../README.md) | **English** | [**Русский**](README-ru.md) | [**한국어**](README-ko.md)

A **host-side only** anti-cheat and anti-griefing mod for **Lethal Company V81** (clients do not need to install it). Protects public and modded lobbies against common exploits (`lc-hax` griefing, identity spoofing, remote enemy kills, free-buy, and chat/sound spam) with minimal performance overhead and broad compatibility with popular mods.

---

## Installation

- **Host**: Install [BepInExPack](https://thunderstore.io/c/lethal-company/p/BepInEx/BepInExPack) and place `AntiCheat.dll` together with the `locales/` folder in `BepInEx/plugins/AntiCheat/`. Config is generated at `BepInEx/config/AntiCheat.cfg` on first launch (supports `LethalConfig`).
- **Clients**: **No installation required.** Vanilla and modded clients can join normally.
- **Language**: Edit `locales/localization_cfg.json` (`current_language` empty = auto-detect, or set `en_US` / `zh_CN` / `ko_KR`).

---

## Core Protections

1. **Connection & Identity**: Blocks Anti-Kick join attempts, SteamID spoofing, kicked-player rejoins, and duplicate joins; optionally adds `[AC]` prefix to lobby names.
2. **Ship Flow & Lever**: Guards ship landing/departure lever conditions, prevents remote/dead lever pulls, limits vote-to-leave abuse, and validates ship furniture placement/storage.
3. **Combat & Weapons**: Validates shovel/knife/shotgun damage, range, swing/fire rate, and real ammo consumption; blocks negative-damage healing, cross-player kill/hit spoofing, and rapid PvP spam (optional in-ship PvP toggle).
4. **Enemy Fatality & Takeover**: Covers V81 enemy kill/grab/explosion RPCs against remote cross-player kills and fake explosions; blocks unauthorized enemy ownership takeover, invalid state switches, remote enemy kills, and spider-web spam.
5. **World Hazards, Cruiser & Ship Systems**: Guards Company Desk attacks/patience, landmines, turrets, spike traps, bridges, Cruiser vehicle griefing, and ship door/horn/light/noisemaker spam.
6. **Terminal & Economy**: Blocks remote terminal hijacking and free purchases (items, vehicles, unlockables, paid moon routes) with host-only operation logs.
7. **Chat Anti-Spoof & Anti-Lag**: Blocks player impersonation, oversized messages, and TMP rich-text lag bombs (`<size>`, `<quad>`, `<color>`, etc.) with rate limiting and notice deduplication.
8. **Items & 5+ Player Fixes**: Guards remote grab, slot/two-hand exploits, invalid throw/place spam, item despawn, keep-item teleport, and multi-use masks/gifts; includes a 5+ player (`MoreCompany`) `PlayerRagdoll4+` tag error fix.

---

## Key Defaults & Compatibility

- `[BossSetting].AllowRemoteSell = true` — Allows remote-sell mods (`GrabToSellUpdated`, terminal sell commands) from the ship/afar while still blocking dead players, stealing items held by other players, and desk attacks.
- `[ChatRealSettings].AllowDeadPlayerChat = true` — Allows dead/spectator chat (compatible with `AdvancedSpectator` / `Enhanced-Spectator` and dead-chat commands) while still enforcing sender identity, length, rich-text filtering, and cooldowns.
- `[ShovelSettings].DisableShipPvP = false` — Optional switch to disable PvP inside the ship.
- `[CompatibilitySetting].FixPlayerRagdollTagOver4 = true` — Fixes Unity `Tag: PlayerRagdoll4 is not defined.` errors in 5+ player lobbies.
- `[LogSetting]` — Built-in log rotation (`LogSizeMB = 8`, 3 backups), duplicate log/notice suppression (`RepeatLogMs = 750`, `RepeatNoticeMs = 3000`), `StayLobby` join coordination (`CoordinateJoin = true`), and optional `AntiCheat.compat.txt` diagnostics (`CompatibilityReport = false`).

**Built-in soft compatibility**: `StayLobby`, `AdvancedSpectator` / `Enhanced-Spectator`, `GrabToSellUpdated`, `MoreTerminalCommands`, `MagnetLock`, `BagConfig`, `GeneralImprovements`, `HotbarPlus`, `LostEnemyFix`, `MoreCompany`.

---

## Known Limitations

- Speed and fly hacks are not enforced host-side due to client-authoritative movement in Lethal Company.
- Dual real-Steam-account online testing and live `Artifice` `RadMechAI` explosion triggers are still pending full online verification (single-account Steam Friends-Only lobby verification and dual-instance local LAN testing have passed).

---

## Credits, Inspiration & AI Disclosure

- **Original Author**: **[chuxiaaaa](https://github.com/chuxiaaaa/AntiCheat)** — creator and long-time maintainer of `AntiCheat`. This V81 `0.9.0` update builds upon `chuxiaaaa/AntiCheat` under Apache License 2.0 attribution.
- **Inspiration**: Selected host-side exploit coverage was informed by public vulnerability reports addressed in [CharlesE2/HostFixes](https://thunderstore.io/c/lethal-company/p/CharlesE2/HostFixes/) (independent V81 implementation; upstream `FacepunchTransport` attribution preserved).
- **Upstream Contributors, Translators & Testers**: `chuxiaaaa`, `CoolLKKPS`, `DeathWrench`, `glyphical`, `P-Asta`, `NilaierMusic`, and all community testers listed in the Chinese README.
- **AI Assistance Disclosure**: The V81 `0.9.0` compatibility updates, performance optimizations, mod-compatibility fixes, documentation, and verification suites were developed with **AI assistance** under human review and in-game testing. Public Thunderstore releases must carry the `AI Generated` (`ai-generated`) category tag; see [NOTICE.md](../NOTICE.md) for full details. The icon is generated deterministically by `thunderstore/icon.ps1`.
