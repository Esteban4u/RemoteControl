namespace RemoteControl.Forms;

public partial class InformationForm : Form
{
    public InformationForm()
    {
        InitializeComponent();
        PopulateContent();
    }

    private static string AppVersion =>
        System.Reflection.Assembly.GetExecutingAssembly().GetName().Version!.ToString(3);

    private static void ApplyIndent(RichTextBox rtb, int pixels = 8)
    {
        rtb.SelectAll();
        rtb.SelectionIndent = pixels;
        rtb.SelectionRightIndent = pixels;
        rtb.Select(0, 0);
    }

    private void PopulateContent()
    {
        txtAbout.Text = $"""
            Remote Control v{AppVersion}. This program allows you to remotely connect to a
            device on the network that you have access to via VNC.

            Originally created by Chris Tschantz (v1.6.5, 2012).
            Rebuilt for modern Windows (10/11) with .NET 8.

            Running the program:

            - After launching the program, type the Computer name or IP address of the
              device you wish to connect to and then press Connect.
            - The program will set up a VNC server on the remote device and connect you
              to it. Once connected you will be viewing the desktop of the currently
              logged-on user. If no user is connected, you will see the logon screen.
            - You can control the remote computer as needed. When you are finished, close
              the VNC session and the program will clean up the remote computer automatically.
            - After a successful connection, the computer name or IP address will be saved
              to the recent hosts list for quick reconnection.
            - Clear the list by pressing "Clear Hosts".
            - Delete individual entries by right-clicking them.
            """;

        txtHowItWorks.Text = """
            Technical Details:

            Framework: .NET 8 Windows Forms
            VNC: TightVNC Server + TightVNC Viewer (embedded as resources)
            Remote Execution: WMI (Win32_Process.Create) — no agent required on remote
            VNC Port: 5993 (non-standard, to avoid conflicts)

            Connection Flow:
            1. Validate: DNS resolution → Ping → Admin share (C$) access → WMI connectivity
            2. Start Remote Registry service on remote machine
            3. Create SoftwareSASGeneration key (enables Ctrl+Alt+Del via VNC)
            4. Deploy TightVNC server files to remote machine (C:\Windows\Temp\RCTEMP)
            5. Configure TightVNC server via registry (HKLM\Software\TightVNC\Server)
            6. Install TightVNC as a service, set to manual start, then start it
            7. Add Windows Firewall rule for TCP port 5993
            8. Launch TightVNC Viewer and connect
            9. On disconnect: stop/remove service, delete registry keys, delete files,
               stop Remote Registry, remove SAS key, remove firewall rule

            Saved Hosts: %APPDATA%\RemoteControl\hosts.json
            Debug Log: %APPDATA%\RemoteControl\remotecontrol.log

            AD Integration: Uses System.DirectoryServices to browse Active Directory
            for computer objects. Only available when the local machine is domain-joined.
            """;
        ApplyIndent(txtHowItWorks);

        txtReleaseNotes.Text = $"""
            v{AppVersion} — Complete Rebuild
            - Rebuilt from scratch in C# / .NET 8 (originally VB.NET / .NET 3.5)
            - Switched from RealVNC Viewer to TightVNC Viewer
            - Modern async/await pattern (replaces BackgroundWorkers)
            - Live status feedback during connection/cleanup
            - Modern firewall commands (netsh advfirewall instead of deprecated netsh firewall)
            - JSON-based host storage (replaces space-delimited text file)
            - Remote files stored in C:\Windows\Temp\RCTEMP (instead of C:\RCTEMP)
            - Hardened IP ACL on VNC server (restricts to connecting machine's IPs)
            - Proper service status checking during cleanup
            - Support for ARM64 remote machines

            v1.6.5 — Original Release (Chris Tschantz, 2012)
            - Visual Studio 2012, VB.NET, .NET Framework 3.5
            - TightVNC Server + RealVNC Viewer
            """;
        ApplyIndent(txtReleaseNotes);

        txtKnownIssues.Text = """
            Known Issues:

            - Windows Defender or SmartScreen on the remote machine may flag the
              TightVNC server executable. In enterprise environments, consider
              adding an exclusion or signing the binary with your organization's
              code-signing certificate.

            - The C$ admin share must be accessible. On workgroup machines, ensure
              file and printer sharing is enabled and the connecting user has local
              admin rights on the target machine.

            - The Remote Registry service must not be permanently disabled via Group
              Policy. The program starts it temporarily but cannot override a GP
              that blocks it.

            - If the remote machine becomes unreachable during a session (reboot,
              network loss), cleanup will be skipped. The leftover files and registry
              keys on the remote machine are harmless. Connecting again and doing a
              clean exit will properly clean up.
            """;
        ApplyIndent(txtKnownIssues);
    }
}
