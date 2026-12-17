# Attribution & Legal Notice

## Upstream Ownership & License

- This project is a V81 compatibility, security-hardening, and mod-compatibility update based on **[chuxiaaaa/AntiCheat](https://github.com/chuxiaaaa/AntiCheat)** by **chuxiaaaa** and upstream contributors.
- Upstream `chuxiaaaa/AntiCheat` included the **Apache License 2.0** (`LICENSE`) from its initial commit (`967d44df`, 2024-02-22) through `066bb5ec` (2025-10-30). Commit `5dad02c7` (2025-11-08) removed `LICENSE`, `CHANGELOG.md`, `manifest.json`, and `icon.png` during a repository cleanup.
- This `0.9.0` release restores the verbatim Apache License 2.0 `LICENSE` file and preserves all upstream author, translator, and tester attributions. Written confirmation has been obtained from `chuxiaaaa` confirming continuation under Apache License 2.0 for V81 co-maintained distribution under `ALAN_TEAM`.

## Modifications in 0.9.0 – 0.9.2 (ALAN_TEAM)

- 0.9.2 includes AI-assisted changes to death confirmation, enemy ownership, mask and teleporter checks, spray paint handling, log batching, documentation and icon numbering. Tested offline.
- V81 RPC signature updates and utility-slot (`ItemOnlySlot`, slot 50) support.
- V81 SteamID identity hardening (`0.9.1`): by-value Facepunch transport hooks, `ConnectionApproval` Steam-lobby verified fallback, brief pre-identity join grace window, and `SteamID=0` `KickedClientIds` guard.
- Expanded host-side anti-grief/exploit guards (`EnemyFatalityPatch`, `WorldGriefGuardPatch`, `PlayerControllerThrowObjectPatch`, `PlayerRagdollTagFixPatch`, and hardened checks across existing feature patches).
- Hot-path zero-GC optimizations (`CooldownManager`, `RateCounter`, O(1) player cache, `sqrMagnitude`, `EventWindow` log/notice deduplication, and `LogArchive` rotation).
- Built-in soft compatibility for `StayLobby`, `AdvancedSpectator` / `Enhanced-Spectator`, `GrabToSellUpdated`, `MoreTerminalCommands`, `MagnetLock`, `BagConfig`, `GeneralImprovements`, `HotbarPlus`, `LostEnemyFix`, and `MoreCompany`.

## Inspiration & Third-Party References

- Selected host-side exploit coverage was informed by public issues addressed in [CharlesE2/HostFixes](https://thunderstore.io/c/lethal-company/p/CharlesE2/HostFixes/) (behavior parity only; existing upstream `FacepunchTransport` SteamID mapping attribution preserved).
- No third-party compiled binaries, game assemblies (`Assembly-CSharp.dll`), commercial fonts, or copyrighted art assets are distributed in this package.

## Icon Provenance & AI-Assisted Development Disclosure

- `thunderstore/icon.png` (256x256 PNG) is generated deterministically from original vector drawing code in `thunderstore/icon.ps1`.
- The `0.9.0` V81 compatibility updates, optimizations, compatibility fixes, documentation, and verification suites were created with **AI assistance** under human review and in-game testing. Public Thunderstore releases must carry the `AI Generated` (`ai-generated`) category tag.

## Trademarks

Lethal Company, Unity, Steam, BepInEx, and Harmony remain the property of their respective owners.

[完整对应源码与构建文件 · Corresponding source and build files · v0.9.2](https://github.com/AlanCratys/AntiCheat/tree/v0.9.2)
