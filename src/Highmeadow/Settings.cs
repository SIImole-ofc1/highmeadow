using System.Text.Json;
using Highmeadow.Core;

namespace Highmeadow;

/// <summary>Options from the Settings menu, kept next to the saves.</summary>
public sealed class Settings
{
    public const int MaxLevel = 10;
    const int CurrentVersion = 2;

    /// <summary>Bumped when a new version changes what the defaults should be.</summary>
    public int Version { get; set; } = CurrentVersion;

    public int MusicLevel { get; set; } = 7;
    public int SoundLevel { get; set; } = 8;

    /// <summary>Which music to play: 0 a mix of every style, then acoustic, orchestral, chiptune, lo-fi.</summary>
    public int MusicStyle { get; set; }
    public bool Fullscreen { get; set; } = true;

    /// <summary>How big each game pixel is on screen. 0 picks a size to suit the screen.</summary>
    public int Zoom { get; set; }

    /// <summary>Whether night monsters (slimes, gnomes and skeletons) come out after dark.</summary>
    public bool NightCreatures { get; set; } = true;

    /// <summary>Whether the small map of the valley shows.</summary>
    public bool Minimap { get; set; } = true;

    /// <summary>Which corner it sits in: top left, top right, bottom left or bottom right.</summary>
    public int MinimapCorner { get; set; }

    /// <summary>Whether the world is lit and coloured with shaders (glow, colour grading).</summary>
    public bool Shaders { get; set; } = true;

    public float MusicVolume => MusicLevel / (float)MaxLevel * 0.8f;
    public float SoundVolume => SoundLevel / (float)MaxLevel;

    static string FilePath => Path.Combine(SaveSystem.AppDir, "settings.json");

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
                    s.Zoom = Math.Clamp(s.Zoom, 0, 12);
                    s.MusicStyle = Math.Clamp(s.MusicStyle, 0, 4);
                    if (s.Version < 2)
                    {
                        // Older versions opened in a small window; the game now fills the screen.
                        s.Fullscreen = true;
                        s.NightCreatures = true;
                    }
                    s.Version = CurrentVersion;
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
