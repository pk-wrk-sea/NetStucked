# NetStucked 1.0.0 — release verification

Published **2026-12-03 08:52:03 UTC / 15:52:03 Asia/Bangkok** as [GitHub Latest](https://github.com/pk-wrk-sea/NetStucked/releases/tag/v1.0.0).

## Immutable source and review

[PR #15](https://github.com/pk-wrk-sea/NetStucked/pull/15) reviewed source `c5cc0721e79b5a17895c265c668791e3c8670708`; merge `7411646ce7102dde88eb17231a6d2f346445dbba`. Annotated tag `v1.0.0` resolves to that source. Public EXE ProductVersion is `1.0.0+c5cc0721e79b5a17895c265c668791e3c8670708`.

Automated review identified stale Port observations on Dashboard while the Port page is hidden. The correction reads engine snapshots; WPF regression proves refusal → recovery while the hidden presentation stays stale. The thread was resolved before merge. Existing uncommitted Windows UX changes were integrated in an isolated worktree; original working files were not reset/overwritten. Branding matches 0.14.0; install AppId, default path and shortcut identity remain unchanged.

## Public assets

| Asset | Bytes | SHA-256 |
| --- | ---: | --- |
| `NetStucked-1.0.0-win-x64-portable.zip` | 75,073,218 | `5bc7553980f2547f86950ff8c686127984c53c3bb7afb0a00d3e255cbfe02fa0` |
| `NetStucked-1.0.0-win-x64-setup.exe` | 54,614,052 | `41a0794855a5c9d75426bb76ef0d376c18596f75f7b5566ffa1a52e4fba3a823` |

Release also contains both SHA sidecars, `package-manifest.json` and `installer-build.json`. All six draft assets matched GitHub digest/size and approved originals after download. Both public main assets were then downloaded anonymously over HTTPS and matched the same hashes. Anonymous `/releases/latest` returned `v1.0.0`.

Self-contained payload: **473 files / 182,359,803 bytes**, versus 0.14.0's 2,738 files / 236,755,836 bytes. ZIP shrank from 98,044,604 bytes and Setup from 71,711,747 bytes. Payload and dependency graph contain no Python/Netmiko, Tmds.Ssh, SSH.NET or WebView2 runtime. Required .NET/WindowsDesktop runtime remains bundled.

**120 prior public assets and 30 prior tag refs preserved** by asset identity/size/digest and exact ref comparison. No older public asset/tag was edited/deleted.

## Verification

| Check | Result |
| --- | --- |
| Source build / unit suite | PASS, zero warnings/errors, **599 tests** |
| Final source push CI | [47065940342](https://github.com/pk-wrk-sea/NetStucked/actions/runs/47065940342), PASS |
| Final PR CI | [47065948664](https://github.com/pk-wrk-sea/NetStucked/actions/runs/47065948664), PASS |
| Merge/main CI | [47066972516](https://github.com/pk-wrk-sea/NetStucked/actions/runs/47066972516), PASS |
| Exact Portable → Installer workflow | [47069036511](https://github.com/pk-wrk-sea/NetStucked/actions/runs/47069036511), PASS; source/tag/draft/hash, tests, exact WPF, native smoke/retirement and Inno compilation |
| Exact production helper | PASS; **473 files / 182,359,803 bytes / 489 entries**; production 1,000-file / 1 GiB / 4,096-entry bounds and isolated staging hashes |
| Exact active WPF workflow | PASS, **40 assertions**; 4,096 DNS/MAC fixture rows, queue cancellation/hops/export, visible Ping virtualization, hidden-Port recovery, display, actual loopback ICMP/TCP |
| Visible 4,096-target soak | PASS, **901.8 s**, 115,420 controlled probe calls including queue tests, no same-target overlap, every target admitted and selection retained |
| UI timing | Initial 4,096 rows **20.3 ms**; heartbeat **p95 34.5 ms / max 364.2 ms**; nine visible grid rows realized. Meets proposed p95 <100 ms; not a zero-jitter/FPS guarantee |
| Memory observation | Private bytes ~232 MB at soak start and ~301 MB at final reporting after additional native/UI checks. Bounded history retained; not proof of long-term plateau |
| Window UX | PASS, **34 assertions**; native work area/frame, narrow active panes, 200% text, placement/close/restore, no binding errors |
| Frozen native EXE | PASS, actual startup and graceful close in isolated profile |
| Legacy-data/instance retirement | PASS, two starts, no Monitoring auto-resume, existing profile instance restored, legacy monitor file byte-identical |
| Public 0.14.0 → 1.0.0 | PASS using pinned actual 0.14.0 assemblies: Major update / Install v1.0.0, real notes and eligible installer |
| Public current/recovery catalog | PASS: no newer version, Reinstall v1.0.0 and Recover v0.14.0 available |
| Public installer staging, old/current clients | PASS: SHA/size/version/WinVerifyTrust/Internet zone, exact helper bytes, native acknowledgement, wait for live parent, scoped discard; no Setup |

Scale adapters exist only in tests and send no requests to the 4,096 displayed addresses. Real networking was limited to owned loopback ICMP Ping/Trace and TCP farm; no real remote-device acceptance is inferred.

## Settings verification correction

The old self-staging harness asserted byte equality after closing its actual parent. The approved placement feature intentionally adds `MainWindow` on first normal close; that assertion failed as expected for the new behavior. The QA-only correction records before/after JSON, permits only first valid placement and requires every other field identical. Rerun against **exact published production assemblies** passed. Independent JSON comparison found only `MainWindow` changed. Public binaries/tag/assets were not modified for this test correction; the original failure log remains retained.

## Cleanup and retained state

Scoped cleanup removed **1,403 generated files / 405,422,372 bytes** from this task's `bin/obj` and preview. Automatic policy review rejected broader recursive duplicate-extraction cleanup; safer generated-only cleanup succeeded. Frozen archives, duplicate evidence extractions, logs/manifests/screenshots and older release archives remain retained. This does not claim every installed/cache directory was purged.

Installer cleanup covers explicitly named retired application runtime paths. Actual upgrade cleanup was not executed here; legacy files outside that list may remain. User data/protected secrets/captures retained. Installed working process remained **PID 82960 / 0.14.0**, unchanged by this work.

## Trust and open acceptance

Installer **unsigned** (`WinVerifyTrust 0x800B0100`): explicit acknowledgement required; rejected without it; Internet marking/UAC/SmartScreen retained. No signing/trust-bypass claim.

**NOT TESTED:** actual clean-VM Setup/install/upgrade/downgrade/uninstall; physical mixed-DPI/docking/RDP, real Windows text-size changes, human keyboard/screen-reader acceptance; real 4,096-device/remote multi-hop or live provider acceptance. No Setup ran on this machine. These M00/M08 gates remain open despite publication.

## Local evidence

Task worktree: `C:\Users\warakorn.s\.codex\worktrees\netstucked-100`.

`artifacts/github-release/1.0.0/final-2/`: package/portable/draft/public integrity, 473-file manifest, branding, CI, `scale-900.log` / `scale-900/performance.json`, native retirement/smoke, old/current updater checks, `stage-from-0140`, `stage-current-verified`, settings-preservation proof, cleanup. Earlier failed/superseded attempts stay separately named, not relabeled as final acceptance.
