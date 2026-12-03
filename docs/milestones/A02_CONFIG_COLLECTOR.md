# A02 — Cisco Config Collector

**0.14.0 publication:** the approved template/Data/Ping/Auth/report slice is implemented and public. [Immutable source/assets/CI/public updater verification](../GITHUB_RELEASE_0.14.0_REPORT_2026-12-03.md). This does not close broader historical A02 DoD or real Cisco/AAA/manual acceptance.

**2026-12-03 superseding scope:** the reviewed Collector import/preflight/report UI is explicitly approved for implementation and 0.14.0 publication. See [scope](../FEATURES_0.14.0.md) and [QA](../QA_0.14.0.md). This supersedes the named mockup gate only for this slice; broader historical DoD and real Cisco/manual acceptance remain open.

**0.12.0 publication:** the named Collector/Inventory revision is implemented and published, and Terminal is retired. [Verification and remaining acceptance](../GITHUB_RELEASE_0.12.0_REPORT_2026-10-22.md). Broader historical DoD is not closed by owned software fixtures.

**2026-10-22 superseding human scope:** [0.12.0](../FEATURES_0.12.0.md) moves Collector to bundled Netmiko, adds the supplied nullable component Inventory layout and retires the Terminal desktop feature. [Scoped QA](../QA_0.12.0.md); broad historical acceptance is not closed by software fixtures.

**2026-10-21 / 0.11.2 incident follow-up:** [Strong-algorithm/console/cancellation correction](../FEATURES_0.11.2.md) and [released-binary reproduction/QA](../QA_0.11.2.md) address the reported existing Collector failure. Required acceptance now includes a CTR/SHA512-ETM-only owned SSH server, strict console CR with unchanged Telnet CRLF, trust-before-auth, rejected-auth-only fallback and cancellation during KEX/auth/shell/output. These scoped checks do not close actual Cisco/AAA/command-corpus or full A02 acceptance.

**Publication:** 0.11.2 is GitHub Latest after 512 tests, 60 SSH matrix assertions, exact WPF/native/CI/public download and old/current updater checks; [immutable evidence](../GITHUB_RELEASE_0.11.2_REPORT_2026-10-21.md). The scoped software-fixture checks pass. Actual Cisco/manual/Setup and broader checklist items below stay open.

**2026-10-21 / 0.11.1:** Captured-banner prompt handling and awaited cancellation fixes, actual production SSH/capture verification and Collector-to-engineering integration are tracked in [QA](../QA_0.11.1.md). Owned software fixtures do not close real Cisco/platform/large-network acceptance.

**2026-10-19 superseding adaptation:** the human explicitly requested the attached collector requirements in the current app theme. The bounded SSH/Telnet/memory-only AUTH/prompt-aware capture slice is implemented for 0.9.0; [scope](../FEATURES_0.9.0.md), [architecture/matrix/plan](../CONFIG_COLLECTOR_2026-10-19.md), [actual QA and limits](../QA_0.9.0.md). Older v2, inventory/group/diff/parser and scheduling statements below are historical backlog, not additional authorization or completion claims. Real Cisco acceptance/full A02 DoD stays open.

## 1. Milestone and version

**A02** / Post-1.0.0 candidate; exact 1.x version unassigned. Planning snapshot 2026-10-09; not a version bump or publication instruction. [Milestone index](../MILESTONE_INDEX.md).

## 2. Feature title

Cisco Config Collector. See retained requirements in [feature registry](../FEATURE_REGISTRY.md).

## 3. Approval, implementation and verification

Current theme adaptation explicitly approved 2026-10-19 and implemented/tested in the named slice. Original v2 mockup remains unlocated; broader backlog is not approved/completed by this adaptation. See the current scope/QA above.

## 4. User problem

Engineers need evidence-preserving collection from pasted device lists without manually opening every terminal.

## 5. Scope and non-goals

Scope: Cisco IOS/IOS XE/NX-OS/ASA SSH collection, multiline targets/import/inventory/groups, protected credential profiles/bounded fallback, parallel timeouts/retries, command templates, raw backups/results/logs/details/viewer/diff/export and observed-fact consumers.

Non-goals: Scheduled collection explicitly excluded; no arbitrary configuration changes, multi-vendor promise or silent human-inventory overwrite.

## 6. Functional acceptance criteria

These checkboxes track remaining milestone acceptance, not just code presence.

- [ ] Match Live Ping-style multiline Host/IP plus optional description input; preview validated authorized devices and group/Select All scope.
- [ ] Read show running-config/show version/show inventory and approved operational templates with vendor/prompt/paging handling.
- [ ] Bound concurrent devices/timeouts/retries and authentication fallback to avoid lockout; await cancel and preserve completed evidence.
- [ ] Keep raw outputs/backups separate from parsed model/serial/software facts; expose per-device outcomes/logs/progress/diff/export.
- [ ] Provide stable evidence/fact contracts for Inventory/CVE; protect configuration contents.

## 7. UI and UX

The 2026-10-19 instruction authorizes the existing-theme collector UI: resizable target/options editor, commands/AUTH tabs, dense results and bounded selected preview. Original v2/diff screens are not reconstructed or claimed approved.

## 8. Architecture and module ownership

Propose Core collection job/device/command contracts; Infrastructure shared SSH transport, Cisco command templates/raw store; Desktop collector VMs/XAML. A04 parsers consume outputs independently.

## 9. Data models and persistence

JobId/AssetId/endpoint/OS family, command/version, raw output hash/path/timestamp/status, credential reference and separate parsed-fact records. Local SQLite indexing + protected backup files.

## 10. Dependencies and prerequisites

Shared verified SSH transport (terminal UI not required), minimal stable Asset contract/A03 subset, protected raw store/M05 patterns, Cisco lab and approved mockup/templates. See [dependency map](../FEATURE_DEPENDENCIES.md). Proposed contracts do not exist merely because named here.

## 11. Security and permissions

Host-key verification, OS-protected credentials/keys, bounded fallback and read-only approved commands. Restrictive ACL/encryption decision and redacted logs before production collection. Apply [security/data policy](../SECURITY_AND_DATA_POLICY.md).

## 12. Performance and scalability

Bound device concurrency, output bytes/job retention and per-command timeouts; handle paging without hanging dispatcher or retry storms.

## 13. Edge cases

IOS/IOS XE/NX-OS/ASA prompt/paging differences, authorization denied, enable-context requirement, huge configs, partial output, failover identity and changed IP.

## 14. Unit and integration tests

Sanitized captured-output prompt/paging fixtures, bounded auth/retry/cancel tests, real owned SSH Cisco lab integration; parser evidence tested separately. Report deterministic, loopback, remote and native/machine results separately.

## 15. Manual Windows acceptance

- [ ] Paste multiple authorized lab devices/descriptions, preview and collect approved commands; validate raw bytes/outcomes.
- [ ] Induce auth/timeout/paging/partial failures, cancel and inspect redacted logs/protected backups.
- [ ] Review configuration diff/export and explicitly approve any inventory reconciliation.

## 16. Definition of Done

- [ ] Collector v2 UI and Cisco command/security scope approved.
- [ ] Protected raw evidence and bounded SSH collection implemented.
- [ ] Cisco-family/credential/cancellation integration tests pass.
- [ ] Multi-device manual acceptance and evidence/export/reconciliation verified; scheduling absent.

An open required item prevents complete status; record environment blockers or explicit human deferrals rather than invent PASS.

## 17. Deliverables

Scoped implementation (only when authorized), meaningful automated tests, actual Windows acceptance evidence, any required approved UI/schema/API contract, and synchronized IMPLEMENTATION_STATUS/FEATURE_REGISTRY/UI_APPROVAL_REGISTER/CHANGELOG/QA report. For On Hold commercial work the current deliverable is this preserved specification, not production code.

## 18. Risks and blockers

No v2 mockup/approval, Cisco lab, shared transport or credential/raw-output protection yet.

## 19. Approval requirements

Approve UI/command templates/credential policy and actual device scope. Collection approval does not authorize configuration write or scheduling.

## 20. Ready-to-copy Codex task prompt

```text
Work on NetStucked A02: Cisco Config Collector.
This is an unapproved candidate. Start implementation only after explicit scope approval and approved UI (or explicit functional-only prototype authority).
Read AGENTS.md, .agents/skills/netstucked-development/SKILL.md,
docs/milestones/A02_CONFIG_COLLECTOR.md, docs/IMPLEMENTATION_STATUS.md,
docs/UI_APPROVAL_REGISTER.md, docs/ARCHITECTURE.md,
docs/SECURITY_AND_DATA_POLICY.md, docs/FEATURE_DEPENDENCIES.md,
and the directly required milestone documents.
For retained/current UI and release behavior also read:
docs/APPROVED_UI_SCOPE.md, docs/UI_REVISION_2026-10-08.md, docs/FEATURES_0.2.0.md, docs/FEATURES_0.3.0.md, docs/FEATURES_0.4.0.md, docs/QA_REPORT.md.
Inspect git status and the actual owning source/tests before edits. Preserve user changes.
Implement only this milestone's approved slice and its acceptance criteria; do not add
unapproved UI, dependencies, network scope or unrelated future features.
Use Core UI-free contracts, Infrastructure adapters and Desktop MVVM/DI;
async/cancellation, bounded work and actual evidence only. Keep secrets out of files/logs.
Test the listed meaningful unit/integration edge cases. Build and test with .NET 10:
dotnet restore NetStucked.sln
dotnet build NetStucked.sln -c Release --no-restore
dotnet test NetStucked.sln -c Release --no-build --logger trx
If dotnet is not on PATH, use the user-local SDK path recorded in DEVELOPMENT.md.
Run appropriate Windows/installer checks only on authorized owned targets/machines,
with isolated QA data and fresh artifact directories; never execute an installer on the
working machine as an implied side effect. Record PASS/FAIL/NOT TESTED precisely.
Update milestone checkboxes/status/CHANGELOG/QA only from actual evidence.
Do not bump release version, commit, push, tag, publish, send alerts or activate payments
without explicit instruction. Preserve canonical references and frozen releases.
```
