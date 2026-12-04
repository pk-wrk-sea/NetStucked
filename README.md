# NetStucked 1.0.2

Windows x64 network diagnostics with C# / WPF / .NET 10. Latest verified release: [NetStucked 1.0.2](https://github.com/pk-wrk-sea/NetStucked/releases/tag/v1.0.2). [Exact public assets, updater verification and remaining acceptance](docs/GITHUB_RELEASE_1.0.2_REPORT_2026-12-04.md).

Active tools: Dashboard, Live Ping, Traceroute (five independent continuous sessions), TCP Port Test, Subnet Calculator, DNS Resolver, MAC Checker, Settings and Updates & Recovery. Config Collector and CVE Checker are retired. Their historical user data is preserved; Python/Netmiko, SSH transports and WebView2 are no longer bundled.

Lists accept up to 4,096 entries. Rate, concurrency and expanded-check limits are separate: large lists do not mean simultaneous probes to every entry. Dashboard only summarizes explicitly started work; ICMP silence does not prove a service outage. Display settings include monitor-fitted window sizes, 80–150% app zoom and table density.

[1.0.2 scope](docs/FEATURES_1.0.2.md) · [verification and limitations](docs/QA_1.0.2.md) · [GitHub releases](https://github.com/pk-wrk-sea/NetStucked/releases)

Use **Updates & Recovery → Check for Updates → Install v1.0.2**, or download the self-contained [Installer](https://github.com/pk-wrk-sea/NetStucked/releases/download/v1.0.2/NetStucked-1.0.2-win-x64-setup.exe) / [Portable ZIP](https://github.com/pk-wrk-sea/NetStucked/releases/download/v1.0.2/NetStucked-1.0.2-win-x64-portable.zip). The actual 1.0.1 updater discovers this release. Installer is unsigned and requires acknowledgement; no Setup was run during verification.

1.0.2 keeps results and Port input controls reachable in short/zoomed windows, wraps complete update acknowledgements/actions, adds Zoom plus and preserves saved diagnostic column layouts. Final 599 unit tests, 422 native layout assertions and all four release CI runs pass. Physical DPI/human accessibility and clean-machine installation remain open.

## Historical release notes

# 0.12.2 history

Latest verified release: [0.12.2](https://github.com/pk-wrk-sea/NetStucked/releases/tag/v0.12.2). Inventory import/search/scroll and audit/Brand corrections, plus bounded restart-helper compatibility for the bundled Netmiko runtime. [Measured verification and limits](docs/GITHUB_RELEASE_0.12.2_REPORT_2026-10-22.md).

**Existing 0.12.0/0.12.1 installations: exit through System Tray → Exit and run the Setup download directly once. Their old helper-copy code can block in-app installation.** The corrected helper applies after that upgrade.

The paragraphs below record earlier releases; Terminal and Wi-Fi desktop features are retired in the current application.

0.11.2 fixes Config Collector strong AES-CTR/SHA-2 SSH compatibility, console Enter framing, separate shell setup timeouts and bounded cancellation/cleanup. [Scope](docs/FEATURES_0.11.2.md) - [QA](docs/QA_0.11.2.md) - [verified source/assets/CI/public updater](docs/GITHUB_RELEASE_0.11.2_REPORT_2026-10-21.md). Real Cisco/AAA acceptance remains separate.

Includes the 0.11.0 integrated workflows: actual-state Dashboard, stable-ID MA Inventory/versioned Excel/audit, offline Cisco evidence/one-hop Topology/config comparison and engineer-reviewed CVE/device change plans. [Integrated scope](docs/FEATURES_0.11.0.md) - [review guide](docs/QA_0.11.0.md).

Windows x64 network toolkit built with C# / WPF / .NET 10 / MVVM. [Download 0.12.2 — GitHub Latest](https://github.com/pk-wrk-sea/NetStucked/releases/tag/v0.12.2).

<img src="docs/branding/NetStuckedBanner.png" width="480" alt="NetStucked — Network Engineer's Toolkit" />

Terminal 0.10.1 removes manual fingerprint entry: first Connect offers Accept Once / Accept & Save / Cancel; saved hosts connect without another prompt, changed keys require review, and Host keys... manages saved identities. [Usage and QA](docs/FEATURES_0.10.1.md) - [publication and updater evidence](docs/GITHUB_RELEASE_0.10.1_REPORT_2026-10-19.md).

Terminal 0.10.0 adds real offline ANSI/xterm emulation, five independent SSH/Telnet tabs, verified SHA256 host pins, password/OpenSSH-key authentication, guarded paste, zoom and nonsecret profiles. Sessions persist across navigation/Tray and drain on Exit/update. [Usage](docs/FEATURES_0.10.0.md) - [QA](docs/QA_0.10.0.md) - [release evidence and updater limits](docs/GITHUB_RELEASE_0.10.0_REPORT_2026-10-19.md).

Config Collector 0.9.0 adds explicit-start SSH/Telnet collection, verified host pins, memory-only AUTH profiles and protected streamed TXT/JSON captures in the existing theme. [Usage and limits](docs/CONFIG_COLLECTOR_2026-10-19.md) - [QA](docs/QA_0.9.0.md). Published packages and actual verification limits: [release evidence](docs/GITHUB_RELEASE_0.9.0_REPORT_2026-10-19.md).

## Tools

- Live Ping, continuous ICMP Traceroute and TCP-only Port Test use real bounded network probes.
- Subnet Calculator calculates single-field IPv4/prefix or dotted masks while typing, with incomplete/error feedback.
- DNS Resolver supports selected records/servers, optional active-adapter IPv6 DNS servers independent of AAAA, and wrapped/resizable answers.
- MAC Checker extracts MACs and same-line IP mappings from pasted MAC/ARP text only after Check, preserving line order and repeated mappings; bounded MACVendors.com lookup remains available.
- URL Checker retrieves existing VirusTotal reports using your personal account key stored in Windows Credential Manager. Palo Alto displays the actual Test A Site inside the app and retains its form/captcha controls. **Edge WebView2 Runtime is required for the embedded website.**
- Monitoring supports up to 50 configured devices: ICMP/TCP secondary and read-only SNMP v1/v2c/v3, Test SNMP, selected interfaces/bandwidth/errors/system/custom numeric OIDs, incidents, maintenance and local notifications. Defaults: ICMP 10s/SNMP 30s, failure 3/recovery 2. Actual check times and observation gaps remain visible.

Only devices explicitly started resume on launch; Stop clears that intent. X hides to System Tray and continues collection. Restore or double-click its icon; tray Exit stops the app. Relaunch restores the existing data-profile instance. Sleep/local-network gaps are separate from device downtime. Settings and monitoring JSON contain no provider/SNMP secrets. Ctrl+mouse wheel zooms result tables/read-only text, Ctrl+0 resets. Light/Dark/System themes, copyable tables and explicit Updates & Recovery remain.

Diagnostics/old DNS/HTTP test and Network Info/Wi-Fi Manager desktop surfaces were retired in 0.7.0. Compatible legacy settings and older immutable releases remain preserved. All current navigation pages now have functional workflows; broader roadmap and real-device acceptance remain separate. [Approved scope](docs/FEATURES_0.8.0.md), [usage and QA limits](docs/QA_0.8.0.md).

## Update or install

**Updates → Check for Updates → Install v0.11.2** (when GitHub public API access is available). Acknowledge the hash-verified unsigned project installer and follow ordinary Windows UAC/SmartScreen prompts. Checking/installation starts only after an explicit user action.

The actual 0.11.1 updater discovers Install v0.11.2; public download/hash/trust/staging and native helper preparation pass without executing Setup during development. Earlier rate-limit results remain in the historical reports; manual release downloads are also available.

The [release page](https://github.com/pk-wrk-sea/NetStucked/releases/tag/v0.10.1) provides a self-contained .NET Windows x64 portable ZIP, setup EXE, SHA-256 files and provenance manifests. Keep the portable directory together. Preferences/logs live under `%LOCALAPPDATA%\NetStucked`; keys/credentials use Windows-protected storage.

## Build and verification

Install a .NET 10 SDK, then run from the repository root:

```powershell
dotnet restore NetStucked.sln
dotnet build NetStucked.sln -c Release --no-restore
dotnet test tests/NetStucked.Tests -c Release --no-build
dotnet run --project tests/NetStucked.WindowsQa -c Release --no-build -- artifacts/windows-qa 0
pwsh -File scripts/Publish.ps1
```

`Directory.Build.props` supplies the application/installer version. Inno Setup 6 is needed to compile Setup. Release operations use fresh directories, immutable source tags and exact payload verification. Diagnose only explicitly authorized targets; ICMP loss alone does not establish a remote service outage.

0.10.1: **442 tests passed**, 49 actual terminal/host-key SSH/WPF checks, 252 exact-payload WPF assertions, native smoke/monitor-resume checks and branch/PR/main/installer Windows CI pass. All six GitHub asset hashes/sizes and the production public updater/hash/trust/helper path pass. Setup was never executed. [Publication evidence and limits](docs/GITHUB_RELEASE_0.10.1_REPORT_2026-10-19.md).

**NOT TESTED:** Windows Clipboard copy/paste (clipboard unavailable here), real terminal devices, physical/mixed DPI/accessibility and long sessions; positive live Cisco/v3/authentication/OID matrices, personal VirusTotal key, successful Palo category verification through captcha, human tray/notification delivery, physical DPI/accessibility, actual clean-machine install/upgrade/recovery/uninstall and long/remote production soak. Automated Test A Site SEARCH was captcha-rejected; no category verdict was invented. Publication does not close full milestone acceptance.

## Product and historical records

[Milestones](docs/MILESTONE_INDEX.md), [implementation status](docs/IMPLEMENTATION_STATUS.md), [features](docs/FEATURE_REGISTRY.md), [next task](docs/CODEX_NEXT_TASK.md), [UI approvals](docs/UI_APPROVAL_REGISTER.md), [architecture](docs/ARCHITECTURE.md), [security](docs/SECURITY_AND_DATA_POLICY.md) and [release procedure](docs/RELEASE.md) distinguish approved implementation from future scope. Original design references remain unchanged. Earlier supported releases remain available for explicit recovery; their reports describe historical features. Only the explicitly authorized historical 0.2.x download retirement is an exception to immutable published assets. [Release/version register](docs/RELEASE_AND_VERSIONING.md).
