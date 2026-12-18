# Wi-Fi Diagnostics · Text selection

Approved for publication as 1.2.2 on 2026-12-18. In Connection Timeline, drag over part of a value or several rows in a table and press Ctrl+C. Each table is a separate read-only selection area. This applies to Network info, Wi-Fi & adapter, Compare and IP & DHCP. Checkpoint labels, status and times are also selectable. Selecting another snapshot replaces the table and clears the previous selection. The Copy buttons and dedicated clipboard commands have been removed. The history format and connection behavior are unchanged.

## Verification

- PASS · Release solution build with no warnings or errors. All 639 .NET tests passed without skips.
- PASS · 70 isolated Wi-Fi WPF checks. Tests used rendered coordinates for partial IP selection, copied a range of rows and checked latency, Internet status, comparison values and selection reset. WPF's copying event supplied the text and was cancelled before writing to the system clipboard. Reviewed light and dark fixture renders.
- NOT TESTED · Physical mouse dragging and pasting into another application. No live Wi-Fi changes, installation or rollback during fixture checks.
