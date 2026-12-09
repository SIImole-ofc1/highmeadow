using System.Text.Json;
using Highmeadow.Core;

namespace Highmeadow;

/// <summary>Options from the Settings menu, kept next to the save file.</summary>
public sealed class Settings
{
    public const int MaxLevel = 10;

    public int MusicLevel { get; set; } = 7;
    public int SoundLevel { get; set; } = 8;
    public bool Fullscreen { get; set; }

    public float MusicVolume => MusicLevel / (float)MaxLevel * 0.8f;
    public float SoundVolume => SoundLevel / (float)MaxLevel;

    static string FilePath => Path.Combine(Path.GetDirectoryName(SaveSystem.DefaultPath)!, "settings.json");

    public static Settings Load()
    {
        try
        {
            if (File.Exists(FilePath))
            {
                var s = JsonSerializer.Deserialize<Settings>(File.ReadAllText(FilePath));
                if (s != null)
                {
                    s.MusicLevel = Math.Clamp(s.MusicLevel, 0, MaxLevel);
                    s.SoundLevel = Math.Clamp(s.SoundLevel, 0, MaxLevel);
                    return s;
                }
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        {
            // A broken settings file just means default settings.
        }
        return new Settings();
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Console.WriteLine("Couldn't save settings: " + e.Message);
        }
    }
}
