using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Play;

/// <summary>Clock, gold, hearts, energy, the hotbar, pickup toasts and short messages.</summary>
public sealed partial class Hud
{
    sealed class Toast
    {
        public string? Item;
        public int Amount;
        public string Text = "";
        public float Time;
    }

    readonly List<Toast> _toasts = new();

    /// <summary>An item flying from the farmer into its hotbar slot. T runs from minus the delay up to 1.</summary>
    sealed class Flyer
    {
        public string Item = "";
        public Vector2 From;
        public float T;
    }

    readonly List<Flyer> _flyers = new();
    readonly float[] _bump = new float[Inventory.HotbarSize]; // a slot hops when something lands in it
    const float FlyTime = 0.5f, BumpTime = 0.3f;
    string? _notice;
    /// <summary>What was last said to the player (for the self-play).</summary>
    public string? LastNotice => _notice;
    float _noticeTime;
    string? _song;
    float _songTime;

    /// <summary>Set while an achievement banner is showing in the same place: the track's name waits below it.</summary>
    public bool SongMovesDown { get; set; }
    float _songDrop;
    const float SongShown = 5f;
    float _nameTime;
    int _lastSelected = -1;
    float _goldShown;

    public bool ShowTips { get; set; }
    /// <summary>In a narrow window the tips slip out to the left while the name of a place or a boss needs the room.</summary>
    public bool TipsAside { get; set; }
    float _tipsOut;
    static int _tipsX;

    // ───────────────────────── The dock ─────────────────────────
    // Like the dock on a Mac: hotbar slots swell as the mouse passes over them, nudging their
    // neighbours aside, and the name of the one under the mouse floats above it. The selection
    // frame slides from slot to slot instead of jumping.
    const float DockPeak = 1.7f, DockSpread = 17f;
    readonly float[] _dock = Enumerable.Repeat(1f, Inventory.HotbarSize).ToArray();
    readonly int[] _dockOrder = new int[Inventory.HotbarSize];
    readonly float[] _dockKeys = new float[Inventory.HotbarSize];
    float _dockAnchor;      // how far along the bar (in slots) the mouse is: the row grows out from there
    float _selShown = -1;   // where the selection frame is, in slots
    int _dockHover = -1;

    /// <summary>Where the mouse is on the screen, or null when it isn't over the game. The scene sets it each frame.</summary>
    public Vector2? Pointer { get; set; }

    /// <summary>Whether the farmer is carrying the torch lit, to show on the torch slot.</summary>
    public bool TorchLit { get; set; }
    float _torchBump;

    public void BumpTorch() => _torchBump = BumpTime;

    /// <summary>The torch slot, just left of the hotbar.</summary>
    public static Rectangle TorchBox => new(Hotbar.X - 29, Hotbar.Y, 27, 28);

    void DrawTorchSlot(SpriteBatch sb, GameState s, float time)
    {
        var box = TorchBox;
        box.X -= (int)MathF.Round(DockGrowth().Left);
        var r = new Rectangle(box.X + 5, box.Y + 5, 18, 18);
        if (TorchLit)
        {
            float g = 0.55f + 0.12f * MathF.Sin(time * 9) + 0.06f * MathF.Sin(time * 23);
            sb.Draw(Gfx.Glow, new Rectangle(r.X - 9, r.Y - 9, r.Width + 18, r.Height + 18), new Color(255, 170, 80) * (0.5f * g));
        }
        Toolbelt.Pocket(sb, r, false, 13);
        if (TorchLit)
        {
            float g = 0.75f + 0.25f * MathF.Sin(time * 11);
            Toolbelt.Ring(sb, new Rectangle(r.X - 1, r.Y - 1, r.Width + 2, r.Height + 2), Color.Lerp(Hex(0xE8642A), Hex(0xFFC24A), g));
        }
        var st = s.Inventory.Torch;
        int hop = _torchBump > 0 ? (int)MathF.Round(MathF.Sin(_torchBump / BumpTime * MathF.PI) * 3) : 0;
        sb.Draw(Sprites.Icon(Inventory.TorchId), new Vector2(r.X + 1, r.Y + 1 - hop), Color.White * (st == null ? 0.25f : 1));
        if (st is { Count: > 1 })
        {
            string n = st.Count.ToString();
            Font.DrawOutlined(sb, n, new Vector2(r.Right - Font.Measure(n) - 1, r.Bottom - 8), Color.White, Hex(0x2B1D14));
        }
        SlotKey(sb, r, "T");
    }
    /// <summary>What's on the four keys: which power, how long it has still to rest, and out of how much.</summary>
    public readonly (Power Kind, float Wait, float Full)?[] PowerKeys = new (Power, float, float)?[Powers.Slots];
    /// <summary>With a controller, which one the stick points at (see <see cref="Input.PowerTilt"/>).</summary>
    public int PowerTilt = -2;
    readonly float[] _powerShake = new float[Powers.All.Length], _powerBump = new float[Powers.All.Length];

    public void ShakePower(Power p) => _powerShake[(int)p] = 0.5f;
    public void PowerUsed(Power p) => _powerBump[(int)p] = 0.4f;

    int PowerCount => PowerKeys.Count(p => p != null);
    /// <summary>The superpowers' keys, just right of the hotbar. Nobody has any to begin with, and then there's nothing here.</summary>
    Rectangle PowerBox => new(Hotbar.Right + 2, Hotbar.Y, PowerCount == 0 ? 0 : 7 + 20 * PowerCount, 28);

    void DrawPowerKeys(SpriteBatch sb, float time)
    {
        if (PowerCount == 0) return;
        var box = PowerBox;
        box.X += (int)MathF.Round(DockGrowth().Right);
        int x = box.X + 5;
        for (int i = 0; i < PowerKeys.Length; i++)
        {
            if (PowerKeys[i] is not { } key) continue;
            var r = new Rectangle(x, box.Y + 5, 18, 18);
            x += 20;
            var def = Powers.Def(key.Kind);
            bool ready = key.Wait <= 0;
            float shake = _powerShake[(int)key.Kind], bump = _powerBump[(int)key.Kind];
            if (shake > 0) r.X += (int)MathF.Round(MathF.Sin(shake * 50) * 2);
            if (bump > 0) r.Y -= (int)MathF.Round(MathF.Sin(bump / 0.4f * MathF.PI) * 3);
            if (ready) sb.Draw(Gfx.Glow, new Rectangle(r.X - 7, r.Y - 7, 32, 32), Hex(def.Colour) * (0.30f + 0.10f * MathF.Sin(time * 3 + i)));
            Toolbelt.Rim(sb, r);
            sb.Draw(Sprites.PowerIcon(key.Kind), new Vector2(r.X, r.Y), ready ? Color.White : new Color(185, 180, 190));
            if (!ready)
            {
                // Still resting: dark from the top down to how far it has come back.
                int dark = (int)MathF.Ceiling(r.Height * Math.Clamp(key.Wait / key.Full, 0, 1));
                sb.Fill(new Rectangle(r.X, r.Y, r.Width, dark), Hex(0x0E0A12) * 0.45f);
                sb.Fill(new Rectangle(r.X, r.Y + dark - 1, r.Width, 1), Hex(def.Colour) * 0.9f);
                string left = $"{MathF.Ceiling(key.Wait):0}";
                Font.DrawOutlined(sb, left, new Vector2(r.Center.X - Font.Measure(left) / 2, r.Y + 7), Color.White, Hex(0x2B1D14));
            }
            sb.Border(r, PowerTilt == i || PowerTilt == -1 && i == 0 ? Hex(0xFFE27A) : ready ? Hex(def.Colour).Mul(0.8f) : Hex(0x4A3A30));
            Toolbelt.Corners(sb, r, Hex(0x1E1009));
            if (!Pads.InUse) SlotKey(sb, r, Input.PowerNames[i]);
            else if (PowerTilt > -2) Arrow(sb, new Vector2(r.Center.X, r.Y - 5), i, PowerTilt == i ? Hex(0xFFE27A) : Color.White);
            else if (i == 0) SlotKey(sb, r, "F");
        }
    }

    /// <summary>A small arrow: up, right, down or left.</summary>
    public static void Arrow(SpriteBatch sb, Vector2 at, int way, Color c)
    {
        int x = (int)at.X, y = (int)at.Y;
        for (int i = 0; i < 4; i++)
        {
            int wide = i * 2 + 1;
            var r = way switch { 0 => new Rectangle(x - i, y - 2 + i, wide, 1), 2 => new Rectangle(x - i, y + 2 - i, wide, 1), 1 => new Rectangle(x + 2 - i, y - i, 1, wide), _ => new Rectangle(x - 2 + i, y - i, 1, wide) };
            sb.Fill(r, c);
        }
    }

    /// <summary>The key a slot answers to, in its corner; for a controller the button hangs over its edge.</summary>
    static void SlotKey(SpriteBatch sb, Rectangle r, string key)
    {
        if (!Pads.InUse) Font.DrawOutlined(sb, key, new Vector2(r.X + 1, r.Y), Hex(0xFFE7A8), Hex(0x2B1D14));
        else if (PadMap.SignsOf(key) is { } signs) PadSigns.Draw(sb, new Vector2(r.X - 7, r.Y - 8), signs);
    }

    static int ViewW => HighmeadowGame.ViewW;
    static int ViewH => HighmeadowGame.ViewH;

    /// <summary>The clock, with the date, the time and how long until the next season.</summary>
    /// <summary>The clock in the corner, for a click on it.</summary>
    public static Rectangle ClockArea => ClockBox;
    static Rectangle ClockBox => new(ViewW - 108, 4, 104, 68);

    static Rectangle GoldBox => new(ViewW - 108, ClockBox.Bottom + 1, 104, 17);

    /// <summary>The hearts, under the gold.</summary>
    /// <summary>Hearts per row; more than that stack into further rows, so they always fit their box.</summary>
    const int HeartsPerRow = 10;
    /// <summary>How many rows of hearts the farmer has (kept from the last draw, for the layout).</summary>
    static int _heartRows = 1;
    static Rectangle HeartsBox => new(ViewW - 108, GoldBox.Bottom + 1, 104, 14 + (_heartRows - 1) * (Sprites.HeartH + 2));

    /// <summary>Whether the minimap is on screen this frame: set by the scene.</summary>
    public static bool MinimapShown;

    public static int HeartsBottom => HeartsBox.Bottom;

    /// <summary>Where banners and the track's name go on the right: just under the hearts, or under the minimap if it hangs there.</summary>
    public static int StackTop => BrewTop + _brewH;

    /// <summary>Where the row of working potions goes: under the hearts, or under the minimap if it hangs there.</summary>
    static int BrewTop => MinimapShown && Minimap.Corner == Minimap.Place.TopRight ? Minimap.Box.Bottom + 3 : HeartsBox.Bottom + 3;
    /// <summary>How tall the potion row was last drawn: none when nothing is working.</summary>
    static int _brewH;

    /// <summary>The top of the free space down the left side: under the minimap when it's showing there.</summary>
    static int LeftTop => MinimapShown && Minimap.Corner == Minimap.Place.TopLeft ? Minimap.Box.Bottom + 4 : 6;

    public bool Noticing => _noticeTime > 0;

    int _healthSeen = -1;
    float _lostT, _gainT;
    (int From, int To) _changed;

    /// <summary>The hotbar, centred along the bottom of the screen.</summary>
    public static Rectangle Hotbar => new(ViewW / 2 - (Inventory.HotbarSize * 20 + 8) / 2, ViewH - 29, Inventory.HotbarSize * 20 + 8, 28);
    static PixelFont Font => Gfx.Font;

    /// <summary>A track's name is showing under the hearts.</summary>
    public bool SongShows => _songTime > 0 && _song != null;

    /// <summary>Shows the name of a track that has just begun, under the clock, for a few seconds.</summary>
    public void SongStarted(string name)
    {
        _song = name;
        _songTime = SongShown;
    }

    void DrawSong(SpriteBatch sb)
    {
        if (_songTime <= 0 || _song == null) return;
        string text = "♪ " + _song;
        int w = Font.Measure(text) + 12;
        float shown = SongShown - _songTime;
        // Slides in from the right edge, rests, then slides back out.
        float slide = Math.Min(Ease(Math.Min(1, shown * 2.5f)), Ease(Math.Min(1, _songTime * 2.5f)));
        int x = ViewW - 4 - (int)MathF.Round(w * slide);
        var r = new Rectangle(x, StackTop + (int)MathF.Round(_songDrop * 34), w, 17);
        sb.Panel(r);
        Font.Draw(sb, "♪", new Vector2(r.X + 6, r.Y + 5), Hex(0xA8723F));
        Font.Draw(sb, _song, new Vector2(r.X + 6 + Font.Measure("♪ "), r.Y + 5), Gfx.TextDark);

        static float Ease(float t) => 1 - (1 - t) * (1 - t) * (1 - t);
    }

    /// <summary>Takes down what it says over the toolbar.</summary>
    public void Hush() => _noticeTime = 0;

    public void Notice(string text, float seconds = 3.2f)
    {
        _notice = PadMap.Words(text);
        _noticeTime = seconds;
    }

    /// <summary>Things picked up since the backpack was last opened: their slots are framed in gold until then.</summary>
    public static readonly HashSet<string> Fresh = new();

    /// <summary>How long a new arrival twinkles before the frame settles and goes still.</summary>
    public const float FreshTime = 2f;

    readonly float[] _fresh = new float[Inventory.HotbarSize];
    float _clock;
    readonly string?[] _freshSeen = new string?[Inventory.HotbarSize];

    /// <summary>
    /// The new-item highlight: a soft gold frame round the slot, and while <paramref name="left"/> runs a few
    /// twinkles that wink in its corners. Once that time is up the frame stays, still, so the eye can find it.
    /// </summary>
    public static void DrawFresh(SpriteBatch sb, Rectangle r, float left, float time, int seed)
    {
        float k = left > 0 ? Math.Min(1, left / 0.4f) : 0;
        var gold = Hex(0xF6D46A);
        sb.Draw(Gfx.Glow, new Rectangle(r.X - 3, r.Y - 3, r.Width + 6, r.Height + 6), gold * (0.12f + 0.22f * k));
        sb.Border(new Rectangle(r.X, r.Y, r.Width, r.Height), gold * (0.55f + 0.3f * k), 1);
        if (k <= 0) return;
        for (int n = 0; n < 3; n++)
        {
            float ph = time * 3.2f + n * 2.1f + seed * 0.7f;
            float tw = MathF.Max(0, MathF.Sin(ph));
            if (tw < 0.25f) continue;
            int cycle = (int)MathF.Floor(ph / MathF.Tau);
            uint h = (uint)(seed * 73856093 ^ n * 19349663 ^ cycle * 83492791);
            int x = r.X + 2 + (int)(h % (uint)Math.Max(1, r.Width - 4)), y = r.Y + 2 + (int)(h / 7 % (uint)Math.Max(1, r.Height - 4));
            var c = Color.White * (tw * k);
            sb.Fill(x, y - 1, 1, 3, c);
            sb.Fill(x - 1, y, 3, 1, c);
        }
    }

    public void Pickup(string itemId, int amount)
    {
        Fresh.Add(itemId);
        var last = _toasts.LastOrDefault();
        if (last != null && last.Item == itemId && last.Time > 1.2f)
        {
            last.Amount += amount;
            last.Time = 3f;
            return;
        }
        _toasts.Add(new Toast { Item = itemId, Amount = amount, Time = 3f });
        if (_toasts.Count > 5) _toasts.RemoveAt(0);
    }

    /// <summary>Sends an item's picture from a spot on the screen down into the hotbar after a moment.</summary>
    public void FlyIn(string itemId, Vector2 from, float delay)
    {
        if (_flyers.Count >= 8) return;
        _flyers.Add(new Flyer { Item = itemId, From = from, T = -delay / FlyTime });
    }

    static bool IntoTorchSlot(GameState s, string item) => item == Inventory.TorchId && s.Inventory.Torch != null;

    static int SlotOf(GameState s, string item)
    {
        for (int i = 0; i < Inventory.HotbarSize; i++)
            if (s.Inventory.Slots[i]?.Id == item) return i;
        return -1;
    }

    public void Info(string text)
    {
        _toasts.Add(new Toast { Text = PadMap.Words(text), Time = 3.2f });
        if (_toasts.Count > 5) _toasts.RemoveAt(0);
    }

    public void Update(float dt, GameState s)
    {
        UpdateXp(dt, s);
        _tipsOut = Math.Clamp(_tipsOut + (TipsAside && ViewW < 560 ? dt : -dt) * 4, 0, 1);
        _tipsX = -(int)(_tipsOut * _tipsOut * (3 - 2 * _tipsOut) * 146);
        _energyBump = Math.Max(0, _energyBump - dt);
        _manaBump = Math.Max(0, _manaBump - dt);
        foreach (var t in _toasts) t.Time -= dt;
        _torchBump = Math.Max(0, _torchBump - dt);
        for (int i = 0; i < _powerShake.Length; i++) (_powerShake[i], _powerBump[i]) = (Math.Max(0, _powerShake[i] - dt), Math.Max(0, _powerBump[i] - dt));
        for (int i = 0; i < _bump.Length; i++) _bump[i] = Math.Max(0, _bump[i] - dt);
        _clock += dt;
        for (int i = 0; i < _fresh.Length; i++)
        {
            // Something new that walked straight into the hotbar twinkles there too.
            var here = s.Inventory.Slots[i];
            if (here != null && Fresh.Contains(here.Id) && _freshSeen[i] != here.Id) { _fresh[i] = FreshTime; _freshSeen[i] = here.Id; }
            else if (here == null || !Fresh.Contains(here.Id)) _freshSeen[i] = null;
            _fresh[i] = Math.Max(0, _fresh[i] - dt);
        }
        for (int i = _flyers.Count - 1; i >= 0; i--)
        {
            var f = _flyers[i];
            f.T += dt / FlyTime;
            if (f.T < 1) continue;
            int slot = SlotOf(s, f.Item);
            if (IntoTorchSlot(s, f.Item)) _torchBump = BumpTime;
            else if (slot >= 0) _bump[slot] = BumpTime;
            if (slot >= 0) _fresh[slot] = FreshTime;
            _flyers.RemoveAt(i);
        }
        _toasts.RemoveAll(t => t.Time <= 0);
        _noticeTime -= dt;
        _songTime -= dt;
        _songDrop += ((SongMovesDown ? 1 : 0) - _songDrop) * Math.Min(1, dt * 10);
        _nameTime -= dt;
        if (s.Inventory.Selected != _lastSelected)
        {
            _lastSelected = s.Inventory.Selected;
            _nameTime = 2.2f;
        }
        UpdateDock(dt, s);
        _goldShown = MathHelper.Lerp(_goldShown, s.Gold, Math.Min(1, dt * 8));
        // Hearts that were just lost flash and shake; ones just mended hop.
        _lostT = Math.Max(0, _lostT - dt);
        _gainT = Math.Max(0, _gainT - dt);
        if (_healthSeen >= 0 && s.Health != _healthSeen)
        {
            if (s.Health < _healthSeen) _lostT = 0.6f;
            else _gainT = 0.6f;
            _changed = (Math.Min(s.Health, _healthSeen), Math.Max(s.Health, _healthSeen));
        }
        _healthSeen = s.Health;
        if (Math.Abs(_goldShown - s.Gold) < 1) _goldShown = s.Gold;
    }

    public void SnapGold(int gold) => _goldShown = gold;

    void UpdateDock(float dt, GameState s)
    {
        var bar = Hotbar;
        bool near = Pointer is { } pt && pt.Y >= bar.Y - 10 && pt.Y <= ViewH && pt.X >= bar.X - 6 && pt.X <= bar.Right + 6;
        if (near) _dockAnchor = Math.Clamp((Pointer!.Value.X - (bar.X + 5)) / 20f, 0, Inventory.HotbarSize);
        for (int i = 0; i < _dock.Length; i++)
        {
            float target = 1;
            if (near)
            {
                float dx = Pointer!.Value.X - (bar.X + 5 + i * 20 + 9);
                target = 1 + (DockPeak - 1) * MathF.Exp(-dx * dx / (2 * DockSpread * DockSpread));
            }
            _dock[i] += (target - _dock[i]) * Math.Min(1, dt * 18);
            if (MathF.Abs(_dock[i] - target) < 0.002f) _dock[i] = target;
        }
        _dockHover = near ? SlotUnder(Pointer!.Value.ToPoint()) : -1;

        float sel = s.Inventory.Selected;
        if (_selShown < 0 || MathF.Abs(sel - _selShown) > 3.5f) _selShown = sel; // a long way round: just go there
        else
        {
            _selShown += (sel - _selShown) * Math.Min(1, dt * 24);
            if (MathF.Abs(sel - _selShown) < 0.01f) _selShown = sel;
        }
    }

    /// <summary>How far past its usual ends the bar reaches while it is swollen: more on the side away from the mouse.</summary>
    (float Left, float Right) DockGrowth()
    {
        int k = Math.Min((int)_dockAnchor, Inventory.HotbarSize - 1);
        float frac = Math.Clamp(_dockAnchor - k, 0, 1);
        float left = 0, total = 0;
        for (int i = 0; i < _dock.Length; i++)
        {
            float extra = 18 * (_dock[i] - 1);
            total += extra;
            if (i < k) left += extra;
            else if (i == k) left += extra * frac;
        }
        return (left, total - left);
    }

    /// <summary>A hotbar slot as it's drawn right now: bigger near the mouse, standing on the bar's floor.</summary>
    public Rectangle DockRect(int i)
    {
        var (left, _) = DockGrowth();
        float x = Hotbar.X + 5 - left;
        for (int j = 0; j < i; j++) x += 18 * _dock[j] + 2;
        int size = (int)MathF.Round(18 * _dock[i]);
        int bottom = Hotbar.Y + 5 + 18;
        return new Rectangle((int)MathF.Round(x + (18 * _dock[i] - size) / 2), bottom - size, size, size);
    }

    /// <summary>Hotbar slot under a point, as the slots are drawn now, or -1.</summary>
    public int SlotUnder(Point p)
    {
        for (int i = 0; i < Inventory.HotbarSize; i++)
        {
            var r = DockRect(i);
            if (p.X >= r.X - 1 && p.X <= r.Right && p.Y >= r.Y - 1 && p.Y <= Hotbar.Bottom) return i;
        }
        return -1;
    }

    /// <summary>True when a point is on the hotbar, swollen icons included, so a click there isn't a click on the world.</summary>
    public bool Covers(Point p)
    {
        var (left, right) = DockGrowth();
        int up = 0;
        for (int i = 0; i < _dock.Length; i++) up = Math.Max(up, (int)MathF.Round(18 * (_dock[i] - 1)));
        var bar = Hotbar;
        up = Math.Max(up, bar.Y - XpBar.Y);
        return new Rectangle(bar.X - (int)left, bar.Y - up, bar.Width + (int)(left + right) + 1, bar.Height + up).Contains(p);
    }

    Rectangle SlotRect(int i) => DockRect(i);

    public void Draw(SpriteBatch sb, GameState s, float time)
    {
        // (Whatever page is open: these are the buttons of the valley.)
        PadMap.InValley = true;
        DrawAll(sb, s, time);
        PadMap.InValley = false;
    }

    void DrawAll(SpriteBatch sb, GameState s, float time)
    {
        DrawClock(sb, s, time);
        DrawHearts(sb, s, time);
        DrawBrews(sb, s, time);
        DrawSong(sb);
        DrawEnergy(sb, s);
        if (s.KnowsMagic) DrawMana(sb, s, time);
        DrawBelt(sb);
        DrawXp(sb, s, time);
        DrawHotbar(sb, s);
        DrawTorchSlot(sb, s, time);
        DrawPowerKeys(sb, time);
        DrawFlyers(sb, s);
        DrawOrbs(sb, time);
        if (ShowTips && _tipsOut < 1) DrawTips(sb);
        DrawToasts(sb, ShowTips && _tipsOut < 1 ? TipsBox.Bottom + 4 : LeftTop);

        if (_noticeTime > 0 && _notice != null)
        {
            var lines = Font.Wrap(_notice, 300);
            int w = lines.Max(l => Font.Measure(l)) + 16, h = lines.Count * 10 + 8;
            var r = new Rectangle(ViewW / 2 - w / 2, Hotbar.Y - h - LabelLift - 2, w, h);
            float a = Math.Min(1, _noticeTime * 3);
            sb.Fill(new Rectangle(r.X + 1, r.Y, r.Width - 2, r.Height), new Color(30, 22, 20) * (0.82f * a));
            sb.Fill(new Rectangle(r.X, r.Y + 1, r.Width, r.Height - 2), new Color(30, 22, 20) * (0.82f * a));
            for (int i = 0; i < lines.Count; i++)
                Font.DrawCentered(sb, lines[i], new Vector2(ViewW / 2, r.Y + 4 + i * 10), Hex(0xFFF3D6) * a);
        }
        else if (_dockHover >= 0 && _dock[_dockHover] > 1.3f && s.Inventory.Slots[_dockHover] is { } hovered)
        {
            // Over the dock: the name of the item under the mouse, just above it.
            float a = Math.Clamp((_dock[_dockHover] - 1.3f) * 4, 0, 1);
            string name = hovered.Def.Name;
            int w = Font.Measure(name) + 12;
            var icon = DockRect(_dockHover);
            var r = new Rectangle(Math.Clamp(icon.Center.X - w / 2, 2, ViewW - w - 2), icon.Y - 16, w, 13);
            sb.Fill(r, Hex(0xF4E4C1) * a);
            sb.Border(r, Hex(0x5E3A20) * a);
            sb.Fill(new Rectangle(r.Center.X - 1, r.Bottom, 3, 1), Hex(0x5E3A20) * a);
            sb.Fill(new Rectangle(r.Center.X, r.Bottom + 1, 1, 1), Hex(0x5E3A20) * a);
            Font.DrawCentered(sb, name, new Vector2(r.Center.X, r.Y + 3), Gfx.TextDark * a);
        }
        else if (_nameTime > 0 && s.SelectedItem is { } item)
        {
            float a = Math.Min(1, _nameTime * 3);
            string name = item.Name;
            if (item.Tool == ToolType.WateringCan) name += $"  ({s.Water}/{s.CanCapacity})";
            int w = Font.Measure(name) + 12;
            var r = new Rectangle(ViewW / 2 - w / 2, Hotbar.Y - LabelLift, w, 13);
            sb.Fill(r, Hex(0xF4E4C1) * a);
            sb.Border(r, Hex(0x5E3A20) * a);
            Font.DrawCentered(sb, name, new Vector2(ViewW / 2, r.Y + 3), Gfx.TextDark * a);
        }
    }

    void DrawClock(SpriteBatch sb, GameState s, float time)
    {
        var r = ClockBox;
        sb.Panel(r);
        var c = s.Clock;
        // The valley and its sky as they are now, and the time on a board hung over the foot of it.
        SkyDial.Draw(sb, new Rectangle(r.X + 4, r.Y + 4, SkyDial.W, SkyDial.H), s, time);
        bool late = c.Minutes >= 24 * 60;
        int tw = Font.Measure(c.TimeText) + 16;
        var board = new Rectangle(r.Center.X - tw / 2, r.Y + 27, tw, 13);
        Ui.Plank(sb, board);
        Font.Draw(sb, c.TimeText, new Vector2(board.X + 8, board.Y + 3), late ? Hex(0xFF9A7A) : Hex(0xFFF3D6));

        Font.Draw(sb, $"{c.WeekDay}. {c.Day}", new Vector2(r.X + 8, r.Y + 43), Gfx.TextDark);
        string season = c.Season.ToString();
        int sw = Font.Measure(season);
        Font.Draw(sb, season, new Vector2(r.Right - 8 - sw, r.Y + 43), Gfx.TextMid);
        sb.Draw(Sprites.SeasonIcon[(int)c.Season], new Vector2(r.Right - 20 - sw, r.Y + 42), Color.White);
        // How long until the next season begins.
        sb.Fill(new Rectangle(r.X + 6, r.Y + 52, r.Width - 12, 1), Gfx.ParchmentDark);
        Font.DrawCentered(sb, SeasonCountdown(c), new Vector2(r.Center.X, r.Y + 54), Gfx.TextMid);

        var g = GoldBox;
        sb.Panel(g);
        sb.Draw(Sprites.Coin, new Vector2(g.X + 7, g.Y + 5), Color.White);
        string gold = s.IsCreative ? "Endless" : $"{(int)MathF.Round(_goldShown):N0}g";
        Font.Draw(sb, gold, new Vector2(g.Right - 8 - Font.Measure(gold), g.Y + 5), Gfx.TextDark);
    }

    /// <summary>"Summer in 12 days", or "Summer tomorrow" on the last day of spring.</summary>
    public static string SeasonCountdown(GameClock c)
    {
        string next = ((Season)(((int)c.Season + 1) % 4)).ToString();
        int days = GameClock.DaysPerSeason - c.Day + 1;
        return days <= 1 ? $"{next} tomorrow" : $"{next} in {days} days";
    }

    /// <summary>
    /// A row of hearts under the gold: ten points of health each, so a heart can be half full. Hearts
    /// just lost flash and shake, mended ones hop, and the last one beats when only two are left.
    /// </summary>
    void DrawHearts(SpriteBatch sb, GameState s, float time)
    {
        int n = Math.Max(1, s.MaxHealth / GameState.HeartHp);
        _heartRows = (n + HeartsPerRow - 1) / HeartsPerRow;
        var r = HeartsBox;
        sb.Panel(r);
        const int gap = 2;
        int perRow = Math.Min(n, HeartsPerRow);
        int total = perRow * Sprites.HeartW + (perRow - 1) * gap;
        int x0 = r.Center.X - total / 2, y0 = r.Y + 4;
        bool low = s.Health > 0 && s.Health <= 2 * GameState.HeartHp;
        int last = (s.Health - 1) / GameState.HeartHp;
        for (int i = 0; i < n; i++)
        {
            int left = s.Health - i * GameState.HeartHp;
            int frame = left >= GameState.HeartHp ? 0 : left >= GameState.HeartHp / 2 ? 1 : 2;
            int lo = i * GameState.HeartHp, hi = lo + GameState.HeartHp;
            bool changed = _changed.To > lo && _changed.From < hi;
            var at = new Vector2(x0 + i % HeartsPerRow * (Sprites.HeartW + gap), y0 + i / HeartsPerRow * (Sprites.HeartH + 2));
            if (changed && _lostT > 0) at.X += MathF.Round(MathF.Sin(_lostT * 70 + i) * 1.2f * (_lostT / 0.6f));
            if (changed && _gainT > 0) at.Y -= MathF.Round(MathF.Sin((1 - _gainT / 0.6f) * MathF.PI) * 2);
            if (low && i == last && (time * 2.2f) % 1 < 0.18f) at.Y -= 1;
            var src = new Rectangle(frame * Sprites.HeartW, 0, Sprites.HeartW, Sprites.HeartH);
            sb.Draw(Sprites.Hearts, at, src, Color.White);
            if (changed && _lostT > 0)
                sb.Draw(Sprites.Hearts, at, new Rectangle(0, 0, Sprites.HeartW, Sprites.HeartH), new Color(255, 255, 255, 0) * (_lostT / 0.6f));
        }
        if (Settings.Current.HealthNumber)
        {
            string hp = $"{Math.Max(0, s.Health)}/{s.MaxHealth}";
            Font.DrawOutlined(sb, hp, new Vector2(r.Right - Font.Measure(hp) - 3, r.Bottom + 1), low ? Hex(0xFF8A7A) : Hex(0xFFD9D2), Hex(0x2A1010));
        }
    }

    void DrawEnergy(SpriteBatch sb, GameState s)
    {
        var r = new Rectangle(ViewW - 20, ViewH - 92, 16, 62);
        sb.Panel(r, parchment: false);
        var inner = new Rectangle(r.X + 4, r.Y + 4, r.Width - 8, r.Height - 8);
        float k = Math.Clamp(s.Energy / s.MaxEnergy, 0, 1);
        int fill = (int)MathF.Round(inner.Height * k);
        var col = k > 0.5f ? Color.Lerp(Hex(0xF2C14E), Hex(0x6DBE4A), (k - 0.5f) * 2) : Color.Lerp(Hex(0xD9502F), Hex(0xF2C14E), k * 2);
        switch (Settings.Current.EnergyStyle)
        {
            case 1:
                // A rainbow rising up the bar, slowly flowing.
                for (int y = 0; y < fill; y++)
                    sb.Fill(new Rectangle(inner.X, inner.Bottom - 1 - y, inner.Width, 1), Hue(y / (float)inner.Height * 0.8f - _clock * 0.15f, 0.78f, 0.97f));
                break;
            case 2:
                sb.Fill(new Rectangle(inner.X, inner.Bottom - fill, inner.Width, fill), Color.Lerp(Hex(0xB8862B), Hex(0xFFD45E), k));
                break;
            default:
                sb.Fill(new Rectangle(inner.X, inner.Bottom - fill, inner.Width, fill), col);
                break;
        }
        sb.Fill(new Rectangle(inner.X, inner.Bottom - fill, 2, fill), Color.White * 0.25f);
        var tab = new Rectangle(r.X + 2, r.Y - 11, 12, 12);
        sb.Panel(tab, parchment: false);
        Font.Draw(sb, "E", new Vector2(tab.X + 4, tab.Y + 3), Hex(0xF2C14E));
        if (Settings.Current.BarNumbers) BarNumber(sb, r, (int)MathF.Ceiling(s.Energy), ref _energySeen, ref _energyBump, Hex(0xF2E27A));
    }

    public static readonly string[] XpStyles = { "Meadow green", "Rainbow", "Gold", "Ocean", "Ember", "Amethyst" };
    public static readonly string[] EnergyStyles = { "Red to green", "Rainbow", "Gold" };

    int _energySeen = -1, _manaSeen = -1;
    float _energyBump, _manaBump;

    /// <summary>
    /// A bar's amount as a number under it, which hops and flashes white for a moment when it changes.
    /// </summary>
    void BarNumber(SpriteBatch sb, Rectangle bar, int value, ref int seen, ref float bump, Color col)
    {
        if (seen >= 0 && value != seen) bump = 0.35f;
        seen = value;
        string n = Math.Max(0, value).ToString();
        int w = Font.Measure(n);
        float hop = bump > 0 ? MathF.Sin(bump / 0.35f * MathF.PI) * 2 : 0;
        var at = new Vector2(bar.Center.X - w / 2, bar.Bottom + 2 - MathF.Round(hop));
        Font.DrawOutlined(sb, n, at, Color.Lerp(col, Color.White, Math.Clamp(bump * 3, 0, 1)), Hex(0x1B140F));
    }

    /// <summary>A colour from its hue (0 to 1, going round), saturation and brightness.</summary>
    public static Color Hue(float h, float sat, float val)
    {
        h -= MathF.Floor(h);
        float c = val * sat, x = c * (1 - MathF.Abs(h * 6 % 2 - 1)), m = val - c;
        var (r, g, b) = (int)(h * 6) switch
        {
            0 => (c, x, 0f),
            1 => (x, c, 0f),
            2 => (0f, c, x),
            3 => (0f, x, c),
            4 => (x, 0f, c),
            _ => (c, 0f, x),
        };
        return new Color(r + m, g + m, b + m);
    }

    /// <summary>Blinks the mana bar, when a spell was tried without enough mana for it.</summary>
    /// <summary>The potions working on the farmer, under the hearts: each one's bottle and how long it has left.</summary>
    void DrawBrews(SpriteBatch sb, GameState s, float time)
    {
        var active = s.Brews.Select(b => b.Potion).Distinct().Select(p => (Id: p, Left: s.BrewLeft(p))).Where(b => b.Left > 0).ToList();
        _brewH = active.Count == 0 ? 0 : 20;
        int x = ViewW - 4, y = BrewTop;
        foreach (var (id, left) in active)
        {
            string label = left >= 120 ? $"{left / 60}h" : $"{left}m";
            int w = 16 + Font.Measure(label) + 8;
            x -= w;
            var r = new Rectangle(x, y, w, 18);
            sb.Fill(new Rectangle(r.X + 1, r.Y, r.Width - 2, r.Height), new Color(30, 22, 20) * 0.7f);
            sb.Fill(new Rectangle(r.X, r.Y + 1, r.Width, r.Height - 2), new Color(30, 22, 20) * 0.7f);
            // Nearly worn off: the bottle blinks.
            bool fading = left < 15 && time * 4 % 2 < 1;
            if (ItemDb.Exists(id)) sb.Draw(Sprites.Icon(id), new Vector2(r.X + 2, r.Y + 1), Color.White * (fading ? 0.35f : 1));
            Font.Draw(sb, label, new Vector2(r.X + 19, r.Y + 5), Hex(0xFFF3D6));
            x -= 3;
        }
    }

    public float ManaFlash;

    /// <summary>The blue mana bar beside the energy bar, once there's a staff to cast with.</summary>
    void DrawMana(SpriteBatch sb, GameState s, float time)
    {
        var r = new Rectangle(ViewW - 38, ViewH - 92, 16, 62);
        sb.Panel(r, parchment: false);
        var inner = new Rectangle(r.X + 4, r.Y + 4, r.Width - 8, r.Height - 8);
        float k = s.MaxMana > 0 ? Math.Clamp(s.Mana / s.MaxMana, 0, 1) : 0;
        int fill = (int)MathF.Round(inner.Height * k);
        var col = Color.Lerp(Hex(0x3B5BD9), Hex(0x6FC3FF), k);
        sb.Fill(new Rectangle(inner.X, inner.Bottom - fill, inner.Width, fill), col);
        sb.Fill(new Rectangle(inner.X, inner.Bottom - fill, 2, fill), Color.White * 0.3f);
        // A slow shimmer rising through the liquid.
        if (fill > 3)
        {
            int y = inner.Bottom - 1 - (int)(time * 14 % fill);
            sb.Fill(new Rectangle(inner.X + 3, y, 2, 1), Color.White * 0.45f);
        }
        if (ManaFlash > 0 && ManaFlash * 8 % 2 > 1)
            sb.Fill(inner, new Color(255, 90, 90) * 0.45f);
        var tab = new Rectangle(r.X + 2, r.Y - 11, 12, 12);
        sb.Panel(tab, parchment: false);
        Font.Draw(sb, "M", new Vector2(tab.X + 3, tab.Y + 3), Hex(0x8FD0FF));
        if (Settings.Current.BarNumbers) BarNumber(sb, r, (int)MathF.Floor(s.Mana), ref _manaSeen, ref _manaBump, Hex(0x9AD4FF));
    }

    void DrawFlyers(SpriteBatch sb, GameState s)
    {
        foreach (var f in _flyers)
        {
            if (f.T <= 0) continue;
            int slot = SlotOf(s, f.Item);
            bool torch = IntoTorchSlot(s, f.Item);
            if (torch) slot = 0;
            var to = torch ? TorchBox.Center.ToVector2() : slot >= 0 ? SlotRect(slot).Center.ToVector2() : new Vector2(Hotbar.Center.X, Hotbar.Y);
            float k = f.T * f.T * (3 - 2 * f.T);
            // An arc: up a little first, then down into the slot.
            var mid = new Vector2((f.From.X + to.X) / 2, Math.Min(f.From.Y, to.Y) - 30);
            var p = Vector2.Lerp(Vector2.Lerp(f.From, mid, k), Vector2.Lerp(mid, to, k), k);
            float a = slot >= 0 ? 1 : 1 - k;
            sb.Draw(Sprites.Icon(f.Item), new Vector2(MathF.Round(p.X - 8), MathF.Round(p.Y - 8)), Color.White * a);
        }
    }

    /// <summary>The board that carries all of them: the torch, the tools, the superpowers and the bar of experience.</summary>
    void DrawBelt(SpriteBatch sb)
    {
        var (left, right) = DockGrowth();
        var bar = Hotbar;
        int l = (int)MathF.Round(left), r = (int)MathF.Round(right), a = TorchBox.X - l;
        bool powers = PowerCount > 0;
        int b = (powers ? PowerBox.Right : bar.Right) + r;
        ReadOnlySpan<int> posts = powers ? stackalloc int[] { bar.X - 3 - l, bar.Right - 1 + r } : stackalloc int[] { bar.X - 3 - l };
        if (Toolbelt.Draw(sb, a, b, bar.Y, bar.X - 1 - l, powers ? bar.Right + 2 + r : b, bar.Center.X, posts)) return;
        sb.Panel(new Rectangle(a, bar.Y, b - a, bar.Height), parchment: false);
    }

    void DrawHotbar(SpriteBatch sb, GameState s)
    {
        // Smallest first, so a swollen slot sits over its neighbours.
        for (int i = 0; i < _dockOrder.Length; i++)
        {
            _dockOrder[i] = i;
            _dockKeys[i] = _dock[i] + i * 0.0001f;
        }
        Array.Sort(_dockKeys, _dockOrder);
        foreach (int i in _dockOrder)
        {
            var r = DockRect(i);
            float m = _dock[i];
            if (m > 1.02f) sb.Draw(Gfx.Glow, new Rectangle(r.X - 3, r.Bottom - 3, r.Width + 6, 7), Color.Black * Math.Min(0.4f, 0.6f * (m - 1)));
            bool sel = i == s.Inventory.Selected;
            Toolbelt.Pocket(sb, r, sel, i);
            var st = s.Inventory.Slots[i];
            if (st == null) continue;
            int hop = _bump[i] > 0 ? (int)MathF.Round(MathF.Sin(_bump[i] / BumpTime * MathF.PI) * 3) : 0;
            int isz = (int)MathF.Round(16 * m);
            if (_fresh[i] > 0) DrawFresh(sb, r, _fresh[i], _clock, i); // in the hotbar only while it twinkles; the bag keeps the frame
            sb.Draw(Sprites.Icon(st.Id), new Rectangle(r.X + (r.Width - isz) / 2, r.Y + (r.Height - isz) / 2 - hop, isz, isz), Color.White);
            if (st.Count > 1)
            {
                string n = st.Count.ToString();
                Font.DrawOutlined(sb, n, new Vector2(r.Right - Font.Measure(n) - 1, r.Bottom - 8), Color.White, Hex(0x2B1D14));
            }
            if (st.Def.Tool == ToolType.WateringCan)
            {
                int bw = r.Width - 4;
                sb.Fill(new Rectangle(r.X + 2, r.Bottom - 3, bw, 2), Hex(0x2B1D14));
                sb.Fill(new Rectangle(r.X + 2, r.Bottom - 3, (int)(bw * (float)s.Water / s.CanCapacity), 2), Hex(0x4B90C2));
            }
        }

        // The selection frame, gliding to the chosen slot.
        int i0 = Math.Clamp((int)MathF.Floor(_selShown), 0, Inventory.HotbarSize - 1), i1 = Math.Min(i0 + 1, Inventory.HotbarSize - 1);
        float f = Math.Clamp(_selShown - i0, 0, 1);
        Rectangle a = DockRect(i0), b = DockRect(i1);
        var fr = new Rectangle((int)MathF.Round(MathHelper.Lerp(a.X, b.X, f)), (int)MathF.Round(MathHelper.Lerp(a.Y, b.Y, f)),
            (int)MathF.Round(MathHelper.Lerp(a.Width, b.Width, f)), (int)MathF.Round(MathHelper.Lerp(a.Height, b.Height, f)));
        Toolbelt.Ring(sb, new Rectangle(fr.X - 1, fr.Y - 1, fr.Width + 2, fr.Height + 2), Hex(0xD9502F));
        Toolbelt.Ring(sb, new Rectangle(fr.X - 2, fr.Y - 2, fr.Width + 4, fr.Height + 4), Hex(0xF2C14E));
        Toolbelt.Corners(sb, new Rectangle(fr.X - 1, fr.Y - 1, fr.Width + 2, fr.Height + 2), Hex(0xF2C14E));
    }

    void DrawToasts(SpriteBatch sb, int y)
    {
        foreach (var t in _toasts)
        {
            float a = Math.Min(1, t.Time * 2.5f);
            string text = t.Item != null ? $"+{t.Amount} {ItemDb.Get(t.Item).Name}" : t.Text;
            int w = Font.Measure(text) + (t.Item != null ? 26 : 12);
            var r = new Rectangle(6, y, w, 18);
            sb.Fill(new Rectangle(r.X + 1, r.Y, r.Width - 2, r.Height), Hex(0xF4E4C1) * (0.92f * a));
            sb.Fill(new Rectangle(r.X, r.Y + 1, r.Width, r.Height - 2), Hex(0xF4E4C1) * (0.92f * a));
            sb.Fill(new Rectangle(r.X + 1, r.Bottom - 1, r.Width - 2, 1), Hex(0xC9AE7C) * a);
            int tx = r.X + 6;
            if (t.Item != null)
            {
                sb.Draw(Sprites.Icon(t.Item), new Vector2(r.X + 3, r.Y + 1), Color.White * a);
                tx = r.X + 21;
            }
            Font.Draw(sb, text, new Vector2(tx, r.Y + 5), Gfx.TextDark * a);
            y += 21;
        }
    }

    static readonly (string Key, string Text)[] PadLines =
    {
        ("WASD", "walk"), ("Aim", "aim"), ("Shift", "run"), ("Space", "jump"), ("Ctrl", "dodge roll"), ("C", "use tool / item"),
        ("E", "interact, harvest"), ("F", "superpower"), ("1-0", "choose an item"), ("Tab", "backpack"),
        ("RMB", "actions, emotes"), ("Pages", "all the pages"), ("T", "torch"), ("Esc", "menu"),
    };

    /// <summary>For the keys, or for the controller that's used: only what it has a button for.</summary>
    static (string Key, string Text)[] TipLines => Pads.InUse ? PadLines.Where(l => PadMap.SignsOf(l.Key) != null).ToArray() : KeyLines;

    static readonly (string Key, string Text)[] KeyLines =
    {
        ("WASD", "walk"), ("Shift", "run"), ("Space", "jump"), ("C", "use tool / item"),
        ("E", "interact, harvest"), ("Hold", "C or E to water all"), ("Tab", "backpack"), ("1-0", "item (Q: previous)"),
        ("RMB", "hold for actions"), ("T G", "torch / set it down"), ("Z", "drop item (Shift: all)"), ("K P", "levels / powers"), ("L", "quests"), ("Esc", "menu"), ("H", "hide tips"),
    };

    /// <summary>In a low window the rows stand closer, so that the board ends above the hotbar.</summary>
    static int TipRowH => ViewH < 300 ? 11 : 12;

    /// <summary>The tips, down the left side under the minimap.</summary>
    static Rectangle TipsBox => new(6 + _tipsX, LeftTop, 134, 10 + TipLines.Length * TipRowH);

    /// <summary>
    /// The panels that things drawn along the screen's edges keep clear of: the clock, gold and
    /// hearts; the energy and mana bars; the hotbar with its torch and spin slots and the bar over it;
    /// and the tips while they show.
    /// </summary>
    public IEnumerable<Rectangle> EdgePanels()
    {
        yield return new Rectangle(ClockBox.X, ClockBox.Y, ClockBox.Width, HeartsBottom - ClockBox.Y);
        yield return new Rectangle(ViewW - 38, ViewH - 92, 34, 62);
        yield return new Rectangle(TorchBox.X, XpBar.Y - 1, Math.Max(Hotbar.Right, PowerBox.Right) - TorchBox.X, ViewH - XpBar.Y + 1);
        if (ShowTips && _tipsOut < 1) yield return TipsBox;
    }

    void DrawTips(SpriteBatch sb)
    {
        var lines = TipLines;
        var r = TipsBox;
        sb.Panel(r, parchment: false);
        for (int i = 0; i < lines.Length; i++)
        {
            var (key, text) = lines[i];
            sb.KeyCap(new Vector2(r.X + 8, r.Y + 6 + i * TipRowH), key);
            Font.Draw(sb, text, new Vector2(r.X + 12 + Gfx.KeyCapWidth(key), r.Y + 8 + i * TipRowH), Hex(0xFFF3D6));
        }
    }

    /// <summary>A small "E" bubble over something you can interact with.</summary>
    public static void DrawPrompt(SpriteBatch sb, Vector2 screen, float time, string key = "E")
    {
        float bob = MathF.Round(MathF.Sin(time * 4) * 1.5f);
        PadMap.InValley = true;
        sb.KeyCap(new Vector2(MathF.Round(screen.X - Gfx.KeyCapWidth(key) / 2f), screen.Y - 12 + bob), key);
        PadMap.InValley = false;
    }

    /// <summary>Corner brackets around the targeted tile.</summary>
    public static void DrawCursor(SpriteBatch sb, Vector2 tileScreen, float time, Color color)
    {
        float pulse = 0.65f + 0.35f * MathF.Sin(time * 6);
        var c = color * pulse;
        int x = (int)tileScreen.X, y = (int)tileScreen.Y;
        foreach (var (cx, cy, dx, dy) in new[] { (x, y, 1, 1), (x + 15, y, -1, 1), (x, y + 15, 1, -1), (x + 15, y + 15, -1, -1) })
        {
            sb.Fill(cx, cy, 1, 1, c);
            sb.Fill(dx > 0 ? cx : cx - 2, cy, 3, 1, c);
            sb.Fill(cx, dy > 0 ? cy : cy - 2, 1, 3, c);
        }
    }
}
