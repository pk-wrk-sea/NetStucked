# NetStucked 1.0.1 QA — published and verified

Human publication authorization: 2026-12-04. Scope and open acceptance: [FEATURES_1.0.1](FEATURES_1.0.1.md). Prior local UI/performance results remain linked there; this report distinguishes new exact-candidate evidence from those historical samples.

Evidence root: `artifacts/github-release/1.0.1/` in the isolated `netstucked-trace-fix` worktree. Final exact candidate: `final-2/`; the first frozen candidate remains separately retained in `final/`.

| Gate | State |
|---|---|
| Source build / unit suite | PASS, zero warnings/errors; 599 passed, zero failed/skipped (`build.log`, `tests.log`) |
| Exact self-contained Portable, retired-runtime exclusion | PASS, 473 files / 182,347,819 bytes; no Python/SSH/WebView2 runtime; `final-2/portable-integrity.json` verifies all ZIP entries |
| Production helper limits and isolated staged-byte verification | PASS, 473 files / 182,347,819 bytes / 489 entries, exact hash-verified staging with production 1,000-file / 1 GiB / 4,096-entry bounds |
| Exact Traceroute, sidebar, native window and active workflow | PASS, 19 / 68 / 34 / 50 assertions respectively; no binding errors. Ten exact MAC/Port Light/Dark/zoom captures also inspected; no lookup API calls |
| Exact combined fixture workload | PASS, 180.12 s, 4,096 Ping / 16,384 TCP / five traces plus 4,096 DNS/MAC; heartbeat p95 33.57 ms, max 322.15 ms; no ICMP overlap; all endpoints attempted; Stop 90.63 ms |
| Native executable smoke / retired workflows and profile instance | PASS, exact EXE opens/closes; eight retirement/profile-instance assertions preserve legacy monitor bytes |
| Reviewed source push / PR / main CI | PASS: 47266297970 / 47266304667 / 47266857148; PR #17, reviewed source 19a231069bd19b3b5ebcac7d91263f280dbed125, merge a337b5220e572d19d717b7a4ee5e5a1cecb7f19e |
| Tagged exact Portable → Installer workflow | PASS, 47267298314; all exact/native gates and Inno compilation |
| Actual public assets and old/current updater/helper | PASS, all six anonymous public downloads match SHA/size; actual 1.0.0 discovers Install v1.0.1; current Reinstall/Recovery and both real unsigned-installer/helper staging checks pass without Setup |
| Older public tags/assets and installed data | PASS, 126 assets / 32 tag refs unchanged; installed 1.0.0 PID 82948, settings hash and four application files unchanged |
| Physical mixed-DPI/human accessibility, remote multi-hop, clean-machine Setup | NOT TESTED |

No working-network probes or Setup were performed. Successful owned fixtures do not prove remote acceptance. Current known limitations include occasional long UI heartbeat gaps, uncalibrated intermediate-hop RTT overhead, unsigned installer acknowledgement and open Windows/manual installation acceptance.

## Preserved first CI attempt

Source push run 47265676864 passed build/599 tests, active workflows, native-window and Traceroute checks, then failed the new sidebar QA because it assumed 300 ms was sufficient for a Background-priority validation callback behind large TextBox layout. The QA synchronization was corrected to observe current valid Start/scope readiness with the existing bounded wait, then reset acknowledgement and retain the original scope/guard assertions. The same completion wait was applied before the optional mixed workload starts its large port scope. Production debounce/admission behavior is unchanged. The original frozen candidate and failure logs were preserved; fresh source/package metadata and all four final release CI runs passed after the QA-only correction.

Published as [GitHub Latest](https://github.com/pk-wrk-sea/NetStucked/releases/tag/v1.0.1) at 2026-12-04 04:39:31 UTC / 11:39:31 Asia/Bangkok. [Immutable source/assets and actual verification report](GITHUB_RELEASE_1.0.1_REPORT_2026-12-04.md). No Setup was run.
