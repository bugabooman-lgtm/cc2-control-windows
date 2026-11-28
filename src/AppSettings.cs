using System.Text.Json;
using System.Text.RegularExpressions;

namespace CC2Control;

/// <summary>Settings saved in %LOCALAPPDATA%\CC2Control\settings.json.</summary>
public sealed class AppSettings
{
    public const string DefaultAddress = "192.168.4.152:8081";
    public const string DefaultPort = "8081";

    public string Address { get; set; } = DefaultAddress;
    public bool KeepAwake { get; set; } = true;
    public bool StartFullScreen { get; set; } = false;
    public bool ShowGear { get; set; } = true;
    public bool AlwaysOnTop { get; set; } = false;

    // Window position, restored on the next start.
    public int[]? Bounds { get; set; }
    public bool Maximized { get; set; }

    public static string DataDir =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CC2Control");

    /// <summary>The page's own storage (LAN code etc.) lives here, so it survives updates.</summary>
    public static string WebDataDir => Path.Combine(DataDir, "WebView2");

    public static string DownloadDir =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads", "CC2");

    private static string FilePath => Path.Combine(DataDir, "settings.json");

    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(FilePath))
            {
                var s = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(FilePath), JsonOptions);
                if (s != null)
                {
                    s.Address = NormalizeAddress(s.Address) ?? DefaultAddress;
                    return s;
                }
            }
        }
        catch
        {
            // Corrupt file: fall back to defaults.
        }
        return new AppSettings();
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(DataDir);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(this, JsonOptions));
        }
        catch
        {
            // Not worth crashing over.
        }
    }

    public string Host => Address.Split(':')[0];
    public string HomeUrl => $"http://{Address}/";

    /// <summary>"http://1.2.3.4:8081/#x" or "1.2.3.4" -> "1.2.3.4:8081"; null if invalid.</summary>
    public static string? NormalizeAddress(string? input)
    {
        var s = (input ?? "").Trim();
        if (s.StartsWith("http://", StringComparison.OrdinalIgnoreCase)) s = s[7..];
        else if (s.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) s = s[8..];
        foreach (var c in new[] { '/', '#', '?' })
        {
            var i = s.IndexOf(c);
            if (i >= 0) s = s[..i];
        }
        if (s.Length == 0) return null;
        if (!s.Contains(':')) s = $"{s}:{DefaultPort}";
        return Regex.IsMatch(s, @"^[A-Za-z0-9.\-]+:\d{1,5}$") ? s : null;
    }
}
