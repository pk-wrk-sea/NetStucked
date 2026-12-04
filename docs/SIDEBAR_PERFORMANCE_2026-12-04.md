# Sidebar edge toggle and performance review — 2026-12-04

**Later publication checkpoint:** these approved local changes are now published in 1.0.1 under the explicit release instruction. [Final release verification](GITHUB_RELEASE_1.0.1_REPORT_2026-12-04.md). Local-only/version wording below records the earlier checkpoint; manual/open gates are retained.


## Approval and implementation

The human selected option 3, **แท็บติดขอบ** (edge tab), from the four interactive sidebar designs and instructed implementation, followed by a review of overall performance/usability. Apply this on top of the unreleased [original Traceroute restoration](TRACEROUTE_REVISION_2026-12-04.md). Version remains 1.0.0; no commit/push, installer execution, installed-profile changes or public release is claimed.

- Replace the full-width Menu button with one 28×40 DIP edge tab, centered on the sidebar boundary near the top. Chevron, tooltip and accessible name indicate Collapse/Expand navigation. Use existing theme resources, keyboard focus and the same navigation command; preserve branding, 64/220 DIP navigation and narrow overlay behavior. Reserve 10 DIP more content gutter to keep the tab clear of page controls.
- Debounce Port Test list/port validation by 180 ms, invalidating Start and scope acknowledgement immediately on edits. Pending/invalid text cannot be acknowledged. Start still revalidates the latest text and retains admission limits/acknowledgement. Stop the validation timer on disposal; correct the old 1,024-host tooltip to the existing 4,096-host limit. This removes repeated 16,384-endpoint planning during rapid edits; it does not increase network rate.
- Suspend the visible continuous Ping/Trace/Port presentation timers and timed Dashboard refresh while the main window is hidden or minimized. Continue network engines, cancellation, state monitoring and bounded DNS/MAC draining. Restore the current page's presentation when the window returns. Preserve selection and existing grids; do not rebuild pages on collapse or navigation.

## Evidence

Isolated branch/worktree: `codex/traceroute-theme-simplify` / `C:\Users\warakorn.s\.codex\worktrees\netstucked-trace-fix`. Evidence root: `artifacts/sidebar-performance/`. Actual WPF captures: `verified/Sidebar-Dark-expanded.png` and `verified/Sidebar-Dark-collapsed.png`. These are actual app renders; performance workloads use owned adapters, not the working network.

| Check | Result |
|---|---|
| Release solution build | PASS, zero warnings/errors, `verified-build.log` |
| Unit regressions | PASS, 599 tests, zero failed/skipped, `tests.log`; Core/Infrastructure unit inputs are unchanged by the subsequent Desktop-only acknowledgement/tooltip correction |
| Actual WPF edge toggle | PASS, focused suite 68 assertions (`verified.log`), Light/Dark, 500/1280 DIP width, 100/150% app zoom; real automation Invoke, pointer hit and keyboard focus; running probe, selection and grid identity preserved |
| Hidden/minimized presentation | PASS, displayed counters freeze while owned engine counters progress; restore catches up with selection intact |
| Input correctness | PASS, invalid/stale Start blocked, edited scope acknowledgement reset, latest 4,096-host × four-port scope requires acknowledgement; no automatic probes |
| Native-window / Traceroute regression | PASS, 34 native-window assertions and 19 actual Traceroute/theme/owned native ICMP lifecycle assertions (`window.log`, `trace.log`), no WPF binding errors |
| Retained active workflows | PASS, 50 assertions, 60 s 4,096-row fixture soak and actual native ICMP/Trace/TCP loopback (`official.log`); zero binding errors |
| Combined scale workload | PASS, 180 s owned fixture workload: 4,096 Ping targets, 16,384 TCP endpoints, five continuous traces, 4,096 DNS and 4,096 MAC results; every Ping/TCP destination gets an attempt; cancellation drains without ICMP overlap (`mixed.log`, `mixed/mixed-performance.json`) |
| Physical mixed-DPI, human accessibility, remote-network throughput, Setup | NOT TESTED |

### Port edit comparison

Identical benchmark: replace the visible Port list 12 times using 4,096 hosts × four ports. `before/interaction-performance.json` measures the prior immediate parser: total setter time **721.79 ms**, worst **79.42 ms**, UI-thread allocated bytes **72,031,592**. The first debounced run (`after/`) measured **299.03 ms**, worst **57.31 ms**, **6,885,824** allocated bytes; the later run (`final/`) measured **16.93 ms**, worst **3.70 ms**, **6,876,384** bytes. Timing varies with WPF/JIT/layout/system load; these are samples, not a universal percentage speedup. Burst allocations fell by approximately **90%**, and final validation still runs after the debounce. This is input responsiveness, not probe throughput or physical keystroke latency.

The final guarded-input build repeats the burst at **300.60 ms**, worst **57.26 ms**, **6,885,952** allocated bytes (`verified/interaction-performance.json`), consistent with the first debounced allocation reduction. Edge-toggle command-to-idle layout measured max **7.34 ms**, mean **3.29 ms** in that run; this is not a screen-presentation latency guarantee.

### Combined workload measurements

The 180.30 s run rotates Ping/Port/Dashboard/Traceroute pages and toggles the sidebar every 15 s while the engines remain active. Actual Windows/WPF measurements over owned response adapters:

| Metric | Observation |
|---|---:|
| Input-priority Dispatcher heartbeat p95 | 36.84 ms |
| Worst heartbeat gap | 463.87 ms |
| Process CPU, machine-normalized / single-core equivalent | 0.96% / 13.44% |
| Private bytes, before/after | 272,805,888 / 312,868,864 |
| Forced Dashboard refresh, worst sampled | 2.36 ms |
| Stop/update preparation, all monitoring drained | 74.05 ms |
| Export 16,384 TCP rows, including presentation flush and CSV generation | 95.76 ms / 2,698,508 characters |

The proposed p95 <100 ms criterion passes, but the **464 ms worst gap is an open responsiveness issue**, not a smoothness PASS for every interaction. This run does not attribute that spike to a specific method; use per-phase ETW/WPF CPU/allocation traces to identify large input/layout/update bursts. The 40 MB private-byte increase over three minutes includes active history, caches and managed heap; it does not prove a leak or a stable long-run plateau. Export measurement uses the in-memory test dialog, excluding physical disk/file picker latency. Mixed workload preceded only the final pending-scope-acknowledgement guard/tooltip correction; final focused QA covers that admission correction separately, with unchanged engines/render paths.

## Overall review and priorities

| Area | Current evidence / decision | Follow-up |
|---|---|---|
| P1: worst-case UI pauses | Mixed workload p95 36.84 ms but max 463.87 ms | Profile phase-tagged large-input/layout/resume batches first; reduce individual Dispatcher slices after attribution rather than hiding the spike behind averages |
| Repeated large Port input planning | Confirmed synchronous parsing on every change; fixed by debounce | If the remaining single validation exceeds the interaction budget on slower PCs, move immutable planning off the Dispatcher with revision/cancellation ownership |
| Minimized / Tray background work | Continuous UI timers formerly ran despite an invisible window; fixed and behavior-tested | Measure battery/CPU on an actual laptop; do not stop active network jobs as an optimization |
| Large tables and navigation | Existing row/column virtualization, recycling, stable grid/row identity and 4 ms update budget retained; edge toggle creates no new pages | Continue measuring sort/filter, deep scroll, column resizing and input at 16,384 endpoints |
| Ping/Trace/Port scheduling | Bounded concurrency/cancellation; Ping and TCP each pace at 128 requests/s with concurrency 32 | A 4,096-target Ping round needs at least 32 s; 16,384 TCP checks need at least 128 s before timeout effects. Treat cadence separately from UI responsiveness. Any future rate setting needs owned-load and target/network acceptance |
| Dashboard | Uses engine snapshots even when tool pages are hidden, throttled to once per second and capped at 100 attention rows; measured max 2.36 ms in this mixed workload | Low priority on this machine; remeasure on slower hardware before adding caches, preserving actual engine truth/recovery |
| DNS/MAC | Bounded 512-result channel with 128-row/4 ms UI draining; MAC provider limits retained | Measure input planning/export separately from external provider latency; do not increase MAC concurrency to bypass rate limits |
| P2: CSV and settings | CSV plus full flush measured 95.76 ms for 16,384 rows, before disk/file picker; settings serialize up to their 2 MB limit | Split immutable snapshot capture from cancellable background serialization/streaming; retain current sort/filter and file safety. Measure flush versus serialization separately before implementation |
| Startup / long-run memory | Retired workflows stay lazy/cold; history/event retention remains bounded | Capture cold-start and longer steady-load/GC/working-set traces before claiming a leak or a memory plateau; no speculative cache rewrite |

## Acceptance tracking

- [x] Approved option 3 implemented; original branding/layout semantics retained.
- [x] Evidence-based Port edit and hidden-window fixes with meaningful WPF regressions.
- [x] Final retained/native and combined-scale checks recorded. The p95 goal passes; worst-case UI latency and long-run memory acceptance remain open as described above.
- [ ] Human visual acceptance; physical/manual gates remain open.

CI runs `--sidebar-performance-check` for the focused functional regression. The optional third numeric argument requests a bounded 60–900-second combined fixture soak and produces `mixed-performance.json` separately.
