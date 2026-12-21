# Implementation status — 2026-10-09

**2026-12-21 · 1.3.0 published** · Remote Diagnostics [release, download and public updater checks](GITHUB_RELEASE_1.3.0_REPORT_2026-12-21.md).

**2026-12-21 · 1.3.0** · User approved [Remote Diagnostics](REMOTE_DIAGNOSTICS_1.3.0.md) and publication. Device Manager, persistent SSH Ping and Traceroute, session controls and per-hop route history. Loopback QA passed. Hardware acceptance remains open.

**2026-12-18 · 1.2.2 published** · [Wi-Fi text selection](WIFI_TEXT_SELECTION.md) and [verified downloads, helper and public update](GITHUB_RELEASE_1.2.2_REPORT_2026-12-18.md).

**1.2.2 · 2026-12-18** — [Wi-Fi text selection](WIFI_TEXT_SELECTION.md) implemented locally on top of 1.2.1.

**2026-12-18 · 1.2.1 published** · [Wi-Fi connection actions and Ping snapshots](WIFI_1.2.1.md) with Multi-Point Capture retained. [Download, helper and updater verification](GITHUB_RELEASE_1.2.1_REPORT_2026-12-18.md).

**2026-12-18 · 1.2.1** · [Wi-Fi card connect, credential editing, copyable Info and five-second Ping history](WIFI_1.2.1.md) with Multi-Point Capture retained. [Fixture verification and open hardware checks](QA_WIFI_1.2.1.md).

**2026-12-17 / 1.2.0 published** · [Multi-Point Capture and NAT matching](CAPTURE_1.2.0.md) with Wi-Fi restored to v1.1.1. [Verified downloads, helper and public update](GITHUB_RELEASE_1.2.0_REPORT_2026-12-17.md).

**2026-12-17 · 1.1.2 published.** [Release verification](GITHUB_RELEASE_1.1.2_REPORT_2026-12-17.md) covers 632 tests, 46 Wi-Fi checks, all public downloads and the update from 1.1.1. Hardware and installation acceptance remain open.

**2026-12-17 · 1.1.2.** [Wi-Fi Info and history](WIFI_INFO_HISTORY.md) implemented in the desktop app. [QA and remaining enterprise lab acceptance](QA_WIFI_INFO_HISTORY.md).

**2026-12-17 · 1.1.1 published.** [Release verification](GITHUB_RELEASE_1.1.1_REPORT_2026-12-17.md) covers the 625-test rerun, Windows workflows, public downloads and update from 1.1.0. Live enterprise Wi-Fi and actual installation remain open.

**2026-12-17 · 1.1.1.** [Wi-Fi account detection](WIFI_ACCOUNT_DETECTION.md) reads Windows profile security and removes the separate domain entry.

**2026-12-17 · 1.1.1.** [Wi-Fi card visibility](WIFI_PROFILE_VISIBILITY.md) is included in 1.1.1. The published 1.1.0 package is unchanged.

**2026-12-17 / 1.1.0 Wi-Fi Profiles.** The user approved the card UI, saved per-profile Windows accounts, password reveal, connection checkpoints and v1.1.0 publication. [Scope and user flow](FEATURES_1.1.0.md) · [Verification](QA_1.1.0.md).

**2026-12-04 / 1.0.2 published as GitHub Latest:** responsive result/Port input/Updates/Zoom corrections are released. Final 599 tests, 422 native layout assertions, retained exact/native checks and four final release CI runs PASS. Six anonymous public assets, actual 1.0.1/current updater and installer/helper staging verified; 132 older assets, 34 tag refs, installed baseline and original dirty checkout preserved. [Immutable source/assets and actual verification](GITHUB_RELEASE_1.0.2_REPORT_2026-12-04.md) / [QA and open physical/manual gates](QA_1.0.2.md). No Setup; earlier preparation entries below are historical.

**2026-12-04 / 1.0.2 implementation and publication authorized:** the human approved the reviewed responsive layout corrections and requested v1.0.2 publication. [Scope](FEATURES_1.0.2.md) / [actual QA and remaining gates](QA_1.0.2.md). Source/exact-package/CI/public verification is in progress; earlier local-only entries are historical. Preserve prior assets, installed data and original checkout; no Setup.

**2026-12-04 / unreleased Traceroute target alignment correction:** the reported 1.0.1 button/editor mismatch was reproduced at 24 DIP. Bottom-align the action group; actual WPF geometry is now 0 DIP in wide layouts, with narrow wrapping retained. [Cause, before/after and QA](TRACEROUTE_TARGET_ALIGNMENT_2026-12-04.md). Published 1.0.1/installed app are unchanged.


**2026-12-04 / 1.0.1 published as GitHub Latest:** approved Traceroute restoration, sidebar edge toggle, MAC panel controls and Port warning/validation/hidden-window fixes are released. Build/599 tests, four release CI runs, exact/native/controlled scale, all six anonymous assets and real 1.0.0/current updater/helper checks PASS. [Immutable source/assets and actual verification](GITHUB_RELEASE_1.0.1_REPORT_2026-12-04.md) / [QA/open gates](QA_1.0.1.md). Prior assets/tags, installed 1.0.0 and user data retained; no Setup. Physical/remote/manual and occasional UI-stall gates remain open. Earlier preparation entries below are historical.


**2026-12-04 / 1.0.1 publication authorized:** human instructed publishing the approved Traceroute/sidebar/performance/MAC/Port corrections. [Scope](FEATURES_1.0.1.md) / [exact release QA](QA_1.0.1.md). Publication remains pending verification; older local-only entries below are historical.


**2026-12-04 / unreleased MAC/Port UI follow-up:** added the requested MAC input-panel fold/splitter and a wrapping red Port scan security warning. [Scope and actual WPF QA](MAC_PORT_UI_2026-12-04.md); no engine/provider changes or installed update.


**2026-12-04 / approved edge sidebar and performance review (unreleased):** human selected option 3 (edge tab). Implemented the theme-aware edge toggle, coalesced Port validation and hidden/minimized continuous-presentation suspension. [Measured evidence, review priorities and open acceptance](SIDEBAR_PERFORMANCE_2026-12-04.md). Public version/installed profile unchanged.


**2026-12-04 / unreleased Traceroute correction:** human explicitly selected the original page only and removal of Queue. Desktop Queue/mode tabs and Dashboard queue summary are removed; original continuous destination tabs remain. [Scope and actual QA](TRACEROUTE_REVISION_2026-12-04.md). Public 1.0.0 and installed data are unchanged.


**2026-12-03 / 1.0.0 published as GitHub Latest.** Approved diagnostics/Dashboard/Display scope implemented: Collector/CVE desktop retirement, 4,096-item inputs and bounded trace queue, responsive window/zoom/density and measured UI work. Release build/599 tests, exact 15-minute WPF/owned loopback, four CI runs, anonymous Portable/Setup downloads and actual 0.14.0/current updater/helper checks PASS. [Immutable release and exact evidence](GITHUB_RELEASE_1.0.0_REPORT_2026-12-03.md) · [QA/open limits](QA_1.0.0.md). Generated cleanup removed 405,422,372 bytes; broader duplicate cleanup policy-rejected. Public assets/tags/user data retained, no Setup. Physical mixed-DPI/human/clean-machine gates remain open; no broad milestone completion inferred.

**Historical 1.0.0 implementation checkpoint.** The human approved the focused diagnostics plan and Dashboard/Display mockup, Collector/CVE retirement, 4,096-item inputs and bounded trace queue, responsive window/zoom/density, performance work and scoped generated-file cleanup. Existing Windows UX changes are integrated in an isolated worktree. [Scope](FEATURES_1.0.0.md) · [actual QA and remaining gates](QA_1.0.0.md). Older publication statements below are historical; 1.0.0 is not yet reported published. Existing public assets and user data are retained.

**2026-12-03 / 0.14.0 published as GitHub Latest:** Collector template/import, Data/Ping/Auth gates and five-sheet reports are released. 591 unit tests, actual WPF/owned SSH, exact helper limits/staging and all four required Windows CI runs PASS. Anonymous downloads verify all six assets and 2,738 Portable files; authentic 0.13.0 discovers Install v0.14.0 and both old/current clients stage the real public installer/helper without running Setup. [Immutable publication and actual checks](GITHUB_RELEASE_0.14.0_REPORT_2026-12-03.md), [scope](FEATURES_0.14.0.md), [QA/open manual gates](QA_0.14.0.md). Real vendor/AAA, physical DPI/accessibility and actual installed upgrade remain NOT TESTED; broader milestones remain open. Earlier preparation entries below are historical.

**2026-12-03 / 0.14.0 authorized Collector workflow:** the human approved implementing the reviewed Template → Data → Ping/Auth → Collection → Report design and publishing an updater release. Four Cisco profiles, Ping 4–10 and Parallel 1–8, exact domain usernames, SSH trust before login, command-free Auth checks, gated fresh-session collection and five-sheet reports are in scope. [Feature/acceptance](FEATURES_0.14.0.md), [actual QA and remaining gates](QA_0.14.0.md). Publication is pending exact-package/CI/public verification; no actual Setup or live vendor/AAA acceptance is claimed.

**2026-11-09 / 0.13.0 published as GitHub Latest:** CVE Checker | IPS and the approved desktop retirements are released. 564 unit tests, four Windows CI runs, exact Portable/current-menu/Collector/native checks, both anonymous public downloads and actual 0.12.2 → 0.13.0 discovery/helper staging pass. [Immutable source/assets and verification](GITHUB_RELEASE_0.13.0_REPORT_2026-11-09.md), [scope](FEATURES_0.13.0.md), [QA](QA_0.13.0.md). No Setup ran; installed 0.12.0/0.12.1 still need one manual Setup upgrade. Live Threat Vault/real SmartConsole/physical-DPI/accessibility/actual installed upgrade gates remain open. Earlier local-only statements below are historical.

**2026-11-09 / unreleased approved CVE Checker | IPS:** implemented the reviewed existing-theme signature/catalog workflow with read-only CSV/XLSX mapping, immutable source/run identities, unique CVE jobs, Threat Vault adapter/protected key configuration, Check Point CSV snapshot matching, source-scoped cache, error/freshness evidence, source-row drilldown and fresh multi-sheet Excel export. Monitoring, Topology Explorer, Inventory and URL Checker desktop routes are retired; Dashboard is Coming soon and Monitoring never auto-resumes. Legacy data and published assets remain intact. [Scope/acceptance](CVE_IPS_2026-11-09.md), [setup](CVE_IPS_SETUP.md), [actual verification and limits](QA_CVE_IPS_2026-11-09.md). Live Threat Vault and human physical-DPI/accessibility gates remain open. Central version stays 0.12.2; no commit/push/release/publication.

**0.12.2 is published as GitHub Latest (2026-10-22).** Inventory performance/Brand/unchanged-audit corrections and bounded helper compatibility pass 527 unit tests, exact WPF/native helper, all four CI runs, public assets/downloads and actual new-client staging. Existing 0.12.0/0.12.1 clients need one manual Setup upgrade; old-client discovery alone is not installation acceptance. [Immutable publication and remaining gates](GITHUB_RELEASE_0.12.2_REPORT_2026-10-22.md).

**2026-10-22 / 0.12.2 helper correction:** the real old-client public staging check exposed the bundled Python file count exceeding the existing helper bound. The new helper excludes only the unnecessary root Collector runtime while retaining .NET, trust/path/size bounds and cancellation. [Scope](FEATURES_0.12.2.md), [QA and one-time manual upgrade limitation](QA_0.12.2.md). All 0.12.1 Inventory fixes and immutable published assets are retained.

**2026-10-22 / 0.12.1 Inventory correction:** imported-list lag is reproduced and corrected in the existing UI. Real 708-row store validates read-only; isolated 708/2,708-row WPF measurements and 523 unit/46 engineering assertions pass. [Scope](FEATURES_0.12.1.md), [QA/remaining acceptance](QA_0.12.1.md). Publication follows exact-package checks; the production process/data and released assets are retained.

**2026-10-22 / 0.12.0 published as GitHub Latest:** bundled Netmiko Collector, interactive host trust, bounded mixed-profile parallel jobs, nullable component Inventory XLSX, Dark switches and Terminal retirement. 520 unit tests, exact WPF/worker/native checks, four CI runs, public downloads and real 0.11.2 updater discovery/staging pass. [Scope](FEATURES_0.12.0.md), [immutable publication evidence](GITHUB_RELEASE_0.12.0_REPORT_2026-10-22.md), [QA/open acceptance](QA_0.12.0.md). Physical vendor/AAA, human DPI/accessibility and Setup acceptance remain open.

**2026-10-21 / 0.11.2 published as GitHub Latest:** Collector strong AES-CTR/SHA-2 compatibility, safe failure classification, SSH console CR/Telnet CRLF and drained cancellation pass 512 tests, a 60-assertion/23-scenario SSH matrix and exact WPF/native/CI checks. Both public downloads and actual 0.11.1 discovery/staging of 0.11.2 pass; no Setup runs. Terminal keeps its provider. [Scope](FEATURES_0.11.2.md), [QA](QA_0.11.2.md), [immutable publication/updater evidence](GITHUB_RELEASE_0.11.2_REPORT_2026-10-21.md). Actual Cisco/manual/Setup and broader milestone acceptance remain open.

**2026-10-21 / 0.11.1 published as GitHub Latest:** Actual-program five-menu fixes include Inventory/editor/workbook, neighbor identity/reanalysis, Collector banner/cancellation, Terminal warnings, CVE timeout/aging and bounded engineering-file contention recovery. 493 tests, exact WPF/SSH/native, 1,000 exact-store writes and all source/main/release CI pass. Both anonymous public downloads match hashes; actual 0.11.0 discovers 0.11.1 and current Reinstall/Recovery checks pass. [Scope](FEATURES_0.11.1.md), [QA](QA_0.11.1.md), [immutable publication evidence](GITHUB_RELEASE_0.11.1_REPORT_2026-10-21.md). Human/real-device/physical-DPI/accessibility/Setup and broader historical acceptance remain open.

**2026-10-20 / 0.11.0 published as GitHub Latest:** All current menus have functional existing-theme workflows, including actual Dashboard, stable-ID MA Inventory/Excel/audit, offline Cisco evidence/one-hop Topology and engineer-reviewed CVE/device change plans. [Scope](FEATURES_0.11.0.md), [review guide](QA_0.11.0.md), [immutable source/assets/CI and updater evidence](GITHUB_RELEASE_0.11.0_REPORT_2026-10-20.md). 462 tests, exact WPF/60s, engineering, SSH and native checks pass; both public direct downloads match frozen hashes. The first 0.11.0 updater catalog check passed; older/subsequent requests and installer staging were blocked by GitHub HTTP 403, not fixed by this version. Human/real-device/physical-DPI/accessibility/Setup gates remain open; broader historical milestone criteria and commercial On Hold status are retained.

**2026-10-19 / 0.10.1 published as GitHub Latest:** Terminal uses first-use Accept Once / Accept & Save / Cancel, saved-key recognition, explicit changed-key review and saved-key management in the existing theme. [Scope/QA](FEATURES_0.10.1.md), [immutable source/assets/CI and public updater evidence](GITHUB_RELEASE_0.10.1_REPORT_2026-10-19.md). Release build, 442 tests, 49 actual SSH/WPF terminal assertions, 252 exact-payload WPF assertions, native checks and four Windows CI runs pass. The real 0.9.0 updater now discovers Install v0.10.1; public installer/hash/trust/helper preparation passes without executing Setup. Earlier rate-limit failures remain historical evidence; this patch does not change the API. Real-device/manual and full A01/M07 gates remain open.

**2026-10-19 / 0.10.0 published as GitHub Latest:** The approved first Terminal slice is implemented and published. [Scope](FEATURES_0.10.0.md), [architecture](TERMINAL_2026-10-19.md), [QA](QA_0.10.0.md), [immutable source/assets/CI/public-download evidence and updater limits](GITHUB_RELEASE_0.10.0_REPORT_2026-10-19.md). Release build, 424 tests, 30 actual owned SSH/emulator assertions, 272 exact-payload WPF/60-second assertions, native checks and four Windows CI runs pass. The anonymous production updater is BLOCKED here by GitHub HTTP 403/rate limit, including an after-reset retry; this is not a PASS. Full A01 and real-device/Windows Clipboard/manual acceptance remain open. Earlier Terminal placeholder gates below are superseded only for this slice.

**2026-10-19 / 0.9.0:** Config Collector is approved and implemented in the existing theme; [scope](FEATURES_0.9.0.md), [architecture and failure matrix](CONFIG_COLLECTOR_2026-10-19.md), [QA and open real-device gates](QA_0.9.0.md). Published as GitHub Latest; [asset, CI and updater evidence including staging limits](GITHUB_RELEASE_0.9.0_REPORT_2026-10-19.md). Older collector-v2/backlog snapshots below are superseded only for this named slice.

**0.8.0 is published as GitHub Latest (2026-10-15).** Local Monitoring/SNMP/tray/auto-resume and utility/URL/result-zoom refinements passed 354 tests, exact portable/installer Windows CI, native saved-monitor resume/instance restoration and the actual public 0.7.0 updater/preparation path. See [publication evidence and limits](GITHUB_RELEASE_0.8.0_REPORT_2026-10-15.md), [scope](FEATURES_0.8.0.md) and [usage/QA](QA_0.8.0.md). Real Cisco/key/captcha/manual/clean-machine acceptance remains open; earlier snapshots below are historical.

**0.7.0 is published as GitHub Latest (2026-10-15).** The approved utility/menu revision, exact portable/installer checks, 315 tests, Windows CI and actual public 0.6.0 → 0.7.0 updater/preparation checks passed. See [the publication evidence and limits](GITHUB_RELEASE_0.7.0_REPORT_2026-10-15.md) and [tool scope](TOOLS_REVISION_2026-10-15.md). URL provider APIs and manual/clean-machine acceptance remain open. Earlier snapshots below are historical.

Earlier source-review snapshot (superseded by published 0.7.0): approved Subnet Cal / DNS Resolver / MAC Checker and in-app URL Checker layout replace the retired desktop DNS/HTTP/Wi-Fi surfaces; Port Test is TCP-only. Subnet uses one field and automatic inline validation. URL API integration awaits account keys and a supported Palo Alto endpoint. See [scope, verification and open gates](TOOLS_REVISION_2026-10-15.md). Published 0.6.0 descriptions below refer to the earlier release.

Current **0.6.0 is published as GitHub Latest**: DNS Test, HTTP / HTTPS Test, grouped navigation, Dark version labels and native Taskbar branding. Build, 265 tests, exact portable WPF/native/soak/package/public checks and both release-source CI workflows PASS. See [GITHUB_RELEASE_0.6.0_REPORT_2026-10-09.md](GITHUB_RELEASE_0.6.0_REPORT_2026-10-09.md) and [manual acceptance checklist](FEATURES_0.6.0.md#human-acceptance-checklist). Wi-Fi remains unchanged. Broader adapters/routes/ARP and durable History/Reports were declined; future menu pages show Pending - Coming Soon. Earlier planning/version snapshots below are historical.

Prior 0.5.0 integration record (historical, 2026-10-09): **0.5.0** combines the approved Network Info Wi-Fi slice with published **0.4.2** diagnostics. Version bump/publication were explicitly authorized; **0.5.0 is now GitHub Latest**, with 242 tests, exact WPF/native/soak/package/public checks and both Windows CI workflows PASS. [Publication report](GITHUB_RELEASE_0.5.0_REPORT_2026-10-09.md). See [0.5.0 scope](FEATURES_0.5.0.md) and [combined verification](QA_0.5.0.md); earlier audit/preview version and release statements below are historical snapshots. Wi-Fi hardware authentication and broader M01 routes/neighbors remain open.

## Subsequent approved Wi-Fi implementation

The later human instruction approves Network Info's **Wi-Fi Profile Manager** using the supplied reference with a **compact table** override. This is real source implementation, superseding the earlier documentation-only task for this slice. See [approved scope](FEATURES_WIFI_2026-10-09.md), [usage/architecture](WIFI_PROFILE_MANAGER.md) and [exact QA](QA_WIFI_2026-10-09.md). Version remains 0.4.1; this is an unreleased local preview, not a new GitHub release. Original references and existing edits are preserved.

Implemented: Native WLAN adapter/profile/availability reads, explicit scan/connect/disconnect and safe profile import/export/edit/delete; Personal key and supported PEAP user credentials via Windows APIs; Windows-managed EAP-TLS; optional Credential Manager; asynchronous cached compact WPF tables, context/transitions/history; configured Gateway/DNS/TCP/HTTP tests, adapter binding, cancellation and saved measured results. No fictional production profiles. Remaining M01 route/neighbor facts and expanded A09 EAP configuration are not included. Hardware scans/connections are NOT TESTED: WLAN AutoConfig is stopped on this machine. Automated details below are historical unless explicitly updated by the Wi-Fi QA report.

Audit began on clean `main` at `d60098cbaf6b7458c4de0285e369f0c72b60021d` with **0.4.0**. A separately authorized concurrent **0.4.1** defect/payload follow-up appeared during documentation; it is preserved and audited as a distinct subject. `Directory.Build.props` now says **0.4.1**. Public **0.4.0** was verified as Latest at the release read; 0.4.1 publication must be verified separately before marking Released. This task itself edits documentation/instructions only and performs no product change, version bump, commit/push or GitHub milestone/release mutation.

During the audit, the concurrent development commit `df8ddd84c37abccf5ac25aac2f05dcbcdb784f33` included the first draft of these new planning documents alongside its 0.4.1 changes. This task did not issue that commit or rewrite its history. Subsequent documentation corrections remain normal working-tree edits until separately committed; read live Git/release state before the next implementation task.

Final read-only GitHub API snapshot for this audit: **0.4.0 Latest**, public releases 0.4.0/0.3.1/0.3.0, and **0.4.1 is Draft** with staged assets. Draft is not Released and the public updater does not offer it. Evidence: `artifacts/milestone-audit/2026-10-09-docs/public-release-state.json`. A subsequent publication by the separate release task can change this state.

## State meanings

- **Approved** means explicit human approval of that scope/design, with an identifiable source. It does not cover every proposed enhancement in the same feature family.
- **Mockup — Awaiting Approval** means a mockup is reported/provided but not approved. Missing local assets are recorded separately.
- **Concept / Planned** describes a proposed requirement, not implementation authority.
- **Future Idea / On Hold** is a preserved backlog, not a committed schedule.
- **Implemented** requires real source; **Built** requires a successful build; **Unit Tested** requires appropriate passing automated cases; **Windows Manually Tested** requires actual human Windows acceptance; **Released** requires published packages.
- **Verified** always names the check and its limits. Programmatic WPF/loopback validation does not establish human GUI, remote-network or machine-installer acceptance. No milestone is fully complete with outstanding Definition of Done items.

## Actual feature audit

| Feature | Planned/design approval | Implemented source | Built | Unit/integration tested | Windows manually tested | Released |
|---|---|---|---|---|---|---|
| Live Ping: IPv4/IPv6, names, IPv4 CIDR, independent scheduling, counters, tables/history/CSV | Approved canonical PNG + 2026-10-08/0.4.0 revisions | Yes: `Core/MultiTargetPingService.cs`, `Desktop/ViewModels/LivePingViewModel.cs`, `Views/LivePingView.xaml` | PASS this audit | PASS; parsing/statistics/cancellation + actual loopback ICMP | NOT TESTED for full human/remote acceptance | Included in 0.3.x and 0.4.0 |
| Continuous IPv4 ICMP Traceroute, independent TTLs/sessions, route events, shared descriptions | Approved canonical PNG + revisions | Yes: `Core/TracerouteMonitoringService.cs`, trace workspace/VM/views, `Services/HopDescriptionService.cs` | PASS | PASS adapters, real loopback and prior WPF checks | Remote multi-hop/ECMP/filtered routes and human acceptance NOT TESTED | Included in 0.3.x and 0.4.0 |
| TCP/UDP Port Test: host/CIDR × ports, templates, bounds; 0.4.1 continuous multiple-target UI, inclusive ranges and configurable payload | Approved 0.2.0/0.4.0 + `FEATURES_0.4.1.md` follow-up | Yes: port scheduler/planner/probes/VM/view; single-pass remains Core-only after follow-up | PASS captured 0.4.1 | PASS; actual owned TCP IPv4/IPv6 payload and UDP IPv4 payload/reply/silence; large ranges previewed only | Remote services and UDP IPv6/port-unreachable matrix NOT TESTED | 0.4.0 published; 0.4.1 release not established by this row |
| Selected-build Updates & Recovery | Approved 0.3.0 explicit-click extension | Yes: release/update Core contracts, `GitHubReleaseSource`, `InstallerDownloader`, `WindowsUpdates`, `UpdateRunner`, Updates VM/view | PASS | PASS integrity/trust/orchestration; prior actual GitHub download/helper checks | Actual machine install/upgrade/recovery/UAC/uninstall NOT TESTED | 0.3.0, 0.3.1 TEST BUILD, 0.4.0 |
| Branding, Light/Dark/System, compact controls, collapsing/resizing | Approved 0.4.0 extension | Yes: `Services/ThemeService.cs`, `BrandAssets.cs`, `Resources/Brand/`, `Behaviors/SlideTrack.cs`, `SettingsView.xaml` | PASS | Prior actual WPF/native render/resize checks PASS | Real monitor-DPI, accessibility and Windows 11 NOT TESTED | 0.4.0 |
| Templates/preferences/column layouts/destination history | Approved existing tools | Yes: `Infrastructure/UserSettingsStore.cs`; schema-1 JSON | PASS | PASS round trips/validation/backwards-compatible preferences | Interactive disk-error/dialog matrix NOT TESTED | Included in current release |
| Dashboard | Proposed; final design pending | Neutral placeholder | Shell builds only | No functional implementation tests | NOT TESTED | No functional page released |
| Network Info / Wi-Fi Manager | Approved human compact-table reference 2026-10-09 | Core Wi-Fi contracts; Native WLAN/security/source-bound service adapters; cached NetworkInfo VM/view | PASS local preview | PASS automated/loopback/WPF; see Wi-Fi QA | NOT TESTED real Wi-Fi/Enterprise/hardware | Unreleased local implementation |
| Dedicated DNS records, HTTP/HTTPS/TLS, target health profiles | Concept; tool-specific UI pending | Not implemented; `DnsResolver` only resolves probe names/reverse names | N/A | NOT TESTED | NOT TESTED | No |
| Network Monitoring/incidents/tray/alerts | Reported mockup awaiting approval | Not implemented; continuous diagnostic sessions are not an incident-monitoring product | N/A | NOT TESTED | NOT TESTED | No |
| SQLite session history/Reports | Planned; UI pending | Not implemented; selected-target histories are in memory, CSV export exists | N/A | NOT TESTED | NOT TESTED | No |
| Terminal / Collector / Inventory / Device Intelligence / Topology / CVE / Upgrade Planner | Pending/concept; see registry | No production modules or corresponding package dependencies found | N/A | NOT TESTED | NOT TESTED | No |
| Commercial licensing/payments | Future Idea / On Hold | Not implemented | N/A | NOT TESTED | NOT TESTED | No |

Paths in the source column are relative to `src/NetStucked.*`. The repository contains three production projects and two test/QA projects; Infrastructure has no SQLite, SSH or payment dependencies. Traceroute is **IPv4 ICMP only**. Optional reverse-DNS machinery exists in Core but the compact desktop settings normalize it off; WAN descriptions are organization/ASN metadata, not hostname or hardware-vendor proof.

The 0.4.1 source also contains approved caption/caret/session-text/Save-spacing/Trace-toolbar/lifecycle fixes. Its scope is [FEATURES_0.4.1](FEATURES_0.4.1.md), with separate [QA_0.4.1](QA_0.4.1.md). These fixes were written by the concurrent development work, not this planning task. TCP/UDP default payload is 32 zero-filled bytes, permitted 0–1400; zero means connect-only TCP/empty UDP. TCP connection timing and successful payload send do not prove an application-level response.

## Checks executed in this documentation audit

Using `C:\Users\PK\.codex\cache\netstucked-tools\dotnet\dotnet.exe`:

```powershell
dotnet restore NetStucked.sln
dotnet build NetStucked.sln -c Release --no-restore
dotnet test NetStucked.sln -c Release --no-build --logger "trx;LogFileName=milestone-audit.trx" --results-directory artifacts/milestone-audit/2026-10-09-docs/tests
```

**PASS initial baseline check:** restore; five-project Release build, zero warnings/errors; **176 tests passed, 0 failed, 0 skipped**. Logs and TRX: `artifacts/milestone-audit/2026-10-09-docs/`. Concurrent work later changed the checkout; this result does not certify the 0.4.1 package.

**PASS captured 0.4.1 source check:** copied 103 exact source/project files into isolated `source-snapshot-041/`, verified every copied file hash against the checkout after capture, then restored/built/tested that snapshot. Build has **zero warnings/errors; 196 tests passed, 0 failed, 0 skipped**. `source-snapshot-041.json` records paths/bytes/SHA-256 and source HEAD at capture; `snapshot-041-{restore,build,tests}.log` and `snapshot-041-tests/snapshot-041.trx` are under the same audit root. Snapshot builds avoid disturbing another task's normal bin/obj outputs. These are source-test results, not installer/release acceptance. The snapshot includes real owned payload integration tests; no installer or broad remote scan was executed.

Original scope/PNG and supplied raster logo hashes match [prior immutable evidence](QA_0.4.0.md). Deterministic adapters remain test-only.

**PASS documentation review:** 24 milestone documents each have all twenty sections, acceptance/DoD checkboxes and a copyable prompt; relative Markdown links/code fences resolve. Skill frontmatter validator reports `Skill is valid!`. `documentation-review.json` records zero protected-asset changes and zero source/project drift from the captured 0.4.1 snapshot at final review. CRLF-aware diff whitespace checking is used to preserve existing Windows line endings.

The published tag `v0.4.0` is `eb5bb0f880d1f9dc2ab4173c935e53cd92d0b22a`, with **175** tests at packaging. Its main test follow-up has **176**; captured 0.4.1 has **196**. These counts are different subjects. [GitHub 0.4.0](https://github.com/pk-wrk-sea/NetStucked/releases/tag/v0.4.0) was read during this audit as Latest; record subsequent publication separately rather than infer it from a local version/changelog.

## Prior evidence, not rerun here

[0.4.0 publication report](GITHUB_RELEASE_0.4_REPORT_2026-10-09.md) records self-contained publish, exact frozen assemblies/native executable, Windows CI/Inno compilation, public catalog/download verification and a 60.4-second simultaneous loopback soak with zero observed per-target/TTL/endpoint overlap. Its largest observed Dispatcher gap was 224.1 ms; responsive UI is not a claim of zero stalls. The short soak does not prove a long-term memory plateau. [Local 0.4.0 QA](QA_0.4.0.md) has different package bytes and is historical evidence.

**NOT TESTED:** full human Windows GUI/accessibility/monitor-DPI matrix, Windows 11, clean-machine install/upgrade/recovery/uninstall, actual remote multi-hop and authorized remote service scans, UDP IPv6/network port-unreachable matrix, long-running current-package memory plateau and production code signing/reputation.

## Completion and next action

M00 functionality and M07 updater are implemented and released through later versions, but full acceptance is open. M02 has an implemented TCP/UDP subset; DNS/HTTP/TLS are absent. The other proposed milestones remain unimplemented. Do not use a completion percentage that mixes approved scope with ideas.

The next approved work is [M00 acceptance closure](milestones/M00_FOUNDATION.md), including the current authorized 0.4.1 regression/package subject, with M07's actual installer/recovery matrix as the related release gate. It adds no future page. Execution instructions/environment blockers are in [CODEX_NEXT_TASK](CODEX_NEXT_TASK.md). Network Info is the next proposed new feature after separate UI/scope approval.
