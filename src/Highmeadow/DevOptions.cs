using Highmeadow.Core;

namespace Highmeadow;

/// <summary>
/// Command-line switches for development: take a screenshot of a chosen moment and exit,
/// or dump all sprites. None of them touch the player's save file.
/// </summary>
public sealed class DevOptions
{
    public string? ShotPath;
    public string? SheetPath;
    public int Frames = 120;
    /// <summary>--film EVERYxSHOTS: from --frames on, a numbered shot every so many frames, to look at something moving (and all of them small on NAME_sheet.png).</summary>
    public (int Every, int Shots) Film = (1, 1);
    /// <summary>A part of the picture to save enlarged: x, y, width, height and how many times bigger.</summary>
    public int[]? Cut { get; set; }
    public string? SheetOnly;
    public string Scene = "title";
    public float? Hour;
    public Season? Season;
    public Weather? Weather;
    public int? Day;
    /// <summary>--shops N: how far every villager's shop has come (1 to 5); N:new has them open again that morning.</summary>
    public string? Shops;
    public string? Menu;
    /// <summary>Settings to try in a screenshot, as Name=number pairs split by commas (e.g. MountainSize=5,MoonSize=2).</summary>
    public string? Set;
    /// <summary>--world FILE: a copy of a saved world to look at instead of the test one (it's never written to).</summary>
    public string? WorldFile;
    public (int X, int Y)? Pos;
    /// <summary>Where the mouse sits in the view during a screenshot, for hover effects.</summary>
    public (int X, int Y)? MousePos;
    public int? Facing;
    public bool Demo;
    public bool Silent;
    public string? HoldItem;
    public bool Bot;
    /// <summary>--botonly PART: only this part of the bot's run ("days", "shops", "friends", "talks", "quests", "fights", "brews", "ruins", "bosses", "victories", "growth", "pad", "ranks", "powers", "works", "girls", "music", "homestead", "guide", "stables", "summons", or "summons:1/2" for every other boss), to try one thing quickly or to run them side by side.</summary>
    public string? BotOnly;
    /// <summary>--botpics FOLDER: the bot leaves pictures of some of its stops there.</summary>
    public string? BotPics;
    public string? IconPath;
    /// <summary>--installer-art folder: paints the installers' pictures there and quits.</summary>
    public string? InstallerArt;
    /// <summary>--host CODE: the test world opens to friends at once, asking for that code.</summary>
    public string? HostCode;
    /// <summary>--join CODE: joins a friend's world straight away (with --name).</summary>
    public string? JoinCode;
    public string? Name;
    /// <summary>--login NAME:PASSWORD signs in for this run only; --owner pretends to be the owner (screenshots).</summary>
    public string? Login;
    public bool Owner;
    /// <summary>--admintest: the owner hosting runs a few Admin commands on the first friend to arrive.</summary>
    public bool AdminTest;
    /// <summary>--summontest: a friend makes a summoning item, lifts it up and beats its boss; both games print what they saw.</summary>
    public bool SummonTest;
    /// <summary>--shoptest FOLDER: two games meet in the bakery; both print what they saw and leave pictures in the folder.</summary>
    public string? ShopTest;

    /// <summary>Play through the start of the game, a day and a night by itself, leaving pictures here (see <see cref="Walkthrough"/>).</summary>
    public string? Walk;
    /// <summary>--voice: a test run opens the mic too (playing together).</summary>
    public bool Voice;
    /// <summary>--voicetone: like --voice, with a hummed tone in place of the microphone.</summary>
    public bool VoiceTone;
    /// <summary>--seconds N: the screenshot waits this long (real time), for multiplayer tests.</summary>
    public float ShotSeconds;
    /// <summary>--pad xbox|playstation|nintendo|other: as if this controller were the one that's used.</summary>
    public string? Pad;
    public bool Farm, Merchant, Inside, Dragon, Slimes, Monsters, Flat;
    /// <summary>The shader pack to test (1 to 4), or -1 for the one in Settings.</summary>
    public int Pack = -1;
    public int Strength = -1;
    /// <summary>Where on the VS card the "bossintro" look starts, in seconds.</summary>
    public float VsAt = 1.2f;
    /// <summary>--vsfriends N: made-up friends beside the farmer on the VS screen.</summary>
    public int VsFriends;
    /// <summary>Health to start with, for a look at the hearts.</summary>
    public int? Health;
    public string? Zoom;
    public int Perf;
    /// <summary>How long a frame may take before --hitches prints it (--hitchms).</summary>
    public double HitchMs = 45;
    /// <summary>Print every frame that takes too long, with what it spent the time on (--hitches).</summary>
    public bool Hitches;
    /// <summary>--gl-setdata: upload textures through MonoGame's SetData (which waits for the graphics card), to compare.</summary>
    public bool GlSetData;
    /// <summary>For a screenshot: put the minimap in this corner (0 top left .. 3 bottom right), without saving it.</summary>
    public int? MinimapCorner;
    public string? MapPath;
    public int MapSeed = 1;
    public int MapGrow;
    public Highmeadow.Core.BiomeSize Lands;

    public bool IsShot => ShotPath != null;

    /// <summary>An option that doesn't exist: the game doesn't start with one, or a slip of the pen would open the player's own worlds.</summary>
    public string? Unknown { get; private set; }

    public static DevOptions Parse(string[] args)
    {
        var o = new DevOptions();
        bool sound = false;
        for (int i = 0; i < args.Length; i++)
        {
            string Next() => i + 1 < args.Length ? args[++i] : "";
            switch (args[i])
            {
                case "--shot": o.ShotPath = Next(); o.Silent = true; break;
                case "--sheet": o.SheetPath = Next(); o.Silent = true; break;
                case "--only": o.SheetOnly = Next(); break;
                case "--frames": o.Frames = int.Parse(Next()); break;
                case "--film":
                    var fl = Next().Split('x');
                    o.Film = (Math.Max(1, int.Parse(fl[0])), Math.Max(1, int.Parse(fl[1])));
                    break;
                case "--cut": // X:Y:W:H:SCALE: this part of the picture, enlarged (NAME_cut.png; with --film, on the sheet instead of the whole view)
                    o.Cut = Next().Split(',', ':').Select(int.Parse).ToArray();
                    break;
                case "--scene": o.Scene = Next(); break;
                case "--hour": o.Hour = float.Parse(Next(), System.Globalization.CultureInfo.InvariantCulture); break;
                case "--season": o.Season = Enum.Parse<Season>(Next(), ignoreCase: true); break;
                case "--weather": o.Weather = Enum.Parse<Weather>(Next(), ignoreCase: true); break;
                case "--day": o.Day = int.Parse(Next()); break;
                case "--shops": o.Shops = Next(); break;
                case "--menu": o.Menu = Next(); break;
                case "--set": o.Set = Next(); break;
                case "--world": o.WorldFile = Next(); break;
                case "--pos":
                    var p = Next().Split(',');
                    o.Pos = (int.Parse(p[0]), int.Parse(p[1]));
                    break;
                case "--mouse":
                    var mp = Next().Split(',');
                    o.MousePos = (int.Parse(mp[0]), int.Parse(mp[1]));
                    break;
                case "--face": o.Facing = int.Parse(Next()); break;
                case "--demo": o.Demo = true; break;
                case "--silent": o.Silent = true; break;
                case "--hold": o.HoldItem = Next(); break;
                case "--bot": o.Bot = true; o.Silent = true; break;
                case "--botonly": o.Bot = true; o.Silent = true; o.BotOnly = Next(); break;
                case "--botpics": o.BotPics = Next(); break;
                case "--icon": o.IconPath = Next(); o.Silent = true; break;
                case "--installer-art": o.InstallerArt = Next(); o.Silent = true; break;
                case "--host": o.HostCode = Next(); break;
                case "--join": o.JoinCode = Next(); o.Scene = "join"; break;
                case "--name": o.Name = Next(); break;
                case "--login": o.Login = Next(); break;
                case "--owner": o.Owner = true; break;
                case "--admintest": o.AdminTest = true; break;
                case "--summontest": o.SummonTest = true; break;
                case "--shoptest": o.ShopTest = Next(); o.Silent = true; break;
                case "--walk": o.Walk = Next(); o.Silent = true; break;
                case "--voice": o.Voice = true; break;
                case "--voicetone": o.Voice = true; o.VoiceTone = true; break;
                case "--seconds": o.ShotSeconds = float.Parse(Next(), System.Globalization.CultureInfo.InvariantCulture); break;
                case "--pad": o.Pad = Next(); break;
                case "--farm": o.Farm = true; break;
                case "--merchant": o.Merchant = true; break;
                case "--inside": o.Inside = true; break;
                case "--flat": o.Flat = true; break;
                case "--pack": o.Pack = int.Parse(Next()); break;
                case "--strength": o.Strength = int.Parse(Next()); break;
                case "--vsfriends": o.VsFriends = int.Parse(Next()); break;
                case "--vsat": o.VsAt = float.Parse(Next(), System.Globalization.CultureInfo.InvariantCulture); break;
                case "--dragon": o.Dragon = true; break;
                case "--slimes": o.Slimes = true; break;
                case "--monsters": o.Monsters = true; break;
                case "--health": o.Health = int.Parse(Next()); break;
                case "--view": o.Zoom = Next(); break;
                case "--map": o.MapPath = Next(); o.Silent = true; break;
                case "--seed": o.MapSeed = int.Parse(Next()); break;
                case "--lands": o.Lands = Enum.Parse<Highmeadow.Core.BiomeSize>(Next(), true); break;
                case "--grow": o.MapGrow = int.Parse(Next()); break;
                case "--perf": o.Perf = int.Parse(Next()); o.Silent = true; break;
                case "--hitches": o.Hitches = true; break;
                case "--hitchms": o.HitchMs = double.Parse(Next(), System.Globalization.CultureInfo.InvariantCulture); break;
                case "--gl-setdata": o.GlSetData = true; break;
                case "--minimap": o.MinimapCorner = int.Parse(Next()); break;
                case "--sound": sound = true; break;
                default: if (args[i].StartsWith("--")) o.Unknown ??= args[i]; break;
            }
        }
        if (o.BotOnly == "music") o.Silent = false;   // (played for real, but with the volume at nothing)
        if (sound) o.Silent = false; // hear (and time) the sound in a perf or bot run
        return o;
    }
}
