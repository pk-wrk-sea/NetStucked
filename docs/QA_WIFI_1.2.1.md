# Wi-Fi verification · 1.2.1

2026-12-18 · [Approved scope](WIFI_1.2.1.md)

- PASS · .NET 10 Release build, 639 tests with no skips and seven offline capture tests. Adapter fixtures exercise five rounds, reply-only averages, DNS failure, missing gateway, timeout, cancellation, link changes, key replacement, malformed data and legacy snapshot compatibility.
- PASS · 57 WPF checks including a full-size button and automation invocation, active card without reconnection, separate credential editing, a password-only dialog, offline PSK save, scoped synthetic vault copy and cleanup, selectable profiles, IP/timeline text, compare, passive events and history reload. Reviewed fixture renders. No real clipboard content was overwritten.
- NOT TESTED · Live Windows WLAN, managed Wi-Fi, DHCP, ICMP, external public IP lookup, actual clipboard integration, mixed physical DPI, screen readers, Setup, installation and rollback. Verify in an authorized lab with a second adapter, blocked ICMP, loss of link during testing, policy-controlled credentials and repeated connections.

The wider A09 and M08 acceptance items remain open. Release package verification is tracked separately.
