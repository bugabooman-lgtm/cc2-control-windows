using Microsoft.Web.WebView2.WinForms;

namespace CC2Control;

/// <summary>Window for the page's pop-outs (live camera, snapshots). Esc or the X closes it.</summary>
public sealed class PopupForm : Form
{
    private readonly FullScreen fullScreen;
    private bool userFullScreen;

    public WebView2 Web { get; }

    public PopupForm(Form owner)
    {
        Text = Theme.AppTitle;
        BackColor = Color.Black;
        AutoScaleMode = AutoScaleMode.Dpi;
        Icon = owner.Icon;
        TopMost = owner.TopMost;
        StartPosition = FormStartPosition.Manual;
        var area = Screen.FromControl(owner).WorkingArea;
        var w = Math.Min(1280, area.Width * 3 / 4);
        var h = Math.Min(800, area.Height * 3 / 4);
        Bounds = new Rectangle(area.X + (area.Width - w) / 2, area.Y + (area.Height - h) / 2, w, h);
        fullScreen = new FullScreen(this);

        Web = new WebView2 { Dock = DockStyle.Fill, DefaultBackgroundColor = Color.Black };
        Controls.Add(Web);
    }

    /// <summary>Called once the CoreWebView2 exists.</summary>
    public void Wire()
    {
        var core = Web.CoreWebView2;
        core.WindowCloseRequested += (_, _) => Close();
        core.DocumentTitleChanged += (_, _) =>
        {
            var t = core.DocumentTitle;
            Text = string.IsNullOrWhiteSpace(t) || t.StartsWith("about:") ? Theme.AppTitle : $"{Theme.AppTitle} — {t}";
        };
        core.ContainsFullScreenElementChanged += (_, _) => UpdateFullScreen();
    }

    private void UpdateFullScreen()
    {
        var page = Web.CoreWebView2?.ContainsFullScreenElement ?? false;
        fullScreen.Set(userFullScreen || page);
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        switch (keyData)
        {
            case Keys.Escape:
                // Page-requested full screen (video): let the page handle Esc itself.
                if (Web.CoreWebView2?.ContainsFullScreenElement == true) break;
                if (fullScreen.IsOn) { userFullScreen = false; UpdateFullScreen(); }
                else Close();
                return true;
            case Keys.F11:
                userFullScreen = !fullScreen.IsOn;
                UpdateFullScreen();
                return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Theme.DarkTitleBar(this);
    }
}
