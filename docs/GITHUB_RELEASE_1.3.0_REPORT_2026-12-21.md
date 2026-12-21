# NetStucked 1.3.0 release verification

[Remote Diagnostics](REMOTE_DIAGNOSTICS_1.3.0.md) was published as [GitHub Latest](https://github.com/pk-wrk-sea/NetStucked/releases/tag/v1.3.0) on 2026-12-21 at 10:41:42 Bangkok time. [PR #28](https://github.com/pk-wrk-sea/NetStucked/pull/28) merged as `290fc7e63be97bbe1e2f5759717abc5158d6d9ca`. The annotated v1.3.0 tag points to tested source `85f31982882ad0760fb43eecd8a1e9443c425155`. Both trees matched `173b5ee3468b856572c824f38522d51f55063b2c`.

| File | Bytes | SHA-256 |
| --- | ---: | --- |
| NetStucked-1.3.0-win-x64-portable.zip | 80,467,671 | `c7f512c9bf9bf045f2ce840b08fb02050920188ff115d474402e35b9c6f2cdf5` |
| NetStucked-1.3.0-win-x64-setup.exe | 57,046,158 | `794d489d83547ab9898f1763a92e61a49d3023a2434478bf69cab48bdb062720` |

## PASS

- Local Release build without warnings or errors, 653 .NET tests without skips and 7 Capture tests. Windows [branch](https://github.com/pk-wrk-sea/NetStucked/actions/runs/50721709338), [PR](https://github.com/pk-wrk-sea/NetStucked/actions/runs/50721727987), [main](https://github.com/pk-wrk-sea/NetStucked/actions/runs/50722231083) and [installer](https://github.com/pk-wrk-sea/NetStucked/actions/runs/50722344388) workflows succeeded.
- Exact WPF startup and graceful exit, 10 SSH loopback assertions, 70 Wi-Fi checks and 70 sidebar checks. The loopback test exercised actual SSH transport with an isolated simulated IOS console. A separate generated test secret round-tripped through Windows Credential Manager, stayed out of the profile file and was removed.
- Helper preflight and isolated staging verified 482 files, 188,506,428 bytes and 499 traversed entries. The payload includes SSH.NET for Remote Diagnostics. Legacy Collector and Terminal remain retired.
- Six anonymous downloads matched the draft, both checksums, installer build record and all 482 ZIP entries. Latest redirected to v1.3.0. The 174 earlier release assets and 48 previous tag references including peeled refs remained unchanged.
- Verified the previous 478-file application against its manifest. The real 1.2.2 client offered Install v1.3.0. The current build offered same-version Reinstall and Recover v1.2.2. Both clients verified public installer size, SHA-256, unsigned status, rejection without acknowledgement, Internet zone, staging and helper readiness on isolated profiles. Setup was never executed.

## NOT TESTED

Physical Cisco hardware, platform variants, enterprise AAA and VRFs, live production networking, manual DPI and accessibility acceptance, installation, UAC and rollback remain unverified. The installer is unsigned.
