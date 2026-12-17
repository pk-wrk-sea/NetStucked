# NetStucked 1.1.0 release verification

GitHub published v1.1.0 as Latest at **2026-12-17 09:57:19 Asia/Bangkok**. The user approved Windows Wi-Fi profile cards, account storage and reveal, connection checkpoints, and publication. [GitHub release](https://github.com/pk-wrk-sea/NetStucked/releases/tag/v1.1.0) · [Feature scope](FEATURES_1.1.0.md)

The tag resolves to `54f9951d29670657da340b1e23086a0042e94726`. The merge is `077cbe1e5535d6ef72c522ccfbbfee82787ed9e4`, with a tree identical to the frozen Portable source. Metadata comparison preserved **138 previous public assets and 36 previous tag refs**. [PR #22](https://github.com/pk-wrk-sea/NetStucked/pull/22)

| Asset | Bytes | SHA-256 |
| --- | ---: | --- |
| `NetStucked-1.1.0-win-x64-portable.zip` | 75,116,204 | `f40f29ff8f7069033dc9dba3a04acee707b131ba759e040c30f837e0322da7ce` |
| `NetStucked-1.1.0-win-x64-setup.exe` | 54,639,439 | `6d730688a10dbfb1ce6d666391f521c428c6b0521a12a4b5830d7e6d621e0b74` |

All six Draft assets matched their byte counts and candidate digests before publication. Inno compiled Setup from the frozen Portable archive. Windows identifies Setup as NetStucked 1.1.0 and unsigned. The exact portable payload contains **473 files / 182,446,407 bytes**. Its helper gate traversed **489 entries** and verified isolated staging byte-for-byte.

| Check | Result |
| --- | --- |
| Local Release build and unit suite | PASS · zero warnings/errors in the serialized build, 602 tests passed, zero failures and skips |
| Wi-Fi Windows UI and credential fixture | PASS · profile cards, protected Windows Credential Manager storage, explicit password retrieval, repeated Connect without new input, checkpoint and IP presentation, EAP failure and settings privacy |
| Exact Portable execution | PASS · WPF startup and graceful exit, Wi-Fi QA loaded the same product DLL bytes as Portable |
| GitHub Windows branch and PR | PASS · [branch](https://github.com/pk-wrk-sea/NetStucked/actions/runs/49961772909) · [PR](https://github.com/pk-wrk-sea/NetStucked/actions/runs/49961779807) |
| GitHub merge and tagged Installer | PASS · [main](https://github.com/pk-wrk-sea/NetStucked/actions/runs/49962348519) · [Installer](https://github.com/pk-wrk-sea/NetStucked/actions/runs/49962387433) |
| Anonymous public downloads | PASS · all six public assets match the verified Draft files by length and SHA-256, all 473 Portable entries match the manifest, and GitHub Latest resolves to v1.1.0 |
| Public updater catalogs | PASS · the actual published 1.0.2 client discovers Install v1.1.0, and 1.1.0 shows Reinstall v1.1.0 and Recover v1.0.2 |
| Published installer staging from 1.0.2 and 1.1.0 | PASS · public Setup hash and Windows trust, unsigned acknowledgement, Internet zone, exact restart-helper files, isolated startup and discard |
| Hardware and human acceptance | NOT TESTED · organizational PEAP/EAP-TLS, DHCP and gateway on an authorized wireless lab, actual Setup installation, physical DPI and accessibility |
