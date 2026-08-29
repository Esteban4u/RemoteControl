# CLAUDE.md

This file provides guidance to Claude Code when working in this repository.

## What this is

A Windows Forms (.NET 8) desktop app that provides **agent-less VNC remote control**:
deploys TightVNC Server to a target machine via WMI/remote registry, connects with
TightVNC Viewer, then removes every trace on disconnect. A ground-up C#/.NET 8 rewrite
of a 2012 VB.NET/.NET Framework 3.5 original (see `REVERSE_ENGINEERING.md` — a **frozen
historical spec** of that original app's internals, used to inform this rewrite; it
documents the *old* app, not this codebase, so don't expect it to track current code).

`README.md` is the primary user-facing doc (features, requirements, install, "How It
Works" step table, project structure) and is kept accurate — check it first for anything
end-user-facing. This file adds the internals README intentionally leaves out: exact
code paths, why things are built the way they are, and what to check first when something
breaks.

## Build

```bash
dotnet build src/RemoteControl.sln
dotnet run --project src/RemoteControl/RemoteControl.csproj
dotnet publish src/RemoteControl/RemoteControl.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
```

**Before building**, 5 TightVNC 2.8.87 binaries must exist in `src/RemoteControl/Resources/`
(`tvnserver32.exe`, `tvnserver64.exe`, `tvnviewer.exe`, `screenhooks32.dll`,
`screenhooks64.dll`) — extracted from TightVNC's GPL MSI installers, not redistributed in
this repo. See `README.md`'s "Obtaining TightVNC binaries" section and
`src/RemoteControl/Resources/README.md` for the extraction steps. The `.csproj` embeds
each one conditionally (`Condition="Exists(...)"`), so the project **will build without
them** but the resulting exe silently can't deploy/view VNC (`ResourceExtractor.Extract`
logs "Embedded resource not found" and returns `false` at runtime, it doesn't fail the
build) — always confirm these 5 files are actually present before trusting a build.

No automated test suite. Verifying a change generally means running the exe against a
real reachable machine — nothing here can be meaningfully tested from a shell alone.

## Architecture

### Entry point and main flow (`Program.cs` → `Forms/MainForm.cs`)

`Program.cs` passes `args` straight into `MainForm`. `MainForm` checks `args[0]` for
**unattended mode**: if present, the form hides itself entirely (`Opacity = 0`,
`Visible = false`, no taskbar entry) and immediately calls `ConnectAsync()` with that
hostname, closing itself when the session ends — this is what lets
`RemoteControl.exe <hostname>` be used as a one-shot connector (e.g. from a shortcut or
another script) with no visible UI at all.

`ConnectAsync()` (`MainForm.cs`) is the actual orchestration, calling into
`VncConnectionService` in sequence:
1. `ValidateAsync` — DNS → ping → `\\host\C$` access → WMI connectivity, in that order,
   each with its own user-facing error message on failure.
2. `SetupAsync` — see below.
3. `LaunchViewerAndWaitAsync` — hides `MainForm`, launches `tvnviewer.exe`, awaits
   `Process.WaitForExitAsync()` (blocks until the user closes the viewer window), then
   re-shows `MainForm`.
4. Re-checks reachability (`NetworkService.IsPingableAsync`) before cleanup — if the
   remote machine dropped off the network mid-session (reboot, sleep, etc.),
   `CleanupAsync(hostname, cleanRemote: false, ...)` is called, which skips every remote
   step and only cleans the **local** temp folder. This is why README's Known Issues
   says a machine that goes unreachable mid-session leaves remote leftovers until the
   next successful connect-and-cleanup cycle — reconnecting re-runs `SetupAsync` (which
   overwrites/reuses the same `RCTEMP` layout) and a clean exit from that session
   removes them.
5. Recent-host entry saved (`HostStorageService`) only after a session actually
   completes, not on connect attempt.

### `Services/VncConnectionService.cs` — the actual deploy/connect/cleanup steps

This is the file to read for the literal sequence of remote operations (also summarized
in README's "How It Works" table — the two should stay in sync). Notable details README
doesn't spell out:
- **VNC port hardcoded to 5993** (`VncPort` const) — chosen specifically to avoid
  colliding with a real VNC install using the standard 5900.
- **Remote staging path**: `C:\Windows\Temp\RCTEMP` on the target (`RemoteTempPath`/
  `RemoteTempLocalPath` — two forms of the same path, one for UNC access from this
  machine, one for the command line executed *on* the remote machine via WMI).
- **Local staging path**: `%TEMP%\RCTEMP` on the connecting machine (viewer binary only).
- Every remote step in `SetupAsync`/`CleanupAsync` is followed by a fixed `Task.Delay`
  (500ms–2000ms) rather than polling for actual completion — these are unverified
  waits, not confirmed-done signals. If a step intermittently fails, a longer delay
  (or a real poll) is the first thing to try before assuming the underlying command
  itself is wrong.
- Both server binary and screenhook DLLs are only extracted/copied to the remote host
  **if not already present** (`if (!File.Exists(...))` checks) — a second connection to
  an already-`RCTEMP`'d machine (e.g. after an interrupted cleanup) reuses what's there
  rather than re-copying.

### `Services/RegistryService.cs` — remote registry configuration

- `CreateVncServerKeys` writes the full TightVNC server config tree under
  `HKLM\Software\TightVNC\Server` on the remote machine via
  `RegistryKey.OpenRemoteBaseKey` (needs Remote Registry running — hence
  `VncConnectionService.SetupAsync` starting that service first). **Authentication is
  deliberately disabled** (`UseVncAuthentication`/`UseControlAuthentication` = 0) —
  access control is `IpAccessControl` instead, locked to this machine's own local IPv4
  addresses (`NetworkService.GetLocalIPv4Addresses`) unless "Prompt User" is checked, in
  which case IP ACL is left empty and the remote user is prompted to accept/deny instead
  (`QueryAcceptOnTimeout` flips accordingly).
- `CreateSasKey`/`DeleteSasKey` toggle `SoftwareSASGeneration` under
  `...\Policies\System` — this is what makes Ctrl+Alt+Del work through the VNC session;
  without it the remote machine's Secure Attention Sequence can't be triggered remotely.
- `IsRemote64Bit` checks the CPU identifier string (`amd64`/`intel64`/`arm64` substrings)
  and falls back to the `PROCESSOR_ARCHITECTURE` environment value. **Note**: ARM64 is
  detected and treated as 64-bit, but there is no separate ARM64 TightVNC binary — an
  ARM64 target still gets `tvnserver64.exe` (the x64 build), which runs under Windows
  11's x64-emulation layer on ARM64. README's "ARM64 support" bullet means "won't
  mis-deploy the 32-bit binary to an ARM64 machine," not "ships a native ARM64 server."
- `IsRemoteVistaOrLater` exists but is effectively a no-op for this app's supported
  target OSes (Windows 10/11 are always Vista+); kept for defensiveness, not currently
  load-bearing.

### `Services/RemoteExecutionService.cs` — remote command execution

Single method, `Execute(hostname, command)`, wrapping `Win32_Process.Create` over WMI.
No return value beyond success/failure logging — callers don't get the remote process's
exit code or output, only whether the WMI call itself succeeded. Every remote
service/firewall command in `VncConnectionService` goes through this.

### Active Directory browsing (`Forms/AdBrowserForm.cs`, `Forms/AdSearchForm.cs`)

Both use `System.DirectoryServices` (`DirectoryEntry`/`DirectorySearcher`) directly
against LDAP, not a cached/indexed copy:
- **`AdBrowserForm`** — lazy-loaded OU/container tree (`Filter =
  "(|(objectClass=organizationalUnit)(objectClass=container))"`), expanding a node
  queries that OU's own computer objects (`Filter = "(objectClass=computer)"`) rather
  than loading the whole domain up front. `FilterOptionsForm` sets a display-only text
  filter (`_displayFilter`) applied client-side after the LDAP query returns, not folded
  into the LDAP filter itself.
- **`AdSearchForm`** — flat substring search across the whole domain
  (`(&(objectClass=computer)(name=*<term>*))`), with the search term passed through
  `InputValidation.EscapeLdapFilter` first — this is the actual call site for the RFC
  4515 escaping method; without it, a search term containing `*`, `(`, `)`, or `\` could
  alter the filter's meaning (LDAP filter injection).
- **`ChangeDomainForm`** lets the user override the domain to browse/search — otherwise
  both forms default to the current machine's own joined domain
  (`DomainService.GetDomainName()`, via `NetGetJoinInformation`/`netapi32.dll`).
- `MainForm.OnShown` disables the "Browse AD" menu item entirely
  (`DomainService.IsDomainJoined()`) when the connecting machine isn't domain-joined —
  AD browsing is simply unavailable on workgroup/home setups, matching README.

### Supporting services

- **`HostStorageService`** — recent-hosts list as JSON at
  `%APPDATA%\RemoteControl\hosts.json` (`Models/HostEntry.cs`: `hostname` +
  `description`). Most-recently-used first; `MainForm` re-serializes the entire
  `ListView` contents on every add/remove rather than diffing.
- **`EventLogService.LogAccess`** — writes an entry to a custom `RemoteControl` Windows
  Event Log **on the remote machine** (via `EventLog` with `MachineName` set), recording
  who connected from where and which locally-logged-in user (found by WMI-querying
  `explorer.exe`'s owner via `Win32_Process.GetOwner`) was present at connect/disconnect
  time. This is an audit trail on the *target*, not the connecting machine — useful for
  after-the-fact "who accessed this machine and when" questions in an enterprise setting.
- **`Logger`** — flat text file at `%APPDATA%\RemoteControl\remotecontrol.log`, append-only,
  swallows its own exceptions (logging must never crash the app). This is the file to
  check first when something silently failed with no UI error.
- **`ResourceExtractor`** — pulls the 5 embedded TightVNC files out of the assembly by
  matching resource names on a suffix (`EndsWith`), not an exact name — tolerant of
  whatever namespace prefix MSBuild assigns the embedded resource.
- **`InputValidation`** — the security boundary for anything that ends up in a UNC path,
  WMI scope, or LDAP filter: `IsValidHostname` (rejects path separators / UNC markers,
  accepts IPv4/IPv6 or an RFC 1123-shaped DNS name), `IsValidDomainName`, and
  `EscapeLdapFilter` (RFC 4515). Any new code path that takes a hostname/domain from user
  input and feeds it into a UNC path, `ManagementScope`, or `DirectorySearcher.Filter`
  should go through this first — `MainForm.ConnectAsync` already does for the connect
  path, `AdSearchForm` already does for LDAP search.

## Known constraints worth remembering

- **Authentication is intentionally absent** on the VNC session itself — security is
  IP-ACL + admin-share/WMI access control, not a VNC password. Don't "fix" this by adding
  VNC auth back without understanding this is a deliberate design choice for this
  enterprise-IT use case (see README's "Authentication: Disabled by design").
- **Workgroup/home targets need `Prepare-RemoteMachine.ps1` run once** (enables OpenSSH
  Server, PSRemoting, File & Printer Sharing, WMI, and Remote Registry firewall groups,
  and sets `LocalAccountTokenFilterPolicy=1` to lift UAC's remote-admin-share
  restriction for local accounts) — domain-joined targets typically don't need this
  since GPO usually already allows admin-share/WMI access.
- **Fixed `Task.Delay`s, not polling**, throughout the setup/cleanup sequence — see
  `VncConnectionService` note above.
