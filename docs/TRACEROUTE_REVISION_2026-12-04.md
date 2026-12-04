# Traceroute revision — 2026-12-04 (unreleased)

**Later publication checkpoint:** these approved local changes are now published in 1.0.1 under the explicit release instruction. [Final release verification](GITHUB_RELEASE_1.0.1_REPORT_2026-12-04.md). Local-only/version wording below records the earlier checkpoint; manual/open gates are retained.


## Human decision

After reporting an inconsistent Dark theme and questioning the extra Sessions/Queue modes, the human explicitly selected: "ใช้หน้า Traceroute เดิมอย่างเดียว ตัด Queue ออก" (keep the original Traceroute page only; remove Queue). This supersedes only the desktop trace queue added in 1.0.0. The original destination tabs, independent continuous traces and five-session bound remain approved. Published 1.0.0 source/assets and the original approved PNGs remain unchanged.

## Cause and change

The new outer TabControl used the default Windows control template, which rendered a light tab strip/background around Dark content. Remove that mode wrapper and the Queue page, commands, workspace exclusion and Dashboard queue summary. The original Traceroute workspace is displayed directly with the dynamic CanvasBrush; original destination controls, result/event tables and continuous engines remain.

Remove the desktop Queue view model and views. The UI-free Core queue contracts and tests remain dormant for compatibility; the active desktop no longer creates or starts a queue. No settings schema or user-data migration is required. Version remains 1.0.0; this is an unreleased source correction, not an overwrite of the immutable public release or the installed application.

## Verification and acceptance

Evidence root: `artifacts/traceroute-fix/` in the isolated `codex/traceroute-theme-simplify` worktree. Build used an isolated official .NET SDK 10.0.404 verified against Microsoft's release-metadata SHA-512; no SDK was installed system-wide.

- [x] Remove Sessions/Queue mode tabs and Queue actions, retain original destination tabs.
- [x] PASS Release solution build, zero warnings/errors (`build.log`); 599 unit tests, zero failures/skips (`tests.log` / TRX).
- [x] PASS Actual WPF Light/Dark at 1280x800, 900x600 and 500x400: themed canvas, no large default white panel, original results/events visible at normal size, no removed-Queue binding errors (`theme.log`, 19 assertions, seven captures). These checks verify theme/layout state, not full accessibility at the smallest size.
- [x] PASS Native ICMP owned loopback Start/Pause/Resume/Stop and five destination tabs; secondary tab closes without removing the primary (`theme.log`).
- [x] PASS Retained active-workflow/4,096-row QA: 50 assertions, 60-second requested fixture soak, actual ICMP/Trace and TCP owned loopback; zero binding errors (`official.log`). Initial 4,096 rows: 14.33 ms; input heartbeat p95 33.13 ms/max 63.52 ms; no same-target overlap. This short regression does not establish a long-run memory plateau or remote-network throughput.
- [x] PASS Native-window QA: 34 assertions, responsive active pages, narrow Traceroute secondary pane, placement, zoom/text size and close/tray behavior (`window.log`); physical mixed-DPI transfers remain NOT TESTED.
- [ ] Human visual acceptance; physical mixed-DPI and remote multi-hop acceptance remain separate.

No Setup, installed-profile writes, working-network probes, commit/push or new public release are included in this local correction. Generated QA profiles are isolated.

Actual WPF capture: `artifacts/traceroute-fix/theme/Traceroute-Dark-live-loopback.png`. The destination/replies are owned loopback evidence, not remote multi-hop acceptance. The former 1.0.0 active-workflow harness now checks the retained Traceroute theme in place of the removed queue; CI also runs the focused native lifecycle regression.
