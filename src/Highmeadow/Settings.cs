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
    /// <summary>Play each song again when it ends.</summary>
    public bool MusicRepeat { get; set; }
    public bool Fullscreen { get; set; } = true;

    /// <summary>How big each game pixel is on screen. 0 picks a size to suit the screen.</summary>
    public int Zoom { get; set; }

    /// <summary>Whether night monsters (slimes, gnomes and skeletons) come out after dark.</summary>
    public bool NightCreatures { get; set; } = true;

    /// <summary>Whether the small map of the valley shows.</summary>
    public bool Minimap { get; set; } = true;

    /// <summary>Whether what's still to do for the quests in hand stands at the right of the screen.</summary>
    public bool QuestList { get; set; } = true;

    /// <summary>Which corner it sits in: top left, top right, bottom left or bottom right.</summary>
    public int MinimapCorner { get; set; }

    /// <summary>Whether the world is lit and coloured with shaders (glow, colour grading).</summary>
    public bool Shaders { get; set; } = true;

    /// <summary>Which shader pack lights the world when shaders are on: 1 TOPAZ, 2 TOPAZ 2, 3 LoTUS, 4 LEVAxSHADERS.</summary>
    public int ShaderPack { get; set; } = 1;

    /// <summary>How strong the shader pack's look is, 0 (barely there) to 10 (everything turned up); 5 is the pack as designed.</summary>
    public int ShaderStrength { get; set; } = 8;

    /// <summary>Whether sunbeams fall through the air, with dust floating in them.</summary>
    public bool Sunbeams { get; set; } = true;

    /// <summary>The vignette: how dark it shades the edges, how far in it reaches, how soft the edges go and how much fog rolls in (0 to 10 each), and its colour (see Play.Vignette.Colors).</summary>
    public int Vignette { get; set; } = 3;
    public int VignetteReach { get; set; } = 4;
    public int VignetteBlur { get; set; } = 2;
    public int VignetteFog { get; set; }
    public int VignetteColor { get; set; }

    /// <summary>The settings in use, for the corners of the game that need one or two of them.</summary>
    public static Settings Current { get; set; } = new();

    // Sound.
    public int MasterLevel { get; set; } = MaxLevel;
    public int AmbientLevel { get; set; } = 8;
    public int UiLevel { get; set; } = 8;
    /// <summary>Silence while the game window isn't the one in front.</summary>
    public bool MuteUnfocused { get; set; } = true;

    // Screen.
    /// <summary>Picture brightness, 70 to 150 (percent).</summary>
    public int Brightness { get; set; } = 100;
    /// <summary>How bright the nights and dark rooms are: 0 as painted, 1 brighter, 2 brightest.</summary>
    public int NightLight { get; set; }
    public bool VSync { get; set; } = true;
    /// <summary>Frames a second: 30, 60, 120, or 0 for as many as the screen takes.</summary>
    public int FrameCap { get; set; } = 60;
    public bool ShowFps { get; set; }
    /// <summary>Screen shake: 0 off, 1 gentle, 2 full.</summary>
    public int Shake { get; set; } = 2;
    /// <summary>Particles: 0 fewer, 1 normal.</summary>
    public int Particles { get; set; } = 1;

    // Game.
    public bool BossIntros { get; set; } = true;
    /// <summary>A beaten boss gets its last moment: the world in ink, the burst, and for the hard ones the storybook's last page.</summary>
    public bool BossVictories { get; set; } = true;
    /// <summary>People who matter say who they are the first time you meet them, and bosses make a speech.</summary>
    public bool Cutscenes { get; set; } = true;
    /// <summary>The camera closes in on whoever you're talking to, every time.</summary>
    public bool TalkCloseUp { get; set; } = true;
    /// <summary>The welcome letter on the door when a new world starts.</summary>
    public bool WelcomeLetter { get; set; } = true;
    /// <summary>The split-second freeze when a big blow lands.</summary>
    public bool HitPause { get; set; } = true;
    /// <summary>Run without holding Shift (hold it to walk).</summary>
    public bool AlwaysRun { get; set; }

    // Multiplayer.
    /// <summary>The name other farmers see over your head.</summary>
    public string PlayerName { get; set; } = "";
    /// <summary>This computer's id in multiplayer, so a host knows a friend coming back and keeps their farmer.</summary>
    public string ClientId { get; set; } = "";
    /// <summary>The last code typed to join a friend.</summary>
    public string LastCode { get; set; } = "";

    // Account (for playing together).
    /// <summary>The account signed in on this computer, as the server spells it; empty when signed out.</summary>
    public string AccountName { get; set; } = "";
    /// <summary>The sign-in the server handed out. Only good until the password changes.</summary>
    public string AccountToken { get; set; } = "";
    /// <summary>The server says this account is the game's owner: the cheat window everywhere, and the Admin tab.</summary>
    public bool AccountOwner { get; set; }

    /// <summary>A test run's settings: never written over the real ones.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public bool NoSave { get; set; }

    // Voice chat (playing together).
    /// <summary>Talk with the mic while playing together, and hear the others.</summary>
    public bool VoiceChat { get; set; } = true;
    /// <summary>Talk only while V is held, instead of whenever the mic hears a voice.</summary>
    public bool PushToTalk { get; set; }
    /// <summary>How easily voice activation starts sending: 1 needs a loud voice, 10 hears a whisper.</summary>
    public int MicSensitivity { get; set; } = 6;
    /// <summary>How loud the others' voices are.</summary>
    public int VoiceLevel { get; set; } = 8;
    /// <summary>The colour of the mic in the corner: see <c>MicIcon.ColorNames</c>.</summary>
    public int MicColor { get; set; }
    /// <summary>The mic is muted (N).</summary>
    public bool MicMuted { get; set; }
    /// <summary>Which microphone to listen to, by its name; empty is the computer's default.</summary>
    public string MicDevice { get; set; } = "";

    // Environment: the sky and the land round the valley.
    /// <summary>How much of the mountain ranges shows: 0 none, 10 all four ranges (the far ones go first).</summary>
    public int Mountains { get; set; } = MaxLevel;
    /// <summary>How big the mountains stand: an index into <see cref="MountainSizes"/>.</summary>
    public int MountainSize { get; set; } = 2;
    /// <summary>How far away the mountains stand: an index into <see cref="DistanceNames"/>.</summary>
    public int MountainDistance { get; set; } = 2;
    /// <summary>How big the sun is: an index into <see cref="SkySizeNames"/> (0 hides it).</summary>
    public int SunSize { get; set; } = 3;
    /// <summary>How big the moon is: an index into <see cref="SkySizeNames"/> (0 hides it).</summary>
    public int MoonSize { get; set; } = 4;
    /// <summary>How high the sun and moon climb: an index into <see cref="SkyPathNames"/>.</summary>
    public int SkyPath { get; set; } = 1;
    /// <summary>How far away the sun and moon are: an index into <see cref="DistanceNames"/> (further is hazier and slower across the sky).</summary>
    public int SkyDistance { get; set; } = 2;
    /// <summary>How brightly the sun and moon glow: 0 none, 10 a great halo.</summary>
    public int SkyGlow { get; set; } = 4;
    /// <summary>How jelly bushes wobble when someone walks through them: 0 they stand still, 10 very wobbly.</summary>
    public int BushJelly { get; set; } = 6;

    public static readonly string[] MountainSizeNames = { "Small", "Smaller", "Normal", "Big", "Bigger", "Huge" };
    public static readonly float[] MountainSizes = { 0.6f, 0.8f, 1f, 1.25f, 1.5f, 2f };
    public static readonly string[] DistanceNames = { "Very near", "Near", "Normal", "Far", "Very far" };
    public static readonly string[] SkySizeNames = { "Hidden", "Small", "Normal", "Big", "Giant" };
    public static readonly string[] SkyPathNames = { "Low", "Middle", "High" };

    // The chat (playing together, and friends' messages).
    /// <summary>The colour of this farmer's name in the chat and over their head: see <c>NameColors</c>. The owner's is always gold.</summary>
    public int NameColor { get; set; } = 2;
    /// <summary>How big the chat is: an index into <see cref="ChatSizes"/>.</summary>
    public int ChatSize { get; set; } = 2;
    /// <summary>How wide the chat is: an index into <see cref="ChatWidths"/>.</summary>
    public int ChatWidth { get; set; } = 1;
    /// <summary>How many messages show at once.</summary>
    public int ChatLines { get; set; } = 6;
    /// <summary>How long a message stays before it fades: an index into <see cref="ChatStays"/>.</summary>
    public int ChatStay { get; set; } = 1;
    /// <summary>A dark backing behind each message: 0 none, 1 soft, 2 dark.</summary>
    public int ChatBacking { get; set; } = 1;
    /// <summary>Each farmer's head beside their messages.</summary>
    public bool ChatHeads { get; set; } = true;

    public static readonly int[] ChatSizes = { 50, 75, 100, 125, 150, 175, 200, 250, 300 };
    public static readonly string[] ChatWidthNames = { "Narrow", "Normal", "Wide", "Wider", "Widest" };
    /// <summary>The chat's width at 100%, in the view's pixels.</summary>
    public static readonly int[] ChatWidths = { 160, 220, 290, 360, 440 };
    /// <summary>Seconds a message stays; 0 is for good.</summary>
    public static readonly int[] ChatStays = { 3, 5, 8, 15, 30, 0 };
    public static readonly string[] ChatStayNames = { "3 seconds", "5 seconds", "8 seconds", "15 seconds", "30 seconds", "Always" };
    public const int MinChatLines = 2, MaxChatLines = 14;

    /// <summary>How loud the mic has to hear something before voice activation sends it (RMS, 0 to 1).</summary>
    public float MicThreshold => PushToTalk ? 0 : 0.002f + (MaxLevel - Math.Clamp(MicSensitivity, 1, MaxLevel)) * 0.0045f;

    public bool SignedIn => AccountToken.Length > 0 && AccountName.Length > 0;

    public void SignOut()
    {
        AccountToken = "";
        AccountOwner = false;
    }

    /// <summary>The id for multiplayer, made the first time it's needed.</summary>
    public string EnsureClientId()
    {
        if (ClientId.Length == 0)
        {
            ClientId = Guid.NewGuid().ToString("N");
            Save();
        }
        return ClientId;
    }
    // The controller: whose button pictures to show (0 by itself), how hard it shakes, how far a stick may rest from
    // its middle, how fast the pointer goes, B for yes, a cross that walks, and what each button does (see PadMap).
    public int PadPictures { get; set; }
    public int PadShake { get; set; } = 7;
    public int PadDeadZone { get; set; } = 4;
    public int PadPointer { get; set; } = 5;
    public bool PadSwapYes { get; set; }
    public bool PadCrossWalks { get; set; }
    public List<int> PadButtons { get; set; } = new();
    public static readonly string[] PadPictureNames = { "By the controller", "Xbox", "PlayStation", "Nintendo", "Plain letters" };

    /// <summary>How the camera follows: 0 snappy, 1 smooth, 2 floaty.</summary>
    public int Camera { get; set; } = 1;
    /// <summary>Pause the farm while the game window isn't the one in front.</summary>
    public bool PauseUnfocused { get; set; }
    public bool ShortLoading { get; set; }

    /// <summary>The big pictures shown lately (see <c>Scenery.All</c>), the latest last, so none comes round again too soon.</summary>
    public List<int> PicturesSeen { get; set; } = new();

    /// <summary>What's behind the main menu (see <c>TitlePictures</c>): "" is the valley, "*" a new picture every time, or a picture's name.</summary>
    public string TitlePicture { get; set; } = "";

    public void SawPicture(int which)
    {
        PicturesSeen.Remove(which);
        PicturesSeen.Add(which);
        if (PicturesSeen.Count > 32) PicturesSeen.RemoveRange(0, PicturesSeen.Count - 32);
        Save();
    }

    // Interface.
    public bool Clock24 { get; set; }
    public bool CustomCursor { get; set; } = true;
    public bool ClickSparks { get; set; } = true;
    public bool DamageNumbers { get; set; } = true;
    /// <summary>Numbers under the energy and mana bars.</summary>
    public bool BarNumbers { get; set; } = true;
    /// <summary>Health as a number under the hearts.</summary>
    public bool HealthNumber { get; set; }
    /// <summary>The colour of the experience bar: see <c>Hud.XpStyles</c>.</summary>
    public int XpStyle { get; set; }
    /// <summary>The colour of the energy bar: 0 from red to green as it fills, 1 rainbow, 2 gold.</summary>
    public int EnergyStyle { get; set; }

    public float MasterVolume => MasterLevel / (float)MaxLevel;
    public float AmbientVolume => AmbientLevel / (float)MaxLevel;
    public float UiVolume => UiLevel / (float)MaxLevel;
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
                    s.MusicStyle = Math.Clamp(s.MusicStyle, 0, 6);
                    s.MasterLevel = Math.Clamp(s.MasterLevel, 0, MaxLevel);
                    s.AmbientLevel = Math.Clamp(s.AmbientLevel, 0, MaxLevel);
                    s.UiLevel = Math.Clamp(s.UiLevel, 0, MaxLevel);
                    s.Brightness = Math.Clamp(s.Brightness, 70, 150);
                    s.ShaderStrength = Math.Clamp(s.ShaderStrength, 0, MaxLevel);
                    s.NightLight = Math.Clamp(s.NightLight, 0, 2);
                    if (s.FrameCap is not (0 or 30 or 60 or 120)) s.FrameCap = 60;
                    s.Shake = Math.Clamp(s.Shake, 0, 2);
                    s.Particles = Math.Clamp(s.Particles, 0, 1);
                    s.Camera = Math.Clamp(s.Camera, 0, 2);
                    s.MicSensitivity = Math.Clamp(s.MicSensitivity, 1, MaxLevel);
                    s.VoiceLevel = Math.Clamp(s.VoiceLevel, 0, MaxLevel);
                    s.MicColor = Math.Clamp(s.MicColor, 0, 6);
                    s.MicDevice ??= "";
                    s.Mountains = Math.Clamp(s.Mountains, 0, MaxLevel);
                    s.MountainSize = Math.Clamp(s.MountainSize, 0, MountainSizes.Length - 1);
                    s.MountainDistance = Math.Clamp(s.MountainDistance, 0, DistanceNames.Length - 1);
                    s.SunSize = Math.Clamp(s.SunSize, 0, SkySizeNames.Length - 1);
                    s.MoonSize = Math.Clamp(s.MoonSize, 0, SkySizeNames.Length - 1);
                    s.SkyPath = Math.Clamp(s.SkyPath, 0, SkyPathNames.Length - 1);
                    s.SkyDistance = Math.Clamp(s.SkyDistance, 0, DistanceNames.Length - 1);
                    s.SkyGlow = Math.Clamp(s.SkyGlow, 0, MaxLevel);
                    s.BushJelly = Math.Clamp(s.BushJelly, 0, MaxLevel);
                    s.NameColor = Math.Clamp(s.NameColor, 0, 13);
                    s.ChatSize = Math.Clamp(s.ChatSize, 0, ChatSizes.Length - 1);
                    s.ChatWidth = Math.Clamp(s.ChatWidth, 0, ChatWidths.Length - 1);
                    s.ChatLines = Math.Clamp(s.ChatLines, MinChatLines, MaxChatLines);
                    s.ChatStay = Math.Clamp(s.ChatStay, 0, ChatStays.Length - 1);
                    s.ChatBacking = Math.Clamp(s.ChatBacking, 0, 2);
                    s.Vignette = Math.Clamp(s.Vignette, 0, MaxLevel);
                    s.VignetteReach = Math.Clamp(s.VignetteReach, 0, MaxLevel);
                    s.VignetteBlur = Math.Clamp(s.VignetteBlur, 0, MaxLevel);
                    s.VignetteFog = Math.Clamp(s.VignetteFog, 0, MaxLevel);
                    s.VignetteColor = Math.Clamp(s.VignetteColor, 0, Play.Vignette.Colors.Length - 1);
                    s.PicturesSeen ??= new();
                    s.TitlePicture ??= "";
                    s.PadButtons ??= new();
                    s.PadPictures = Math.Clamp(s.PadPictures, 0, PadPictureNames.Length - 1);
                    s.PadShake = Math.Clamp(s.PadShake, 0, MaxLevel);
                    s.PadDeadZone = Math.Clamp(s.PadDeadZone, 0, MaxLevel);
                    s.PadPointer = Math.Clamp(s.PadPointer, 0, MaxLevel);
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
        if (NoSave) return;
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
