namespace Paste_AL.Models;

public class AppSettings
{
    public string AccentColor { get; set; } = "#0078D4";
    public string ThemePreset { get; set; } = "Blue";
    public bool AutoStart { get; set; } = false;

    public static readonly Dictionary<string, string> Presets = new()
    {
        ["Blue"]   = "#0078D4",
        ["Purple"] = "#8B5CF6",
        ["Orange"] = "#F97316",
        ["Green"]  = "#22C55E",
        ["Pink"]   = "#EC4899",
        ["Teal"]   = "#14B8A6",
    };
}
