# 1.0.0 verification — 2026-12-03

Candidate verification is in progress. Publication is not implied by a version number or passing source tests.

## Source and owned checks

| Check | Result | Evidence / boundary |
| --- | --- | --- |
| Release build | PASS at recorded source revision | `artifacts/official-100/source-build.log`, no warnings/errors; repeat for final frozen source |
| Unit suite | PASS, 599 tests | `artifacts/official-100/unit-adapters.log`; includes legacy adapter sources now linked only to test projects |
| 4,096-item boundary / queue workers / cancellation / preferences | PASS in unit suite | `tests/NetStucked.Tests/Official100Tests.cs` |
| First WPF workflow / native loopback | PASS at initial candidate | `artifacts/official-100/qa-first.log`; 4,096 DNS/MAC fixture rows, trace queue cancellation/hops/export, virtualized Ping, actual ICMP Ping/Trace; not final payload acceptance |
| Initial 61-second scale result | PASS, bounded observation | `qa-first/performance.json`: heartbeat p95 36.33 ms, max 67.14 ms, no same-target overlap. Private bytes ~398→396 MB across the measured interval; not a long-term plateau claim |
| Retired dependency removal | Implemented, final publish verification pending | Production no Python/Netmiko/WebView2/SSH dependencies; retained adapter code moves to regression test compilation |
| Updated visible 4,096-row workflow | PASS, 61.5 seconds | `qa-visible-60/performance.json`: initial rows 48.55 ms, heartbeat p95 36.19 ms / max 42.16 ms; no same-target overlap. Loopback ICMP Ping/Trace and owned TCP farm pass |
| Final exact-package long scale | PENDING | Run on the frozen package; preliminary compact-pane soak was stopped and is not accepted as visible-load evidence |
| Window UX/native process | PASS at source candidate | `artifacts/official-100/window-ux.log`; active pages, 200% text, native work area and close/restore |
| Exact portable / installer / helper gate | PENDING | Fresh payload and immutable package manifest required |
| Anonymous public downloads / updater | PENDING | No publication claim yet |

## Evidence boundaries

Scale adapters generate controlled success/missing-reply responses in test assemblies only. They do not send to the 4,096 displayed test addresses. Native checks are restricted to owned loopback. DNS/MAC batch tests use owned adapters, not working DNS servers or MACVendors quotas.

No Setup has been executed on the working machine. Real remote multi-hop/service behavior, clean Windows 10/11 install/upgrade/uninstall, physical mixed-DPI/docking/RDP, Windows accessibility changes and human keyboard/screen-reader acceptance are NOT TESTED. Preserve those open M00/M08 gates.

## Development failures retained

The first compile/test iteration exposed stale 1,024-host test expectations and concurrent build/test output locking; those checks were corrected/re-run rather than counted as PASS. Moving SSH implementations out of production exposed a dormant historical Dashboard DI dependency on Collector; startup validation caught it and the unused registration was removed. At a compact window, per-row initial collection notifications admitted only 2,646/4,096 rows before the 15-second deadline. Initial Ping/Port sources now publish one reset at a new-session boundary; live rows retain identity. Visible-load QA admits all rows in 48.55 ms. The preliminary compact-pane soak was stopped explicitly before acceptance. Initial generic bitmap captures were un-settled; new native-client captures wait for layout and use actual client dimensions. Subsequent scale failures, if any, remain in their named attempt directories and are investigated before final acceptance.

## PR review correction

PR #15 identified stale Port attention when its presentation timer stops on navigation. Dashboard now reads the Port engine snapshot, including scope, rather than cached UI rows. The WPF regression keeps the hidden presentation at Refused, changes the owned engine result to Connected and requires Dashboard to remove the recovered endpoint. The earlier `final-1` package/long soak is superseded, not published or relabeled as final acceptance. Ctrl+Shift+Plus is also accepted alongside Ctrl+Equals/numpad Plus while rejecting Alt combinations.
