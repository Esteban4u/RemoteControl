using System.DirectoryServices;
using RemoteControl.Services;

namespace RemoteControl.Forms;

public partial class AdSearchForm : Form
{
    private readonly string _domainPath;
    public string SelectedComputer { get; private set; } = string.Empty;
    public string SelectedDescription { get; private set; } = string.Empty;

    private TextBox txtSearch = null!;
    private Button btnSearch = null!;
    private ListView listView = null!;
    private ColumnHeader colName = null!;
    private ColumnHeader colDescription = null!;
    private ColumnHeader colDn = null!;

    public AdSearchForm(string domainPath)
    {
        _domainPath = domainPath;
        InitializeComponent();
    }

    private void InitializeComponent()
    {
        txtSearch = new TextBox();
        btnSearch = new Button();
        listView = new ListView();
        colName = new ColumnHeader();
        colDescription = new ColumnHeader();
        colDn = new ColumnHeader();

        // ── Search input ─────────────────────────────────────────────
        txtSearch.Location = new System.Drawing.Point(12, 12);
        txtSearch.Size = new System.Drawing.Size(400, 23);
        txtSearch.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        txtSearch.KeyDown += (s, e) =>
        {
            if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; PerformSearch(); }
        };

        btnSearch.Text = "Find";
        btnSearch.Location = new System.Drawing.Point(418, 11);
        btnSearch.Size = new System.Drawing.Size(70, 25);
        btnSearch.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnSearch.Click += (s, e) => PerformSearch();

        // ── Results ListView ─────────────────────────────────────────
        colName.Text = "Computer Name";
        colName.Width = 180;
        colDescription.Text = "Description";
        colDescription.Width = 200;
        colDn.Text = "Location";
        colDn.Width = 250;

        listView.Columns.AddRange(new ColumnHeader[] { colName, colDescription, colDn });
        listView.Location = new System.Drawing.Point(12, 42);
        listView.Size = new System.Drawing.Size(476, 310);
        listView.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        listView.FullRowSelect = true;
        listView.GridLines = true;
        listView.View = View.Details;
        listView.DoubleClick += ListView_DoubleClick;

        // ── Form ─────────────────────────────────────────────────────
        AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new System.Drawing.Size(500, 364);
        Controls.Add(txtSearch);
        Controls.Add(btnSearch);
        Controls.Add(listView);
        FormBorderStyle = FormBorderStyle.SizableToolWindow;
        MinimumSize = new System.Drawing.Size(400, 300);
        Name = "AdSearchForm";
        StartPosition = FormStartPosition.CenterParent;
        Text = "Find Computer";
    }

    private async void PerformSearch()
    {
        var searchText = txtSearch.Text.Trim();
        if (string.IsNullOrEmpty(searchText)) return;

        // Limit search input length to prevent DoS
        if (searchText.Length > 100)
        {
            MessageBox.Show("Search term is too long.", "Input Error",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        listView.Items.Clear();
        btnSearch.Enabled = false;

        try
        {
            // Escape LDAP special characters to prevent injection
            var escapedSearch = InputValidation.EscapeLdapFilter(searchText);

            var results = await Task.Run(() =>
            {
                var found = new List<(string Name, string Description, string Dn)>();
                using var entry = new DirectoryEntry($"LDAP://{_domainPath}");
                using var searcher = new DirectorySearcher(entry)
                {
                    Filter = $"(&(objectClass=computer)(name=*{escapedSearch}*))",
                    SearchScope = SearchScope.Subtree,
                    SizeLimit = 200
                };
                searcher.PropertiesToLoad.AddRange(new[] { "name", "description", "distinguishedName" });

                foreach (SearchResult result in searcher.FindAll())
                {
                    var name = result.Properties["name"].Count > 0
                        ? result.Properties["name"][0]?.ToString() ?? "" : "";
                    var desc = result.Properties["description"].Count > 0
                        ? result.Properties["description"][0]?.ToString() ?? "" : "";
                    var dn = result.Properties["distinguishedName"].Count > 0
                        ? result.Properties["distinguishedName"][0]?.ToString() ?? "" : "";
                    found.Add((name, desc, dn));
                }
                return found;
            });

            foreach (var (name, desc, dn) in results)
            {
                var item = new ListViewItem(name);
                item.SubItems.Add(desc);
                item.SubItems.Add(dn);
                listView.Items.Add(item);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Search failed:\n{ex.Message}", "Search Error",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            btnSearch.Enabled = true;
        }
    }

    private void ListView_DoubleClick(object? sender, EventArgs e)
    {
        if (listView.SelectedItems.Count == 0) return;

        SelectedComputer = listView.SelectedItems[0].Text;
        SelectedDescription = listView.SelectedItems[0].SubItems.Count > 1
            ? listView.SelectedItems[0].SubItems[1].Text : "";

        DialogResult = DialogResult.OK;
        Close();
    }
}
