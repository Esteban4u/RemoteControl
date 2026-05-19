namespace RemoteControl.Forms;

public partial class FilterOptionsForm : Form
{
    public int FilterValue { get; private set; }

    private Label lblFilter = null!;
    private TextBox txtFilter = null!;
    private Button btnOk = null!;

    public FilterOptionsForm(int currentFilter)
    {
        FilterValue = currentFilter;
        InitializeComponent();
        txtFilter.Text = currentFilter > 0 ? currentFilter.ToString() : "";
    }

    private void InitializeComponent()
    {
        lblFilter = new Label();
        txtFilter = new TextBox();
        btnOk = new Button();

        lblFilter.Text = "Maximum number of computers to display (0 = no limit):";
        lblFilter.Location = new System.Drawing.Point(12, 15);
        lblFilter.AutoSize = true;

        txtFilter.Location = new System.Drawing.Point(12, 38);
        txtFilter.Size = new System.Drawing.Size(100, 23);
        txtFilter.KeyPress += (s, e) =>
        {
            if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar))
                e.Handled = true;
        };

        btnOk.Text = "OK";
        btnOk.Location = new System.Drawing.Point(12, 72);
        btnOk.Size = new System.Drawing.Size(75, 28);
        btnOk.Click += (s, e) =>
        {
            FilterValue = int.TryParse(txtFilter.Text, out var val) ? val : 0;
            DialogResult = DialogResult.OK;
            Close();
        };

        AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new System.Drawing.Size(370, 112);
        Controls.Add(lblFilter);
        Controls.Add(txtFilter);
        Controls.Add(btnOk);
        AcceptButton = btnOk;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Name = "FilterOptionsForm";
        StartPosition = FormStartPosition.CenterParent;
        Text = "Filter Options";
    }
}
