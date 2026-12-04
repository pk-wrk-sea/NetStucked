# NetStucked 1.0.2 — release verification

Published **2026-12-04 08:25:58 UTC / 15:25:58 Asia/Bangkok** as [GitHub Latest](https://github.com/pk-wrk-sea/NetStucked/releases/tag/v1.0.2). The human explicitly authorized implementing the layout review and publishing v1.0.2. [Scope](FEATURES_1.0.2.md), [QA and open acceptance](QA_1.0.2.md).

## Source and review

[PR #19](https://github.com/pk-wrk-sea/NetStucked/pull/19) implements the layout correction; [PR #20](https://github.com/pk-wrk-sea/NetStucked/pull/20) completes short-window Port input reachability before publication. Final reviewed source: **77ab7da70d1e0524678dc8d708f7b3ddcb362306**; merge: **b86082f204ec2e37db7b2dd4b7844907d6d5f74d**. Published annotated tag object: **4a1c66c4c08d60fd4b056af692c3ee777f41c10e**, resolving to the final reviewed source. Exact EXE ProductVersion: `1.0.2+77ab7da70d1e0524678dc8d708f7b3ddcb362306`.

Configured GitHub Code Review completed for both source heads with no reported findings or unresolved findings. Security Review also reports completed; its summary finding booleans are null and no separate finding comment was observed. This is not human accessibility or independent security certification. Agent review covered finite layout/scroll extents, virtualization, complete acknowledgements/actions, stable-key saved columns, unchanged commands/network engines and exact-package identity. The merged production tree matches the frozen candidate.

## Final assets

| Asset | Bytes | SHA-256 |
| --- | ---: | --- |
| `NetStucked-1.0.2-win-x64-portable.zip` | 75,073,886 | `2be767f037bfe4bb7de3413b2fc07cc09462b9d60e44da943f0d16deaa676e39` |
| `NetStucked-1.0.2-win-x64-setup.exe` | 54,600,524 | `7d29a04cad1da56faa2311c565046c720b28df5f31f63282be56f9dc4a5c260f` |

The release also contains both SHA sidecars, `package-manifest.json` and `installer-build.json`. Self-contained payload: **473 files / 182,353,267 bytes**. All manifest entries and ZIP CRC are verified. Production helper gate: **473 files / 182,353,267 bytes / 489 traversed entries**, with exact isolated staged-byte verification under the unchanged 1,000-file / 1 GiB / 4,096-entry bounds. No retired Python/Netmiko, SSH or WebView2 runtime is bundled.

## Actual verification

| Gate | Result |
| --- | --- |
| Final source build / unit suite | PASS, zero-warning local build; 599 tests, zero failures/skips in final branch and tagged installer CI |
| Final branch / PR CI | [47295673420](https://github.com/pk-wrk-sea/NetStucked/actions/runs/47295673420) / [47295774756](https://github.com/pk-wrk-sea/NetStucked/actions/runs/47295774756), PASS |
| Final merge/main CI | [47296459029](https://github.com/pk-wrk-sea/NetStucked/actions/runs/47296459029), PASS |
| Tagged exact Portable → Installer CI | [47296587344](https://github.com/pk-wrk-sea/NetStucked/actions/runs/47296587344), PASS; frozen ZIP hash, actual application code, helper gate and Inno compilation |
| Exact native layout | PASS, 422 assertions; Light/Dark × nine window/zoom/text profiles on seven affected pages; complete result rows, pane labels, Port editors/warning/Stop, Updates acknowledgement/actions and Zoom controls reachable |
| Saved layout / scale | PASS, stable-key saved Trace column order survives new defaults and transitions; 4,096 DNS fixture rows retain selection with bounded realized rows |
| Exact retained regressions | PASS, Traceroute theme/native loopback 19, native window/responsive/tray 34, sidebar/input/presentation 68, active workflow 50, native retirement/profile-instance 8 assertions |
| Native self-contained EXE | PASS, actual WPF startup and graceful exit; legacy monitor data retained byte-for-byte |
| Controlled 4,096-target workload | PASS, 61.51 s; initial admission 18.42 ms, nine visible rows, no ICMP overlap; heartbeat p95 34.62 ms, max 190.91 ms |
| Anonymous public downloads | PASS, all six asset SHA-256/size values match Draft/workflow expectations; all 473 ZIP entries verified; Latest resolves to v1.0.2 |
| Actual published 1.0.1 updater | PASS, production source/ViewModel discovers Patch update / Install v1.0.2 and real release notes |
| Actual current/recovery catalog | PASS, byte-identical published 1.0.2 reports no newer release, same-version Reinstall and Recover v1.0.1 remain available |
| Public installer/helper, old and current clients | PASS, actual public installer hash/size/product/version/Windows trust, Internet zone, unsigned rejection without acknowledgement, accepted staging with acknowledgement, exact application helper bytes, native readiness/wait and safe discard; no Setup |
| Installed baseline / original checkout | PASS, PID 68760 remains 1.0.1; four application files plus settings hash unchanged; 42 original dirty checkout files unchanged |
| Older public versions | PASS, 132 prior assets and 34 prior tag refs unchanged by asset ID/name/size/digest and exact ref comparison |
| Physical/human/clean-machine acceptance | NOT TESTED; remains open |

The window profiles use DIP sizes 1600×900, 1280×800, 900×600 and 500×400 with app zoom 100/150% and isolated application-font-resource simulation at 200%. They do not change physical resolution or Windows text scaling. DNS/Trace presentation rows are owned fixtures; Subnet performs a real local calculation. Separate lifecycle checks use owned loopback ICMP/TCP. No working-network or DNS/MAC diagnostic-provider probes were performed. Small windows intentionally require scrolling; horizontal table scrolling is retained. The row-reachability checks exercise page scrollbars and do not establish complete human keyboard/screen-reader acceptance.

The short controlled sample's private bytes were 237,551,616 → 248,913,920. It does not prove a long-run memory plateau, remote throughput or zero UI stalls. Intermediate-hop RTT/wire calibration remains open; measurement semantics were not changed by this layout release.

## Preserved candidate and harness evidence

The first frozen candidate (`5a7dd36…`) passed its four CI runs and six Draft-asset hash checks, but final all-menu rendering exposed Port input space being consumed by wrapped selectors and the warning. It was not published. Its package, all six downloaded Draft assets, source/tag object and completed workflow evidence remain under `artifacts/github-release/1.0.2/final/` and the parent directory. Only this task-owned unpublished candidate tag/Draft assets were finalized against the revised reviewed source before publication, using a lease against the recorded initial tag object. Older published tags/assets were never altered. The final published tag/assets are immutable.

Initial layout failures caught the nested star-row/scroll-extent defect before packaging. One local rebuild also encountered an owned QA process holding its DLLs; the failed log is retained and a serialized rebuild after QA exited passed with zero warnings/errors. Neither result is hidden or treated as production acceptance.

The first old-client check attempted to load 1.0.1 dependencies with a 1.0.2 QA executable and was rejected by CLR assembly-version binding. The successful old-client checks instead use the matching pinned 1.0.1 QA runtime, with all 473 actual public application files hash-verified. This was a harness mismatch; no application compatibility workaround or published binary was changed. Failed evidence is retained separately.

Both public staging profiles preserve every setting except the expected first normal-close window placement. Installer is unsigned according to WinVerifyTrust **0x800B0100**; explicit acknowledgement, Internet marking and ordinary Windows UAC/SmartScreen policy remain. No Setup was executed, and the running installed application was not upgraded by QA.

## Evidence and remaining gates

Worktree: `C:\Users\warakorn.s\.codex\worktrees\netstucked-trace-fix`. Final candidate/evidence: `artifacts/github-release/1.0.2/final-2/`: exact publish/manifest/ZIP, `qa-exact-integrity.json`, layout/native/active checks, downloaded Draft/public assets, `public-integrity.json`, old/current updater/helper logs and installed preservation. Matching 1.0.1 baseline: `artifacts/github-release/1.0.1/final-2/qa-exact/`; the unsuccessful mixed-version harness remains separately retained.

**NOT TESTED:** physical mixed-DPI/docking/RDP, human screen-reader/keyboard acceptance, real remote multi-hop or 4,096-device throughput, actual clean-machine Setup/install/upgrade/downgrade/recovery/uninstall and permission-prompt interaction. Existing M00/M08/manual gates remain open; publication does not close broad milestone acceptance.
