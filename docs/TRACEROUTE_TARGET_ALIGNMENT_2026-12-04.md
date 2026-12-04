# Traceroute target/action alignment — 2026-12-04 (unreleased)

Included in published [v1.0.2](GITHUB_RELEASE_1.0.2_REPORT_2026-12-04.md) under the later human release instruction. The local-only statements below describe the preceding defect investigation.

The human reported that Traceroute's Target editor and Settings/Start/Pause/Stop did not align in the supplied 1.0.1 screenshot. The installed executable was verified as `1.0.1+19a231069bd19b3b5ebcac7d91263f280dbed125`; it is left intact. This is a local defect correction, not a new version/publication or an overwrite of the immutable 1.0.1 release.

## Cause and correction

The target `ResultHeader` contains an action WrapPanel and a StackPanel holding both Label and ComboBox. `VerticalAlignment="Bottom"` was applied to the individual buttons only. Their WrapPanel still stretched over the full label/editor height and laid out its first line at the top, so the button bottoms were **24 DIP above** the editor bottom.

Set `VerticalAlignment="Bottom"` on that action WrapPanel. The group now aligns to the editor bottom in wide mode. Leave the existing ResultHeader docking/wrapping behavior in place for narrow windows; do not alter shared headers, controls, scheduling or RTT measurement.

## Actual evidence and acceptance

Evidence: `artifacts/traceroute-alignment/` in the isolated `netstucked-trace-fix` worktree, branch `codex/traceroute-target-alignment`.

- [x] PASS Before/after native WPF geometry at Light/Dark, app zoom 100/150%, widths 1600/1280/500 DIP. All eight wide cases changed from **−24 DIP to 0 DIP** bottom difference. All four narrow cases still place actions on the next row, with the same +34 DIP bottom difference. Measurements: `before/alignment.json`, `after/alignment.json`.
- [x] PASS Actual Light/Dark renders inspected; the after capture shows editor/button bottom alignment. The editor was populated with owned loopback text only; the render process sent no probes. `after/Traceroute-Dark.png` / `Traceroute-Light.png`.
- [x] PASS Release solution build, zero warnings/errors (`build.log`).
- [x] PASS Existing actual Traceroute/theme/native loopback lifecycle regression: 19 assertions (`trace-qa.log`).
- [x] PASS Existing native-window/responsive-page regression: 34 assertions (`window-qa.log`).
- [x] PASS Empty render binding-error log; existing QA also reports no binding errors. Whitespace check permits retained Windows CR-at-EOL.
- [ ] Human visual acceptance and physical mixed-DPI/accessibility remain open.

No new unit tests or full unit rerun for this one-property reversible view correction. The previous release's 599-unit result remains historical; the supported build, actual measurements/renders and existing native regressions are the current evidence. No commit/push, version bump, Setup or working-network probes are included.
