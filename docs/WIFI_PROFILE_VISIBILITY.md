# Wi-Fi profile visibility

NetStucked 1.1.1 change requested on 2026-12-17.

In **Wi-Fi Diagnostics**, select the adapter and open **Choose profiles**. Check one or more saved Windows profiles and click **Apply**. **Cancel** discards edits. **Show all** clears that adapter's selection and brings back nearby networks, including those without a Windows profile.

Only cards are filtered. The current link, IP and attempt timeline remain visible. A profile omitted from a snapshot stays in the picker so it can be deselected or displayed again when Windows reports it. A distinct Windows profile name appears alongside its SSID to distinguish profiles sharing a network.

Schema 1 stores the chosen profile names by adapter GUID in `VisibleWifiProfiles`. An absent entry shows all cards. Old settings need no migration. Older builds may discard this new field when rewriting preferences. Visibility changes do not call WLAN or Credential Manager and store no account data.

## Verification

- PASS · .NET 10 Release build with zero warnings and errors. All 604 tests passed, including schema 1 loading, per-adapter persistence, case-sensitive and Thai names, and duplicate SSID labels.
- PASS · Windows WPF `--wifi-profiles-check` with synthetic WLAN snapshots and isolated settings. Checked selection with a bound checkbox, multiple profiles, cancel, stale card protection, hidden active link, preserved credential, scan, refresh, fresh view model from disk, adapter changes, absent and returning profile, Show all, save failure and binding errors. The existing test creates and removes a synthetic Windows Credential Manager entry.
- PASS · Reviewed local light and dark WPF captures under `artifacts/wifi-visibility/run2`.
- PASS · The local self-contained Windows x64 preview started with isolated settings and closed with exit code 0. Repeated the WPF checks using the preview's hash-matched Desktop, Core and Infrastructure assemblies.
- NOT TESTED · Live enterprise Wi-Fi, physical display scaling, screen reader and installer. No change to published assets or installed application.
