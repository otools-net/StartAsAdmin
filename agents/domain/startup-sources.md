# Startup sources Windows uses (what Feature 1 reads)

| Source | Location | Disable mechanism |
|---|---|---|
| Per-user Run | `HKU\<sid>\Software\Microsoft\Windows\CurrentVersion\Run` | `HKU\<sid>\...\Explorer\StartupApproved\Run` |
| Per-user RunOnce | `HKU\<sid>\...\CurrentVersion\RunOnce` | none (delete only) |
| Machine Run (64-bit) | `HKLM\Software\Microsoft\Windows\CurrentVersion\Run` | `HKLM\...\StartupApproved\Run` |
| Machine Run (32-bit) | `HKLM\Software\WOW6432Node\Microsoft\Windows\CurrentVersion\Run` | `HKLM\...\StartupApproved\Run32` |
| Machine RunOnce | `HKLM\...\RunOnce` (+ WOW6432Node) | none |
| User Startup folder | `HKU\<sid>\...\Explorer\User Shell Folders\Startup` (REG_EXPAND_SZ) | `HKU\<sid>\...\StartupApproved\StartupFolder` (value = file name) |
| Common Startup folder | `%ProgramData%\Microsoft\Windows\Start Menu\Programs\Startup` | `HKLM\...\StartupApproved\StartupFolder` |
| Scheduled tasks | Task Scheduler, tasks with Logon/Boot triggers (we skip `\Microsoft\`) | task `Enabled` flag |

## StartupApproved value format
Binary, 12 bytes. Byte 0 = state: `0x02` or `0x06` = enabled, `0x03` or `0x07` = disabled
(odd = disabled). Bytes 4–11 = FILETIME when it was disabled (zero when enabled).
A **missing** value means *enabled*. This is exactly what Task Manager writes, so toggling here
shows up in Task Manager's Startup tab and vice versa.

## Why we read HKU\<sid> instead of HKCU
When the app is relaunched elevated it runs as the **Admin** account, so HKCU would be the admin's
hive. We pass the original user's SID (`--interactive-user-sid`) and always use `HKU\<sid>`.
