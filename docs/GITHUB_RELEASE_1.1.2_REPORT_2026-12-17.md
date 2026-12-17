# NetStucked 1.1.2 release verification

GitHub published [v1.1.2](https://github.com/pk-wrk-sea/NetStucked/releases/tag/v1.1.2) as Latest on 2026-12-17 at 12:50:56 Asia/Bangkok. [Wi-Fi Info and Compare](WIFI_INFO_HISTORY.md) adds per-SSID details and bounded connection history. See [fixture QA](QA_WIFI_INFO_HISTORY.md) for coverage.

[PR #24](https://github.com/pk-wrk-sea/NetStucked/pull/24) merged as `37eeb61e4d56906872720cdab646e1b7ec92ccef`. Its tree matched the tested source `5eeb6bd84b361554cd953e0eed1f4bd39199fb93` targeted by annotated tag `v1.1.2`. All 150 prior public assets and 40 prior tag refs retained their identities after publication.

| Windows x64 download | Bytes | SHA-256 |
| --- | ---: | --- |
| NetStucked-1.1.2-win-x64-portable.zip | 77,526,962 | `ed068158df45ad2b554f45fd52a37c4cc0eccd465596ffb59fc1b7f2572b722a` |
| NetStucked-1.1.2-win-x64-setup.exe | 54,680,792 | `ccba0dae66fe723dbb8ea0ec176924c9922a21945b9c7c495d8a284eaff8176f` |

| Check | Result |
| --- | --- |
| Release build | PASS · Zero warnings or errors. All 632 tests passed with zero skips. |
| Windows application | PASS · The packaged WPF application started and closed cleanly. All 46 Wi-Fi fixture checks passed with isolated data. |
| Helper preflight | PASS · The production planner staged 473 files totaling 182,564,099 bytes across 489 traversed entries. Staged hashes matched. |
| GitHub Windows jobs | PASS · [branch](https://github.com/pk-wrk-sea/NetStucked/actions/runs/49985321223), [PR](https://github.com/pk-wrk-sea/NetStucked/actions/runs/49985350991), [main](https://github.com/pk-wrk-sea/NetStucked/actions/runs/49986068703) and [installer](https://github.com/pk-wrk-sea/NetStucked/actions/runs/49986203811). Inno Setup compiled from the verified ZIP. |
| Anonymous downloads | PASS · Latest redirected to v1.1.2. The six public files matched the draft, both checksum files, the installer build record and all 473 ZIP entries. |
| Public updater | PASS · The previous public 1.1.1 client offered Install v1.1.2. The new client offered Reinstall v1.1.2 and Recover v1.1.1. |
| Installer staging | PASS · Both clients downloaded the unsigned installer, checked its size, SHA-256 and Windows trust, required explicit unsigned acknowledgement and preserved its Internet zone. The isolated helper waited for parent exit. Both jobs were discarded. |
| Open acceptance | NOT TESTED · Setup execution, installation or rollback, enterprise WLAN authentication, live Windows Wi-Fi notifications, DHCP and AP attribution on hardware, physical DPI and screen readers. |
