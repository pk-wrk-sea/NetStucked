# Multi-Point Capture · 1.2.0

The user requested the reviewed capture diagram, TCP playback, NAT matching and publication of 1.2.0. The Wi-Fi feature set explicitly returns to tag v1.1.1. Existing 1.1.2 snapshots remain on disk. This build does not open the Info page or collect new history.

## Using the analyzer

Choose Multi-Point Capture in Network Operations and open the local analyzer in a current browser. The packaged files under Capture run offline, with no embedded browser dependency. The browser tab remains independent of the WPF window. Close the tab to release the session.

1. Arrange the points in client-to-server order. Use separate points for firewall interfaces. Select PCAP or timestamped PCAPNG files. Edit an offset in milliseconds when the clock error is known.
2. Enter the original IPv4 endpoints, destination TCP port and optionally a client port. Press Play. Compare frame numbers and adjusted times across both directions. Replay speed is illustrative.
3. Inspect NAT evidence and the per-hop tuples. The copy action includes IP addresses, filenames, ports and frame details. Review before sharing.
4. Check missing observations against capture filters, asymmetric paths, clock offsets, retransmissions and segmentation offload before assigning cause.

## Translation evidence

Auto detect uses the first point that sees each original source port. It tests candidate translations using raw TCP sequence and acknowledgment numbers, flags, payload length and a configurable time window. Full captured payloads get SHA-256 evidence when Web Crypto is available. Unique aligned evidence in both directions or multiple distinct signatures with a matching payload hash can support a high-confidence mapping. Repeated or competing candidates and unknown mappings require review. A simultaneous change of both endpoints is supported. The engine compares each point against the original flow. A full proxy or rewritten sequence space can break correspondence. No decryption or active probes are performed.

Disabled keeps the original tuple. Manual mapping accepts one original-to-observed TCP tuple per row on each translated card. Import Firewall NAT log uses the following normalized CSV with inclusive Unix epoch millisecond bounds. Convert vendor exports to these headers, with one mapping per original connection per card. Confirmation depends on the supplied log.

```csv
src,sport,dst,dport,newsrc,newsport,newdst,newdport,start_ms,end_ms
192.0.2.5,52433,203.0.113.9,443,198.51.100.7,60000,203.0.113.9,443,1797494400000,1797494499000
```

Omit the final two fields for manual mode. Use a narrow capture interval for reused ports. Up to 16 points, 128 MiB per file, 120,000 examined TCP frames per file, 240,000 aggregate and 80,000 selected observations. Workers read at most two files concurrently. Supported input includes Ethernet with VLANs, raw IP, Linux cooked and some readable 802.11 LLC frames. Fragmented IPv4 and encrypted Wi-Fi frames are skipped. A missing frame does not establish packet loss or a firewall drop.

## Acceptance

- PASS locally on Windows · Release build with zero warnings and errors, 625 .NET tests and 7 Node capture tests. Sidebar QA passed 70 checks including the analyzer command and package path. The v1.1.1 Wi-Fi fixture passed 34 checks.
- PASS in Edge on owned files · mixed PCAP and PCAPNG correlation, SNAT with port translation, disabled, manual and time-scoped CSV modes, weak match and a four-point return gap. Unit checks include DNAT, dual translation, weak and competing evidence, payload conflict and invalid input.
- NOT TESTED · live multi-site firewall captures, vendor log formats outside the CSV schema, enterprise authentication, physical multi-DPI, installation and rollback. Keep broad acceptance open. Exact release evidence is recorded separately.
