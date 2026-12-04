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
