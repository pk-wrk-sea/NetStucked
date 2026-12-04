# MAC Checker fold and Port Test warning — 2026-12-04 (unreleased)

**Later publication checkpoint:** these approved local changes are now published in 1.0.1 under the explicit release instruction. [Final release verification](GITHUB_RELEASE_1.0.1_REPORT_2026-12-04.md). Local-only/version wording below records the earlier checkpoint; manual/open gates are retained.


The human requested MAC Checker's missing slide-panel toggle and an asterisk/red warning that Port Test may be detected by security teams and should be used only when necessary and with caution. This approves these two existing-page UI changes only, on top of the other unreleased corrections. Central version remains 1.0.0; published assets and the installed application/profile are unchanged.

## Changes

- MAC Checker reuses the existing `ToggleAddressesCommand`, `AddressesExpanded`, `SlideTrack` and compact-pane visibility behavior. Its wide input panel folds to 64 DIP with a reachable expansion button; input, message and Check/Stop hide with the wide panel. The existing input/result selector owns narrow layouts. Add the existing-style column splitter; preserve input/result/selection objects and lookup semantics.
- Port Test is a TCP connect/payload test of explicitly entered hosts and ports, repeated under its existing continuous scheduling. Add a wrapping, theme-red notice above the workspace, visible independently of the input panel and narrow input/results choice:

  `* Warning: Port scanning may be detected by your security team. Use only when necessary and exercise caution.`

No new confirmation dialog, scan, network call, provider setting or engine change is introduced.

## Actual verification

Evidence root: `artifacts/mac-port-review/` in `C:\Users\warakorn.s\.codex\worktrees\netstucked-trace-fix`.

- [x] PASS Release solution build, zero warnings/errors (`build.log`).
- [x] PASS Actual WPF Light/Dark captures at 1280×800/100% zoom and 500×400/150% zoom (`screens/`), inspected MAC and Port renders. Warning remains wrapped/readable. These captures do not close general high-DPI/accessibility acceptance; the existing narrow History choice truncation at 150% is not newly resolved here.
- [x] PASS Actual MAC toggle invoked through its WPF automation peer in both themes: input track 64 DIP, expansion button visible; expansion restores the form (`render.log`). No external MAC lookup was started.
- [x] PASS No WPF binding errors (`screens/binding-errors.log`, zero bytes).
- [x] PASS Existing native-window/responsive-page QA, 34 assertions, owned loopback only (`window.log`).
- [x] PASS Diff whitespace check with CR-at-EOL allowed for retained Windows files.
- [ ] Human visual acceptance and physical mixed-DPI/accessibility remain open. No Setup, public release or working-network/security-detection validation.

No new unit tests were added for these reversible layout/copy changes; the supported build, actual renders/actions and existing Windows QA provide the scoped verification. Prior 599 unit-test success is historical and was not rerun for this XAML-only follow-up.
