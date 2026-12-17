# Wi-Fi Info and Compare verification

2026-12-17 · Pre-release verification for 1.1.2. [Scope, operation and data limits](WIFI_INFO_HISTORY.md).

## Automated verification

- PASS · .NET SDK 10.0.404 restore, Release solution build with zero warnings and errors, and 632 tests passed with zero failures and skips. The storage tests cover exact key isolation, idempotent saves, concurrent writes, per-profile and global limits, reload, cancellation, corrupt JSON and invalid records.
- PASS · Windows WPF workflow, 46 assertions including the binding error check. Verified every Info action, scan-only state, current versus saved values, switching both selectors, selecting earlier success, elapsed EAP time, failure without stale IP, confirmed timeline fallback, partial cancellation, passive success and failure, duplicate suppression, reload and listener disposal. The first development run exposed repeated shutdown after disposal. The final runs completed cleanly.
- PASS · Actual self-contained Windows x64 preview started in an isolated directory and closed with exit code 0. Compared SHA-256 for the Desktop, Core and Infrastructure assemblies copied from the preview into the QA runner and repeated all 46 checks. The Wi-Fi service and WLAN events used owned fixtures. Temporary synthetic Credential Manager data was removed. History and settings were checked for the synthetic account and password.
- PASS · Rendered Light and Dark WPF views. Local evidence under `artifacts/wifi-info/preview-result` includes `WiFi-info-IP.png`, `WiFi-info-adapter.png`, `WiFi-info-compare.png` and a narrow window capture. The QA log is `artifacts/wifi-info/preview-result.log`.

## Open acceptance

NOT TESTED · Live connection events, Location restrictions, AP roaming, DHCP lease data, real enterprise credentials or authentication, RADIUS correlation, physical DPI, assistive technology, installation and updater. No real network mutation or installer execution. The isolated startup check skips passive WLAN registration.

In an authorized lab, compare a Windows connection and an in-app connection on the same adapter. Check each resulting record against interface status, WLAN events and the corresponding adapter section of `ipconfig /all`. Repeat after a disconnect, an association or EAP failure, an IP timeout and an AP change. Verify BSSID, lease and DNS only when observed. Confirm that an unavailable network has no borrowed active address and reopening the app preserves prior attempts.
