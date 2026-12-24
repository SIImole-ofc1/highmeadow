using Highmeadow.Audio;
using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Play;

/// <summary>
/// Settings, in eight tabs: Sound (master, music, effects, ambience, menus), Screen (fullscreen, zoom,
/// brightness, night light, lighting, frame rate, shake, particles), Environment (the mountains, the sun
/// and moon, how bushes wobble), Game (night monsters, boss entrances,
/// hit pause, running, camera, pausing), Interface (minimap, clock, pointer, sparks, damage numbers), Controller (its buttons, sticks and how it shakes), Online (account, voice chat) and
/// Updates. Rows scroll smoothly with a bar down the side. Left and right change a row, Q and R (or a click)
/// change tab.
/// </summary>
public sealed class SettingsMenu
{
    /// <summary>One row: its name, what it shows, and what left, right and a click do.</summary>
    sealed class Opt
    {
        public string Label = "";
        public Func<string>? Value;
        public Func<int>? Level;
        public Action<int>? SetLevel;
        public Action<int>? Step;
        public Action? Act;
        public string Help = "";
        public Func<bool>? Enabled;
        /// <summary>The button of a controller this row is about: its picture stands before the name, which goes by the controller.</summary>
        public Pb? Button;
        public Func<string>? Named;
    }

    static readonly string[] TabNames = { "Sound", "Screen", "Environment", "Game", "Interface", "Controller", "Online", "Updates" };
    static readonly string[] StyleNames = { "Mixed", "Acoustic", "Orchestral", "Chiptune", "Lo-fi", "Dark fantasy", "Calm piano" };

    /// <summary>Open on the Updates tab (with the update button picked).</summary>
    public const int UpdateRow = -2;

    public const int EnvironmentTab = 2, ControllerTab = 5, OnlineTab = 6, UpdatesTab = 7;

    static Rectangle Box => Ui.Center(Math.Min(HighmeadowGame.ViewW - 14, 400), Math.Min(HighmeadowGame.ViewH - 18, 252));

    /// <summary>A tab: as wide as its name, the room left over shared out between them all.</summary>
    static Rectangle TabRect(int i)
    {
        var f = Gfx.Font;
        int n = TabNames.Length, total = 0;
        foreach (var name in TabNames) total += f.Measure(name) + 6;
        int extra = Math.Max(0, (Box.Width - 16 - total - (n - 1) * 2) / n);
        int x = Box.X + 8;
        for (int j = 0; j < i; j++) x += f.Measure(TabNames[j]) + 6 + extra + 2;
        return new Rectangle(x, Box.Y + 22, f.Measure(TabNames[i]) + 6 + extra, 14);
    }
    const int RowH = 15;
    static int ListTop => Box.Y + 42;
    static int Visible => Math.Max(3, (Box.Bottom - 40 - ListTop) / RowH);
    static Rectangle RowRect(int slot) => new(Box.X + 8, ListTop + slot * RowH, Box.Width - 24, RowH - 1);
    static Rectangle Track => new(Box.Right - 12, ListTop, 4, Visible * RowH - 1);
    static Rectangle BarCell(int y, int cell) => new(Box.X + 150 + cell * 8, y + 3, 6, 7);

    readonly HighmeadowGame _g;
    readonly bool _inGame;
    readonly List<Opt>[] _tabs;
    readonly Scroller _scroll = new();
    readonly AccountPanel _account;
    readonly MusicPanel _songs;
    int _tab, _sel;
    float _tabT = 1, _tabFrom;

    public SettingsMenu(HighmeadowGame g, bool inGame)
    {
        _g = g;
        _inGame = inGame;
        _account = new AccountPanel(g);
        _songs = new MusicPanel(g);
        _tabs = Build();
    }

    Settings S => _g.Settings;

    void Saved() { _g.SaveSettings(); }
    void Audio() { _g.ApplyAudioSettings(); Saved(); }
    void Misc() { _g.ApplyMiscSettings(); Saved(); }
    static string OnOff(bool b) => b ? "On" : "Off";
    static int Wrap(int v, int n) => ((v % n) + n) % n;

    Opt Volume(string label, Func<int> get, Action<int> set, string help) => new()
    {
        Label = label, Level = get, Help = help,
        SetLevel = v => { set(Math.Clamp(v, 0, Settings.MaxLevel)); Audio(); },
        Step = d => { set(Math.Clamp(get() + d, 0, Settings.MaxLevel)); Audio(); },
    };

    Opt Level(string label, Func<int> get, Action<int> set, string help) => new()
    {
        Label = label, Level = get, Help = help,
        SetLevel = v => { set(Math.Clamp(v, 0, Settings.MaxLevel)); Saved(); },
        Step = d => { set(Math.Clamp(get() + d, 0, Settings.MaxLevel)); Saved(); },
    };

    Opt Toggle(string label, Func<bool> get, Action<bool> set, Action after, string help) => new()
    {
        Label = label, Value = () => OnOff(get()), Help = help,
        Step = _ => { set(!get()); after(); },
    };

    Opt Choice(string label, string[] names, Func<int> get, Action<int> set, Action after, string help) => new()
    {
        Label = label, Value = () => "◄ " + names[Math.Clamp(get(), 0, names.Length - 1)] + " ►", Help = help,
        Step = d => { set(Wrap(get() + (d == 0 ? 1 : d), names.Length)); after(); },
    };

    /// <summary>Rows with more to explain than there's room for under the list.</summary>
    internal IEnumerable<string> TooLong() => _tabs.SelectMany((rows, t) => rows.Where(o => Gfx.Font.Wrap(o.Help, Box.Width - 28).Count > 2).Select(o => $"settings, {TabNames[t]}, {o.Label}: {o.Help}"));

    List<Opt>[] Build()
    {
        var sound = new List<Opt>
        {
            Volume("Master volume", () => S.MasterLevel, v => S.MasterLevel = v, "Everything the game plays, all together."),
            Volume("Music", () => S.MusicLevel, v => S.MusicLevel = v, "The songs of the valley."),
            Choice("Music style", StyleNames, () => S.MusicStyle, v => S.MusicStyle = v, Audio, "Which kind of music plays: a mix (everything but chiptune, dark fantasy most of all), or just one style."),
            new Opt
            {
                Label = "Song list", Help = "Every song in the game: pick one to play, pause it, or put it on repeat (J in a world).",
                Value = () => _g.Audio.NowPlaying is { } now ? "♪ " + now.Name : "Pick a song ►",
                Act = () => _songs.Open(),
            },
            Toggle("Repeat song", () => S.MusicRepeat, v => S.MusicRepeat = v, () => { _g.Audio.Repeat = S.MusicRepeat; Saved(); }, "Play the same song again when it ends, instead of moving on."),
            new Opt
            {
                Label = "Next song", Value = () => "►►", Help = "Fade out this song and let the valley choose another.",
                Act = () => _g.Audio.Skip(),
            },
            Volume("Sound effects", () => S.SoundLevel, v => S.SoundLevel = v, "Tools, footsteps, animals, monsters and more."),
            Volume("Ambient sounds", () => S.AmbientLevel, v => S.AmbientLevel = v, "Wind, rain, crickets and the air of the ruins."),
            Volume("Menu sounds", () => S.UiLevel, v => S.UiLevel = v, "The clicks and ticks of menus."),
            Toggle("Quiet in background", () => S.MuteUnfocused, v => S.MuteUnfocused = v, Saved, "Silence the game while another window is in front."),
        };
        var screen = new List<Opt>
        {
            new Opt { Label = "Fullscreen", Value = () => OnOff(_g.Fullscreen), Help = "Fill the whole screen, or play in a window (F11).",
                Step = _ => { _g.SetFullscreen(!_g.Fullscreen); S.Fullscreen = _g.Fullscreen; Saved(); } },
            new Opt
            {
                Label = "Zoom", Help = "How big each pixel is. Auto suits your screen.",
                Value = () => { var (_, _, auto) = _g.ZoomRange(); return "◄ " + (S.Zoom == 0 ? $"Auto ({auto}x)" : $"{S.Zoom}x") + " ►"; },
                Step = d =>
                {
                    var (min, max, _) = _g.ZoomRange();
                    var options = new List<int> { 0 };
                    for (int z = min; z <= max; z++) options.Add(z);
                    int at = Math.Max(0, options.IndexOf(S.Zoom));
                    S.Zoom = options[Wrap(at + (d == 0 ? 1 : d), options.Count)];
                    _g.ApplyZoom();
                    Saved();
                },
            },
            new Opt
            {
                Label = "Brightness", Help = "Brighten or darken the whole picture.",
                Value = () => $"◄ {S.Brightness}% ►",
                Step = d => { S.Brightness = d == 0 ? 100 : Math.Clamp(S.Brightness + d * 10, 70, 150); Saved(); },
            },
            Choice("Night light", new[] { "As painted", "Brighter", "Brightest" }, () => S.NightLight, v => S.NightLight = v, Saved, "How dark nights, rooms and ruins get."),
            new Opt
            {
                Label = "Shaders",
                Help = "TOPAZ: bright and warm. TOPAZ 2: bold colour, light shafts. LoTUS: soft drifting fog. LEVAxSHADERS: golden and cinematic.",
                Value = () => !WorldShader.Available ? "Simple (no shaders here)" : $"◄ {ShaderPacks.Names[S.Shaders ? Math.Clamp(S.ShaderPack, 1, ShaderPacks.Count) : 0]} ►",
                Enabled = () => WorldShader.Available,
                Step = d =>
                {
                    int n = ShaderPacks.Count + 1, cur = S.Shaders ? Math.Clamp(S.ShaderPack, 1, ShaderPacks.Count) : 0;
                    cur = (cur + (d < 0 ? n - 1 : 1)) % n;
                    S.Shaders = cur > 0;
                    if (cur > 0) S.ShaderPack = cur;
                    WorldShader.Enabled = S.Shaders;
                    WorldShader.Pack = S.ShaderPack;
                    Saved();
                },
            },
            new Opt
            {
                Label = "Shader strength", Help = "How strong the shader's light and colour are. The middle is the pack as designed; full is everything turned up.",
                Level = () => S.ShaderStrength, Enabled = () => WorldShader.Available && S.Shaders,
                SetLevel = v => { S.ShaderStrength = Math.Clamp(v, 0, Settings.MaxLevel); WorldShader.Strength = ShaderPacks.StrengthOf(S.ShaderStrength); Saved(); },
                Step = d => { S.ShaderStrength = Math.Clamp(S.ShaderStrength + d, 0, Settings.MaxLevel); WorldShader.Strength = ShaderPacks.StrengthOf(S.ShaderStrength); Saved(); },
            },
            Toggle("Sunbeams", () => S.Sunbeams, v => { S.Sunbeams = v; WorldShader.Sunbeams = v; }, Saved, "Shafts of sunlight through the air, with dust glittering in them (moonbeams at night)."),
            Level("Vignette", () => S.Vignette, v => S.Vignette = v, "Shades the edges of the picture. Empty turns it off."),
            Level("Vignette reach", () => S.VignetteReach, v => S.VignetteReach = v, "How far in from the edges the vignette comes."),
            new Opt
            {
                Label = "Vignette blur", Help = "How soft and blurry the edges go (needs shaders).",
                Level = () => S.VignetteBlur, Enabled = () => WorldShader.Available && S.Shaders,
                SetLevel = v => { S.VignetteBlur = Math.Clamp(v, 0, Settings.MaxLevel); Saved(); },
                Step = d => { S.VignetteBlur = Math.Clamp(S.VignetteBlur + d, 0, Settings.MaxLevel); Saved(); },
            },
            Level("Vignette fog", () => S.VignetteFog, v => S.VignetteFog = v, "Slow fog rolling in from the edges, in the vignette's colour."),
            Choice("Vignette colour", Vignette.Names, () => S.VignetteColor, v => S.VignetteColor = v, Saved, "The colour of the vignette and its fog."),
            Toggle("Vertical sync", () => S.VSync, v => S.VSync = v, () => { _g.ApplyVideoSettings(); Saved(); }, "Wait for the screen between frames: no tearing."),
            Choice("Frame rate", new[] { "30", "60", "120", "Unlimited" }, () => S.FrameCap switch { 30 => 0, 120 => 2, 0 => 3, _ => 1 },
                v => S.FrameCap = v switch { 0 => 30, 2 => 120, 3 => 0, _ => 60 }, () => { _g.ApplyVideoSettings(); Saved(); }, "Frames a second. More is smoother; fewer saves battery."),
            Toggle("Show frame rate", () => S.ShowFps, v => S.ShowFps = v, Saved, "A little counter in the corner."),
            Choice("Screen shake", new[] { "Off", "Gentle", "Full" }, () => S.Shake, v => S.Shake = v, Saved, "How much the screen shakes at big blows and falling trees."),
            Choice("Particles", new[] { "Fewer", "Normal" }, () => S.Particles, v => S.Particles = v, Saved, "Dust, chips, sparks and leaves."),
        };
        var environment = new List<Opt>
        {
            Level("Mountains", () => S.Mountains, v => S.Mountains = v, "How much of the mountains you see behind the valley. The far ranges fade first; empty hides them all."),
            Choice("Mountain size", Settings.MountainSizeNames, () => S.MountainSize, v => S.MountainSize = v, Saved, "How big the mountains stand over the valley."),
            Choice("Mountain distance", Settings.DistanceNames, () => S.MountainDistance, v => S.MountainDistance = v, Saved,
                "How far away the mountains are. Far ones sit lower and hazier and slide by slower; near ones loom."),
            Choice("Sun", Settings.SkySizeNames, () => S.SunSize, v => S.SunSize = v, Saved, "How big the sun is as it crosses the sky by day."),
            Choice("Moon", Settings.SkySizeNames, () => S.MoonSize, v => S.MoonSize = v, Saved, "How big the moon is as it crosses the sky at night."),
            Choice("Sun and moon path", Settings.SkyPathNames, () => S.SkyPath, v => S.SkyPath = v, Saved, "How high the sun and moon climb on their way across the sky."),
            Choice("Sun and moon distance", Settings.DistanceNames, () => S.SkyDistance, v => S.SkyDistance = v, Saved,
                "How far away the sun and moon are. Far away they're hazier and hardly move as you walk; near, they slide by."),
            Level("Sun and moon glow", () => S.SkyGlow, v => S.SkyGlow = v, "How much the sun and moon light up the sky round them. Empty: no halo at all."),
            Level("Bush wobble", () => S.BushJelly, v => S.BushJelly = v, "How much bushes wobble like jelly when someone walks through them. Empty: they stand still."),
        };
        var game = new List<Opt>
        {
            Toggle("Night monsters", () => S.NightCreatures, v => S.NightCreatures = v, Saved, "Slimes, gnomes and skeletons come out after dark."),
            Toggle("Boss entrances", () => S.BossIntros, v => S.BossIntros = v, Saved, "The VS card and FIGHT! when a boss wakes."),
            Toggle("Boss victories", () => S.BossVictories, v => S.BossVictories = v, Saved, "The world in ink, the burst, and the storybook's last page when a boss is beaten."),
            Toggle("Talk close-ups", () => S.TalkCloseUp, v => S.TalkCloseUp = v, Saved, "The camera closes in on whoever you're talking to, every time."),
            Toggle("Cutscenes", () => S.Cutscenes, v => S.Cutscenes = v, Saved, "Shopkeepers, merchants and the witch say who they are the first time you meet, and bosses make a speech."),
            Toggle("Welcome letter", () => S.WelcomeLetter, v => S.WelcomeLetter = v, Saved, "The letter on the cabin door when a new world starts."),
            Toggle("Hit pause", () => S.HitPause, v => S.HitPause = v, Saved, "A split-second freeze when a big blow lands."),
            Toggle("Always run", () => S.AlwaysRun, v => S.AlwaysRun = v, Misc, "Run without holding Shift (hold it to walk)."),
            Choice("Camera", new[] { "Snappy", "Smooth", "Floaty" }, () => S.Camera, v => S.Camera = v, Saved, "How the camera follows the farmer."),
            Toggle("Pause in background", () => S.PauseUnfocused, v => S.PauseUnfocused = v, Saved, "Stop the clock while another window is in front."),
            Choice("Behind the main menu", TitlePictures.Names, () => TitlePictures.Index(S.TitlePicture), v => S.TitlePicture = TitlePictures.Key(v), Saved, "The picture on the title screen. There's a page to choose it from there, too: Background."),
            Toggle("Short loading screens", () => S.ShortLoading, v => S.ShortLoading = v, Saved, "Move on as soon as loading is done."),
        };
        var ui = new List<Opt>
        {
            new Opt
            {
                Label = "Minimap", Help = "The small map of the valley, and which corner it sits in.",
                Value = () => "◄ " + (S.Minimap ? Minimap.PlaceNames[Math.Clamp(S.MinimapCorner, 0, Minimap.PlaceNames.Length - 1)] : "Off") + " ►",
                Step = d =>
                {
                    int n = Minimap.PlaceNames.Length + 1;
                    int at = S.Minimap ? Math.Clamp(S.MinimapCorner, 0, n - 2) + 1 : 0;
                    at = Wrap(at + (d == 0 ? 1 : d), n);
                    S.Minimap = at > 0;
                    if (at > 0) S.MinimapCorner = at - 1;
                    Saved();
                },
            },
            Toggle("Quest list", () => S.QuestList, v => S.QuestList = v, Saved, "What's still to do for up to three quests, at the right of the screen."),
            Toggle("24-hour clock", () => S.Clock24, v => S.Clock24 = v, Misc, "18:30 instead of 6:30 pm."),
            Toggle("Game pointer", () => S.CustomCursor, v => S.CustomCursor = v, Misc, "The white mitten pointer, or your computer's own."),
            Toggle("Click sparks", () => S.ClickSparks, v => S.ClickSparks = v, Saved, "A little burst of sparks where you click."),
            Toggle("Damage numbers", () => S.DamageNumbers, v => S.DamageNumbers = v, Saved, "Numbers that pop up when you hit something."),
            Toggle("Bar numbers", () => S.BarNumbers, v => S.BarNumbers = v, Saved, "How much energy and mana you have, as numbers under the bars."),
            Toggle("Health number", () => S.HealthNumber, v => S.HealthNumber = v, Saved, "Your health as a number under the hearts."),
            Choice("Experience bar", Hud.XpStyles, () => S.XpStyle, v => S.XpStyle = v, Saved, "The colour of the bar over the hotbar. Rainbow shimmers as it fills."),
            Choice("Energy bar", Hud.EnergyStyles, () => S.EnergyStyle, v => S.EnergyStyle = v, Saved, "The colour of the energy bar."),
        };
        void Pad() { _g.ApplyPadSettings(); Saved(); }
        var pad = new List<Opt>
        {
            new Opt
            {
                Label = "Controller", Value = () => Pads.Connected ? Pads.Name : "None yet: plug one in, or pair it",
                Help = "Xbox, PlayStation, Switch and nearly every other controller. Play goes on with whatever you touched last, so you can change over any time.",
                Step = _ => Pads.Rumble(0.6f, 0.6f, 0.35f),
            },
            Choice("Button pictures", Settings.PadPictureNames, () => S.PadPictures, v => S.PadPictures = v, Pad, "Whose signs stand for the buttons, here and everywhere else in the game."),
            new Opt
            {
                Label = "Shaking", Level = () => S.PadShake, Help = "How hard the controller shakes when you're hit, when the ground trembles and when a fish bites. Empty: never.",
                SetLevel = v => { S.PadShake = Math.Clamp(v, 0, Settings.MaxLevel); Pad(); Pads.Rumble(0.7f, 0.7f, 0.3f); },
                Step = d => { S.PadShake = Math.Clamp(S.PadShake + d, 0, Settings.MaxLevel); Pad(); Pads.Rumble(0.7f, 0.7f, 0.3f); },
            },
            new Opt
            {
                Label = "Stick rest", Level = () => S.PadDeadZone, Help = "How far a stick moves before it counts. More, if your farmer walks off by themself.",
                SetLevel = v => { S.PadDeadZone = Math.Clamp(v, 0, Settings.MaxLevel); Pad(); },
                Step = d => { S.PadDeadZone = Math.Clamp(S.PadDeadZone + d, 0, Settings.MaxLevel); Pad(); },
            },
            new Opt
            {
                Label = "Pointer speed", Level = () => S.PadPointer, Help = "How fast the right stick moves the pointer over a page. A clicks with it, X is the right button.",
                SetLevel = v => { S.PadPointer = Math.Clamp(v, 0, Settings.MaxLevel); Pad(); },
                Step = d => { S.PadPointer = Math.Clamp(S.PadPointer + d, 0, Settings.MaxLevel); Pad(); },
            },
            Toggle("Swap yes and back", () => S.PadSwapYes, v => S.PadSwapYes = v, Pad, "On pages the right-hand button says yes and the lower one goes back."),
            Toggle("Cross walks", () => S.PadCrossWalks, v => S.PadCrossWalks = v, Pad, "The cross walks like the left stick, instead of having jobs of its own (always so on a controller without sticks)."),
        };
        for (int i = 0; i < PadMap.World.Length; i++)
        {
            int b = i;
            pad.Add(new Opt
            {
                Named = b < (int)Pb.LB ? () => PadMap.Said((Pb)b) is { Length: 1 } l ? "Button " + l : PadMap.Said((Pb)b) : null,
                Label = b switch { (int)Pb.Up => "Cross up", (int)Pb.Down => "Cross down", (int)Pb.Left => "Cross left", (int)Pb.Right => "Cross right", (int)Pb.LS => "Left stick, pressed", (int)Pb.RS => "Right stick, pressed", (int)Pb.LB => "Left shoulder", (int)Pb.RB => "Right shoulder", (int)Pb.LT => "Left trigger", (int)Pb.RT => "Right trigger", _ => "Button" },
                Button = (Pb)b, Value = () => "◄ " + PadMap.Name(PadMap.World[b]) + " ►",
                Help = "What this button does out in the valley. On pages it's always the same, and stands along the lower edge.",
                Enabled = () => b < (int)Pb.Up || !PadMap.Walks,
                Step = d =>
                {
                    S.PadButtons = PadMap.World.Select(x => (int)x).ToList();
                    S.PadButtons[b] = Wrap(S.PadButtons[b] + (d == 0 ? 1 : d), PadMap.Acts.Length);
                    Pad();
                },
            });
        }
        pad.Add(new Opt { Label = "Buttons as they were", Value = () => S.PadButtons.Count == 0 ? "They are" : "Put them back", Act = () => { S.PadButtons = new(); Pad(); }, Help = "Every button does what it did at first." });
        var account = new List<Opt>
        {
            new Opt
            {
                Label = "Account", Help = "Sign in to play together: your name stays yours. Playing alone needs no account.",
                Value = () => S.SignedIn ? S.AccountName + (S.AccountOwner ? "  (owner)" : "") : "Sign in or make one",
                Act = () => _account.Open(),
            },
            new Opt
            {
                Label = "Password", Help = "Change your password. Other computers signed in to your account are signed out.",
                Value = () => S.SignedIn ? "Change it" : "-", Enabled = () => S.SignedIn,
                Act = () => _account.Open(),
            },
            Toggle("Voice chat", () => S.VoiceChat, v => S.VoiceChat = v, Saved, "Talk with your mic while playing together, and hear the others. N mutes your mic."),
            Choice("Talk", new[] { "When I speak", "Hold V to talk" }, () => S.PushToTalk ? 1 : 0, v => S.PushToTalk = v == 1, Saved,
                "When I speak: the mic sends whenever it hears your voice (holding V sends even a whisper). Hold V: only while the key is down."),
            new Opt
            {
                Label = "Microphone", Help = "Which microphone your voice comes from. Default follows your computer's own choice.",
                Value = () => "◄ " + (S.MicDevice.Length == 0 ? "Default" : VoiceChat.ShortName(S.MicDevice)) + " ►",
                Step = d =>
                {
                    var names = VoiceChat.Microphones();
                    names.Insert(0, "");
                    if (!names.Contains(S.MicDevice)) names.Add(S.MicDevice); // picked before, unplugged now
                    int at = Math.Max(0, names.IndexOf(S.MicDevice));
                    S.MicDevice = names[Wrap(at + (d == 0 ? 1 : d), names.Count)];
                    Saved();
                },
            },
            Volume("Mic sensitivity", () => S.MicSensitivity, v => S.MicSensitivity = Math.Max(1, v), "Higher hears a quiet voice; lower ignores a noisy room. The mic's dots show what it hears."),
            Volume("Voices", () => S.VoiceLevel, v => S.VoiceLevel = v, "How loud the others are."),
            Choice("Mic colour", MicIcon.ColorNames, () => S.MicColor, v => S.MicColor = v, Saved, "The colour of the mic in the bottom-left corner."),
            new Opt
            {
                Label = "Name colour", Help = "The colour of your name in the chat and over your head. Gold belongs to the owner, and shines.",
                Value = () => S.AccountOwner ? "Gold, shining (owner)" : "◄ " + NameColors.Names[NameColors.Clamp(S.NameColor)] + " ►",
                Enabled = () => !S.AccountOwner,
                Step = d => { S.NameColor = Wrap(S.NameColor + (d == 0 ? 1 : d), NameColors.Count); Saved(); },
            },
            new Opt
            {
                Label = "Chat size", Help = "How big the chat's letters and heads are.",
                Value = () => "◄ " + Settings.ChatSizes[S.ChatSize] + "% ►",
                Step = d => { S.ChatSize = Math.Clamp(S.ChatSize + (d == 0 ? 1 : d), 0, Settings.ChatSizes.Length - 1); Saved(); },
            },
            Choice("Chat width", Settings.ChatWidthNames, () => S.ChatWidth, v => S.ChatWidth = v, Saved, "How far across the screen a message runs before it wraps."),
            new Opt
            {
                Label = "Chat lines", Help = "How many messages show at once.",
                Value = () => "◄ " + S.ChatLines + " ►",
                Step = d => { S.ChatLines = Math.Clamp(S.ChatLines + (d == 0 ? 1 : d), Settings.MinChatLines, Settings.MaxChatLines); Saved(); },
            },
            Choice("Chat fades after", Settings.ChatStayNames, () => S.ChatStay, v => S.ChatStay = v, Saved, "How long a message stays before it fades away. Opening the chat (T) shows them all again."),
            Choice("Chat backing", new[] { "Off", "Soft", "Dark" }, () => S.ChatBacking, v => S.ChatBacking = v, Saved, "A dark plate behind each message, so it reads on bright ground."),
            Toggle("Chat heads", () => S.ChatHeads, v => S.ChatHeads = v, Saved, "Each farmer's head beside what they said."),
        };
        var updates = new List<Opt>
        {
            new Opt { Label = "Updates", Value = () => UpdateLabel(_g.Updater), Act = UpdateAction, Help = "Look for a new version, and install it." },
        };
        return new[] { sound, screen, environment, game, ui, pad, account, updates };
    }

    List<Opt> Rows => _tabs[_tab];

    public void Open(int selected = 0)
    {
        _tab = selected == UpdateRow ? UpdatesTab : 0;
        _sel = 0;
        _scroll.Reset();
        _tabT = 1;
    }

    /// <summary>For screenshots: the Account tab, with its window open or not.</summary>
    /// <summary>For a screenshot: open on one tab.</summary>
    public void DevTab(int tab, int row = 0)
    {
        _tab = tab;
        _sel = row;
        _scroll.Show(_sel, Visible, Rows.Count);
    }

    /// <summary>Opens the song list (from the Sound tab).</summary>
    /// <summary>What a controller's buttons do here: the songs have a page of their own.</summary>
    public PadPage Pad => _songs.IsOpen ? MusicPanel.Pad : PadPage.Menu;

    public void OpenSongs() { _tab = 0; _songs.Open(); }

    public void DevAccount(bool open)
    {
        _tab = OnlineTab;
        if (open) _account.Open();
    }

    void SwitchTab(int t)
    {
        t = Wrap(t, _tabs.Length);
        if (t == _tab) return;
        _tabFrom = t > _tab ? 1 : -1;
        _tab = t;
        _sel = 0;
        _scroll.Reset();
        _tabT = 0;
        Sfx("select");
    }

    void Sfx(string name) => _g.Audio.Play(name);

    /// <summary>Returns false when the menu is closed.</summary>
    public bool Update(float dt)
    {
        var input = _g.Input;
        _tabT = Math.Min(1, _tabT + dt * 6);
        if (_account.IsOpen)
        {
            _account.Update(dt);
            return true;
        }
        if (_songs.IsOpen)
        {
            _songs.Update(dt);
            return true;
        }
        if (input.Cancel || input.RightPressed)
        {
            Sfx("menu");
            return false;
        }
        if (input.Pressed(Microsoft.Xna.Framework.Input.Keys.Q) || input.Pressed(Microsoft.Xna.Framework.Input.Keys.PageUp)) SwitchTab(_tab - 1);
        if (input.Pressed(Microsoft.Xna.Framework.Input.Keys.R) || input.Pressed(Microsoft.Xna.Framework.Input.Keys.Tab) || input.Pressed(Microsoft.Xna.Framework.Input.Keys.PageDown)) SwitchTab(_tab + 1);
        for (int i = 0; i < _tabs.Length; i++)
            if (input.LeftPressed && input.MouseInView && TabRect(i).Contains(input.Mouse)) SwitchTab(i);

        int count = Rows.Count;
        if (input.MenuUp) { _sel = Wrap(_sel - 1, count); Sfx("select"); _scroll.Show(_sel, Visible, count); }
        if (input.MenuDown) { _sel = Wrap(_sel + 1, count); Sfx("select"); _scroll.Show(_sel, Visible, count); }
        if (input.Wheel != 0 && input.MouseInView && Box.Contains(input.Mouse)) _scroll.First -= input.Wheel;
        _scroll.Update(dt, input, Track, Visible, count);

        bool click = false;
        if (!_scroll.Dragging)
            for (int i = 0; i < count; i++)
            {
                if (_scroll.Fade(i, Visible) < 0.6f) continue;
                var r = RowRect((int)MathF.Round(_scroll.Slot(i)));
                if (!input.MouseInView || !r.Contains(input.Mouse)) continue;
                if (input.MouseIdle < 0.1f && _sel != i) { _sel = i; Sfx("select"); }
                if (input.LeftPressed) click = true;
            }

        _sel = Math.Clamp(_sel, 0, count - 1);
        var o = Rows[_sel];
        if (o.Enabled != null && !o.Enabled()) return true;
        int step = (input.MenuRight ? 1 : 0) - (input.MenuLeft ? 1 : 0);
        if (o.Level != null)
        {
            if (step != 0) { o.Step!(step); Sfx("select"); }
            if (click)
            {
                int y = RowRect((int)MathF.Round(_scroll.Slot(_sel))).Y;
                int level = o.Level();
                for (int c = 0; c < Settings.MaxLevel; c++)
                    if (new Rectangle(BarCell(y, c).X - 1, y, 8, 14).Contains(input.Mouse))
                    {
                        o.SetLevel!(level == c + 1 && c == 0 ? 0 : c + 1);
                        Sfx("select");
                    }
            }
        }
        else if (o.Act != null)
        {
            if (click || input.Confirm || input.InteractPressed || step > 0) { Sfx("menu"); o.Act(); }
        }
        else if (o.Step != null)
        {
            if (step != 0) { o.Step(step); Sfx("select"); }
            else if (click || input.Confirm || input.InteractPressed) { o.Step(0); Sfx("menu"); }
        }
        return true;
    }

    void UpdateAction()
    {
        var u = _g.Updater;
        switch (u.Stage)
        {
            case UpdateStage.Idle:
            case UpdateStage.UpToDate:
            case UpdateStage.Failed:
                Sfx("menu");
                u.Check();
                break;
            case UpdateStage.Available:
                Sfx("coin");
                u.Install();
                break;
        }
    }

    string UpdateLabel(Updater u) => u.Stage switch
    {
        UpdateStage.Checking => "Checking...",
        UpdateStage.Available => $"Install version {Updater.VersionText(u.Latest!.Version)}",
        UpdateStage.Downloading => $"Downloading... {(int)(u.Progress * 100)}%",
        UpdateStage.Installing => "Unpacking...",
        UpdateStage.Restarting => "Restarting...",
        UpdateStage.Failed => "Try again",
        _ => "Check for updates",
    };

    readonly NoticeBoard _board = new("Settings");

    /// <summary>Has its board painted ahead, for when it's opened.</summary>
    public static void GetReady()
    {
        NoticeBoard.GetReady("Settings", Box);
        MusicPanel.GetReady();
    }

    public void Draw(SpriteBatch sb, float time)
    {
        _board.Hang(sb, Box, () => DrawPage(sb, time));
        if (_account.IsOpen) _account.Draw(sb, time);
        else if (_songs.IsOpen) _songs.Draw(sb, time, over: true);
    }

    void DrawPage(SpriteBatch sb, float time)
    {
        var f = Gfx.Font;
        var u = _g.Updater;
        var box = Box;

        // The tabs.
        for (int i = 0; i < _tabs.Length; i++)
        {
            var r = TabRect(i);
            bool on = i == _tab;
            bool hover = _g.Input.MouseInView && r.Contains(_g.Input.Mouse);
            // Folder tabs: rounded tops, the open one lit gold along its top edge.
            var face = on ? Hex(0xD9A441) : hover ? Ui.Highlight : Hex(0xD8C39A);
            sb.Fill(new Rectangle(r.X + 1, r.Y, r.Width - 2, r.Height), face);
            sb.Fill(new Rectangle(r.X, r.Y + 1, r.Width, r.Height - 1), face);
            sb.Fill(new Rectangle(r.X + 1, r.Y, r.Width - 2, 1), on ? Hex(0xF6D47A) : Hex(0xE8D8B4));
            sb.Fill(new Rectangle(r.X, r.Y + 1, 1, r.Height - 1), on ? Hex(0xB07A30) : Hex(0xB89C70));
            sb.Fill(new Rectangle(r.Right - 1, r.Y + 1, 1, r.Height - 1), on ? Hex(0xB07A30) : Hex(0xB89C70));
            if (on) sb.Fill(new Rectangle(r.X, r.Bottom - 1, r.Width, 1), Hex(0xA8723F));
            else sb.Fill(new Rectangle(r.X, r.Bottom - 1, r.Width, 1), Hex(0xB89C70));
            f.Draw(sb, TabNames[i], new Vector2(r.Center.X - f.Measure(TabNames[i]) / 2, r.Y + 3), on ? Gfx.TextDark : Gfx.TextMid);
        }

        // The rows, gliding as they scroll, sliding in from the side when the tab changes.
        float slide = (1 - _tabT) * (1 - _tabT) * 30 * _tabFrom;
        var rows = Rows;
        for (int i = 0; i < rows.Count; i++)
        {
            float a = _scroll.Fade(i, Visible) * (0.3f + 0.7f * _tabT);
            if (a <= 0) continue;
            var o = rows[i];
            var r = RowRect(0);
            r.Y = ListTop + (int)MathF.Round(_scroll.Slot(i) * RowH);
            r.X += (int)slide;
            bool sel = i == _sel;
            bool enabled = o.Enabled?.Invoke() ?? true;
            // Every other row a shade darker, like lines in a ledger.
            if (i % 2 == 1) sb.Fill(r, Hex(0xE2CDA0) * (0.35f * a));
            if (sel)
            {
                sb.Fill(r, Ui.Highlight * a);
                f.Draw(sb, "►", new Vector2(r.X + 3 + MathF.Round(MathF.Sin(time * 8)), r.Y + 3), Hex(0xD9502F) * a);
            }
            var text = (sel ? Gfx.TextDark : Gfx.TextMid) * a;
            if (o.Button is { } pb) PadSigns.Draw(sb, new Vector2(r.X + 14, r.Y + 2), (int)pb, a);
            f.Draw(sb, o.Named?.Invoke() ?? o.Label, new Vector2(r.X + (o.Button != null ? 32 : 14), r.Y + 3), text);
            var value = new Vector2(box.X + 150 + (int)slide, r.Y + 3);
            if (o.Level != null) DrawBar(sb, r.Y, o.Level(), a, (int)slide);
            else if (o.Value != null)
            {
                string full = o.Value(), shown = full;
                for (int cut = full.Length; cut > 4 && f.Measure(shown) > r.Right - 4 - value.X; cut--) shown = full[..cut] + "..";
                var col = !enabled ? Ui.Muted * a : o.Act != null && u.Stage == UpdateStage.Available ? Hex(0x3F8236) * a : text;
                f.Draw(sb, shown, value, col);
            }
        }
        _scroll.DrawBar(sb, Track, Visible, rows.Count);

        // What the picked row does.
        int y = ListTop + Visible * RowH + 2;
        Ui.Rule(sb, box.X + 8, y, box.Width - 16);
        y += 5;
        int x = box.X + 14, width = box.Width - 28;
        var help = f.Wrap(rows[Math.Clamp(_sel, 0, rows.Count - 1)].Help, width);
        for (int i = 0; i < help.Count; i++) f.Draw(sb, help[i], new Vector2(x, y + (help.Count > 2 ? i * 9 - 1 : i * 10)), Gfx.TextMid);

        if (_tab == UpdatesTab) DrawUpdates(sb, u, x, ListTop + 2 * RowH + 2, width);
        Ui.Hints(sb, box.Right - 10, box.Bottom - 6, ("Q/R", "tab"), ("◄►", "change"), ("Esc", "back"));
    }

    void DrawUpdates(SpriteBatch sb, Updater u, int x, int y, int width)
    {
        var f = Gfx.Font;
        f.Draw(sb, $"Highmeadow {Updater.VersionText(Updater.CurrentVersion)}", new Vector2(x, y), Ui.Muted);
        y += 13;
        if (u.Stage is UpdateStage.Downloading or UpdateStage.Installing)
        {
            var bar = new Rectangle(x, y + 1, width, 6);
            sb.Fill(bar, Hex(0xC9AE7C));
            sb.Fill(new Rectangle(bar.X, bar.Y, (int)(bar.Width * u.Progress), bar.Height), Hex(0x6DBE4A));
            y += 12;
        }
        var lines = new List<(string Text, Color Color)>();
        if (u.Message.Length > 0)
            lines.Add((u.Message, u.Stage == UpdateStage.Failed ? Hex(0xB5452F) : Gfx.TextDark));
        if (u.Stage == UpdateStage.Available && u.Latest is { } latest)
        {
            var notes = ReleaseFeed.NoteLines(latest.Notes, 4);
            if (notes.Count > 0)
            {
                lines.Add(("What's new:", Gfx.TextMid));
                foreach (var n in notes) lines.Add(("· " + n, Gfx.TextMid));
            }
            if (_inGame) lines.Add(("Installing restarts the game. Today isn't saved until you sleep.", Hex(0xB5452F)));
        }
        else if (u.Stage == UpdateStage.Idle) lines.Add(("New versions are published on GitHub.", Gfx.TextMid));
        int maxY = ListTop + Visible * RowH - 10;
        foreach (var (t, c) in lines)
            foreach (var l in f.Wrap(t, width))
            {
                if (y > maxY) return;
                f.Draw(sb, l, new Vector2(x, y), c);
                y += 10;
            }
    }

    void DrawBar(SpriteBatch sb, int y, int level, float a, int dx)
    {
        for (int c = 0; c < Settings.MaxLevel; c++)
        {
            var cell = BarCell(y, c);
            cell.X += dx;
            bool on = c < level;
            sb.Fill(cell, (on ? Hex(0xD9A441) : Hex(0xD8C39A)) * a);
            sb.Fill(new Rectangle(cell.X, cell.Bottom - 1, cell.Width, 1), (on ? Hex(0xA8723F) : Hex(0xC9AE7C)) * a);
        }
        Gfx.Font.Draw(sb, level == 0 ? "off" : (level * 10) + "%", new Vector2(BarCell(y, 9).Right + 6 + dx, y + 3), Ui.Muted * a);
    }
}
