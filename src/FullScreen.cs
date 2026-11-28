namespace CC2Control;

/// <summary>Borderless full screen on whichever monitor the window is on.</summary>
internal sealed class FullScreen
{
    private readonly Form form;
    private FormBorderStyle savedBorder;
    private FormWindowState savedState;
    private Rectangle savedBounds;

    public FullScreen(Form form) => this.form = form;

    public bool IsOn { get; private set; }

    /// <summary>Bounds to remember for next start (the normal, non-full-screen size).</summary>
    public Rectangle NormalBounds =>
        IsOn ? savedBounds : form.WindowState == FormWindowState.Normal ? form.Bounds : form.RestoreBounds;

    public bool WasMaximized =>
        IsOn ? savedState == FormWindowState.Maximized : form.WindowState == FormWindowState.Maximized;

    public void Set(bool on)
    {
        if (on == IsOn) return;
        if (on)
        {
            savedBorder = form.FormBorderStyle;
            savedState = form.WindowState == FormWindowState.Minimized ? FormWindowState.Normal : form.WindowState;
            savedBounds = form.WindowState == FormWindowState.Normal ? form.Bounds : form.RestoreBounds;
            form.WindowState = FormWindowState.Normal;
            form.FormBorderStyle = FormBorderStyle.None;
            form.Bounds = Screen.FromControl(form).Bounds;
        }
        else
        {
            form.FormBorderStyle = savedBorder;
            form.Bounds = savedBounds;
            form.WindowState = savedState;
        }
        IsOn = on;
    }
}
