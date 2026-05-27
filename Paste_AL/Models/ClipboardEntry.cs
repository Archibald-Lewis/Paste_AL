using System.Windows;

namespace Paste_AL.Models;

public class ClipboardEntry
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];
    public string Key { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public int Order { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public string ShortcutLabel
    {
        get
        {
            if (Order >= 0 && Order < 9)
                return (Order + 1).ToString();
            if (Order >= 9 && Order < 35)
                return ((char)('a' + (Order - 9))).ToString();
            return string.Empty;
        }
    }

    public Visibility ShortcutBadgeVisibility =>
        string.IsNullOrEmpty(ShortcutLabel) ? Visibility.Collapsed : Visibility.Visible;

    public Visibility NoShortcutDotVisibility =>
        string.IsNullOrEmpty(ShortcutLabel) ? Visibility.Visible : Visibility.Collapsed;

    public Visibility KeySeparatorVisibility =>
        string.IsNullOrEmpty(Key) ? Visibility.Collapsed : Visibility.Visible;

    /// <summary>Display text for the value column — first line only, trimmed.</summary>
    public string ValuePreview
    {
        get
        {
            if (string.IsNullOrEmpty(Value)) return "";
            var firstLine = Value.Replace("\r", "").Split('\n')[0];
            return firstLine.Length > 80 ? firstLine[..80] + "…" : firstLine;
        }
    }
}
