# RemoteControl v1.6.5 - Reverse Engineering Analysis

## Overview
- **Framework:** .NET Framework 3.5 (CLR v2.0.50727)
- **Language:** VB.NET (Visual Studio 2012)
- **Architecture:** Windows Forms application
- **VNC Components:** TightVNC Server (32/64-bit) + RealVNC Viewer (embedded as resources)
- **Remote Execution:** WMI (Win32_Process Create)
- **VNC Port:** 5993 (non-standard)

## Embedded Resources
- `RemoteControl.tvnserver32.exe` - TightVNC Server 32-bit
- `RemoteControl.tvnserver64.exe` - TightVNC Server 64-bit
- `RemoteControl.screenhooks32.dll` - TightVNC screen hooks DLL 32-bit
- `RemoteControl.screenhooks64.dll` - TightVNC screen hooks DLL 64-bit
- `RemoteControl.vncviewer.exe` - RealVNC Viewer

## Class Structure

### RemoteControl.Functions (Static utility class)
- `Win7` (Boolean) - Whether local OS is Vista+
- `KeepVNCViewerKeys` (Boolean) - Whether VNC viewer keys existed before we started
- `PromptChecked` (Boolean) - Whether "Prompt User" option is checked

### RemoteControl.Program (Main Form)
- `TextBox1` - Computer name/IP input
- `TextBox2` - Description input
- `ConnectBtn` - Connect button
- `ClearBtn` - Clear hosts button
- `ListView1` - Recent hosts list (2 columns: name, description)
- `ProgressBar1` - Status progress bar
- `MenuStrip1` - Main menu (File > Exit, Options > Browse AD / Prompt User / Information)
- `ContextMenuStrip1` - Right-click menu for removing individual hosts
- `BackgroundWorkerDNS` - DNS resolution worker
- `BackgroundWorkerPing` - Ping check worker
- `ConnectProcess` - VNC setup worker
- `CleanProcess` - Cleanup worker
- `OkToCleanup` (Boolean) - Whether remote cleanup should proceed
- `Unattended` (Boolean) - Console/unattended mode
- `UnattendedComputerName` (String) - Computer name from CLI args

### RemoteControl.ADTree (AD Browser Form)
- TreeView for OU structure
- ListView for computers (name + description columns)
- BackgroundWorkers for OU enumeration and computer enumeration
- Filter options support
- Context menu: Find, Change Domain

### RemoteControl.NetworkInformation
- P/Invoke: `NetGetJoinInformation`, `NetApiBufferFree`
- Determines if machine is domain-joined (JoinStatus enum: Unknown, UnJoined, Workgroup, Domain)

---

## Detailed Flow

### Program_Load
1. Check command line args - if 2+ args, set `Unattended = True` and `UnattendedComputerName = args[1]`
2. If unattended: hide form (Opacity=0, Visible=false, ShowInTaskbar=false)

### Program_Shown
1. Detect OS version: if Major >= 6, set `Functions.Win7 = True`
2. Determine AppData path:
   - If Win7+: `%APPDATA%`
   - Else: `%USERPROFILE%\Application Data`
3. Build path: `{appdata}\RemoteControl\remotecontrol.tmp`
4. If file exists, read it line by line:
   - Split each line on space (first token = hostname, rest = description)
   - Add as ListViewItem with subitems
5. Set tooltips on controls
6. Check if VNC viewer registry keys already exist (`HKCU\Software\RealVNC`):
   - If yes: `KeepVNCViewerKeys = True` (preserve them during cleanup)
   - If no: `KeepVNCViewerKeys = False` (remove them during cleanup)
7. Check domain join status - disable "Browse AD" if not domain-joined
8. If Unattended: set TextBox1 text and simulate Connect click

### ConnectBtn_Click
1. Set progress bar to marquee style
2. Get trimmed text from TextBox1
3. Disable TextBox1, TextBox2, ConnectBtn
4. Set button text to "Connecting..."
5. If text is empty: show error "You must have forgotten to enter a Host Name or IP Address", re-enable controls, return
6. If Unattended and empty: close form
7. Start `BackgroundWorkerDNS` with hostname as argument

### BackgroundWorkerDNS_DoWork
1. Call `Functions.HostIsResolvable(hostname)` - tries `Dns.GetHostEntry()`
2. Call `Functions.Dnsisok(hostname)` - verifies DNS entry has valid addresses
3. If either fails: set `e.Cancel = True`

### BackgroundWorkerDNS_RunWorkerCompleted
1. If cancelled: show DNS error message, re-enable controls, return
2. If Unattended and cancelled: close form
3. Start `BackgroundWorkerPing` with hostname

### BackgroundWorkerPing_DoWork
1. Call `Functions.HostIsPingable(hostname)` - uses `My.Computer.Network.Ping()`
2. If not pingable: set `e.Cancel = True`

### BackgroundWorkerPing_RunWorkerCompleted
1. If cancelled: show Ping error, re-enable controls, return
2. If Unattended and cancelled: close form
3. Call `Functions.HaveAccess(hostname)`:
   - Tries `Directory.GetFileSystemEntries("\\{hostname}\C$\")`
   - If fails: show "Access Denied" error, return
4. Call `Functions.isWMIGood(hostname)`:
   - Tries `ManagementScope("\\{hostname}\root\cimv2").Connect()`
   - If fails: show "WMI Problem" error, return
5. Start `ConnectProcess` BackgroundWorker with hostname

### ConnectProcess_DoWork (The main setup sequence)
1. Set `OkToCleanup = False`
2. Check if remote is Win7+ via `Functions.RemoteCIsWin7(hostname)`:
   - WMI query: `SELECT * FROM Win32_OperatingSystem` on remote machine
   - Check if Version starts with "6" or "7"
3. If Win7+:
   - Start Remote Registry: `startprocess(hostname, "sc start RemoteRegistry")`
   - Sleep 500ms
   - Create SAS key: `HKLM\Software\Microsoft\Windows\CurrentVersion\Policies\System\SoftwareSASGeneration = "1"` (on remote)
4. Extract VNC viewer to local `C:\RCTEMP\vncviewer.exe` (from embedded resources)
5. Copy files to remote `\\{hostname}\C$\RCTEMP\`:
   - Check if remote is 64-bit via `Functions.RemoteCis64bit()`:
     - Reads `HKLM\HARDWARE\DESCRIPTION\System\CentralProcessor\0\Identifier` on remote
     - Checks for "amd64" or "intel64"
     - Fallback: reads `HKLM\System\CurrentControlSet\Control\Session Manager\Environment\PROCESSOR_ARCHITECTURE`
   - If 64-bit: write `tvnserver64.exe` as `tvnserver.exe`
   - If 32-bit: write `tvnserver32.exe` as `tvnserver.exe`
   - Write `screenhooks64.dll` (only if file size != 2959367 bytes — unclear check)
   - Write `screenhooks32.dll`
6. Set `Functions.PromptChecked` based on menu checkbox state
7. Create VNC Server registry keys on remote machine
8. Create VNC Viewer registry keys on local machine
9. Install TightVNC service: `startprocess(hostname, "C:\RCTEMP\tvnserver.exe -install -silent")`
10. Sleep 500ms
11. Set service to manual start: `startprocess(hostname, "sc config tvnserver start= demand")`
12. Sleep 500ms
13. Start TightVNC: `startprocess(hostname, "C:\RCTEMP\tvnserver.exe -start -silent")`
14. Sleep 500ms
15. Add firewall rule: `startprocess(hostname, "netsh firewall add portopening TCP 5993 VNC")`
16. Sleep 1000ms

### ConnectProcess_RunWorkerCompleted
1. Launch VNC viewer: `Process.Start("C:\RCTEMP\vncviewer.exe", "{hostname}:5993")`
2. If viewer can't start: show error, return
3. Hide main form, log "Connected"
4. `Process.WaitForExit()` - blocks until viewer is closed
5. Log "Disconnected"
6. Show main form again
7. Remove existing entry for this host from ListView (if any)
8. Add new ListViewItem with hostname and description
9. Call `Functions.UpdateSavedHosts()` to persist list
10. Check `Functions.HostIsPingable()`:
    - If not pingable: show warning about cleanup, set `OkToCleanup = False`
11. Set button text to "Cleaning", start `CleanProcess` BackgroundWorker

### CleanProcess_DoWork (Cleanup sequence)
1. Remove VNC Viewer keys from local machine (`Functions.RemoveVNCViewerKeys`)
   - If `KeepVNCViewerKeys = False`: delete entire `HKCU\Software\RealVNC` tree
   - If `KeepVNCViewerKeys = True`: only delete the specific known host entry and MRU entries for this connection
2. If `OkToCleanup = True` (remote is still accessible):
   a. Stop VNC server: `startprocess(hostname, "C:\RCTEMP\tvnserver.exe -stop -silent")`
   b. Sleep 1000ms
   c. Stop again (redundant): same command
   d. Sleep 2000ms
   e. Remove VNC service: `startprocess(hostname, "C:\RCTEMP\tvnserver.exe -remove -silent")`
   f. Sleep 1000ms
   g. Remove again (redundant): same command
   h. Sleep 2000ms
   i. Remove VNC Server registry keys from remote: delete `HKLM\Software\TightVNC\Server` and `HKLM\Software\TightVNC`
   j. Delete files in remote `\\{hostname}\C$\RCTEMP\` then delete the folder
   k. If remote is Win7+:
      - Stop Remote Registry: `startprocess(hostname, "sc stop RemoteRegistry")`
      - Sleep 500ms
      - Delete SAS key
   l. Remove firewall rule: `startprocess(hostname, "netsh firewall delete portopening TCP 5993")`
3. Delete local `C:\RCTEMP\` files and folder

### CleanProcess_RunWorkerCompleted
1. If Unattended: close form (exit app)
2. Re-enable controls, reset button text to "Connect", reset progress bar

---

## Functions.startprocess (WMI Remote Execution)
```
ManagementClass("\\{Computer}\root\cimv2:Win32_Process")
  .GetMethodParameters("Create")
  .["CommandLine"] = command
  .InvokeMethod("Create", ...)
```

## Functions.CreateVNCServerKeys
Registry path: `HKLM\Software\TightVNC\Server` (on remote machine)

| Key | Value |
|-----|-------|
| ExtraPorts | "" |
| QueryTimeout | "30" |
| QueryAcceptOnTimeout | "0" (or "1" if PromptChecked) |
| LocalInputPriorityTimeout | "3" |
| LocalInputPriority | "0" |
| BlockRemoteInput | "0" |
| BlockLocalInput | "0" |
| IpAccessControl | "{local_ips}:2," (allow only connecting machine) or "" |
| RfbPort | "5993" |
| HttpPort | "5800" |
| DisconnectAction | "0" |
| AcceptRfbConnections | "1" |
| UseVncAuthentication | "0" |
| UseControlAuthentication | "0" |
| LoopbackOnly | "0" |
| AcceptHttpConnections | "0" |
| LogLevel | "0" |
| EnableFileTransfers | "1" |
| BlankScreen | "0" |
| RemoveWallpaper | "0" |
| EnableUrlParams | "0" |
| AlwaysShared | "0" |
| NeverShared | "0" |
| DisconnectClients | "0" |
| PollingInterval | "1000" |
| AllowLoopback | "0" |
| VideoRecognitionInterval | "3000" |
| GrabTransparentWindows | "1" |
| SaveLogToAllUsersPath | "0" |
| RunControlInterface | "0" |
| VideoClasses | "" |
| UseMirrorDriver | "1" |

**IP Access Control logic:**
- When PromptChecked = False: builds IP ACL string from local machine's IPv4 addresses in format `{ip}:2,` (allow)
- When PromptChecked = True: sets IpAccessControl to "" (allow all)

## Functions.CreateVNCViewerKeys
Registry path: `HKCU\Software\RealVNC\vncviewer` (on local machine)

| Key | Value |
|-----|-------|
| Scaling | "AspectFit" |
| KnownHosts\{hostname}::5993/extra | (byte array - likely cert/fingerprint) |

## Functions.CreateSASKey / DeleteSASKey
Registry path: `HKLM\Software\Microsoft\Windows\CurrentVersion\Policies\System` (on remote)
- Creates/deletes `SoftwareSASGeneration = "1"` (allows VNC to send Ctrl+Alt+Del)

## Functions.LogAccess
- Creates Windows Event Log source "RemoteControlSrc" on the remote machine
- Log name: "RemoteControl"
- Entries include: who connected, from where, logged-on user (found via explorer.exe process owner via WMI), and action (Connected/Disconnected)

## Functions.UpdateSavedHosts
- Writes `%APPDATA%\RemoteControl\remotecontrol.tmp`
- Format: one line per host, `{hostname} {description}` (space-separated)

## Functions.RemoteCis64bit
Two-step detection:
1. Read `HKLM\HARDWARE\DESCRIPTION\System\CentralProcessor\0\Identifier` - check for "amd64" or "intel64"
2. Fallback: Read `HKLM\System\CurrentControlSet\Control\Session Manager\Environment\PROCESSOR_ARCHITECTURE` - check for "amd64"

---

## UI Forms
- **Program** - Main form (hostname input, description, connect, clear hosts, recent hosts list)
- **ADTree** - Active Directory browser (tree view of OUs, list view of computers with descriptions)
- **ADTreeFind** - Search within AD
- **ChangeDomain** - Change AD domain dialog
- **ChangeDomainFind** - Browse for domain
- **FilterOptions** - AD display filter (numeric input)
- **InformationFrm** - About/How it Works/Release Notes/Known Issues (tabbed textboxes)
