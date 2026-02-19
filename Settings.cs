using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace YasarPad
{
    public class Settings
    {
        public string Theme { get; set; } = "Light"; // "Light" or "Dark"
        public string Accent { get; set; } = "#2563EB";
        public bool WordWrap { get; set; } = false;
        public double FontSize { get; set; } = 14;

        public double? WindowWidth { get; set; }
        public double? WindowHeight { get; set; }
        public double? WindowLeft { get; set; }
        public double? WindowTop { get; set; }
        public bool IsMaximized { get; set; } = false;

        public List<string> RecentFiles { get; set; } = new();

        public static string GetSettingsPath()
        {
            var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "YasarPad");
            Directory.CreateDirectory(dir);
            return Path.Combine(dir, "settings.json");
        }

        public static Settings Load()
        {
            try
            {
                var path = GetSettingsPath();
                if (File.Exists(path))
                {
                    var json = File.ReadAllText(path);
                    var loaded = JsonSerializer.Deserialize<Settings>(json);
                    if (loaded != null) return loaded;
                }
            }
            catch { }
            return new Settings();
        }

        public void Save()
        {
            try
            {
                var path = GetSettingsPath();
                var json = JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(path, json);
            }
            catch { }
        }

        public void TouchRecent(string file, int max = 10)
        {
            if (string.IsNullOrWhiteSpace(file)) return;
            RecentFiles.RemoveAll(f => string.Equals(f, file, StringComparison.OrdinalIgnoreCase));
            RecentFiles.Insert(0, file);
            if (RecentFiles.Count > max)
            {
                RecentFiles.RemoveRange(max, RecentFiles.Count - max);
            }
        }
    }
}

