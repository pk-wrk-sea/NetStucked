# NetStucked 1.0.1 QA — release preparation

Human publication authorization: 2026-12-04. Scope and open acceptance: [FEATURES_1.0.1](FEATURES_1.0.1.md). Prior local UI/performance results remain linked there; this report distinguishes new exact-candidate evidence from those historical samples.

Evidence root: `artifacts/github-release/1.0.1/` in the isolated `netstucked-trace-fix` worktree.

| Gate | State |
|---|---|
| Source build / unit suite | PASS, zero warnings/errors; 599 passed, zero failed/skipped (`build.log`, `tests.log`) |
| Exact self-contained Portable, retired-runtime exclusion | Pending |
| Production helper limits and isolated staged-byte verification | Pending |
| Exact Traceroute, sidebar, native window and active workflow | Pending |
| Exact combined fixture workload | Pending |
| Native executable smoke / retired workflows and profile instance | Pending |
| Reviewed source push / PR / main CI | Pending |
| Tagged exact Portable → Installer workflow | Pending |
| Actual public assets and old/current updater/helper | Pending |
| Older public tags/assets and installed data | Preserve, verify before/after |
| Physical mixed-DPI/human accessibility, remote multi-hop, clean-machine Setup | NOT TESTED |

No working-network probes or Setup will run. Successful owned fixtures do not prove remote acceptance. Current known limitations include occasional long UI heartbeat gaps, uncalibrated intermediate-hop RTT overhead, unsigned installer acknowledgement and open Windows/manual installation acceptance.

## Preserved first CI attempt

Source push run 47265676864 passed build/599 tests, active workflows, native-window and Traceroute checks, then failed the new sidebar QA because it assumed 300 ms was sufficient for a Background-priority validation callback behind large TextBox layout. Correct the QA synchronization to observe current valid Start/scope readiness with the existing bounded wait, then reset acknowledgement and retain the original scope/guard assertions. Apply the same completion wait before the optional mixed workload starts its large port scope. Production debounce/admission behavior is unchanged. Keep the original frozen candidate and failure logs; rebuild fresh source/package metadata after the QA-only correction and require new CI success.
