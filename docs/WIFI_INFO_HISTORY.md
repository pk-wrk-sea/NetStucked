# Wi-Fi Info and connection history

Approved on 2026-12-17 for Wi-Fi Diagnostics. The follow-up request authorizes publication as 1.1.2. Windows profile configuration is unchanged.

## Using Info

1. Open **Wi-Fi Diagnostics** and select **Info** on an SSID card. **Current connection** shows a point-in-time Windows reading. Open Info again to refresh. A nearby network without a connection or a matching snapshot has scan information only.
2. Choose a saved **Attempt** for its source, start time, capture time, result and available checkpoints. **IP & DNS** groups IPv4, mask and prefix, IPv6, gateways, DHCP source and lease, DNS servers and suffix. **Wi-Fi & adapter** groups access point, signal, radio, band, channel, negotiated rates, host, interface, client MAC and profile security.
3. Open **Compare**. The default reference is the nearest earlier connection with a usable address when available. Choose a different entry with **Compare with**. Highlighted rows include differences in data availability. A dash means no observation. Times prefixed with + are elapsed from the request. Stage durations require both start and end observations.
4. Use **Back to profiles** to return to the cards and the existing connection timeline.

## Recording and attribution

- Connect and Save & connect record one attempt including partial, stopped, failed and unconfirmed observations. A matching Windows completion during the request is consumed once. A subsequent Windows reconnect is a separate event. Viewing, refreshing and filtering cards create no records.
- The running app listens to [Windows WLAN notifications](https://learn.microsoft.com/en-us/windows/win32/api/wlanapi/nf-wlanapi-wlanregisternotification). Passive records come from final connection events with a usable SSID, including reported failures. They have no reconstructed checkpoint trace. No active scan, gateway test, account lookup or reconnect is initiated by the listener. Card visibility controls display only. The listener stops at shutdown.
- After a successful Windows event, the worker observes the selected interface for up to 18 seconds, ending early when addressed or superseded. The queue holds 64 events. Permissions, rapid changes, missing metadata, an unavailable WLAN service or a full queue can limit history. Connections while the app is closed are not reconstructed.
- The record key includes adapter GUID, exact Windows profile name, SSID bytes and security. Unmatched records are excluded from that card. Adapter readings require a matching connected profile and SSID before and after sampling and an unchanged BSSID. A confirmed IP observation from the app timeline can be retained if the detailed query fails. Windows profile security describes configured settings. IP availability does not establish internet access.
- The file `%LOCALAPPDATA%\NetStucked\wifi-attempts-v1.json` contains local network metadata including host, MAC, AP, IP and DNS identifiers. Treat it as internal data. The app excludes sign-in credentials and profile XML. Atomic replacement keeps at most 50 entries per key and 500 total within 8 MiB. Invalid or oversized existing data is preserved and the UI reports a warning. There is no settings migration.

## Verification

See [Wi-Fi Info QA](QA_WIFI_INFO_HISTORY.md) for test boundaries.
