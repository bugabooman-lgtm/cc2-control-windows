namespace CC2Control;

/// <summary>
/// Settings dialog. Returns OK after saving into the settings object,
/// Retry for "Reload page", Cancel otherwise.
/// </summary>
public sealed class SettingsForm : Form
{
    private readonly AppSettings settings;
    private readonly TextBox address;
    private readonly Label error;
    private readonly CheckBox keepAwake, startFullScreen, showGear, alwaysOnTop;

    public bool AddressChanged { get; private set; }

    public SettingsForm(AppSettings settings)
    {
        this.settings = settings;
        Text = "CC2 Control settings";
        BackColor = Theme.Bg;
        ForeColor = Theme.Text;
        Font = new Font("Segoe UI", 10f);
        AutoScaleMode = AutoScaleMode.Dpi;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        Padding = new Padding(18, 14, 18, 10);

        var col = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Dock = DockStyle.Fill,
        };

        col.Controls.Add(new Label { Text = "Printer address (IP or IP:port)", AutoSize = true, Margin = new Padding(0, 0, 0, 4) });
        address = new TextBox
        {
            Text = settings.Address,
            Width = 380,
            BackColor = Theme.Panel,
            ForeColor = Theme.Text,
            BorderStyle = BorderStyle.FixedSingle,
            PlaceholderText = AppSettings.DefaultAddress,
        };
        col.Controls.Add(address);
        error = new Label { AutoSize = true, ForeColor = Theme.Error, Visible = false, Margin = new Padding(0, 2, 0, 0) };
        col.Controls.Add(error);

        keepAwake = Check("Keep the screen awake while the app is open", settings.KeepAwake);
        keepAwake.Margin = new Padding(0, 12, 0, 2);
        startFullScreen = Check("Start in full screen (F11 toggles)", settings.StartFullScreen);
        showGear = Check("Show settings button on screen", settings.ShowGear);
        alwaysOnTop = Check("Keep window on top of other windows", settings.AlwaysOnTop);
        col.Controls.AddRange(new Control[] { keepAwake, startFullScreen, showGear, alwaysOnTop });

        col.Controls.Add(new Label
        {
            Text = "Hidden the button? Press Ctrl+, or right-click the title bar → CC2 Control settings.",
            AutoSize = true,
            MaximumSize = new Size(420, 0),
            ForeColor = Theme.Muted,
            Font = new Font("Segoe UI", 9f),
            Margin = new Padding(0, 6, 0, 0),
        });
        col.Controls.Add(new Label
        {
            Text = $"CC2 Control {Theme.AppVersion} for Windows\n" +
                   "Tested with CC2 Community Firmware 4.4.4 · Control Center 1.2.29, 1.2.30",
            AutoSize = true,
            ForeColor = Theme.Muted,
            Font = new Font("Segoe UI", 9f),
            Margin = new Padding(0, 12, 0, 8),
        });

        var buttons = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0, 6, 0, 0) };
        var save = Theme.MakeButton("Save");
        var cancel = Theme.MakeButton("Cancel");
        var reload = Theme.MakeButton("Reload page");
        var downloads = Theme.MakeButton("Open Downloads\\CC2");
        save.Margin = new Padding(0, 6, 6, 6);
        save.Click += (_, _) => DoSave();
        cancel.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };
        reload.Click += (_, _) => { DialogResult = DialogResult.Retry; Close(); };
        downloads.Click += (_, _) =>
        {
            Directory.CreateDirectory(AppSettings.DownloadDir);
            Theme.OpenExternal(AppSettings.DownloadDir);
        };
        buttons.Controls.AddRange(new Control[] { save, cancel, reload, downloads });
        col.Controls.Add(buttons);

        Controls.Add(col);
        AcceptButton = save;
        CancelButton = cancel;
    }

    private static CheckBox Check(string text, bool value) => new()
    {
        Text = text,
        Checked = value,
        AutoSize = true,
        ForeColor = Theme.Text,
        Margin = new Padding(0, 2, 0, 2),
    };

    private void DoSave()
    {
        var normalized = AppSettings.NormalizeAddress(address.Text);
        if (normalized == null)
        {
            error.Text = "Enter an IP like 192.168.4.152 (port optional)";
            error.Visible = true;
            address.Focus();
            return;
        }
        AddressChanged = normalized != settings.Address;
        settings.Address = normalized;
        settings.KeepAwake = keepAwake.Checked;
        settings.StartFullScreen = startFullScreen.Checked;
        settings.ShowGear = showGear.Checked;
        settings.AlwaysOnTop = alwaysOnTop.Checked;
        DialogResult = DialogResult.OK;
        Close();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Theme.DarkTitleBar(this);
    }
}
