# 1.0.0 verification — 2026-12-03

Published as [GitHub Latest](https://github.com/pk-wrk-sea/NetStucked/releases/tag/v1.0.0). [Immutable source/assets, CI, public download/updater proof and limitations](GITHUB_RELEASE_1.0.0_REPORT_2026-12-03.md).

| Check | Result |
| --- | --- |
| Source build / unit suite | PASS, zero warnings/errors, 599 tests |
| Final push / PR / main / Installer CI | PASS, all four runs in release report |
| Exact 4,096-row WPF workflow | PASS, 40 assertions: actual Dashboard/hidden-Port recovery, bounded trace queue, owned DNS/MAC adapters, display and native loopback ICMP/TCP |
| Exact visible-load soak | PASS, 901.8 s; initial rows 20.3 ms; heartbeat p95 34.5 ms / max 364.2 ms; no same-target overlap. Not a zero-jitter guarantee |
| Window UX | PASS, 34 assertions; narrow panes, 200% text, native work area/close/restore; physical/human review separate |
| Payload / helper | PASS, 473 files / 182,359,803 bytes; no retired Python/SSH/WebView2 production runtime; exact helper within production limits |
| Native frozen EXE / legacy retirement | PASS, startup/close, profile-instance restoration, monitor file retained and no auto-resume |
| Anonymous public ZIP / Setup | PASS, SHA-256/size match frozen assets |
| Actual 0.14.0 → 1.0.0 updater | PASS, Major update / Install v1.0.0 |
| Current Reinstall / Recovery | PASS, 1.0.0 / previous 0.14.0 available |
| Actual installer staging, old/current | PASS, hash/size/version/trust/MOTW/helper; Setup never executed |
| Settings preservation | PASS, first close adds only valid MainWindow; all other JSON fields preserved. QA-only correction/original byte-assertion failure recorded |
| Generated cleanup | PASS, 1,403 files / 405,422,372 bytes removed. Broader duplicate cleanup policy-rejected; frozen/evidence archives retained |

**NOT TESTED:** clean-machine Setup/upgrade/rollback/uninstall; physical mixed-DPI/docking/RDP, real system text changes and human accessibility; real remote/4,096-device/live-provider acceptance. Deterministic adapters, rendered scales and loopback do not substitute. Installer unsigned with explicit acknowledgement/Windows controls.

Original failed/superseded attempts remain distinct: stale 1,024-host expectations, concurrent output locking, historical Dashboard DI dependency after Collector removal, un-settled captures, per-row initial notifications exceeding the compact-window admission deadline, stale hidden-Port data, and the old settings-byte predicate. Fixes were verified separately. Original user worktree/data/process and all 120 prior public assets / 30 tag refs retained.
