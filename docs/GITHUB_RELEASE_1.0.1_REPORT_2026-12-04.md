# NetStucked 1.0.1 — release verification

Published **2026-12-04 04:39:31 UTC / 11:39:31 Asia/Bangkok** as [GitHub Latest](https://github.com/pk-wrk-sea/NetStucked/releases/tag/v1.0.1). Human explicitly requested `publish version 1.0.1` on 2026-12-04. [Scope](FEATURES_1.0.1.md), [QA](QA_1.0.1.md).

## Source and review

[PR #17](https://github.com/pk-wrk-sea/NetStucked/pull/17), reviewed source **19a231069bd19b3b5ebcac7d91263f280dbed125**, merge **a337b5220e572d19d717b7a4ee5e5a1cecb7f19e**. Annotated tag `v1.0.1` resolves to that reviewed source; exact EXE ProductVersion is `1.0.1+19a231069bd19b3b5ebcac7d91263f280dbed125`.

Maintainer source review covered UI bindings/lifetime, Port validation/acknowledgement, Queue retirement and exact-package CI. It is not independent human accessibility or physical acceptance. The first source push CI [47265676864](https://github.com/pk-wrk-sea/NetStucked/actions/runs/47265676864) passed other gates and exposed a fixed-300-ms QA synchronization assumption on the slower runner. The QA-only correction observes actual readiness with the existing 15-second bounded wait; original assertions and production behavior are retained. Superseded candidate/logs stay preserved separately.

Original user working-tree edits, installed process/data, branding/install identity, canonical PNGs and older public versions are preserved. Release work occurs in an isolated worktree.

## Assets

| Asset | Bytes | SHA-256 |
|---|---:|---|
| `NetStucked-1.0.1-win-x64-portable.zip` | 74,814,990 | `5daf4f3c9f8ab51b2f1d8227c99088c95c928f02fa6b7a9f431bd537ccaab039` |
| `NetStucked-1.0.1-win-x64-setup.exe` | 54,599,185 | `576c7f08ee2fe87a8aa3db04c794fd2f9eb77625bf79386ef3a11247a47e30ff` |

The release also includes both SHA sidecars, `package-manifest.json` and `installer-build.json`. Exact self-contained payload: **473 files / 182,347,819 bytes**; no production Python/Netmiko, SSH or WebView2 runtime. Updater helper gate: **473 files / 182,347,819 bytes / 489 traversed entries**, matching current production inclusion/exclusion and 1,000-file / 1 GiB / 4,096-entry bounds, with isolated staged-byte hashes.

## Verification

| Gate | Result |
|---|---|
| Source build / unit suite | PASS, zero warnings/errors, 599 tests |
| Final source push / PR CI | [47266297970](https://github.com/pk-wrk-sea/NetStucked/actions/runs/47266297970) / [47266304667](https://github.com/pk-wrk-sea/NetStucked/actions/runs/47266304667), PASS |
| Merge/main CI | [47266857148](https://github.com/pk-wrk-sea/NetStucked/actions/runs/47266857148), PASS |
| Tagged exact Portable → Installer workflow | [47267298314](https://github.com/pk-wrk-sea/NetStucked/actions/runs/47267298314), PASS |
| Frozen Portable and exact QA runtime | PASS, all 473 manifest entries byte/hash verified, ZIP CRC and root contents verified |
| Exact WPF / native scope | PASS, 68 sidebar/input/hidden-window, 19 Traceroute/theme/native loopback, 34 native-window and 50 active-workflow assertions; zero binding errors |
| MAC/Port UI | PASS, ten actual Light/Dark, 1280×800 and 500×400/150% captures; actual fold/expand actions, empty binding log; no MAC provider calls |
| Combined controlled workload | PASS, 180.12 s: 4,096 Ping / 16,384 TCP / five continuous traces plus 4,096 DNS/MAC results; all Ping/TCP targets attempted; no ICMP overlap; all monitoring drained |
| Mixed workload input timing | Heartbeat p95 **33.57 ms**, max **322.15 ms**; proposed p95 <100 ms passes, occasional long pauses remain open |
| Mixed memory/CPU | Private bytes **261,435,392 → 275,120,128**; CPU ~**0.87% machine-normalized** on this QA machine. Short controlled run does not prove a long-run plateau or remote throughput |
| Stop / Dashboard / CSV sample | All-monitoring Stop **90.63 ms**; worst sampled forced Dashboard refresh **1.43 ms**; 16,384-row CSV including flush **85.41 ms**, excluding file picker/disk |
| Native self-contained EXE | PASS, opens actual WPF window and closes cleanly; eight retirement/profile-instance assertions preserve legacy monitor data byte-for-byte |
| Anonymous public downloads | PASS, all six assets match approved SHA-256/size, ZIP CRC and all 473 entry hashes; anonymous Latest resolves to v1.0.1 |
| Actual 1.0.0 updater | PASS, pinned public 1.0.0 assemblies report Patch update / Install v1.0.1 and actual release notes |
| Actual current/recovery catalog | PASS, byte-identical published 1.0.1 assemblies report no newer release, same-version Reinstall and Recover v1.0.0 available |
| Public installer/helper staging, old/current clients | PASS, actual downloaded installer hash/size/Windows trust/Internet zone; unsigned rejected without acknowledgement; exact helper bytes and native readiness/wait; staged job safely discarded; no Setup |

Controlled scale adapters exist only in QA and send no packets to the displayed private addresses. Real network QA is limited to owned loopback ICMP Ping/Trace and TCP listeners. Successful echo RTT still uses Windows integer-ms values; intermediate-hop elapsed measurement remains uncalibrated against wire timestamps.

## Preservation and trust

**126 prior public assets and 32 prior tag refs** are unchanged by ID/name/size/digest and exact ref comparison. Installed process **PID 82948 / 1.0.0** remains running; its settings SHA-256 and four application files match the preserved published 1.0.0 baseline. No Setup ran. Both staging profiles preserve every setting except the expected first normal-close MainWindow placement.

Installer is **unsigned**, measured by Windows WinVerifyTrust **0x800B0100**; explicit acknowledgement is required, Internet marking and UAC/SmartScreen are retained. Draft Inno metadata uses fixed padded string fields; trim padding to compare product/version/description without weakening identity or hash checks. All six Draft files matched the approved source/workflow before publication, then anonymous public downloads matched those same bytes.

**NOT TESTED:** actual clean-machine Setup/install/upgrade/downgrade/uninstall; physical mixed-DPI/docking/RDP; human screen-reader/keyboard acceptance; real remote multi-hop or 4,096-device throughput/provider acceptance. Existing M00/M08 manual gates remain open. Publication is not a blanket stable/zero-jitter/RTT-calibration claim.

## Evidence

Worktree: `C:\Users\warakorn.s\.codex\worktrees\netstucked-trace-fix`.

`artifacts/github-release/1.0.1/final-2/`: exact publish/QA payload, Portable/manifest/hash, native render/smoke/retirement, `mixed-180/`, `active-60/`, public downloads/integrity, old/current catalog/helper staging, settings preservation and installed baseline evidence. The first frozen candidate remains in `final/`; first CI failure is retained in `ci-first-failure.log`. No frozen asset/evidence directory was overwritten.
