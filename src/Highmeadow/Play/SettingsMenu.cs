using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Play;

/// <summary>Volume, fullscreen, zoom, lighting, night creatures, the minimap, and checking for a new version of the game.</summary>
public sealed class SettingsMenu
{
    enum Row { Music, Style, Track, Sound, Fullscreen, Zoom, Lighting, Creatures, Minimap, Update, Back }

    static Rectangle Box => Ui.Center(280, 262);
    const int RowCount = 11;

    /// <summary>The row with the button that checks for and installs a new version.</summary>
    public const int UpdateRow = (int)Row.Update;

    static readonly string[] StyleNames = { "Mixed", "Acoustic", "Orchestral", "Chiptune", "Lo-fi" };

    readonly HighmeadowGame _g;
    readonly bool _inGame;
    int _sel;

    public SettingsMenu(HighmeadowGame g, bool inGame)
    {
        _g = g;
        _inGame = inGame;
    }

    public void Open(int selected = 0) => _sel = selected;

    static Rectangle RowRect(int i) => new(Box.X + 8, Box.Y + 25 + i * 15, Box.Width - 16, 14);

    static Rectangle BarCell(int row, int cell) => new(Box.X + 128 + cell * 8, RowRect(row).Y + 3, 6, 7);

    void Sfx(string name) => _g.Audio.Play(name);

    /// <summary>Returns false when the menu is closed.</summary>
    public bool Update(float dt)
    {
        var input = _g.Input;
        if (input.Cancel || input.RightPressed)
        {
            Sfx("menu");
            return false;
        }
        if (input.MenuUp) { _sel = (_sel + RowCount - 1) % RowCount; Sfx("select"); }
        if (input.MenuDown) { _sel = (_sel + 1) % RowCount; Sfx("select"); }

        bool click = false;
        for (int i = 0; i < RowCount; i++)
        {
            if (!RowRect(i).Contains(input.Mouse)) continue;
            if (input.MouseIdle < 0.1f && _sel != i) { _sel = i; Sfx("select"); }
            if (input.LeftPressed) click = true;
        }

        var row = (Row)_sel;
        int step = (input.MenuRight ? 1 : 0) - (input.MenuLeft ? 1 : 0);
        switch (row)
        {
            case Row.Music:
            case Row.Sound:
                int level = row == Row.Music ? _g.Settings.MusicLevel : _g.Settings.SoundLevel;
                int next = Math.Clamp(level + step, 0, Settings.MaxLevel);
                if (click)
                {
                    for (int c = 0; c < Settings.MaxLevel; c++)
                        if (BarCell(_sel, c).Contains(input.Mouse) || new Rectangle(BarCell(_sel, c).X - 1, RowRect(_sel).Y, 8, 14).Contains(input.Mouse))
                            next = level == c + 1 && c == 0 ? 0 : c + 1;
                }
                if (next != level)
                {
                    if (row == Row.Music) _g.Settings.MusicLevel = next;
                    else _g.Settings.SoundLevel = next;
                    _g.ApplyAudioSettings();
                    _g.SaveSettings();
                    Sfx("select");
                }
                break;
            case Row.Style:
                if (click || input.Confirm) step = 1;
                if (step != 0)
                {
                    _g.Settings.MusicStyle = (_g.Settings.MusicStyle + step + StyleNames.Length) % StyleNames.Length;
                    _g.ApplyAudioSettings();
                    _g.SaveSettings();
                    Sfx("select");
                }
                break;
            case Row.Track:
                if (click || input.Confirm || input.InteractPressed || step > 0)
                {
                    _g.Audio.Skip();
                    Sfx("menu");
                }
                break;
            case Row.Fullscreen:
                if (step != 0 || click || input.Confirm || input.InteractPressed)
                {
                    _g.SetFullscreen(!_g.Fullscreen);
                    _g.Settings.Fullscreen = _g.Fullscreen;
                    _g.SaveSettings();
                    Sfx("menu");
                }
                break;
            case Row.Zoom:
            {
                var (min, max, _) = _g.ZoomRange();
                var options = new List<int> { 0 };
                for (int z = min; z <= max; z++) options.Add(z);
                int at = Math.Max(0, options.IndexOf(_g.Settings.Zoom));
                if (click || input.Confirm) step = 1;
                if (step != 0)
                {
                    at = (at + step + options.Count) % options.Count;
                    _g.Settings.Zoom = options[at];
                    _g.ApplyZoom();
                    _g.SaveSettings();
                    Sfx("select");
                }
                break;
            }
            case Row.Lighting:
                if (WorldShader.Available && (step != 0 || click || input.Confirm || input.InteractPressed))
                {
                    _g.Settings.Shaders = !_g.Settings.Shaders;
                    WorldShader.Enabled = _g.Settings.Shaders;
                    _g.SaveSettings();
                    Sfx("menu");
                }
                break;
            case Row.Creatures:
                if (step != 0 || click || input.Confirm || input.InteractPressed)
                {
                    _g.Settings.NightCreatures = !_g.Settings.NightCreatures;
                    _g.SaveSettings();
                    Sfx("menu");
                }
                break;
            case Row.Minimap:
                if (step != 0 || click || input.Confirm || input.InteractPressed)
                {
                    // Off, then each corner in turn.
                    int n = Minimap.PlaceNames.Length + 1;
                    int at = _g.Settings.Minimap ? Math.Clamp(_g.Settings.MinimapCorner, 0, n - 2) + 1 : 0;
                    at = ((at + (step != 0 ? step : 1)) % n + n) % n;
                    _g.Settings.Minimap = at > 0;
                    if (at > 0) _g.Settings.MinimapCorner = at - 1;
                    _g.SaveSettings();
                    Sfx("menu");
                }
                break;
            case Row.Update:
                if (click || input.Confirm || input.InteractPressed) UpdateAction();
                break;
            case Row.Back:
                if (click || input.Confirm || input.InteractPressed)
                {
                    Sfx("menu");
                    return false;
                }
                break;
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

    public void Draw(SpriteBatch sb, float time)
    {
        var f = Gfx.Font;
        var u = _g.Updater;
        Ui.Dim(sb, 0.5f);
        sb.Panel(Box);
        f.DrawCentered(sb, "Settings", new Vector2(Box.Center.X, Box.Y + 9), Gfx.TextDark);
        Ui.Rule(sb, Box.X + 8, Box.Y + 21, Box.Width - 16);

        for (int i = 0; i < RowCount; i++)
        {
            var r = RowRect(i);
            bool sel = i == _sel;
            if (sel)
            {
                sb.Fill(r, Ui.Highlight);
                f.Draw(sb, "►", new Vector2(r.X + 3 + MathF.Round(MathF.Sin(time * 8)), r.Y + 3), Hex(0xD9502F));
            }
            var text = sel ? Gfx.TextDark : Gfx.TextMid;
            var label = new Vector2(r.X + 14, r.Y + 3);
            var value = new Vector2(Box.X + 128, r.Y + 3);
            switch ((Row)i)
            {
                case Row.Music:
                    f.Draw(sb, "Music", label, text);
                    DrawBar(sb, i, _g.Settings.MusicLevel);
                    break;
                case Row.Style:
                    f.Draw(sb, "Music style", label, text);
                    f.Draw(sb, "◄ " + StyleNames[_g.Settings.MusicStyle] + " ►", value, text);
                    break;
                case Row.Track:
                {
                    f.Draw(sb, "Now playing", label, text);
                    var now = _g.Audio.NowPlaying;
                    string full = now == null ? "(quiet for a moment)" : "♪ " + now.Name, name = full, skip = sel ? "  ►►" : "";
                    for (int cut = full.Length; cut > 4 && f.Measure(name + skip) > Box.Right - 10 - value.X; cut--) name = full[..cut] + "..";
                    f.Draw(sb, name + skip, value, now == null ? Ui.Muted : text);
                    break;
                }
                case Row.Sound:
                    f.Draw(sb, "Sound effects", label, text);
                    DrawBar(sb, i, _g.Settings.SoundLevel);
                    break;
                case Row.Fullscreen:
                    f.Draw(sb, "Fullscreen", label, text);
                    f.Draw(sb, _g.Fullscreen ? "On" : "Off", value, text);
                    break;
                case Row.Zoom:
                {
                    f.Draw(sb, "Zoom", label, text);
                    var (_, _, auto) = _g.ZoomRange();
                    string z = _g.Settings.Zoom == 0 ? $"Auto ({auto}x)" : $"{_g.Settings.Zoom}x";
                    f.Draw(sb, "◄ " + z + " ►", value, text);
                    break;
                }
                case Row.Lighting:
                    f.Draw(sb, "Lighting", label, text);
                    f.Draw(sb, !WorldShader.Available ? "Simple (no shaders here)" : _g.Settings.Shaders ? "Shaders" : "Simple", value,
                        WorldShader.Available ? text : Ui.Muted);
                    break;
                case Row.Creatures:
                    f.Draw(sb, "Night monsters", label, text);
                    f.Draw(sb, _g.Settings.NightCreatures ? "On" : "Off", value, text);
                    break;
                case Row.Minimap:
                    f.Draw(sb, "Minimap", label, text);
                    f.Draw(sb, _g.Settings.Minimap ? Minimap.PlaceNames[Math.Clamp(_g.Settings.MinimapCorner, 0, Minimap.PlaceNames.Length - 1)] : "Off", value, text);
                    break;
                case Row.Update:
                    f.Draw(sb, "Updates", label, text);
                    f.Draw(sb, UpdateLabel(u), value, u.Stage == UpdateStage.Available ? Hex(0x3F8236) : text);
                    break;
                case Row.Back:
                    f.Draw(sb, "Back", label, text);
                    break;
            }
        }

        // What the updater has to say.
        int y = RowRect(RowCount - 1).Bottom + 6;
        Ui.Rule(sb, Box.X + 8, y, Box.Width - 16);
        y += 6;
        int x = Box.X + 14, width = Box.Width - 28;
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
        {
            var color = u.Stage == UpdateStage.Failed ? Hex(0xB5452F) : Gfx.TextDark;
            foreach (var l in f.Wrap(u.Message, width)) lines.Add((l, color));
        }
        if (u.Stage == UpdateStage.Available && u.Latest is { } latest)
        {
            var notes = ReleaseFeed.NoteLines(latest.Notes, 3);
            if (notes.Count > 0)
            {
                lines.Add(("What's new:", Gfx.TextMid));
                foreach (var n in notes)
                    foreach (var l in f.Wrap("· " + n, width)) lines.Add((l, Gfx.TextMid));
            }
            if (_inGame) lines.Add(("Installing restarts the game. Today isn't saved until you sleep.", Hex(0xB5452F)));
        }
        else if (u.Stage == UpdateStage.Idle)
        {
            lines.Add(("New versions are published on GitHub.", Gfx.TextMid));
        }

        var wrapped = new List<(string, Color)>();
        foreach (var (t, c) in lines)
            foreach (var l in f.Wrap(t, width)) wrapped.Add((l, c));
        int maxLines = (Box.Bottom - 22 - y) / 10;
        for (int i = 0; i < wrapped.Count && i < maxLines; i++)
            f.Draw(sb, wrapped[i].Item1, new Vector2(x, y + i * 10), wrapped[i].Item2);

        Ui.Hints(sb, Box.Right - 10, Box.Bottom - 19, ("◄►", "change"), ("Esc", "back"));
    }

    void DrawBar(SpriteBatch sb, int row, int level)
    {
        for (int c = 0; c < Settings.MaxLevel; c++)
        {
            var cell = BarCell(row, c);
            bool on = c < level;
            sb.Fill(cell, on ? Hex(0xD9A441) : Hex(0xD8C39A));
            sb.Fill(new Rectangle(cell.X, cell.Bottom - 1, cell.Width, 1), on ? Hex(0xA8723F) : Hex(0xC9AE7C));
        }
        Gfx.Font.Draw(sb, level == 0 ? "off" : (level * 10) + "%", new Vector2(BarCell(row, 9).Right + 6, RowRect(row).Y + 3), Ui.Muted);
    }
}
