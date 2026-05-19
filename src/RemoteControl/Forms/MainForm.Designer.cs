namespace RemoteControl.Forms;

partial class MainForm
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
        exitMenuItem = new ToolStripMenuItem();
        optionsMenu = new ToolStripMenuItem();
        browseAdMenuItem = new ToolStripMenuItem();
        promptUserMenuItem = new ToolStripMenuItem();
        informationMenuItem = new ToolStripMenuItem();

        lblHostname = new Label();
        txtHostname = new TextBox();
        lblDescription = new Label();
        txtDescription = new TextBox();
        btnConnect = new Button();
        btnClear = new Button();
        lblStatus = new Label();
        progressBar = new ProgressBar();
        hostListView = new ListView();
        colHostname = new ColumnHeader();
        colDescription = new ColumnHeader();
        contextMenu = new ContextMenuStrip(components);
        toolTip = new ToolTip(components);

        // ── Menu Strip ───────────────────────────────────────────────
        menuStrip.Items.AddRange(new ToolStripItem[] { fileMenu, optionsMenu });
        menuStrip.Location = new System.Drawing.Point(0, 0);
        menuStrip.Size = new System.Drawing.Size(500, 24);

        fileMenu.Text = "&File";
        fileMenu.DropDownItems.Add(exitMenuItem);
        exitMenuItem.Text = "E&xit";
        exitMenuItem.Click += ExitMenuItem_Click;

        optionsMenu.Text = "&Options";
        optionsMenu.DropDownItems.AddRange(new ToolStripItem[]
        {
            browseAdMenuItem,
            new ToolStripSeparator(),
            promptUserMenuItem,
            new ToolStripSeparator(),
            informationMenuItem
        });

        browseAdMenuItem.Text = "Browse &AD";
        browseAdMenuItem.Click += BrowseAdMenuItem_Click;

        promptUserMenuItem.Text = "&Prompt User";
        promptUserMenuItem.CheckOnClick = true;
        promptUserMenuItem.Checked = false;

        informationMenuItem.Text = "&Information";
        informationMenuItem.Click += InformationMenuItem_Click;

        // ── Labels & Inputs ──────────────────────────────────────────
        lblHostname.Text = "Computer Name or IP:";
        lblHostname.Location = new System.Drawing.Point(12, 35);
        lblHostname.Size = new System.Drawing.Size(130, 20);
        lblHostname.TextAlign = ContentAlignment.MiddleRight;

        txtHostname.Location = new System.Drawing.Point(148, 35);
        txtHostname.Size = new System.Drawing.Size(280, 23);
        txtHostname.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        txtHostname.KeyDown += TxtHostname_KeyDown;

        lblDescription.Text = "Description:";
        lblDescription.Location = new System.Drawing.Point(12, 63);
        lblDescription.Size = new System.Drawing.Size(130, 20);
        lblDescription.TextAlign = ContentAlignment.MiddleRight;

        txtDescription.Location = new System.Drawing.Point(148, 63);
        txtDescription.Size = new System.Drawing.Size(280, 23);
        txtDescription.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

        // ── Buttons ──────────────────────────────────────────────────
        btnConnect.Text = "Connect";
        btnConnect.Location = new System.Drawing.Point(436, 33);
        btnConnect.Size = new System.Drawing.Size(90, 55);
        btnConnect.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnConnect.Click += BtnConnect_Click;

        btnClear.Text = "Clear Hosts";
        btnClear.Location = new System.Drawing.Point(12, 93);
        btnClear.Size = new System.Drawing.Size(90, 28);
        btnClear.Click += BtnClear_Click;

        // ── Status ───────────────────────────────────────────────────
        lblStatus.Text = "Ready";
        lblStatus.Location = new System.Drawing.Point(110, 98);
        lblStatus.Size = new System.Drawing.Size(310, 20);
        lblStatus.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        lblStatus.ForeColor = System.Drawing.SystemColors.GrayText;

        progressBar.Location = new System.Drawing.Point(12, 125);
        progressBar.Size = new System.Drawing.Size(514, 8);
        progressBar.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        progressBar.Style = ProgressBarStyle.Continuous;

        // ── Host ListView ────────────────────────────────────────────
        colHostname.Text = "Computer";
        colHostname.Width = 240;
        colDescription.Text = "Description";
        colDescription.Width = 250;

        hostListView.Columns.AddRange(new ColumnHeader[] { colHostname, colDescription });
        hostListView.FullRowSelect = true;
        hostListView.GridLines = true;
        hostListView.Location = new System.Drawing.Point(12, 139);
        hostListView.Size = new System.Drawing.Size(514, 250);
        hostListView.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        hostListView.View = View.Details;
        hostListView.MultiSelect = false;
        hostListView.Click += HostListView_Click;
        hostListView.MouseUp += HostListView_MouseUp;

        // ── Context Menu ─────────────────────────────────────────────
        contextMenu.ItemClicked += ContextMenu_ItemClicked;

        // ── ToolTips ─────────────────────────────────────────────────
        toolTip.SetToolTip(txtHostname, "Enter the Host Name or IP address");
        toolTip.SetToolTip(txtDescription, "Enter an identifying description or leave blank");
        toolTip.SetToolTip(btnConnect, "Connect");
        toolTip.SetToolTip(btnClear, "Clear the recent hosts list");

        // ── Form ─────────────────────────────────────────────────────
        AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new System.Drawing.Size(538, 401);
        Controls.Add(menuStrip);
        Controls.Add(lblHostname);
        Controls.Add(txtHostname);
        Controls.Add(lblDescription);
        Controls.Add(txtDescription);
        Controls.Add(btnConnect);
        Controls.Add(btnClear);
        Controls.Add(lblStatus);
        Controls.Add(progressBar);
        Controls.Add(hostListView);
        MainMenuStrip = menuStrip;
        MinimumSize = new System.Drawing.Size(450, 350);
        Name = "MainForm";
        StartPosition = FormStartPosition.CenterScreen;
        Text = $"Remote Control v{System.Reflection.Assembly.GetExecutingAssembly().GetName().Version!.ToString(3)}";
        FormClosing += MainForm_FormClosing;
    }

    private MenuStrip menuStrip;
    private ToolStripMenuItem fileMenu;
    private ToolStripMenuItem exitMenuItem;
    private ToolStripMenuItem optionsMenu;
    private ToolStripMenuItem browseAdMenuItem;
    private ToolStripMenuItem promptUserMenuItem;
    private ToolStripMenuItem informationMenuItem;
    private Label lblHostname;
    private TextBox txtHostname;
    private Label lblDescription;
    private TextBox txtDescription;
    private Button btnConnect;
    private Button btnClear;
    private Label lblStatus;
    private ProgressBar progressBar;
    private ListView hostListView;
    private ColumnHeader colHostname;
    private ColumnHeader colDescription;
    private ContextMenuStrip contextMenu;
    private ToolTip toolTip;
}
