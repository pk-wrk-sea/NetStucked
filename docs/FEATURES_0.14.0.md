# 0.14.0 — Collector template, preflight and reports

**Published:** [0.14.0 GitHub Latest and immutable verification](GITHUB_RELEASE_0.14.0_REPORT_2026-12-03.md). Owned-fixture/exact-package/public updater checks pass; real vendor/AAA, physical DPI/accessibility and Setup acceptance remain separate.

Human authorization: 2026-12-03, after reviewing the interactive mockup and flow chart: implement this feature and publish a new version for the updater. Commit/push, reviewed integration, immutable tag, exact Portable/Installer workflow, publication and anonymous download/updater verification are within that request. Preserve older public assets and installed/user data. Never execute Setup on the working machine.

## Approved slice

- Export an empty versioned XLSX device template with Devices / Instructions / Profiles sheets, four profile dropdown values and AUTH1/AUTH2 choices. Import value-only XLSX or CSV into a reviewable table with original source row numbers and source SHA256; 1–256 nonblank rows. No automatic connections on import.
- New selectable profiles: Cisco IOS-XE, Cisco NX-OS, Cisco IOS Software, Cisco IOS XR Software. Preserve prior aliases/legacy adapters; the new dropdown exposes these four only.
- Identify every duplicate IPv4 row, including same IP/different port. Reject invalid IPv4/CIDR/hostname input, missing/unsupported profiles, invalid port/auth slot, formulas, credential/unknown columns and unsafe workbook formats. Blank optional label is a warning. Editing invalidates prior checks; explicitly select valid rows and acknowledge warnings.
- Explicit Verify Ping: 4–10 attempts/device, default 4, complete every selected attempt without stopping on the first reply. Parallel devices 1–8, default 2. Record actual Sent/Received/Loss and min/mean/max RTT, time and Pass/Partial reply/No reply/Error/Cancelled. No reply requires explicit permission to proceed to SSH; it does not establish device outage.
- Explicit Verify Auth uses the existing bundled Python/Netmiko worker, verified SSH host identity and exact username string, including backslash/dot/case. One password attempt for each selected AUTH slot; no implicit retry/fallback. The verify-only worker exits immediately after login without preparation/enable/collection commands. Credentials remain memory-only, view inputs clear immediately and navigation/expiry discards waiting credentials.
- Auth evidence expires after five minutes. Username/password or input/settings changes invalidate affected checks. Start requires every selected row to pass Data, Ping policy and fresh Auth. Select Ready excludes unresolved rows explicitly. Collection opens a fresh verified/authenticated session in the bounded queue; login success is separate from command permission. Standard cancellation/shutdown/update drain applies.
- Five-sheet XLSX report: Summary / Data Validation / Ping Verify / Auth Verify / Collection. Include all imported source rows, errors/warnings, explicit exclusions, check times, packet measurements, run settings, real outcome and available protected capture paths/hashes. Reports contain no passwords, enable secrets or raw config content. Never overwrite an imported/existing file.
- Implement the previously requested exact helper-payload gate: production planner and release gate share root CollectorRuntime exclusion and limits of 1,000 copied files / 1 GiB / 4,096 traversed entries. Test isolated production helper staging and byte hashes before packaging/publication. Preserve installer AppId, registered installation directory, shortcuts and brand.

## Verification boundaries

Owned loopback/software fixtures establish implementation behavior, not real Cisco/AAA acceptance. Real devices/AAA and physical/mixed-DPI/accessibility acceptance remain open. Setup/installed upgrade/recovery are not executed here. Existing 0.12.0/0.12.1 helpers still need their documented one-time manual Setup upgrade; a new server release cannot rewrite an old executing helper. Portable-to-installed update behavior is retained; in-place Portable replacement is not introduced.

Actual evidence and open acceptance are in [QA_0.14.0.md](QA_0.14.0.md). Broad historical A02/M07/1.0 acceptance remains separate.
