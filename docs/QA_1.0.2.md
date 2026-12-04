# NetStucked 1.0.2 QA — preparation

Human implementation/publication authorization: 2026-12-04. [Scope](FEATURES_1.0.2.md). Release is pending exact-candidate and public verification.

## Local implementation checks

- PASS: solution Release build, zero warnings/errors.
- PASS: 599 unit tests, zero failures/skips (`artifacts/layout102-tests.log`).
- PASS: revised native layout matrix (`artifacts/layout102-port-qa/`), 422 assertions, Light/Dark × nine profiles, no binding errors; saved diagnostic column order, 4,096-row selection/finite realization, Port host/ports editors, warning and Stop reachability pass. The preceding 350-assertion suite is retained separately.
- First attempts correctly exposed that descendant MinHeight alone did not enlarge the outer ScrollViewer extent. The opt-in ViewportGrid correction now reports required nested content height with finite table measurement. Failed attempts remain preserved.
- PASS: existing Traceroute theme/owned loopback (19 assertions), native window/responsive/tray (34), sidebar/input/performance (68), and 60-second active/4,096-target/owned loopback workflow (50). Logs are `artifacts/layout102-{traceroute-theme,window-ux,sidebar-performance,active}.log`.
- Exact package, CI and public checks: PENDING.
- Final all-menu capture exposed one further short-window Port input issue after selector wrapping. The first frozen source/package, all six hash-verified draft assets and four completed CI runs remain retained under `artifacts/github-release/1.0.2/final/` and its parent. The unpublished Draft is being revised before public release. The correction adds scroll reachability checks for host/ports editors, warning and Stop in all 18 profiles. A fresh package and all release gates are required; initial candidate success is not final acceptance. The initial pre-publication tag object/source are recorded; only this task's unpublished candidate tag will be finalized against the revised reviewed source, never an older released tag.
- NOT TESTED: physical Windows text scaling/mixed DPI, human keyboard/screen reader, real remote throughput/multi-hop RTT calibration, clean-machine Setup/install/upgrade/recovery/uninstall.

## Measurement boundaries

Layout profiles use application-window DIP sizes 1600×900, 1280×800, 900×600 and 500×400, app zoom 100/150%, and isolated application font-resource simulation at 200%. They do not change the machine's resolution or Windows text settings. DNS/Trace rows in the new layout test are labeled owned presentation fixtures; Subnet uses a real local calculation. The test invokes no probes/provider/update commands. Existing separate lifecycle QA uses owned loopback only.

The first-row check explicitly exercises page scrollbars because WPF DataGrid consumes its internal BringIntoView request. It establishes scrollbar reachability, not full human keyboard acceptance. Wide tables intentionally retain horizontal scrolling. The 4,096-row check validates bounded realized rows and retained selection; it does not establish remote-network performance.

No Setup or installed-process mutation is performed. Previous published assets/tags and the original dirty user checkout are retained.
