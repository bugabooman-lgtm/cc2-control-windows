using System.Runtime.InteropServices;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace CC2Control;

public sealed class MainForm : Form
{
    private const int RetrySeconds = 10;

    private readonly AppSettings settings = AppSettings.Load();
    private readonly WebView2 web;
    private readonly Panel offline;
    private readonly Label offlineDetail;
    private readonly Button gear;
    private readonly Label toast;
    private readonly ProgressBar progress;
    private readonly System.Windows.Forms.Timer retryTimer = new() { Interval = RetrySeconds * 1000 };
    private readonly System.Windows.Forms.Timer toastTimer = new() { Interval = 4000 };
    private readonly FullScreen fullScreen;
    private readonly ToolTip tips = new();

    private CoreWebView2Environment? env;
    private bool userFullScreen;
    private string? lastSavedFile;

    public MainForm()
    {
        Text = Theme.AppTitle;
        BackColor = Theme.Bg;
        ForeColor = Theme.Text;
        AutoScaleMode = AutoScaleMode.Dpi;
        StartPosition = FormStartPosition.CenterScreen;
        Size = new Size(1280, 800);
        MinimumSize = new Size(480, 360);
        try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
        fullScreen = new FullScreen(this);

        web = new WebView2 { Dock = DockStyle.Fill, DefaultBackgroundColor = Theme.Bg };

        progress = new ProgressBar
        {
            Dock = DockStyle.Top,
            Height = 3,
            Style = ProgressBarStyle.Marquee,
            MarqueeAnimationSpeed = 25,
            Visible = false,
        };

        // "Can't reach the printer" screen.
        offline = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Bg, Visible = false };
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        var title = new Label
        {
            Text = "Can't reach the printer",
            AutoSize = true,
            Anchor = AnchorStyles.None,
            Font = new Font("Segoe UI", 18f, FontStyle.Bold),
            ForeColor = Theme.Text,
        };
        offlineDetail = new Label
        {
            AutoSize = true,
            Anchor = AnchorStyles.None,
            TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font("Segoe UI", 11f),
            ForeColor = Theme.Muted,
            Margin = new Padding(0, 12, 0, 18),
        };
        var buttons = new FlowLayoutPanel { AutoSize = true, Anchor = AnchorStyles.None, WrapContents = false };
        var retry = Theme.MakeButton("Retry");
        retry.Click += (_, _) => LoadHome();
        var offlineSettings = Theme.MakeButton("Settings");
        offlineSettings.Click += (_, _) => ShowSettings();
        buttons.Controls.Add(retry);
        buttons.Controls.Add(offlineSettings);
        layout.Controls.Add(title, 0, 1);
        layout.Controls.Add(offlineDetail, 0, 2);
        layout.Controls.Add(buttons, 0, 3);
        offline.Controls.Add(layout);

        gear = new Button
        {
            Text = "⚙",
            Font = new Font("Segoe UI Symbol", 14f),
            FlatStyle = FlatStyle.Flat,
            BackColor = Theme.Bg,
            ForeColor = Theme.Muted,
            Size = new Size(40, 40),
            Cursor = Cursors.Hand,
            TabStop = false,
            UseVisualStyleBackColor = false,
        };
        gear.FlatAppearance.BorderSize = 0;
        gear.FlatAppearance.MouseOverBackColor = Theme.Panel;
        gear.Click += (_, _) => ShowSettings();
        tips.SetToolTip(gear, "Settings (Ctrl+,)");

        toast = new Label
        {
            AutoSize = true,
            BackColor = Theme.Panel,
            ForeColor = Theme.Text,
            Font = new Font("Segoe UI", 10f),
            Padding = new Padding(12, 8, 12, 8),
            Visible = false,
            Cursor = Cursors.Hand,
        };
        toast.Click += (_, _) =>
        {
            toast.Visible = false;
            if (lastSavedFile != null && File.Exists(lastSavedFile))
                Theme.OpenExternal("explorer.exe", $"/select,\"{lastSavedFile}\"");
        };

        Controls.Add(web);
        Controls.Add(offline);
        Controls.Add(progress);
        Controls.Add(gear);
        Controls.Add(toast);
        gear.BringToFront();
        toast.BringToFront();

        retryTimer.Tick += (_, _) => { retryTimer.Stop(); if (offline.Visible) LoadHome(); };
        toastTimer.Tick += (_, _) => { toastTimer.Stop(); toast.Visible = false; };
        Resize += (_, _) => PlaceOverlays();

        RestoreWindow();
        ApplySettings();
        Load += async (_, _) => await InitWebViewAsync();
    }

    // ---------- WebView setup ----------

    private async Task InitWebViewAsync()
    {
        try
        {
            env = await CoreWebView2Environment.CreateAsync(null, AppSettings.WebDataDir);
            await web.EnsureCoreWebView2Async(env);
        }
        catch (WebView2RuntimeNotFoundException)
        {
            var r = MessageBox.Show(
                "CC2 Control needs the Microsoft Edge WebView2 Runtime, which isn't installed.\n\n" +
                "Open the download page now?",
                "CC2 Control", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (r == DialogResult.Yes) Theme.OpenExternal("https://go.microsoft.com/fwlink/p/?LinkId=2124703");
            Close();
            return;
        }
        catch (Exception e)
        {
            MessageBox.Show($"Couldn't start the web view:\n\n{e.Message}", "CC2 Control",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
            Close();
            return;
        }

        var core = web.CoreWebView2;
        Attach(core);

        core.NavigationStarting += (_, _) => progress.Visible = true;
        core.NavigationCompleted += (_, e) =>
        {
            progress.Visible = false;
            if (e.IsSuccess) HideOffline();
            else if (IsConnectionError(e.WebErrorStatus)) ShowOffline(Describe(e.WebErrorStatus));
        };
        core.DocumentTitleChanged += (_, _) =>
        {
            var t = core.DocumentTitle;
            Text = string.IsNullOrWhiteSpace(t) || t.StartsWith("http") ? Theme.AppTitle : $"{Theme.AppTitle} — {t}";
        };
        core.ContainsFullScreenElementChanged += (_, _) => UpdateFullScreen();
        core.ProcessFailed += (_, e) =>
        {
            if (e.ProcessFailedKind == CoreWebView2ProcessFailedKind.BrowserProcessExited)
            {
                Application.Restart();
            }
            else if (e.ProcessFailedKind is CoreWebView2ProcessFailedKind.RenderProcessExited
                     or CoreWebView2ProcessFailedKind.RenderProcessUnresponsive)
            {
                core.Reload();
            }
        };

        LoadHome();
        web.Focus();
    }

    /// <summary>Settings and handlers shared by the main view and pop-outs.</summary>
    internal void Attach(CoreWebView2 core)
    {
        var s = core.Settings;
        s.AreDevToolsEnabled = true;           // F12, same idea as chrome://inspect on Android
        s.AreDefaultContextMenusEnabled = true;
        s.AreBrowserAcceleratorKeysEnabled = true;
        s.IsZoomControlEnabled = true;
        s.IsStatusBarEnabled = false;

        // Printer pages stay in the app; anything else (GitHub, docs) opens in the normal browser.
        core.NavigationStarting += (_, e) =>
        {
            if (!IsPrinterUrl(e.Uri))
            {
                e.Cancel = true;
                Theme.OpenExternal(e.Uri);
            }
        };
        core.NewWindowRequested += OnNewWindowRequested;
        core.DownloadStarting += OnDownloadStarting;
    }

    private bool IsPrinterUrl(string uri)
    {
        if (!Uri.TryCreate(uri, UriKind.Absolute, out var u)) return true;
        return u.Scheme switch
        {
            "http" or "https" => string.Equals(u.Host, settings.Host, StringComparison.OrdinalIgnoreCase),
            "blob" or "data" or "about" or "javascript" => true,
            _ => false,
        };
    }

    /// <summary>Live camera and snapshot pop-outs (window.open) get their own window.</summary>
    private async void OnNewWindowRequested(object? sender, CoreWebView2NewWindowRequestedEventArgs e)
    {
        if (!IsPrinterUrl(e.Uri))
        {
            e.Handled = true;
            Theme.OpenExternal(e.Uri);
            return;
        }
        if (env == null) return;

        var deferral = e.GetDeferral();
        try
        {
            var popup = new PopupForm(this);
            popup.Show();
            await popup.Web.EnsureCoreWebView2Async(env);
            Attach(popup.Web.CoreWebView2);
            popup.Wire();
            e.NewWindow = popup.Web.CoreWebView2;
            e.Handled = true;
        }
        catch (Exception ex)
        {
            ShowToast($"Couldn't open pop-out: {ex.Message}");
        }
        finally
        {
            deferral.Complete();
        }
    }

    /// <summary>Exports and downloads go straight to Downloads\CC2, no prompt.</summary>
    private void OnDownloadStarting(object? sender, CoreWebView2DownloadStartingEventArgs e)
    {
        try
        {
            Directory.CreateDirectory(AppSettings.DownloadDir);
            var name = Path.GetFileName(e.ResultFilePath);
            foreach (var c in Path.GetInvalidFileNameChars()) name = name.Replace(c, '_');
            if (string.IsNullOrWhiteSpace(name)) name = "download";

            var path = Path.Combine(AppSettings.DownloadDir, name);
            var stem = Path.GetFileNameWithoutExtension(name);
            var ext = Path.GetExtension(name);
            for (var i = 1; File.Exists(path); i++)
                path = Path.Combine(AppSettings.DownloadDir, $"{stem} ({i}){ext}");

            e.ResultFilePath = path;
            e.Handled = true; // no Edge download bubble
            var saved = Path.GetFileName(path);
            var op = e.DownloadOperation;
            op.StateChanged += (_, _) =>
            {
                if (op.State == CoreWebView2DownloadState.Completed)
                {
                    lastSavedFile = path;
                    ShowToast($"Saved to Downloads\\CC2\\{saved}  (click to show)");
                }
                else if (op.State == CoreWebView2DownloadState.Interrupted)
                {
                    ShowToast($"Download failed: {op.InterruptReason}");
                }
            };
        }
        catch (Exception ex)
        {
            ShowToast($"Download failed: {ex.Message}");
        }
    }

    private static bool IsConnectionError(CoreWebView2WebErrorStatus s) => s is
        CoreWebView2WebErrorStatus.CannotConnect or
        CoreWebView2WebErrorStatus.ConnectionReset or
        CoreWebView2WebErrorStatus.Disconnected or
        CoreWebView2WebErrorStatus.HostNameNotResolved or
        CoreWebView2WebErrorStatus.ServerUnreachable or
        CoreWebView2WebErrorStatus.Timeout or
        CoreWebView2WebErrorStatus.ErrorHttpInvalidServerResponse or
        CoreWebView2WebErrorStatus.UnexpectedError;

    private static string Describe(CoreWebView2WebErrorStatus s) => s switch
    {
        CoreWebView2WebErrorStatus.CannotConnect => "Connection refused",
        CoreWebView2WebErrorStatus.Timeout => "Timed out",
        CoreWebView2WebErrorStatus.HostNameNotResolved => "Address not found",
        CoreWebView2WebErrorStatus.ServerUnreachable => "Printer unreachable",
        CoreWebView2WebErrorStatus.Disconnected => "Network disconnected",
        _ => s.ToString(),
    };

    // ---------- Screens ----------

    private void LoadHome()
    {
        retryTimer.Stop();
        if (web.CoreWebView2 == null) return;
        try
        {
            web.CoreWebView2.Navigate(settings.HomeUrl);
        }
        catch (Exception e)
        {
            ShowOffline(e.Message);
        }
    }

    private void ShowOffline(string detail)
    {
        offlineDetail.Text = $"{settings.HomeUrl}\n{detail}\n\nRetrying every {RetrySeconds} seconds…";
        offline.Visible = true;
        offline.BringToFront();
        gear.BringToFront();
        toast.BringToFront();
        retryTimer.Stop();
        retryTimer.Start();
    }

    private void HideOffline()
    {
        retryTimer.Stop();
        offline.Visible = false;
    }

    private void ShowToast(string message)
    {
        toast.Text = message;
        toast.Visible = true;
        toast.BringToFront();
        PlaceOverlays();
        toastTimer.Stop();
        toastTimer.Start();
    }

    private void PlaceOverlays()
    {
        var m = LogicalToDeviceUnits(10);
        gear.Size = new Size(LogicalToDeviceUnits(40), LogicalToDeviceUnits(40));
        gear.Location = new Point(ClientSize.Width - gear.Width - m, ClientSize.Height - gear.Height - m);
        toast.Location = new Point((ClientSize.Width - toast.Width) / 2, ClientSize.Height - toast.Height - m * 2);
    }

    // ---------- Settings ----------

    private void ShowSettings()
    {
        using var dlg = new SettingsForm(settings);
        var result = dlg.ShowDialog(this);
        if (result == DialogResult.OK)
        {
            var changed = dlg.AddressChanged;
            settings.Save();
            ApplySettings();
            if (changed || offline.Visible) LoadHome();
        }
        else if (result == DialogResult.Retry)
        {
            if (offline.Visible || web.CoreWebView2 == null) LoadHome();
            else web.CoreWebView2.Reload();
        }
    }

    private void ApplySettings()
    {
        Theme.KeepAwake(settings.KeepAwake);
        TopMost = settings.AlwaysOnTop;
        gear.Visible = settings.ShowGear;
        PlaceOverlays();
    }

    private void UpdateFullScreen()
    {
        var page = web.CoreWebView2?.ContainsFullScreenElement ?? false;
        fullScreen.Set(userFullScreen || page);
        PlaceOverlays();
    }

    private void ToggleFullScreen()
    {
        userFullScreen = !fullScreen.IsOn;
        UpdateFullScreen();
    }

    // ---------- Keyboard and title-bar menu ----------

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        switch (keyData)
        {
            case Keys.F11:
                ToggleFullScreen();
                return true;
            case Keys.Control | Keys.Oemcomma:
                ShowSettings();
                return true;
            case Keys.Control | Keys.Home:
                LoadHome();
                return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    private const int WM_SYSCOMMAND = 0x112;
    private const int MenuSettings = 0x1000, MenuFullScreen = 0x1010, MenuHome = 0x1020;

    [DllImport("user32.dll")]
    private static extern IntPtr GetSystemMenu(IntPtr hWnd, bool revert);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern bool AppendMenu(IntPtr menu, uint flags, UIntPtr id, string? text);

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Theme.DarkTitleBar(this);
        // Right-click the title bar (or Alt+Space): reachable even with the gear hidden.
        var menu = GetSystemMenu(Handle, false);
        AppendMenu(menu, 0x800, UIntPtr.Zero, null);
        AppendMenu(menu, 0, (UIntPtr)MenuSettings, "CC2 Control settings…\tCtrl+,");
        AppendMenu(menu, 0, (UIntPtr)MenuFullScreen, "Full screen\tF11");
        AppendMenu(menu, 0, (UIntPtr)MenuHome, "Back to printer home\tCtrl+Home");
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WM_SYSCOMMAND)
        {
            switch ((int)(m.WParam.ToInt64() & 0xFFF0))
            {
                case MenuSettings: ShowSettings(); return;
                case MenuFullScreen: ToggleFullScreen(); return;
                case MenuHome: LoadHome(); return;
            }
        }
        base.WndProc(ref m);
    }

    // ---------- Window position ----------

    private void RestoreWindow()
    {
        var b = settings.Bounds;
        if (b is { Length: 4 } && b[2] >= 300 && b[3] >= 200)
        {
            var r = new Rectangle(b[0], b[1], b[2], b[3]);
            if (Screen.AllScreens.Any(s => s.WorkingArea.IntersectsWith(r)))
            {
                StartPosition = FormStartPosition.Manual;
                Bounds = r;
            }
        }
        if (settings.Maximized) WindowState = FormWindowState.Maximized;
        if (settings.StartFullScreen)
        {
            userFullScreen = true;
            Shown += (_, _) => UpdateFullScreen();
        }
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        var r = fullScreen.NormalBounds;
        settings.Bounds = new[] { r.X, r.Y, r.Width, r.Height };
        settings.Maximized = fullScreen.WasMaximized;
        settings.Save();
        Theme.KeepAwake(false);
        base.OnFormClosing(e);
    }
}
