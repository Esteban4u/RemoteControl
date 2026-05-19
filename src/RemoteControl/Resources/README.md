# VNC Binary Resources

Place the following TightVNC 2.8.x files in this directory before building:

| File | Source |
|------|--------|
| `tvnserver32.exe` | TightVNC 2.8.x 32-bit Server installer → extract `tvnserver.exe` from the 32-bit MSI |
| `tvnserver64.exe` | TightVNC 2.8.x 64-bit Server installer → extract `tvnserver.exe` from the 64-bit MSI |
| `screenhooks32.dll` | From the 32-bit TightVNC Server installation directory |
| `screenhooks64.dll` | From the 64-bit TightVNC Server installation directory |
| `tvnviewer.exe` | TightVNC 2.8.x Viewer (standalone exe from the installer) |

## How to obtain

1. Download TightVNC from https://www.tightvnc.com/download.php
2. Run the installer (or extract the MSI with `msiexec /a`)
3. Copy the files listed above into this directory
4. Build the project — the files will be embedded as resources in the executable

## Notes

- The 32-bit and 64-bit server executables are both named `tvnserver.exe` in their
  respective installers. Rename them to `tvnserver32.exe` and `tvnserver64.exe`.
- The viewer (`tvnviewer.exe`) is architecture-independent for our purposes — use either.
- If files are missing at build time, the project will still compile but will fail
  at runtime when attempting to extract the missing resources.
