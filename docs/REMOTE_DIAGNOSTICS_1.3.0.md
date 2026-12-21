# Remote Diagnostics · 1.3.0

The user approved the interactive Remote Diagnostics design, per-hop change history, implementation and publication as 1.3.0. Local Ping, Traceroute, Wi-Fi and Multi-Point Capture remain independent. The old Terminal and Collector stay retired.

## Use

1. In Device Manager add a Cisco name, management IPv4, SSH port, platform, username and password. Optional source and VRF entries must each be a single token. Windows Credential Manager holds passwords. The separate remote-devices.json profile stores connection metadata, username and verified host key. Use only authorized devices and destinations.
2. Test SSH is temporary. On first use check the fingerprint with the device administrator before accepting. A discrepancy blocks login. Verify a replacement out of band before removing and recreating that profile. Connect holds an idle SSH session. Starting a job can reuse it.
3. Choose Remote Ping for one to four IPv4 targets, or Remote Traceroute for one target. A trace shortcut carries the selected ping target. Start creates a new run. Each device can run one of each concurrently. The cap is eight pending or open sessions across devices. There is no general-purpose console. CLI templates request single probes. Timings come from Cisco. Intervals follow command completion.
4. Inspect sessions, task, uptime and session log in Device Manager. Switching tabs or pages retains running sessions. Pause stops new commands and discards results that arrive while paused. The device may still enforce an idle timeout. Stop, disconnect, exit or update drains the appropriate sessions. Connection loss stops collection. Restart explicitly.
5. Select a Route Changes count or Last Route Change time for history. Compare the previous and new replying IP, timestamp, round, gap, RTT before and after, and delta. Each session counts changes per TTL, retaining the latest 120 changes per hop. Unknown replies, unsampled hops and timeouts do not replace a known IP. Returning to the original IP counts again. A consecutive A-B-A sequence is flagged as possible ECMP. IP changes alone do not prove routing failover. Summary statistics and the latest CLI result are in memory. Starting a new trace clears its previous series.

## Verification and acceptance

- PASS on Windows with an owned loopback SSH console using IOS-style output. Test SSH, first-key verification, changed-key rejection, concurrent tasks, idle reuse, pause and resume, hidden monitoring, timeout gaps, route return and drill-down, independent stop, disconnect all and update shutdown. WPF bindings and normal and narrow renders checked.
- PASS on the local release build, 653 .NET tests and seven offline Capture tests. Run the remote check with Python and Paramiko 4.0.0 installed via `dotnet tests/NetStucked.WindowsQa/bin/Release/net10.0-windows/NetStucked.WindowsQa.dll --remote-check artifacts/remote`. No device credentials required.
- NOT TESTED on physical IOS, IOS XE, NX-OS or IOS XR, enterprise AAA or real VRFs. Privileges, prompt formats, option support and output vary. Rejected or unsupported output stops the job. No working network probes, production password or Setup use. Manual DPI, installation and rollback acceptance remain open. Package, CI and publication results are tracked separately.
