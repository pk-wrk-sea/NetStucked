# NetStucked 1.2.2 release verification

GitHub published [v1.2.2](https://github.com/pk-wrk-sea/NetStucked/releases/tag/v1.2.2) as Latest on 2026-12-18 at 11:57:09 Asia/Bangkok. [Connection Timeline selection](WIFI_TEXT_SELECTION.md) replaces dedicated Copy buttons with read-only text selection.

[PR #27](https://github.com/pk-wrk-sea/NetStucked/pull/27) merged as `beff46a07d81951c7dce89dfd304682bd9ecc831`. The merge tree matches tested source `920eb53a41af2be72e8301c998c2ead3842570b3`, targeted by annotated tag `v1.2.2`. Verified all 168 previous public assets and 46 prior tag refs including peeled refs remained unchanged.

| Windows x64 download | Bytes | SHA-256 |
| --- | ---: | --- |
| NetStucked-1.2.2-win-x64-portable.zip | 77,572,576 | `5851b769a47762b807dbdbb443cb86abfb5bc365a3eff8b065727e5b60ccfa2b` |
| NetStucked-1.2.2-win-x64-setup.exe | 54,721,651 | `ae52fc80d9627982a95b696bbb07b0502e0242fbc2c680099b43bbccb06c510c` |

| Check | Result |
| --- | --- |
| Build and tests | PASS · Release build with zero warnings and errors, 639 .NET tests without skips and seven offline capture tests. |
| Exact package | PASS · WPF startup and clean exit, 70 Wi-Fi checks and 70 navigation and performance checks with isolated fixtures. WPF copying events exposed the selected text and were cancelled before writing the clipboard. |
| Helper preflight | PASS · 478 files, 182,693,811 bytes and 495 traversed entries. Isolated staging hashes matched the candidate files. |
| Windows jobs | PASS · [Branch](https://github.com/pk-wrk-sea/NetStucked/actions/runs/50226964378), [PR](https://github.com/pk-wrk-sea/NetStucked/actions/runs/50226979828), [main](https://github.com/pk-wrk-sea/NetStucked/actions/runs/50227687334) and [installer](https://github.com/pk-wrk-sea/NetStucked/actions/runs/50227737274). |
| Public downloads | PASS · Latest redirected to v1.2.2. The six anonymous downloads matched the draft, both checksums, installer build record and all 478 ZIP entries. |
| Public updater | PASS on retry · GitHub first returned HTTP 403 because the unauthenticated API quota was exhausted. After reset, the public 1.2.1 client offered Install v1.2.2. The 1.2.2 client offered Reinstall v1.2.2 and Recover v1.2.1. |
| Installer staging | PASS · Both clients verified the public installer size, SHA-256, unsigned Windows trust status, explicit acknowledgement and Internet zone. Each isolated helper waited for parent exit. Both jobs were discarded. |
| Open acceptance | NOT TESTED · Physical mouse drag and paste into another program, mixed physical DPI, screen readers, live enterprise Wi-Fi, Setup, installation or rollback. |
