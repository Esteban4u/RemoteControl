namespace RemoteControl.Forms;

public partial class ChangeDomainForm : Form
{
    public string DomainName { get; private set; } = string.Empty;

    private Label lblDomain = null!;
    private TextBox txtDomain = null!;
    private Button btnOk = null!;
    private Button btnCancel = null!;

    public ChangeDomainForm()
    {
        InitializeComponent();
    }

    private void InitializeComponent()
    {
        lblDomain = new Label();
        txtDomain = new TextBox();
        btnOk = new Button();
        btnCancel = new Button();

        lblDomain.Text = "Enter domain name:";
        lblDomain.Location = new System.Drawing.Point(12, 15);
        lblDomain.AutoSize = true;

        txtDomain.Location = new System.Drawing.Point(12, 38);
        txtDomain.Size = new System.Drawing.Size(310, 23);
        txtDomain.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

        btnOk.Text = "OK";
        btnOk.Location = new System.Drawing.Point(166, 72);
        btnOk.Size = new System.Drawing.Size(75, 28);
        btnOk.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
        btnOk.Click += (s, e) =>
        {
            DomainName = txtDomain.Text.Trim();
            if (string.IsNullOrEmpty(DomainName))
                return;

            if (!Services.InputValidation.IsValidDomainName(DomainName))
            {
                MessageBox.Show(
                    "Invalid domain name format.\n\nPlease enter a valid domain name (e.g., corp.example.com).",
                    "Invalid Input", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            DialogResult = DialogResult.OK;
            Close();
        };

        btnCancel.Text = "Cancel";
        btnCancel.Location = new System.Drawing.Point(247, 72);
        btnCancel.Size = new System.Drawing.Size(75, 28);
        btnCancel.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
        btnCancel.DialogResult = DialogResult.Cancel;

        AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new System.Drawing.Size(334, 111);
        Controls.Add(lblDomain);
        Controls.Add(txtDomain);
        Controls.Add(btnOk);
        Controls.Add(btnCancel);
        AcceptButton = btnOk;
        CancelButton = btnCancel;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Name = "ChangeDomainForm";
        StartPosition = FormStartPosition.CenterParent;
        Text = "Change Domain";
    }
}
