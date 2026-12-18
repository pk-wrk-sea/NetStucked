# NetStucked 1.2.1 release verification

GitHub published [v1.2.1](https://github.com/pk-wrk-sea/NetStucked/releases/tag/v1.2.1) as Latest on 2026-12-18 at 10:24:07 Asia/Bangkok. [Wi-Fi Diagnostics](WIFI_1.2.1.md) combines profile actions and latency snapshots with the existing Multi-Point Capture workflow. [Fixture coverage](QA_WIFI_1.2.1.md).

[PR #26](https://github.com/pk-wrk-sea/NetStucked/pull/26) merged as `2f36d6e951c2d8d1b47adb6396eb8564b4b8bd25`. Its tree matched tested source `8c9191858fffb33f3cfb6f48fe7eaa855fc760aa`, targeted by annotated tag `v1.2.1`. All 162 prior public assets and 44 older tag refs including peeled refs retained their identities.

| Windows x64 download | Bytes | SHA-256 |
| --- | ---: | --- |
| NetStucked-1.2.1-win-x64-portable.zip | 77,573,066 | `99916c0ac4199c88b65c509956685faef3a99ce1b630e939c29ea891194cf976` |
| NetStucked-1.2.1-win-x64-setup.exe | 54,713,856 | `66f0dcfe774c86e018d8b24432d0867d664fff8a752fba5289ab621acfb65365` |

| Check | Result |
| --- | --- |
| Release build | PASS · Zero warnings and errors, 639 .NET tests without skips and seven Node tests. |
| Packaged app | PASS · WPF startup and clean exit, 57 Wi-Fi checks and 70 navigation and performance checks using isolated fixtures. The five analyzer assets matched those in public 1.2.0. |
| Helper preflight | PASS · 478 files, 182,694,567 bytes, 495 traversed entries. Exact isolated staging hashes matched. |
| Windows workflows | PASS · [Branch](https://github.com/pk-wrk-sea/NetStucked/actions/runs/50215576253), [PR](https://github.com/pk-wrk-sea/NetStucked/actions/runs/50215594658), [main](https://github.com/pk-wrk-sea/NetStucked/actions/runs/50216128021) and [verified installer](https://github.com/pk-wrk-sea/NetStucked/actions/runs/50216190140). |
| Anonymous downloads | PASS · Latest redirected correctly. All six public files matched the verified draft. Both sidecars, installer build record and all 478 ZIP entries matched. The version check trims trailing spaces from Inno metadata. |
| Public updater | PASS · The QA host built against 1.2.1 could not load older DLLs. Retested with the 1.2.0 host and hash-verified public 1.2.0 application files. It offered Install v1.2.1. The 1.2.1 client offered Reinstall v1.2.1 and Recover v1.2.0. |
| Isolated staging | PASS · Each client verified the public installer size, SHA-256, Windows trust status, unsigned acknowledgement and Internet zone. Both helpers waited for parent exit and the test discarded both jobs. |
| Open acceptance | NOT TESTED · Setup execution, installation, rollback, physical DPI, screen readers, live WLAN authentication, AP and DHCP events, clipboard integration, real ICMP and public IP lookup. |
