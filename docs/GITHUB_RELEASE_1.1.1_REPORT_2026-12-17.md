# NetStucked 1.1.1 release verification

GitHub published [v1.1.1](https://github.com/pk-wrk-sea/NetStucked/releases/tag/v1.1.1) as Latest on **2026-12-17 at 11:26:15 Asia/Bangkok**. The patch includes [per-adapter profile visibility](WIFI_PROFILE_VISIBILITY.md) and [Windows profile detection with two-field sign-in](WIFI_ACCOUNT_DETECTION.md).

[PR #23](https://github.com/pk-wrk-sea/NetStucked/pull/23) merged as `3c83e7b59794e07d949b253dcc3ff99eef1968d5`. The merge tree matches the tested source `bfe7c0efe0156edcc075b8a4322ff677e036b08b` targeted by annotated tag `v1.1.1`. All 144 prior public assets and 38 prior tag refs retained their recorded identities.

| Download | Bytes | SHA-256 |
| --- | ---: | --- |
| NetStucked-1.1.1-win-x64-portable.zip | 77,485,048 | `f03c01d4639a6ff8ca7005a3db94ab574e5edebab22929e2970937deede8f6a7` |
| NetStucked-1.1.1-win-x64-setup.exe | 54,656,843 | `efb0e78aa0b96c34240cb7495a4903b0e789e0ae7ed59a0d625149d53c6e3387` |

| Check | Result |
| --- | --- |
| Local Release build and tests | PASS · zero build warnings and errors. The first run passed 624 of 625 when the loopback DNS fixture could not reserve a common TCP/UDP port. Its isolated rerun and all 625 tests passed on the same binaries with zero skips. |
| Windows Wi-Fi fixture | PASS · the packaged application assemblies exercised the actual two-field dialog, account reuse, hidden profile behavior, per-adapter selection, failure recovery and connection checkpoints with synthetic WLAN data and an isolated Windows credential. |
| Portable and helper | PASS · WPF startup and graceful exit. Production helper preflight verified 473 files, 182,469,959 bytes and 489 traversed entries with matching staging hashes. |
| GitHub Windows jobs | PASS · [branch](https://github.com/pk-wrk-sea/NetStucked/actions/runs/49974085058), [PR](https://github.com/pk-wrk-sea/NetStucked/actions/runs/49974118898), [main](https://github.com/pk-wrk-sea/NetStucked/actions/runs/49974748794) and [tagged installer](https://github.com/pk-wrk-sea/NetStucked/actions/runs/49974823548). Inno Setup used the verified Portable ZIP. |
| Anonymous downloads | PASS · GitHub Latest and six public files verified. All sizes and SHA-256 digests match the draft. Both sidecars, installer build record and all 473 archive entries match. |
| Public updater | PASS · after a temporary anonymous API limit and catalog refresh, the published 1.1.0 client offered Install v1.1.1. The 1.1.1 client offered Reinstall and Recover v1.1.0. |
| Installer staging | PASS · both clients downloaded the public installer, checked size, hash and Windows trust, enforced explicit acknowledgement of unsigned Setup, retained the Internet zone and verified the helper waited for parent exit. Staged jobs were discarded. |
| Acceptance still open | NOT TESTED · actual Setup installation or rollback, live organizational 802.1X authentication, DHCP and gateway reachability on wireless hardware, physical DPI and screen reader use. |
