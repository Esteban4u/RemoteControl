using RemoteControl.Models;
using RemoteControl.Services;

namespace RemoteControl.Forms;

public partial class MainForm : Form
{
    private readonly VncConnectionService _vnc = new();
    private readonly bool _unattended;
    private readonly string? _unattendedHostname;
    private CancellationTokenSource? _cts;
    private bool _isConnecting;

    public MainForm(string[] args)
    {
        InitializeComponent();

        // Unattended mode: RemoteControl.exe <hostname>
        if (args.Length >= 1 && !string.IsNullOrWhiteSpace(args[0]))
        {
            _unattended = true;
            _unattendedHostname = args[0].Trim();
        }
    }

    // ── Form lifecycle ───────────────────────────────────────────────────

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);

        LoadSavedHosts();

        // Disable AD browsing if not domain-joined
        browseAdMenuItem.Enabled = DomainService.IsDomainJoined();

        if (_unattended)
        {
            Opacity = 0;
            Visible = false;
            ShowInTaskbar = false;
            txtHostname.Text = _unattendedHostname;
            _ = ConnectAsync();
        }
    }

    private void MainForm_FormClosing(object? sender, FormClosingEventArgs e)
    {
        if (_unattended) return;

        var result = MessageBox.Show(
            "Are you sure you want to exit Remote Control?",
            "Confirm Exit",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question,
            MessageBoxDefaultButton.Button2);

        if (result == DialogResult.No)
            e.Cancel = true;
    }

    // ── Connect flow ─────────────────────────────────────────────────────

    private async void BtnConnect_Click(object? sender, EventArgs e) => await ConnectAsync();

    private void TxtHostname_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Enter)
        {
            e.SuppressKeyPress = true;
            _ = ConnectAsync();
        }
    }

    private async Task ConnectAsync()
    {
        // Prevent concurrent connection attempts
        if (_isConnecting) return;

        var hostname = txtHostname.Text.Trim();
        if (string.IsNullOrEmpty(hostname))
        {
            ShowError("You must enter a Host Name or IP Address.", "Missing Input");
            return;
        }

        // Validate hostname format before any network operations
        if (!InputValidation.IsValidHostname(hostname))
        {
            ShowError(
                "The hostname contains invalid characters.\n\n" +
                "Please enter a valid computer name or IP address (letters, numbers, hyphens, and dots only).",
                "Invalid Input");
            return;
        }

        _isConnecting = true;
        SetUiState(connecting: true);
        _cts = new CancellationTokenSource();
        var progress = new Progress<string>(status => UpdateStatus(status));
        bool cleanRemote = false;

        try
        {
            // Validate network connectivity
            var (valid, error) = await _vnc.ValidateAsync(hostname, progress);
            if (!valid)
            {
                ShowError(error, "Connection Error");
                return;
            }

            // Setup
            await _vnc.SetupAsync(hostname, promptUserMenuItem.Checked, progress);
            cleanRemote = true;

            // Launch viewer and wait
            Hide();
            try
            {
                await _vnc.LaunchViewerAndWaitAsync(hostname, progress);
            }
            catch (Exception ex)
            {
                ShowError($"Could not start VNC Viewer.\n\n{ex.Message}", "VNC Viewer Error");
            }
            Show();

            // Save host to recent list
            SaveHostEntry(hostname, txtDescription.Text.Trim());

            // Check if remote is still reachable for cleanup
            UpdateStatus("Checking remote accessibility...");
            cleanRemote = await NetworkService.IsPingableAsync(hostname);
            if (!cleanRemote)
            {
                MessageBox.Show(
                    $"We can't access {hostname}. Maybe the device is rebooting.\n\n" +
                    "All this means is that we can't clean up the remote computer.",
                    "Remote Computer Offline",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
            }

            // Cleanup
            UpdateStatus("Cleaning up...");
            await _vnc.CleanupAsync(hostname, cleanRemote, progress);
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            Logger.Log($"Connection error: {ex.Message}");
            ShowError($"An unexpected error occurred:\n\n{ex.Message}", "Error");
        }
        finally
        {
            _isConnecting = false;
            SetUiState(connecting: false);
            _cts?.Dispose();
            _cts = null;

            if (_unattended)
                Close();
        }
    }

    // ── UI state management ──────────────────────────────────────────────

    private void SetUiState(bool connecting)
    {
        txtHostname.Enabled = !connecting;
        txtDescription.Enabled = !connecting;
        btnConnect.Enabled = !connecting;
        btnConnect.Text = connecting ? "Connecting..." : "Connect";
        toolTip.SetToolTip(btnConnect, btnConnect.Text);
        progressBar.Style = connecting ? ProgressBarStyle.Marquee : ProgressBarStyle.Continuous;

        if (!connecting)
            UpdateStatus("Ready");
    }

    private void UpdateStatus(string status)
    {
        if (InvokeRequired)
        {
            Invoke(() => UpdateStatus(status));
            return;
        }
        lblStatus.Text = status;
    }

    private static void ShowError(string message, string title)
    {
        MessageBox.Show(message, title, MessageBoxButtons.OK, MessageBoxIcon.Error);
    }

    // ── Host list management ─────────────────────────────────────────────

    private void LoadSavedHosts()
    {
        var hosts = HostStorageService.Load();
        hostListView.Items.Clear();
        foreach (var host in hosts)
        {
            var item = new ListViewItem(host.Hostname);
            item.SubItems.Add(host.Description);
            hostListView.Items.Add(item);
        }
    }

    private void SaveHostEntry(string hostname, string description)
    {
        // Remove existing entry for this host
        foreach (ListViewItem item in hostListView.Items)
        {
            if (string.Equals(item.Text, hostname, StringComparison.OrdinalIgnoreCase))
            {
                hostListView.Items.Remove(item);
                break;
            }
        }

        // Add at top of list
        var newItem = new ListViewItem(hostname);
        newItem.SubItems.Add(description);
        hostListView.Items.Insert(0, newItem);

        PersistHostList();
    }

    private void PersistHostList()
    {
        var hosts = new List<HostEntry>();
        foreach (ListViewItem item in hostListView.Items)
        {
            hosts.Add(new HostEntry
            {
                Hostname = item.Text,
                Description = item.SubItems.Count > 1 ? item.SubItems[1].Text : ""
            });
        }
        HostStorageService.Save(hosts);
    }

    private void HostListView_Click(object? sender, EventArgs e)
    {
        if (hostListView.SelectedItems.Count == 0) return;

        var selected = hostListView.SelectedItems[0];
        txtHostname.Text = selected.Text;
        txtDescription.Text = selected.SubItems.Count > 1 ? selected.SubItems[1].Text : "";
    }

    // ── Right-click context menu ─────────────────────────────────────────

    private void HostListView_MouseUp(object? sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Right) return;

        var hitTest = hostListView.HitTest(e.Location);
        if (hitTest.Item == null) return;

        hitTest.Item.Selected = true;
        contextMenu.Items.Clear();
        var menuItem = contextMenu.Items.Add($"Remove \"{hitTest.Item.Text}\" from list");
        menuItem.Name = hitTest.Item.Text;
        contextMenu.Show(hostListView, e.Location);
    }

    private void ContextMenu_ItemClicked(object? sender, ToolStripItemClickedEventArgs e)
    {
        var hostname = e.ClickedItem?.Name;
        if (string.IsNullOrEmpty(hostname)) return;

        foreach (ListViewItem item in hostListView.Items)
        {
            if (string.Equals(item.Text, hostname, StringComparison.OrdinalIgnoreCase))
            {
                hostListView.Items.Remove(item);
                break;
            }
        }
        PersistHostList();
    }

    // ── Button handlers ──────────────────────────────────────────────────

    private void BtnClear_Click(object? sender, EventArgs e)
    {
        hostListView.Items.Clear();
        HostStorageService.Delete();
    }

    private void ExitMenuItem_Click(object? sender, EventArgs e) => Close();

    private void InformationMenuItem_Click(object? sender, EventArgs e)
    {
        using var form = new InformationForm();
        form.ShowDialog(this);
    }

    private void BrowseAdMenuItem_Click(object? sender, EventArgs e)
    {
        using var form = new AdBrowserForm();
        if (form.ShowDialog(this) == DialogResult.OK && !string.IsNullOrEmpty(form.SelectedComputer))
        {
            txtHostname.Text = form.SelectedComputer;
            txtDescription.Text = form.SelectedDescription;
        }
    }
}
