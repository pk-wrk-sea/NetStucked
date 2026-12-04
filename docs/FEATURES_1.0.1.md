# NetStucked 1.0.1 — Traceroute and diagnostics UI correction

## Authorization

The human explicitly instructed `publish version 1.0.1` on 2026-12-04, authorizing version assignment, source commit/push, reviewed merge, immutable version tag, Portable/Installer workflow, GitHub publication and real public download/updater verification for the approved changes below. This supersedes their local/unreleased status only. Preserve older tags/assets, canonical references, branding, installation identity and all user data; never execute Setup on this machine. Original working-tree edits remain intact in the original repository; release work is isolated.

## Included changes

- Restore the original Traceroute page; remove the extra Sessions/Queue mode wrapper, desktop Queue and Dashboard queue summary. Use the theme canvas directly, fixing the default white Dark surface. Keep five independently controlled continuous destination tabs and original results/events. [Approval and QA](TRACEROUTE_REVISION_2026-12-04.md).
- Implement the human-selected sidebar edge tab (option 3), accessible Collapse/Expand names, themed chevron and narrow overlay behavior. Keep logo, 64/220 DIP navigation, existing pages/grids and selection.
- Debounce Port input validation for 180 ms, invalidate stale Start/scope acknowledgement immediately, reject acknowledgement while latest input is pending, and revalidate at Start. Keep 4,096 hosts / 64 ports / 16,384 checks and existing packet-rate/concurrency ceilings.
- Suspend continuous result presentation and timed Dashboard refresh while hidden/minimized, retaining network engines and state/cancellation. Restore presentation without replacing the session/selection. [Measured performance and unresolved priorities](SIDEBAR_PERFORMANCE_2026-12-04.md).
- Add MAC Checker's missing input fold/resize controls and a wrapping theme-red Port security warning with an asterisk. No new confirmation or provider requests. [Actual renders and acceptance](MAC_PORT_UI_2026-12-04.md).
- Add relevant exact-package Traceroute/sidebar/window checks to installer CI; retain production helper limits/isolated staging and forbidden-runtime gates.

## Preserved behavior and limits

No RTT/network engine change. Successful Ping/destination Trace uses Windows integer-ms RTT; intermediate hop elapsed measurement still includes native/asynchronous completion overhead, with no calibrated wire-time error bound. No remote multi-hop or physical mixed-DPI/accessibility acceptance is inferred. No Collector/CVE return, runtime payload expansion, schema change or automatic installation.

Existing controlled mixed-workload evidence had input heartbeat p95 36.84 ms but max 463.87 ms; the latter remains an open responsiveness issue, not a guarantee of zero jitter. CSV/background serialization and longer/slower-machine memory/latency profiling remain follow-up work. Publication does not close M00/M08 manual/clean-machine gates.

## Release acceptance

Run supported build/unit suite, fresh self-contained payload gates, exact assemblies/native executable and meaningful WPF/owned loopback checks. Record measured candidate counts, package/source hashes, reviewed CI and anonymous actual downloads. Verify installed 1.0.0 → 1.0.1 discovery and actual installer/helper staging without executing Setup. [Release QA](QA_1.0.1.md).
