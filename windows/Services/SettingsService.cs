using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using WritingTools.Models;

namespace WritingTools.Services;

public class SettingsService
{
    private static readonly string ConfigDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "WritingTools"
    );

    private static readonly string SettingsFile = Path.Combine(ConfigDir, "settings.json");

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    public AppSettings Settings { get; private set; } = new();

    private readonly string _settingsFilePath;
    private readonly string _configDirPath;

    public SettingsService(string? customSettingsFilePath = null)
    {
        if (!string.IsNullOrWhiteSpace(customSettingsFilePath))
        {
            _settingsFilePath = customSettingsFilePath;
            _configDirPath = Path.GetDirectoryName(customSettingsFilePath) ?? ConfigDir;
        }
        else
        {
            _settingsFilePath = SettingsFile;
            _configDirPath = ConfigDir;
        }

        Load();
    }

    public void Load()
    {
        try
        {
            if (File.Exists(_settingsFilePath))
            {
                var json = File.ReadAllText(_settingsFilePath);
                var loaded = JsonSerializer.Deserialize<AppSettings>(json, JsonOptions);
                if (loaded != null)
                {
                    Settings = loaded;
                    if (!Settings.SaveHistoryToDisk && Settings.RecentHistory.Count > 0)
                    {
                        Settings.RecentHistory.Clear();
                    }
                    return;
                }
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Failed to load settings: {ex.Message}");
        }

        Settings = new AppSettings();
    }

    public void Save()
    {
        try
        {
            if (!Directory.Exists(_configDirPath))
            {
                Directory.CreateDirectory(_configDirPath);
            }

            List<HistoryItem>? sessionHistoryBackup = null;
            if (!Settings.SaveHistoryToDisk && Settings.RecentHistory.Count > 0)
            {
                // Keep history strictly in volatile RAM for the current session; write zero history items to disk
                sessionHistoryBackup = new List<HistoryItem>(Settings.RecentHistory);
                Settings.RecentHistory = new List<HistoryItem>();
            }

            string json;
            try
            {
                json = JsonSerializer.Serialize(Settings, JsonOptions);
            }
            finally
            {
                if (sessionHistoryBackup != null)
                {
                    Settings.RecentHistory = sessionHistoryBackup;
                }
            }

            var tempFile = _settingsFilePath + ".tmp";
            File.WriteAllText(tempFile, json);
            File.Move(tempFile, _settingsFilePath, overwrite: true);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Failed to save settings: {ex.Message}");
        }
    }

    public void AddHistory(HistoryItem item)
    {
        Settings.RecentHistory.Insert(0, item);
        while (Settings.RecentHistory.Count > 20)
        {
            Settings.RecentHistory.RemoveAt(Settings.RecentHistory.Count - 1);
        }
        Save();
    }

    public bool RemoveHistoryItem(string id)
    {
        int removed = Settings.RecentHistory.RemoveAll(h => h.Id == id);
        if (removed > 0)
        {
            Save();
            return true;
        }
        return false;
    }

    public void ClearHistory()
    {
        Settings.RecentHistory.Clear();
        Save();
    }
}
