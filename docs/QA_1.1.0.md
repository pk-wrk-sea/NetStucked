# NetStucked 1.1.0 verification

**PASS:** Release build, 602 unit tests, Windows profile card and credential fixture, exact Portable smoke and helper staging, and four Windows CI runs through the Installer workflow. [Published asset verification](GITHUB_RELEASE_1.1.0_REPORT_2026-12-17.md)

The Windows build runs `--wifi-profiles-check` with owned WLAN fixtures and a short-lived Windows Credential Manager record. The tagged installer workflow runs the same check with assemblies from the frozen Portable candidate and runs the shared production helper-payload gate before packaging.

The test checks card navigation and binding, profile and adapter credential isolation, immediate Connect after save, password retrieval on explicit request, reuse of the saved account, checkpoint and IP presentation, and an EAP failure without a stale IP. The QA record stores only synthetic outcomes. Actual enterprise association, PEAP, EAP-TLS, policy prompts, DHCP and gateway access require an authorized lab and are **NOT TESTED**. Human DPI/accessibility and actual Setup are **NOT TESTED**.
