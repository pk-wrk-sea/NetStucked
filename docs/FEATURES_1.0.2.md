# NetStucked 1.0.2 — approved responsive layout corrections

Human instruction on 2026-12-04: implement the preceding layout review and publish v1.0.2. This authorizes the named UI corrections, source review/commit/push/merge, immutable version tag, exact Portable/Installer workflow and public download/updater verification. Preserve older releases, installed data, logo, AppId and install path; do not execute Setup here.

## Resulting behavior

- Include the preceding Traceroute target/action bottom-alignment fix. Retain the original five destination tabs and continuous trace; no desktop Queue or Sessions/Queue mode selector.
- Traceroute, DNS, Subnet Calculator and Dashboard expose a finite minimum result viewport inside a vertically reachable page. The opt-in viewport layout accounts for nested star-row minimums without measuring result tables with infinite height. Small windows may require vertical scrolling; no automatic font reduction.
- DNS prioritizes a minimum result area and reduces the initial details region from 220 to 160 DIP; retain its collapse/resize control and selected record.
- Compact pane choices wrap, including Port History. Preserve the red Port scan security notice and existing command/admission/cancellation semantics.
- Port Test's entire warning/workspace can scroll when height is scarce; reserve sufficient workspace height and report the input form's full minimum extent so wrapped selectors do not reduce the host/ports editor to a sliver. Warning and Stop remain reachable.
- Updates acknowledgement wraps with its exact text; Install/Check captions wrap and actions stack when their natural widths no longer fit. The status badge can move below the status text. Explicit unsigned acknowledgement and installer verification remain mandatory.
- Settings provides minus / percentage / plus, flexible slider and Reset with unchanged 80–150% bounds and 10% steps. Compact padding and wrapping labels improve reachability.
- Reprioritize default result columns: key status/address/timing values first, DNS answers before metadata and MAC vendor before OUI. Stable-key saved diagnostic column layouts continue to restore. Dashboard prioritizes Tool/Status/Open before Scope. Normalize MAC export to the shared named icon toolbar, use a named shared-hop editor icon, and remove disabled obsolete chart placeholders from Ping/Trace.

## Acceptance and verification

- [x] Supported solution build and full unit suite.
- [x] Native WPF Light/Dark matrix across nine window/zoom/text profiles; actual/owned-fixture first rows reachable, complete pane labels and Updates text, Zoom actions, no binding errors.
- [x] Saved column order and 4,096-row selection/finite realization regression.
- [x] Existing native-window, original Traceroute/owned loopback, sidebar/performance and active-workflow checks.
- [x] Frozen exact Portable/helper limits, staged-byte verification, native EXE and retired-runtime checks.
- [x] Reviewed source push/PR/main CI and tagged exact Portable-to-Installer workflow.
- [x] Six real anonymous public assets, preserved older tags/assets, actual 1.0.1/current updater and installer/helper staging without Setup.
- [ ] Human physical mixed-DPI/accessibility and clean-machine Setup acceptance (separate, not inferred from rendering).

Evidence and actual results: [QA_1.0.2](QA_1.0.2.md). The [preceding review](LAYOUT_REVIEW_2026-12-04.md) remains a historical proposal/evidence record. Network engines, RTT/loss semantics, secrets, settings schema and provider integrations are outside this layout correction.
