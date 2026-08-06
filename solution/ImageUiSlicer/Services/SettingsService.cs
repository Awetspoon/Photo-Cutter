using System.Diagnostics;
using System.Text.Json;
using ImageUiSlicer.Models;

namespace ImageUiSlicer.Services;

public sealed class SettingsService : Contracts.ISettingsService
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
    };

    private readonly string _root;
    private readonly string _fallbackRoot;
    private readonly string[] _legacySettingsPaths;

    public SettingsService()
    {
        _root = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "Photo Cutter");
        _fallbackRoot = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Photo Cutter");
        _legacySettingsPaths =
        [
            Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "ImageUiSlicer",
                "settings.json"),
            Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "ImageUiSlicer",
                "settings.json"),
        ];

        TryEnsureDirectory(_root);
        TryEnsureDirectory(_fallbackRoot);
    }

    public string SettingsPath => Path.Combine(_root, "settings.json");

    private string FallbackSettingsPath => Path.Combine(_fallbackRoot, "settings.json");

    public AppSettings Load()
    {
        var candidates = new[] { SettingsPath, FallbackSettingsPath }
            .Concat(_legacySettingsPaths)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Where(File.Exists)
            .OrderByDescending(GetLastWriteTimeUtc);

        foreach (var path in candidates)
        {
            try
            {
                var settings = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(path), SerializerOptions);
                if (settings is not null)
                {
                    return settings;
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Photo Cutter settings load failed at '{path}': {ex}");
            }
        }

        return new AppSettings();
    }

    public void Save(AppSettings settings)
    {
        var json = JsonSerializer.Serialize(settings, SerializerOptions);
        if (TryWriteFile(SettingsPath, json))
        {
            return;
        }

        if (TryWriteFile(FallbackSettingsPath, json))
        {
            return;
        }

        Debug.WriteLine("Photo Cutter settings save skipped because both settings locations are unavailable.");
    }

    private static bool TryWriteFile(string path, string content)
    {
        try
        {
            var directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrWhiteSpace(directory))
            {
                Directory.CreateDirectory(directory);
            }

            AtomicFile.WriteAllText(path, content);
            return true;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Photo Cutter settings write failed at '{path}': {ex.Message}");
            return false;
        }
    }

    private static void TryEnsureDirectory(string path)
    {
        try
        {
            Directory.CreateDirectory(path);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Photo Cutter settings directory unavailable '{path}': {ex.Message}");
        }
    }

    private static DateTime GetLastWriteTimeUtc(string path)
    {
        try
        {
            return File.GetLastWriteTimeUtc(path);
        }
        catch
        {
            return DateTime.MinValue;
        }
    }
}
