using System.DirectoryServices;

namespace RemoteControl.Forms;

public partial class AdBrowserForm : Form
{
    public string SelectedComputer { get; private set; } = string.Empty;
    public string SelectedDescription { get; private set; } = string.Empty;

    private string _domainPath = string.Empty;
    private string _domainName = string.Empty;
    private int _displayFilter;
    private ColumnHeader? _sortingColumn;

    public AdBrowserForm()
    {
        InitializeComponent();
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        LoadDomain(null); // null = current domain
    }

    // ── Domain loading ───────────────────────────────────────────────────

    private void LoadDomain(string? domainName)
    {
        treeView.Nodes.Clear();
        listView.Items.Clear();

        try
        {
            using var rootDse = string.IsNullOrEmpty(domainName)
                ? new DirectoryEntry("LDAP://RootDSE")
                : new DirectoryEntry($"LDAP://{domainName}/RootDSE");

            _domainPath = rootDse.Properties["defaultNamingContext"][0]?.ToString()
                ?? throw new InvalidOperationException("Could not read domain naming context.");

            // Derive friendly domain name from DN (DC=corp,DC=example,DC=com → corp.example.com)
            _domainName = _domainPath
                .Replace("DC=", "").Replace("dc=", "")
                .Replace(",", ".");

            Text = $"Browse Active Directory — {_domainName}";

            var rootNode = new TreeNode(_domainName) { Tag = _domainPath };
            treeView.Nodes.Add(rootNode);

            LoadOUs(rootNode, _domainPath);
            rootNode.Expand();
        }
        catch (Exception ex)
        {
            Services.Logger.Log($"AD connection error: {ex.Message}");
            MessageBox.Show(
                "Failed to connect to Active Directory.\n\nPlease check the domain name and network connectivity.",
                "AD Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void LoadOUs(TreeNode parentNode, string path)
    {
        try
        {
            using var entry = new DirectoryEntry($"LDAP://{path}");
            using var searcher = new DirectorySearcher(entry)
            {
                Filter = "(|(objectClass=organizationalUnit)(objectClass=container))",
                SearchScope = SearchScope.OneLevel
            };
            searcher.PropertiesToLoad.AddRange(new[] { "name", "distinguishedName", "objectClass" });

            foreach (SearchResult result in searcher.FindAll())
            {
                var name = result.Properties["name"][0]?.ToString() ?? "";
                var dn = result.Properties["distinguishedName"][0]?.ToString() ?? "";

                var node = new TreeNode(name) { Tag = dn };
                parentNode.Nodes.Add(node);

                // Add placeholder so the [+] expand icon shows
                node.Nodes.Add(new TreeNode("Loading..."));
            }
        }
        catch (Exception ex)
        {
            Services.Logger.Log($"Failed to load OUs for {path}: {ex.Message}");
        }
    }

    // ── TreeView events ──────────────────────────────────────────────────

    private void TreeView_AfterSelect(object? sender, TreeViewEventArgs e)
    {
        if (e.Node?.Tag is not string dn) return;

        // Lazy-load child OUs if this node has placeholder
        if (e.Node.Nodes.Count == 1 && e.Node.Nodes[0].Text == "Loading...")
        {
            e.Node.Nodes.Clear();
            LoadOUs(e.Node, dn);
        }

        // Load computers in the selected OU
        _ = LoadComputersAsync(dn);
    }

    private async Task LoadComputersAsync(string ouPath)
    {
        listView.Items.Clear();
        progressBar.Style = ProgressBarStyle.Marquee;

        try
        {
            var items = await Task.Run(() =>
            {
                var results = new List<(string Name, string Description)>();
                using var entry = new DirectoryEntry($"LDAP://{ouPath}");
                using var searcher = new DirectorySearcher(entry)
                {
                    Filter = "(objectClass=computer)",
                    SearchScope = SearchScope.OneLevel,
                    SizeLimit = _displayFilter > 0 ? _displayFilter : 0
                };
                searcher.PropertiesToLoad.AddRange(new[] { "name", "description" });

                foreach (SearchResult result in searcher.FindAll())
                {
                    var name = result.Properties["name"].Count > 0
                        ? result.Properties["name"][0]?.ToString() ?? "" : "";
                    var desc = result.Properties["description"].Count > 0
                        ? result.Properties["description"][0]?.ToString() ?? "" : "";
                    results.Add((name, desc));
                }
                return results;
            });

            foreach (var (name, desc) in items)
            {
                var item = new ListViewItem(name);
                item.SubItems.Add(desc);
                listView.Items.Add(item);
            }
        }
        catch (Exception ex)
        {
            Services.Logger.Log($"Failed to enumerate computers: {ex.Message}");
        }
        finally
        {
            progressBar.Style = ProgressBarStyle.Continuous;
        }
    }

    private void TreeView_MouseUp(object? sender, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Right)
        {
            var hitNode = treeView.GetNodeAt(e.Location);
            if (hitNode != null)
                treeView.SelectedNode = hitNode;

            contextMenu.Show(treeView, e.Location);
        }
    }

    // ── ListView events ──────────────────────────────────────────────────

    private void ListView_DoubleClick(object? sender, EventArgs e)
    {
        if (listView.SelectedItems.Count == 0) return;

        SelectedComputer = listView.SelectedItems[0].Text;
        SelectedDescription = listView.SelectedItems[0].SubItems.Count > 1
            ? listView.SelectedItems[0].SubItems[1].Text : "";

        DialogResult = DialogResult.OK;
        Close();
    }

    private void ListView_ColumnClick(object? sender, ColumnClickEventArgs e)
    {
        var col = listView.Columns[e.Column];
        var newOrder = (_sortingColumn == col && listView.Sorting == SortOrder.Ascending)
            ? SortOrder.Descending : SortOrder.Ascending;
        _sortingColumn = col;
        listView.Sorting = newOrder;
        listView.ListViewItemSorter = new ListViewColumnComparer(e.Column, newOrder);
    }

    // ── Menu handlers ────────────────────────────────────────────────────

    private void FilterMenuItem_Click(object? sender, EventArgs e)
    {
        using var form = new FilterOptionsForm(_displayFilter);
        if (form.ShowDialog(this) == DialogResult.OK)
            _displayFilter = form.FilterValue;
    }

    private void FindMenuItem_Click(object? sender, EventArgs e)
    {
        using var form = new AdSearchForm(_domainPath);
        if (form.ShowDialog(this) == DialogResult.OK && !string.IsNullOrEmpty(form.SelectedComputer))
        {
            SelectedComputer = form.SelectedComputer;
            SelectedDescription = form.SelectedDescription;
            DialogResult = DialogResult.OK;
            Close();
        }
    }

    private void ChangeDomainMenuItem_Click(object? sender, EventArgs e)
    {
        using var form = new ChangeDomainForm();
        if (form.ShowDialog(this) == DialogResult.OK && !string.IsNullOrEmpty(form.DomainName))
        {
            LoadDomain(form.DomainName);
        }
    }
}

// ── Helper: ListView column sort comparer ────────────────────────────────

internal sealed class ListViewColumnComparer : System.Collections.IComparer
{
    private readonly int _column;
    private readonly SortOrder _order;

    public ListViewColumnComparer(int column, SortOrder order)
    {
        _column = column;
        _order = order;
    }

    public int Compare(object? x, object? y)
    {
        if (x is not ListViewItem a || y is not ListViewItem b) return 0;
        var textA = _column < a.SubItems.Count ? a.SubItems[_column].Text : "";
        var textB = _column < b.SubItems.Count ? b.SubItems[_column].Text : "";
        var result = string.Compare(textA, textB, StringComparison.OrdinalIgnoreCase);
        return _order == SortOrder.Descending ? -result : result;
    }
}
