namespace RemoteControl.Forms;

partial class AdBrowserForm
{
    private System.ComponentModel.IContainer components = null;

    protected override void Dispose(bool disposing)
    {
        if (disposing && components != null)
            components.Dispose();
        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();

        menuStrip = new MenuStrip();
        fileMenu = new ToolStripMenuItem();
        closeMenuItem = new ToolStripMenuItem();
        viewMenu = new ToolStripMenuItem();
        filterMenuItem = new ToolStripMenuItem();

        splitContainer = new SplitContainer();
        treeView = new TreeView();
        listView = new ListView();
        colName = new ColumnHeader();
        colDescription = new ColumnHeader();
        progressBar = new ProgressBar();
        contextMenu = new ContextMenuStrip(components);
        findMenuItem = new ToolStripMenuItem();
        changeDomainMenuItem = new ToolStripMenuItem();

        // ── Menu ─────────────────────────────────────────────────────
        menuStrip.Items.AddRange(new ToolStripItem[] { fileMenu, viewMenu });

        fileMenu.Text = "&File";
        closeMenuItem.Text = "&Close";
        closeMenuItem.Click += (s, e) => Close();
        fileMenu.DropDownItems.Add(closeMenuItem);

        viewMenu.Text = "&View";
        filterMenuItem.Text = "&Filter Options";
        filterMenuItem.Click += FilterMenuItem_Click;
        viewMenu.DropDownItems.Add(filterMenuItem);

        // ── Split Container ──────────────────────────────────────────
        splitContainer.Dock = DockStyle.Fill;
        splitContainer.SplitterDistance = 220;

        // ── TreeView (left pane — OUs) ───────────────────────────────
        treeView.Dock = DockStyle.Fill;
        treeView.AfterSelect += TreeView_AfterSelect;
        treeView.MouseUp += TreeView_MouseUp;

        // ── ListView (right pane — computers) ────────────────────────
        colName.Text = "Computer Name";
        colName.Width = 220;
        colDescription.Text = "Description";
        colDescription.Width = 280;

        listView.Columns.AddRange(new ColumnHeader[] { colName, colDescription });
        listView.Dock = DockStyle.Fill;
        listView.FullRowSelect = true;
        listView.GridLines = true;
        listView.View = View.Details;
        listView.DoubleClick += ListView_DoubleClick;
        listView.ColumnClick += ListView_ColumnClick;

        // ── Progress Bar ─────────────────────────────────────────────
        progressBar.Dock = DockStyle.Bottom;
        progressBar.Size = new System.Drawing.Size(0, 6);
        progressBar.Style = ProgressBarStyle.Continuous;

        // ── Context Menu (for TreeView right-click) ──────────────────
        findMenuItem.Text = "&Find...";
        findMenuItem.Click += FindMenuItem_Click;
        changeDomainMenuItem.Text = "&Change Domain...";
        changeDomainMenuItem.Click += ChangeDomainMenuItem_Click;
        contextMenu.Items.AddRange(new ToolStripItem[] { findMenuItem, changeDomainMenuItem });

        // ── Layout ───────────────────────────────────────────────────
        splitContainer.Panel1.Controls.Add(treeView);
        splitContainer.Panel2.Controls.Add(listView);

        Controls.Add(splitContainer);
        Controls.Add(progressBar);
        Controls.Add(menuStrip);
        MainMenuStrip = menuStrip;

        // ── Form ─────────────────────────────────────────────────────
        AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new System.Drawing.Size(700, 500);
        MinimumSize = new System.Drawing.Size(500, 350);
        Name = "AdBrowserForm";
        StartPosition = FormStartPosition.CenterParent;
        Text = "Browse Active Directory";
    }

    private MenuStrip menuStrip;
    private ToolStripMenuItem fileMenu;
    private ToolStripMenuItem closeMenuItem;
    private ToolStripMenuItem viewMenu;
    private ToolStripMenuItem filterMenuItem;
    private SplitContainer splitContainer;
    private TreeView treeView;
    private ListView listView;
    private ColumnHeader colName;
    private ColumnHeader colDescription;
    private ProgressBar progressBar;
    private ContextMenuStrip contextMenu;
    private ToolStripMenuItem findMenuItem;
    private ToolStripMenuItem changeDomainMenuItem;
}
