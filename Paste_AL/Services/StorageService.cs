using System.IO;
using System.Text.Json;
using Paste_AL.Models;

namespace Paste_AL.Services;

public class StorageService
{
    private readonly string _filePath;
    private readonly string _settingsPath;

    public StorageService()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var folder = Path.Combine(appData, "Paste_AL");
        Directory.CreateDirectory(folder);
        _filePath = Path.Combine(folder, "entries.json");
        _settingsPath = Path.Combine(folder, "settings.json");
    }

    public List<ClipboardEntry> Load()
    {
        try
        {
            if (!File.Exists(_filePath))
                return [];

            var json = File.ReadAllText(_filePath);
            return JsonSerializer.Deserialize<List<ClipboardEntry>>(json) ?? [];
        }
        catch
        {
            return [];
        }
    }

    public void Save(List<ClipboardEntry> entries)
    {
        try
        {
            var json = JsonSerializer.Serialize(entries, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(_filePath, json);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[Paste_AL] Save failed: {ex.Message}");
        }
    }

    public AppSettings LoadSettings()
    {
        try
        {
            if (!File.Exists(_settingsPath))
                return new AppSettings();
            var json = File.ReadAllText(_settingsPath);
            return JsonSerializer.Deserialize<AppSettings>(json) ?? new AppSettings();
        }
        catch
        {
            return new AppSettings();
        }
    }

    public void SaveSettings(AppSettings settings)
    {
        try
        {
            var json = JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(_settingsPath, json);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[Paste_AL] SaveSettings failed: {ex.Message}");
        }
    }
}
