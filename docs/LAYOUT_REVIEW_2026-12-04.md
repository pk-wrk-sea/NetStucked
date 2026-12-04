# Layout review — 2026-12-04 (proposals only)

Subsequent human authorization approved implementation and v1.0.2 publication. [Implemented scope](FEATURES_1.0.2.md) / [published verification](GITHUB_RELEASE_1.0.2_REPORT_2026-12-04.md). The review below is the historical pre-implementation snapshot.

The human requested another layout review and suggestions. This record does not approve or implement the proposals below. The reviewed local source includes the preceding one-property Traceroute target/action alignment correction; it is not the exact published 1.0.1 binary. No further production code change, version bump, commit, push, publication or Setup execution was performed for this review.

## Scope and evidence

Native WPF renders cover Dashboard, Live Ping, Traceroute, Port Test, Subnet Calculator, DNS Resolver, MAC Checker, Settings and Updates & Recovery, in Light and Dark. Nine window/zoom/text profiles produced 232 page/pane captures and observations, followed by 16 scrolled Settings/Updates detail captures. Both binding-error logs are empty. Rendering without binding errors does not establish layout acceptance: the access failures below remain open.

Evidence root: `artifacts/layout-review-2026-12-04/` in this isolated worktree. Raw observations are `screens/observations.json` and `details/observations.json`; filtered geometry is `confirmed-geometry.json`. The render harness is under `render/` and is not production code.

| Profile | Window size (DIP) | App zoom | App text resource scale |
| --- | --- | --- | --- |
| wide | 1600 × 900 | 100% | 100% |
| normal | 1280 × 800 | 100% | 100% |
| laptop | 900 × 600 | 100% | 100% |
| narrow | 500 × 400 | 100% | 100% |
| normal-150 | 1280 × 800 | 150% | 100% |
| laptop-150 | 900 × 600 | 150% | 100% |
| narrow-150 | 500 × 400 | 150% | 100% |
| text200 | 900 × 600 | 100% | 200% |
| narrow-text200 | 500 × 400 | 100% | 200% |

These are window dimensions, not physical display resolutions. The last two profiles simulate enlarged application font resources in the isolated renderer; they are not physical Windows text-scale or mixed-DPI acceptance. The renders are idle and send no probes, provider requests or updater checks. Subnet Calculator uses the documentation address `192.0.2.10/24` for a real local calculation. No diagnostic telemetry is fabricated.

## P1: keep results reachable when height is limited

The shared adaptive pane logic responds primarily to width. Auto-sized forms, wrapped toolbars and fixed details heights can exhaust the available vertical space.

| Page | Confirmed observation | Proposed behavior |
| --- | --- | --- |
| Traceroute | Results grid height is 0 DIP at narrow/100%, and only 4 DIP at laptop/150%. A table header alone cannot fit. | Use a compact Target/action arrangement when height is limited; make input collapsible or reachable separately while reserving a useful results viewport. Preserve five destination tabs and one action group. Do not restore Queue or a Sessions/Queue mode selector. |
| DNS Resolver | The Results grid reaches 0 DIP at narrow/100% and laptop/150%; the fixed 220-DIP Record Details region consumes the result area. | Prioritize Results. Collapse or limit Details in compact mode, or provide an explicit Results/Details choice, retaining the current wide split and selection. |
| Dashboard | Attention results reach 0 DIP at narrow/100% and laptop/150%, while the Jobs region consumes the body. | Make all sections reachable vertically in compact mode. Prioritize Tool, Status and Open, with Scope on a secondary line where needed. Retain bounded table viewports and virtualization. |
| Subnet Calculator | The calculated table reaches 0 DIP at narrow/150% and narrow/text200 despite valid calculated results. | Allow the form and results to remain reachable, and adapt the fixed Property/Value columns with wrapping or stacked values at narrow widths. Preserve the single input and immediate calculation. |

Representative captures: `screens/Dark-narrow-Traceroute.png`, `screens/Dark-laptop-150-Traceroute.png`, `screens/Dark-narrow-DNS-Resolver-Results.png`, `screens/Dark-narrow-150-Dashboard.png`, `screens/Dark-narrow-150-Subnet-Calculator.png`. These findings occur in both themes; changing colors does not correct the geometry.

Future acceptance should use owned fixture rows to show that the table header and at least one complete result row remain reachable, not merely a positive grid height. Start/Stop, selection, running jobs and cancellation must remain usable through layout transitions.

## P1: show complete navigation, acknowledgements and actions

1. **Port Test pane selector:** History is visibly clipped at narrow/150% and narrow/text200. The shared pane selector uses a horizontal StackPanel with clipping. Let its choices wrap or use a compact two-row arrangement, preserving keyboard access and the selected pane. Keep the red security notice readable. Evidence: `screens/Dark-narrow-150-Port-Test.png` and `screens/Dark-narrow-150-Port-Test-History.png`.
2. **Updates & Recovery acknowledgement:** the unsigned-installer acknowledgement is clipped even after scrolling to it. Install and Check for Updates also truncate in their fixed two-column arrangement. Wrap the full acknowledgement text and stack the action buttons at compact widths. Preserve the exact acknowledgement meaning and explicit user action; do not auto-check or auto-install. Evidence: `details/Dark-narrow-150-Updates-ack.png` and `details/Dark-narrow-text200-Updates-ack.png`.

Future acceptance: every pane choice and the entire acknowledgement must be visible/reachable without guessing truncated text; action captions must be complete at the reviewed profiles.

## P2: simplify controls and use consistent result toolbars

- **Settings zoom:** the minus button, fixed-width slider, percentage and Reset break into separate rows at narrow/150%. There is no visible plus button although a ZoomIn command exists. Propose a clear minus / percentage / plus group, a flexible slider and Reset, with adaptive padding and wrapped labels. Preserve zoom bounds and shortcuts. Evidence: `details/Dark-narrow-150-Settings-zoom.png` and `screens/Dark-normal-Settings.png`.
- **Result toolbars:** Ping/Port/MAC toolbars can consume much of a short viewport when wrapped. Use consistent title/action placement and move infrequently used actions to a compact overflow menu where needed. Keep frequent actions, accessible names and Stop discoverable; do not shrink the user's chosen font to force a fit.
- **Column priority:** consider Status/Host/Last/Loss for Ping; Hop/Address/Last/Loss for Trace; Status/Endpoint/Response for Port; Query/Type/Result/Answer for DNS; and IP (when known)/MAC/Vendor/Status for MAC. Retain all data through scrolling, details, copy/export and column customization. Preserve saved column preferences rather than silently resetting them.
- **Spacing/alignment:** retain the existing theme and sidebar edge toggle. Standardize control baselines, toolbar gaps and result headers after the access defects are resolved. The preceding Traceroute target fix is already documented separately. No new Dashboard metrics, persistent charts or duplicate action groups are proposed.

## Interpretation and limits

Horizontal scrolling in a wide data table is intentional and is not automatically a defect. Offscreen controls inside a working vertical ScrollViewer are also not automatically clipped. Geometry heuristics for tiny checkbox glyphs generated false positives; only visually confirmed findings are included above. Idle renders do not establish performance under 4,096 active targets, network correctness, keyboard/screen-reader acceptance, physical DPI behavior or installed-binary acceptance.

The preferred order is: result reachability, full navigation/acknowledgement/action text, then zoom controls and toolbar consistency. Proposed implementation should preserve virtualization, bounded data/concurrency, theme, current commands, user preferences and actual measurement semantics.

## Microsoft guidance considered

Microsoft's [WPF automatic layout guidance](https://learn.microsoft.com/en-us/dotnet/desktop/wpf/advanced/use-automatic-layout-overview) supports content-aware sizing with layout panels instead of fixed positioning. Its [responsive window guidance](https://learn.microsoft.com/en-us/windows/apps/design/layout/screen-sizes-and-breakpoints-for-responsive-design) says to design for available application-window space rather than physical screen size. Applying those principles to these observed cases suggests responding to available height as well as width; the particular proposals and priorities above are this project's review recommendations, not Microsoft-prescribed layouts.

Status: native render review complete; identified usability failures open; all proposed layout changes pending human direction. No additional application fix is included in this review.
