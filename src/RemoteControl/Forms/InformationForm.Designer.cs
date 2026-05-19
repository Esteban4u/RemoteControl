namespace RemoteControl.Forms;

partial class InformationForm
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

        tabControl = new TabControl();
        tabAbout = new TabPage();
        tabHowItWorks = new TabPage();
        tabReleaseNotes = new TabPage();
        tabKnownIssues = new TabPage();
        txtAbout = new TextBox();
        txtHowItWorks = new RichTextBox();
        txtReleaseNotes = new RichTextBox();
        txtKnownIssues = new RichTextBox();
        btnOk = new Button();

        // ── Tab Control ──────────────────────────────────────────────
        tabControl.Location = new System.Drawing.Point(12, 12);
        tabControl.Size = new System.Drawing.Size(460, 340);
        tabControl.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;

        tabAbout.Text = "About";
        tabAbout.Controls.Add(txtAbout);
        tabHowItWorks.Text = "How it Works";
        tabHowItWorks.Controls.Add(txtHowItWorks);
        tabReleaseNotes.Text = "Release Notes";
        tabReleaseNotes.Controls.Add(txtReleaseNotes);
        tabKnownIssues.Text = "Known Issues";
        tabKnownIssues.Controls.Add(txtKnownIssues);

        tabControl.TabPages.AddRange(new TabPage[] { tabAbout, tabHowItWorks, tabReleaseNotes, tabKnownIssues });

        // ── About tab (plain TextBox) ────────────────────────────────
        txtAbout.Dock = DockStyle.Fill;
        txtAbout.Multiline = true;
        txtAbout.ReadOnly = true;
        txtAbout.ScrollBars = ScrollBars.Vertical;
        txtAbout.BackColor = System.Drawing.SystemColors.Window;
        txtAbout.Font = new System.Drawing.Font("Segoe UI", 10F);

        // ── Rich text tabs (How it Works / Release Notes / Known Issues) ──
        foreach (var rtb in new[] { txtHowItWorks, txtReleaseNotes, txtKnownIssues })
        {
            rtb.Dock = DockStyle.Fill;
            rtb.ReadOnly = true;
            rtb.ScrollBars = RichTextBoxScrollBars.Vertical;
            rtb.BackColor = System.Drawing.SystemColors.Window;
            rtb.Font = new System.Drawing.Font("Segoe UI", 10F);
            rtb.WordWrap = true;
            rtb.BorderStyle = BorderStyle.None;
        }

        // ── OK Button ────────────────────────────────────────────────
        btnOk.Text = "OK";
        btnOk.Location = new System.Drawing.Point(397, 360);
        btnOk.Size = new System.Drawing.Size(75, 28);
        btnOk.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
        btnOk.DialogResult = DialogResult.OK;
        btnOk.Click += (s, e) => Close();

        // ── Form ─────────────────────────────────────────────────────
        AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new System.Drawing.Size(484, 396);
        Controls.Add(tabControl);
        Controls.Add(btnOk);
        AcceptButton = btnOk;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Name = "InformationForm";
        StartPosition = FormStartPosition.CenterParent;
        Text = "Information";
    }

    private TabControl tabControl;
    private TabPage tabAbout;
    private TabPage tabHowItWorks;
    private TabPage tabReleaseNotes;
    private TabPage tabKnownIssues;
    private TextBox txtAbout;
    private RichTextBox txtHowItWorks;
    private RichTextBox txtReleaseNotes;
    private RichTextBox txtKnownIssues;
    private Button btnOk;
}
