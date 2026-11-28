using System.Runtime.InteropServices;

namespace CC2Control;

/// <summary>Colours from the control page, plus small Windows helpers.</summary>
internal static class Theme
{
    public static readonly Color Bg = Color.FromArgb(0x03, 0x16, 0x22);
    public static readonly Color Panel = Color.FromArgb(0x0B, 0x2A, 0x3A);
    public static readonly Color Accent = Color.FromArgb(0x00, 0xD3, 0xED);
    public static readonly Color Text = Color.FromArgb(0xE6, 0xF4, 0xF8);
    public static readonly Color Muted = Color.FromArgb(0x8F, 0xA9, 0xB5);
    public static readonly Color Error = Color.FromArgb(0xFF, 0x7A, 0x7A);

    public static Button MakeButton(string text)
    {
        var b = new Button
        {
            Text = text,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlatStyle = FlatStyle.Flat,
            BackColor = Panel,
            ForeColor = Text,
            Padding = new Padding(10, 4, 10, 4),
            Margin = new Padding(6),
            Cursor = Cursors.Hand,
            UseVisualStyleBackColor = false,
        };
        b.FlatAppearance.BorderColor = Accent;
        b.FlatAppearance.MouseOverBackColor = Color.FromArgb(0x12, 0x3D, 0x52);
        return b;
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

    /// <summary>Dark title bar in the page's colour (Windows 11; ignored elsewhere).</summary>
    public static void DarkTitleBar(Form form)
    {
        try
        {
            int on = 1;
            DwmSetWindowAttribute(form.Handle, 20, ref on, sizeof(int));      // immersive dark mode
            int colour = Bg.R | (Bg.G << 8) | (Bg.B << 16);                   // COLORREF 0x00BBGGRR
            DwmSetWindowAttribute(form.Handle, 35, ref colour, sizeof(int));  // caption colour
        }
        catch
        {
            // Older Windows: normal title bar.
        }
    }

    [DllImport("kernel32.dll")]
    private static extern uint SetThreadExecutionState(uint flags);

    /// <summary>Stops the screen sleeping while the app is open.</summary>
    public static void KeepAwake(bool on)
    {
        const uint ES_CONTINUOUS = 0x80000000, ES_SYSTEM_REQUIRED = 0x1, ES_DISPLAY_REQUIRED = 0x2;
        SetThreadExecutionState(on ? ES_CONTINUOUS | ES_SYSTEM_REQUIRED | ES_DISPLAY_REQUIRED : ES_CONTINUOUS);
    }

    public static void OpenExternal(string target, string? arguments = null)
    {
        try
        {
            var psi = new System.Diagnostics.ProcessStartInfo(target) { UseShellExecute = true };
            if (arguments != null) psi.Arguments = arguments;
            System.Diagnostics.Process.Start(psi);
        }
        catch (Exception e)
        {
            MessageBox.Show($"Couldn't open {target}\n\n{e.Message}", "CC2 Control");
        }
    }

    /// <summary>"CC2 Control 1.0.N" — shown in every window title.</summary>
    public static string AppTitle => $"CC2 Control {AppVersion}";

    public static string AppVersion
    {
        get
        {
            var v = typeof(Theme).Assembly.GetName().Version;
            return v == null ? "" : $"{v.Major}.{v.Minor}.{v.Build}";
        }
    }
}
