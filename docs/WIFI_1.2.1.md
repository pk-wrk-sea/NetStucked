# Wi-Fi Diagnostics · 1.2.1

Approved 2026-12-18. The user chose 1.2.1 as Latest to retain [Multi-Point Capture](CAPTURE_1.2.0.md) and restore [Info and Compare](WIFI_INFO_HISTORY.md). This supersedes the 1.2.0 Wi-Fi rollback.

## Wi-Fi Diagnostics

- Click an available Windows profile to connect. Click the current profile for details. **Change User/Pass** saves supported PEAP accounts or WPA2/WPA3 Personal passwords separately from Connect. IT-managed and certificate profiles keep Windows policy.
- **Info** restores the network table, per-row copy, timeline and snapshot comparison, including history saved by 1.1.2.
- After in-app IP confirmation, five rounds of ICMP check the gateway, google.com and 1.1.1.1. A direct HTTPS request to api.ipify.org checks the public IP. Results are saved locally. **Ping 5 s** checks the current connection again. Passive observations make no such requests.
- Green means both external targets replied. ICMP filtering can leave reachability unconfirmed. The existing Multi-Point Capture analyzer remains available.

Windows x64. The installer is unsigned. Verify SHA-256 before use. Tests used isolated fixtures. Live enterprise Wi-Fi, actual installation and rollback were not exercised.

## Operation

The profile body supports hover, keyboard activation and focus. Change User/Pass and Info are separate actions. A nearby network without a profile opens Windows setup. Saved profiles can be edited while out of range. Windows handles connection using the existing profile. No alternate EAP method or certificate policy is tried.

For eligible PEAP/MSCHAPv2 profiles use the username and password form. Explicitly saving also updates the per-user Credential Manager copy. Open View saved account to reveal it. Personal profiles accept a new 8–63 printable ASCII passphrase, or 64 hex digits for WPA2. The Windows profile keeps its existing scope. The dialog identifies all-user profiles. NetStucked does not request plaintext WLAN keys or save a second PSK copy.

The current inspection and saved attempts are distinct. Pick a timestamp to see recorded results. Compare defaults to an earlier success when available. Copy all includes the SSID, timestamp, checkpoint evidence and network table. Review local, public and physical addresses before sharing. The optional measurements on a saved attempt include the public IP, echo destinations, reply counts, attempts and average successful RTT. The existing 50-per-profile, 500-total and 8 MiB limits apply. No account fields or profile XML are included.

## Measurement limits

The app checks the adapter, profile, SSID bytes, access point and IP configuration before and during the test. It discards results on detected path changes. The resolver uses the selected interface's DNS servers. HTTPS uses bound sockets, normal TLS verification, no redirects and no proxy. A failed lookup leaves the public IP unavailable independently of ICMP. Echo probes use a selected adapter source address. DNS preparation may add up to 1.5 seconds before the five one-second rounds. Missed deadlines are skipped. Missing targets have no RTT. With one external responder the display shows Partial reachability. With neither it shows Internet unconfirmed. These indicators describe ICMP only.

[Verification](QA_WIFI_1.2.1.md) tracks fixture and remaining hardware acceptance.
