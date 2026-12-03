# NetStucked 1.0.0 — focused network diagnostics

## Authorization and baseline

The human reviewed the 2026-12-03 plan and Dashboard/Display preview, then instructed implementation ("จัดการ"). This authorizes the named 1.0.0 scope, necessary compatible fixes, generated-file cleanup, and preparation of the official same-product update under the standing publication instruction. It supersedes the Dashboard placeholder and Collector/CVE desktop exposure for this revision. It does not authorize Setup on the working machine, working-network probes, deletion of user data, or modification of older public releases.

Base: published 0.14.0 plus its recorded release evidence. Existing uncommitted Windows UX changes were copied by file/three-way patch from the original working tree into a separate `codex/official-1.0.0` worktree. The original tree is preserved. Canonical screenshots and branding bytes remain unchanged.

## Active product

Dashboard; Live Ping; Traceroute sessions and queue; TCP Port Test; Subnet Calculator; DNS Resolver; MAC Checker; Settings; Updates & Recovery. Other retired workflows stay retired. Subnet Calculator retains its single-input calculation workflow; a 4,096-row list limit applies to tools that consume lists, not to unrelated settings/history.

Collector and CVE/IPS navigation and startup access are retired. The Python/Netmiko payload and WebView2 are removed from the application build/publish. SSH transport implementation sources are linked only into regression test assemblies, with their NuGet dependencies confined to those test projects. Legacy data models/offline recovery sources and existing user files/secrets are retained. No new runtime store or migration copies secrets.

## Lists, admission and evidence

- Ping accepts 4,096 unique targets after CIDR expansion, including old profiles whose former cap was 1,024. Default desktop pacing remains 128 requests/s, concurrency 32. More than 256 targets requires explicit scope confirmation. Display estimated minimum cadence rather than suggesting that every target is checked once per second.
- Port accepts 4,096 hosts; 64 selected ports and 16,384 expanded endpoint checks remain separate ceilings. Scope acknowledgement and actual TCP semantics are retained.
- DNS accepts 4,096 unique names. Query products (names × record types × resolvers) have a separate 16,384-query ceiling, displayed before large runs; at most four resolvers and existing bounded worker choices apply.
- MAC accepts 4,096 detected rows/unique addresses within bounded pasted text. Same-line IP associations, input order, cached timestamps and API cooldown/rate semantics are preserved. Tests use an owned lookup adapter; no external quota test is implied.
- Traceroute adds a one-shot destination queue (IPv4 literals/hostnames/CIDRs, descriptions and deduplication), maximum 4,096 destinations and 1–5 workers. Manual sessions and queue work do not start over each other. Manual continuous sessions retain their five-session cap.
- Queue Stop awaits owned engines. Completed and partial hop evidence stays inspectable/exportable; cancelled and unstarted rows are distinguished. No final ICMP reply is not an outage verdict. IPv6 trace remains unsupported.

## Display and Dashboard

Integrate [Windows UX](WINDOW_UX_2026-12-03.md): native resizable caption/Snap region, monitor-work-area placement and restoration, narrow navigation/panes, close preference and Windows text scaling. Product breakpoints are WPF layout choices informed by Microsoft's guidance, not a WinUI migration.

Settings provides Auto/Fit and 1024×768, 1280×720, 1366×768, 1920×1080 physical-pixel window presets clamped to the current monitor. App zoom 80–150% scales content while leaving native caption/Windows resolution unchanged. Ctrl +/-/0 adjusts/resets app zoom. Existing result-region Ctrl+wheel zoom remains separate. Comfortable/Compact adjusts table density; schema-1 display fields persist with safe defaults.

Dashboard summarizes only explicitly started jobs in this process: actual state/scope, queued trace count and up to 100 observed Ping/Port attention rows. It offers navigation to tools and Display Settings. Empty state has zero jobs/results, no seeded health score and no probes. Summary refresh is throttled to one second while Dashboard is visible.

## Performance and cleanup

Ping validation is debounced and Start availability uses cached validity; Start revalidates before admission. Live Ping/Trace presentation coalesces at 50 ms, applies a cooperative 4 ms row budget, publishes initial Ping/Port rows in one collection reset, preserves live row identity, and refreshes sorting/filtering at most every 500 ms. Edit transactions defer refresh. History/sample retention remains bounded; network cadence and measured RTT are independent of UI refresh.

DNS/MAC worker results drain to the Dispatcher in batches (up to 128 rows / 4 ms), through a bounded 512-row channel rather than one Dispatcher operation per result. MAC IP-match display avoids rescanning the entire collection for every added row. Grids retain row/column virtualization and recycling.

Cleanup is scoped to generated staging/build/cache duplicates and retired application-owned binaries. Preserve user files, source/Git history, immutable public assets and required QA evidence. Record exact removed paths/counts/bytes. Installer keeps AppId `{82CA4B18-541C-4D04-9A09-E676AB21F504}`, default install path and logo/shortcut identity. Upgrade removes only explicitly named retired runtime/binaries under `{app}`; it never clears `%LOCALAPPDATA%\NetStucked`.

## Release acceptance

- Build and meaningful boundary/scheduling/cancellation/settings regressions; relevant retained diagnostics checks.
- Actual WPF all active pages in Light/Dark, narrow/large windows, zoom and native placement; no binding errors; viewport realization at 4,096 rows.
- Repeated bounded scale workload, mixed success/missing replies, no same-target overlap, fair admission, stable selection, awaited Stop; record UI heartbeat and memory/CPU rather than promise zero jitter. Proposed steady-load input heartbeat p95 <100 ms on the recorded QA machine.
- Native ICMP Ping/Trace and TCP only to owned loopback; simulated 4,096-host workload is labelled separately from actual network acceptance.
- Exact fresh self-contained payload without Python/SSH/WebView2, SHA-256 manifest, updater helper production-limit gate, portable ZIP/Inno compilation, isolated smoke/start/stop and updater staging. Preserve older tags/assets.
- Public release, anonymous downloads and current/previous-client updater discovery must be observed before claiming published/update-ready. Setup is never executed on this machine.

Mixed-DPI physical transfers, Windows 10/clean-machine installation, RDP/docking and human accessibility remain NOT TESTED unless separately evidenced. The label 1.0.0 does not convert these gates to PASS. [QA](QA_1.0.0.md).
