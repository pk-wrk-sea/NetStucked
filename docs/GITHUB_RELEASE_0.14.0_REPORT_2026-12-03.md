# 0.14.0 publication — 2026-12-03

[NetStucked 0.14.0](https://github.com/pk-wrk-sea/NetStucked/releases/tag/v0.14.0) is public, stable and **GitHub Latest**, published **2026-12-03T04:36:10Z / 11:36:10 Asia/Bangkok**. [Feature scope](FEATURES_0.14.0.md), [QA and manual gates](QA_0.14.0.md).

## Reviewed source and immutable packages

- Annotated tag `v0.14.0` resolves to `3ee103f8eb8e83193e506db11d30bcd08be2b838`.
- [PR #14](https://github.com/pk-wrk-sea/NetStucked/pull/14) merged as `93f3904eb1be874364c157041b5c4ee529e136ca`.
- Automated review on the original revision identified editable credentials during Auth verification. The final revision disables AUTH/options during operations, checks current usernames, clears waiting credentials on navigation/expiry and covers these conditions in actual WPF regressions. The addressed thread was resolved before merge.
- Frozen candidate: `artifacts/github-release/0.14.0/final-2` in the isolated release worktree. **2,738 files / 236,755,836 payload bytes**. Earlier local candidate bytes remain separate and were not published.
- EXE ProductVersion `0.14.0+3ee103f8eb8e83193e506db11d30bcd08be2b838`; EXE SHA256 `097bcca0b8a602d0ef6d2a556599418e807c53501d81b24a16dd00c617920a6d`.

| Public asset | Bytes | SHA256 |
|---|---:|---|
| NetStucked-0.14.0-win-x64-portable.zip | 98,044,604 | `9fed43693da44ca64e67b65ef1aad92e03999742a36e2d187c8397f9ee04de92` |
| NetStucked-0.14.0-win-x64-setup.exe | 71,711,747 | `334cc05fadd6c46783499704ddaf22a7a75faf9b5517ca5d3364f48821fd90cd` |

The six public assets include both sidecars, `package-manifest.json` and `installer-build.json`. The installer workflow compiled the exact frozen Portable ZIP, and its source/portable/installer hashes match. PE product/version and Windows trust were checked. The installer is **NotSigned**; no signature/reputation or Windows prompts were bypassed.

## Automated and exact-payload checks

- **591 unit tests PASS**, plus four Python console framing tests. Relevant cases cover complete Ping counts, bounded Auth concurrency, duplicate-row preservation, exact domain usernames, no implicit rejected-auth retry, imports and reports.
- Actual WPF workflow and owned native loopback Ping/SSH PASS: original-row validation; explicit exclusions; four complete native Ping attempts; host-key prompt before credentials; server receives `pttdigital\zwarakorn.se` exactly; Auth verification sends zero preparation/enable/collection commands; aged/edited/navigation-cleared credentials block Start; explicit re-verification restores readiness; fresh-session collection and five-sheet reports retain all source rows.
- Exact published assemblies, actual self-contained host startup/shutdown, standard WPF/current navigation regressions and relevant legacy bundled-Netmiko checks PASS. Scripted Light/Dark and narrow/scaled renders do not establish physical-DPI/manual acceptance.
- The new gate executes the **exact candidate production Infrastructure assembly**. Shared `UpdateHelperPayload.Inspect` / production `CopyHelperAsync` measure **490 files / 190,842,090 bytes / 510 traversed entries**, below **1,000 / 1 GiB / 4,096**. Root CollectorRuntime alone is excluded. Isolated production staging count and every copied file hash PASS. Local Publish and both Windows workflows invoke this gate.

| Required Windows CI | Result |
|---|---|
| [Latest source push](https://github.com/pk-wrk-sea/NetStucked/actions/runs/47034245030) | PASS |
| [PR final revision](https://github.com/pk-wrk-sea/NetStucked/actions/runs/47034254106) | PASS |
| [Reviewed main merge](https://github.com/pk-wrk-sea/NetStucked/actions/runs/47035402197) | PASS |
| [Frozen-package Installer](https://github.com/pk-wrk-sea/NetStucked/actions/runs/47035441117) | PASS |

The Installer workflow was dispatched from the reviewed main merge and explicitly checked out `v0.14.0` at `3ee103f`; it used that source and the frozen Portable SHA256 above.

## Actual anonymous public download and updater checks

- Anonymous HTTPS downloads of **all six assets PASS** against GitHub digest/size metadata and both sidecars. Downloaded Portable has the exact manifest file set; every one of 2,738 entry hashes/lengths and ZIP integrity PASS. Installer build metadata matches the immutable source and Portable/Installer hashes.
- Authentic preserved **0.13.0** application binaries match their published manifest. The actual production `GitHubReleaseSource` / `UpdatesViewModel` from those binaries discovers and selects **Install v0.14.0**, displays the actual release notes and enables the explicit install action.
- Exact **0.14.0** sees no newer version, offers same-version Reinstall and retains 0.13.0 Recovery selection.
- Both real 0.13.0 and exact 0.14.0 stage the **actual public 0.14.0 installer**: download/hash/size/product/version/Windows trust and Internet Zone checks PASS. Unsigned installation without acknowledgement is rejected. The real helper copies exact application bytes, acknowledges startup and waits for its owned original parent. QA stops its owned helper while the parent remains alive and discards only the isolated job; no Setup is executed. Isolated settings stay byte-identical.
- **114 older public assets and 28 pre-existing tag refs are unchanged.** Original approved PNG/scope bytes are unchanged. The unrelated working-tree UX work was preserved outside this isolated release.

Evidence root: `artifacts/github-release/0.14.0/final-2/`: public release/CI JSON, downloaded assets, `public-integrity.json`, exact WPF/smoke logs, `update-from-0130`, `update-current`, `stage-from-0130`, `stage-current` and their logs. The installed `C:\Program Files\NetStucked\NetStucked.exe` process was observed at 0.13.0 and left running; tests use isolated profiles/owned child processes.

## Open acceptance

**NOT TESTED:** real Cisco/organizational AAA, physical/mixed DPI, accessibility, actual Setup/installed upgrade/recovery/uninstall. Existing real Threat Vault/SmartConsole acceptance remains open. No working-network device was probed, no real device configuration was changed, and no installed application/user data was replaced during QA. Existing 0.12.0/0.12.1 helpers retain their documented one-time manual Setup requirement; a new release cannot rewrite their executing helper. Portable-to-installed updater behavior remains unchanged.

The scoped feature is implemented and published. Broader historical A02/M07/manual milestones are not closed by these software-fixture and staging results.
