# NetStucked 1.2.0 release verification

GitHub published [v1.2.0](https://github.com/pk-wrk-sea/NetStucked/releases/tag/v1.2.0) as Latest on 2026-12-17 at 16:40:18 Asia/Bangkok. [Multi-Point Capture](CAPTURE_1.2.0.md) runs locally in a browser. The Wi-Fi source and fixture suite match v1.1.1. No existing history files are migrated or deleted.

[PR #25](https://github.com/pk-wrk-sea/NetStucked/pull/25) merged as `2a306fa1ea22b4c1742d5dfca06e0c56f4f0beaa`. The merge and the annotated tag target `3fa337d0b671e75249b4d70165ca48bb4aae67d4` have identical trees. The 156 existing release assets and 42 previous tag refs, including peeled refs, retained their identities.

| Windows x64 asset | Bytes | SHA-256 |
| --- | ---: | --- |
| NetStucked-1.2.0-win-x64-portable.zip | 77,515,131 | `3a57f5c2a6cf9645735a8ba44c6658a5a1915b129c1d1269ad492c64d8576e83` |
| NetStucked-1.2.0-win-x64-setup.exe | 54,671,311 | `ddf164f4e42ae68cbd8f6d6584caca348ba4d0d69e6b9439c7b04d6ad073e186` |

| Verification | Result |
| --- | --- |
| Build and tests | PASS · 0 warnings and errors, 625 .NET tests, 7 Node checks. |
| Packaged application | PASS · Smoke launch and shutdown, 34 Wi-Fi checks and 70 sidebar checks including the analyzer launch command. |
| Capture | PASS · The extracted Edge analyzer matched owned four-point PCAP and PCAPNG fixtures, distinguished an observed return gap from missing NAT evidence, handled translated ports, manual and CSV mappings and disabled inference. |
| Helper | PASS · 478 files, 182,560,219 bytes, 495 traversed entries. Isolated staging hashes matched. |
| Windows workflows | PASS · [Branch](https://github.com/pk-wrk-sea/NetStucked/actions/runs/50020824943), [PR](https://github.com/pk-wrk-sea/NetStucked/actions/runs/50020857593), [main](https://github.com/pk-wrk-sea/NetStucked/actions/runs/50021706314) and [installer](https://github.com/pk-wrk-sea/NetStucked/actions/runs/50021883113). |
| Anonymous downloads | PASS · Latest resolved to v1.2.0. All six assets matched the draft, checksum files, installer build record and ZIP manifest. |
| Public updater | PASS · The initial v1.2.0 harness could not load the older assemblies. The matching v1.1.2 harness and verified public v1.1.2 client selected Install v1.2.0. The v1.2.0 client offered Reinstall and Recover v1.1.2. |
| Installer staging | PASS · Both clients verified the public unsigned installer, size, SHA-256, Windows trust, unsigned acknowledgement and Internet zone. The helper waited for the parent. Both staging jobs were discarded. |
| Open acceptance | NOT TESTED · Setup, in-place upgrade or rollback, live firewall NAT logs and multi-site paths, enterprise Wi-Fi, physical DPI and assistive technology. |
