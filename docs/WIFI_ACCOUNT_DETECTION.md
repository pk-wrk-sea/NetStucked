# Wi-Fi account detection

NetStucked 1.1.1 follow-up to the December 17 profile card and visibility work.

Select **Sign in & connect** on a supported, available card. Enter a username and password, then **Save & connect**. A username can be plain, a UPN such as `staff@example.test`, or a Windows account such as `LAB\staff`. Only the last format supplies a separate domain. After saving, use **Connect**. **Use Windows sign-in** lets Windows handle an existing account without saving another copy.

Windows provides [network availability, profile association and default algorithms](https://learn.microsoft.com/en-us/windows/win32/api/wlanapi/ns-wlanapi-wlan_available_network). The app prioritizes Windows' exact profile association and checks the SSID bytes, security type and configured cipher when matching an unnamed scan result. The timeline reports profile settings at request time. Negotiation remains with Windows.

The account form requires a writable WPA2 or WPA3 Enterprise profile with a recognized AES-family cipher and a Microsoft PEAP tunnel containing MSCHAPv2. The app reads the nested method configuration and [802.1X policy](https://learn.microsoft.com/en-us/windows/win32/nativewifi/onexschema-onex-element). It leaves Windows sign-in, machine-only, SSO, certificate, policy-managed, caching-disabled and unrecognized configurations to Windows. A profile explicitly disabling server validation cannot use this form. The app rechecks the selected profile before credential submission and connection, preserves certificate settings and submits one profile request. It never cycles the password through security methods.

For a new SSID, **Set up in Windows** opens Wi-Fi Settings. Provision the profile in Windows or obtain it from IT, then refresh. The scan cannot supply the organization's certificate trust policy or inner EAP configuration. Existing Windows Credential Manager storage, reveal controls and [card visibility preferences](WIFI_PROFILE_VISIBILITY.md) remain in place.

## Verification

- PASS · .NET 10 Release build with zero warnings and errors. All 625 tests passed. New cases cover account parsing, malformed input, nested EAP methods, caching, SSO, machine credentials, trust changes and mismatched ciphers.
- PASS · The Windows WPF check exercised the two input fields in the real dialog with a synthetic account, verified the selected SSID action, saved-account reuse, protected storage, profile visibility and checkpoints. The WLAN service used owned fixtures. The temporary Windows Credential Manager test entry was removed.
- PASS · The local self-contained Windows x64 preview launched with isolated data and closed with exit code 0. The Wi-Fi checks passed again against hash-matched assemblies from this preview.
- NOT TESTED · Enterprise WLAN association, actual server authentication, GPO, DHCP, physical DPI, screen reader or installation. The 1.1.0 release and installed application are unchanged.
