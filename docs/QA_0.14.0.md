# 0.14.0 verification

**Final publication verified:** [0.14.0 is public and GitHub Latest](GITHUB_RELEASE_0.14.0_REPORT_2026-12-03.md). Exact-payload WPF/native/helper checks, all four required Windows CI runs, six anonymous asset downloads and actual 0.13.0 → 0.14.0 discovery/staging PASS. Helper: 490 files / 190,842,090 bytes / 510 entries. No Setup ran; user settings and the installed 0.13.0 process were retained. Earlier pending statements below are development history; actual machine/vendor/manual gates remain open.

## Executed development checks

- PASS: Release solution build, zero warnings/errors, using the user-local .NET 10.0.402 SDK.
- PASS: 27 focused Collector workflow unit cases: four profile aliases, duplicate source-row preservation, input errors, Ping 4/7/10 complete attempts, partial/silent replies, Auth concurrency 1/2/8, exact domain username, no implicit rejected-auth retry, safe template/import/report behavior and range limits.
- PASS: actual WPF `--collector-workflow-check` with isolated user data and owned loopback Paramiko fixture. Native ICMP sends four requests; SSH host-key dialog precedes credentials; the server receives `pttdigital\zwarakorn.se` exactly; Verify Auth executes one login and zero preparation/collection commands; gated Start makes a new login and saves only the selected device; five-sheet workbook retains all source rows. Username and Ping changes invalidate evidence. Light/Dark 1536×1024 and 1280×800 renders have no binding errors.
- PASS: full unit suite, **591 passed / 0 failed / 0 skipped**, including existing updater/helper, SSH and schema compatibility regressions. `artifacts/verification-0140/tests/final.trx`.
- PASS: standard actual WPF diagnostics/current-menu regression harness and legacy bundled-Netmiko/current-navigation checks. The historical transport regression uses its controller entry point; it does not claim to exercise the new guarded Start button. The new workflow harness above separately exercises the actual guarded Verify Auth/Start buttons.
- PASS: owned console framing Python suite, 4 tests. Original approved PNG/scope files are unchanged. No unrelated working-tree UX edits are part of this isolated release.
- PASS: review of source boundaries, cancellation, explicit exclusions, source-row identities, credential lifetime, no formula evaluation and helper planner/gate alignment. Exact-package/CI/helper/public updater results remain pending and will be recorded from their actual output.
- PASS: additional actual WPF navigation regression: leaving Collector discards waiting credentials/Auth while retaining nonsecret Ping evidence; returning requires explicit Auth verification before Start. AUTH/options remain disabled while an operation owns its immutable snapshot. Five-minute credential expiry applies even when all login attempts fail, and fresh field values must match verified usernames. Evidence: `artifacts/verification-0140/review-final`.

## Required manual/external acceptance

- NOT TESTED: real Cisco IOS/IOS-XE/NX-OS/IOS XR and real organizational AAA/AD policies.
- NOT TESTED: physical/mixed DPI, screen readers and interactive Windows accessibility acceptance.
- NOT TESTED: actual Setup, installed upgrade/rollback/UAC/restart/uninstall. No Setup executes on this machine.
- Existing Threat Vault/SmartConsole manual gates from 0.13.0 remain open and unchanged.

No working-network targets were probed. No production credentials, installed process or user data were changed.
