using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Play;

/// <summary>
/// Doing up a house of one's own: wallpaper, floor, windows and new rooms, on a board along the bottom of the screen
/// while the room itself shows what it would look like.
/// </summary>
public sealed class HomeFitter
{
    public enum Page { Paper, Floor, Windows, Beds, Rooms }
    public enum Result { Stay, Close, Chose, Turned, Papered, Bedded, Hung, TookUp, TookDown, Built, Refused }

    /// <summary>The right shoulder turns the page as E does, and X takes a window away.</summary>
    public static readonly PadPage Pad = new(RB: Keys.E, X: Keys.X) { NoPointer = false };

    static readonly string[] Names = { "Wallpaper", "Floor", "Windows", "Beds", "Rooms" };
    const int BoxH = 84, Pitch = 40, TabW = 62;

    readonly HighmeadowGame _g;
    Input In => _g.Input;
    public HomeFitter(HighmeadowGame g) => _g = g;

    public Page Now { get; private set; }
    public Wing Room { get; private set; }

    int _house, _sel, _bed, _style, _plan, _cursor, _windowFrom;
    float _stripF, _t, _noteT;
    Wing _fromWing;
    RoomWindow? _carried;
    bool _mouseLeads;
    string _note = "";
    bool _noteBad;

    /// <summary>How much of the bottom of the screen the board takes.</summary>
    public static int Height => BoxH + 38;

    public Building? House(GameState s) => s.Outdoors.BuildingById(_house);

    public void Open(GameState s, Building b, Wing room, Page page = Page.Paper)
    {
        _house = b.Id;
        Room = HomePlans.Of(b).Of(room) != null ? room : Wing.Main;
        _t = 0;
        _note = "";
        _noteT = 0;
        _carried = null;
        _cursor = HomePlans.Inner(b.Kind, Room).X * 2 + HomePlans.Inner(b.Kind, Room).W;
        _plan = Math.Max(0, HomePlans.Wings(b.Kind).ToList().FindIndex(w => HomePlans.Of(b).Of(w) == null));
        _room = s.World;
        Turn(b, page);
        _stripF = Math.Max(0, Chosen);
    }

    /// <summary>For a screenshot: all the way up, with this one chosen.</summary>
    public void DevShow(int n)
    {
        _t = 1;
        if (Now == Page.Rooms) _plan = n; else if (n > 0) Chosen = n;
        _stripF = Chosen;
    }

    World? _room;

    void Turn(Building b, Page page)
    {
        Now = page;
        _note = "";
        if (page == Page.Beds && _room != null && Beds.In(_room, b.Kind, Room).Count == 0 && Beds.In(_room, b.Kind) is { Count: > 0 } beds) Room = HomePlans.WingAt(b.Kind, beds[0].X);
        if (page is Page.Paper or Page.Floor or Page.Beds) Find(b);
        _stripF = Chosen;
    }

    /// <summary>The strip goes to what's on the wall (or floor) of the room now.</summary>
    void Find(Building b)
    {
        if (Now == Page.Beds)
        {
            _bed = Math.Max(0, Beds.All.ToList().FindIndex(p => p.Id == BedNow(b)));
            return;
        }
        if (HomePlans.Of(b).Of(Room) is not { } fit) return;
        _sel = Now == Page.Paper ? HomePlans.Papers.ToList().FindIndex(p => p.Id == fit.Paper) : HomePlans.Floors.ToList().FindIndex(p => p.Id == fit.Floor);
        _sel = Math.Max(0, _sel);
    }

    /// <summary>What the room should be drawn with while it's being chosen.</summary>
    public (Wing, string?, string?)? Trying => Now switch
    {
        Page.Paper => (Room, HomePlans.Papers[_sel].Id, null),
        Page.Floor => (Room, null, HomePlans.Floors[_sel].Id),
        _ => null,
    };

    /// <summary>The bed that stands in the room, or null if there's none.</summary>
    string? BedNow(Building b) => _room != null && Beds.In(_room, b.Kind, Room) is { Count: > 0 } beds ? _room.ObjectAt(beds[0].X, beds[0].Y).Item : null;

    /// <summary>And which bed is being tried in it.</summary>
    public (Wing, string)? TryingBed => Now == Page.Beds ? (Room, Beds.All[_bed].Id) : null;

    /// <summary>What the picture should be centred on, in pixels across the house.</summary>
    public float FocusX(Building b)
    {
        if (Now == Page.Windows) return _cursor * 8;
        var wing = Now == Page.Rooms && HomePlans.Of(b).Of(HomePlans.Wings(b.Kind)[_plan]) != null ? HomePlans.Wings(b.Kind)[_plan] : Room;
        var (x, w) = HomePlans.Inner(b.Kind, wing);
        return (x + w / 2f) * World.Tile;
    }

    static Rectangle Box
    {
        get
        {
            int w = Math.Min(HighmeadowGame.ViewW - 12, 452);
            return new Rectangle((HighmeadowGame.ViewW - w) / 2, HighmeadowGame.ViewH - BoxH - 18, w, BoxH);
        }
    }

    static Rectangle TabAt(int i) => new(Box.X + 10 + i * (TabW + 2), Box.Y - 18, TabW, 17);
    static Rectangle Strip => new(Box.X + 8, Box.Y + 7, Box.Width - 16, 44);
    Rectangle CellAt(int i) => new((int)MathF.Round(Strip.Center.X - 17 + (i - _stripF) * Pitch), Strip.Y + 6, 34, 32);

    int Count => Now switch { Page.Paper => HomePlans.Papers.Count, Page.Floor => HomePlans.Floors.Count, Page.Windows => HomePlans.Windows.Count, Page.Beds => Beds.All.Count, _ => 0 };
    int Chosen
    {
        get => Now == Page.Windows ? _style : Now == Page.Beds ? _bed : _sel;
        set { if (Now == Page.Windows) _style = value; else if (Now == Page.Beds) _bed = value; else _sel = value; }
    }

    void Say(string note, bool bad = false) => (_note, _noteBad, _noteT) = (note, bad, 3.2f);

    // ───────────────────────── Choosing ─────────────────────────

    /// <summary><paramref name="mouse"/> is where the mouse points in the house, in pixels.</summary>
    public Result Update(float dt, GameState s, World room, Vector2 mouse)
    {
        _t += dt;
        _noteT = Math.Max(0, _noteT - dt);
        if (House(s) is not { } b) return Result.Close;
        Scroller.Ease(ref _stripF, Chosen, dt);
        if (In.Cancel || In.BackpackPressed || In.RightPressed && Now != Page.Windows)
        {
            PutBack(b);
            return Result.Close;
        }
        int turn = In.Pressed(Keys.Q) ? -1 : In.Pressed(Keys.E) || In.Pressed(Keys.R) ? 1 : 0;
        for (int i = 0; i < Names.Length; i++) if (In.LeftPressed && TabAt(i).Contains(In.Mouse) && i != (int)Now) turn = i - (int)Now;
        if (turn != 0)
        {
            PutBack(b);
            Turn(b, (Page)(((int)Now + turn + Names.Length) % Names.Length));
            return Result.Turned;
        }
        return Now switch { Page.Windows => Hang(b, room, mouse), Page.Beds => Bed(s, b, room), Page.Rooms => Plan(s, b, room), _ => Paper(s, b) };
    }

    bool Yes => In.Confirm || In.UsePressed;

    Result Paper(GameState s, Building b)
    {
        int step = (In.MenuRight ? 1 : 0) - (In.MenuLeft ? 1 : 0) + In.Wheel * -1;
        bool pick = false;
        if (In.LeftPressed && Strip.Contains(In.Mouse))
            for (int i = 0; i < Count; i++)
                if (CellAt(i).Contains(In.Mouse)) { if (i == _sel) pick = true; else { _sel = i; return Result.Chose; } }
        var plan = HomePlans.Of(b);
        int other = (In.MenuDown ? 1 : 0) - (In.MenuUp ? 1 : 0);
        if (other != 0 && plan.Rooms.Count > 1)
        {
            // The rooms as they stand, from west to east.
            var row = plan.Rooms.Select(r => r.Wing).OrderBy(w => HomePlans.Inner(b.Kind, w).X).ToList();
            Room = row[(row.IndexOf(Room) + other + row.Count) % row.Count];
            Find(b);
            return Result.Turned;
        }
        if (step != 0)
        {
            _sel = (_sel + step + Count) % Count;
            return Result.Chose;
        }
        bool everywhere = In.Pressed(Keys.X) && plan.Rooms.Count > 1;
        if (!pick && !everywhere && !Yes) return Result.Stay;
        var f = Now == Page.Paper ? HomePlans.Papers[_sel] : HomePlans.Floors[_sel];
        bool bought = !HomePlans.Owned(s, Now == Page.Paper ? "paper" : "floor", f);
        foreach (var wing in everywhere ? plan.Rooms.Select(r => r.Wing).ToList() : new List<Wing> { Room })
            if (!HomePlans.Fit(s, b, wing, Now == Page.Paper ? f.Id : null, Now == Page.Floor ? f.Id : null))
            {
                Say($"That's {f.Price}g, and there isn't as much in the purse.", bad: true);
                return Result.Refused;
            }
        Say(everywhere ? "In every room." : bought ? "Yours now, for every room there is." : Now == Page.Paper ? "Up it goes." : "Down it goes.");
        return Result.Papered;
    }

    // ───────────────────────── Beds ─────────────────────────

    Result Bed(GameState s, Building b, World room)
    {
        _room = room;
        int step = (In.MenuRight ? 1 : 0) - (In.MenuLeft ? 1 : 0) - In.Wheel;
        bool pick = false;
        if (In.LeftPressed && Strip.Contains(In.Mouse))
            for (int i = 0; i < Count; i++)
                if (CellAt(i).Contains(In.Mouse)) { if (i == _bed) pick = true; else { _bed = i; return Result.Chose; } }
        var rooms = Beds.In(room, b.Kind).OrderBy(t => t.X).Select(t => HomePlans.WingAt(b.Kind, t.X)).Distinct().ToList();
        int other = (In.MenuDown ? 1 : 0) - (In.MenuUp ? 1 : 0);
        if (other != 0 && rooms.Count > 1)
        {
            Room = rooms[(rooms.IndexOf(Room) + other + rooms.Count) % rooms.Count];
            Find(b);
            return Result.Turned;
        }
        if (step != 0)
        {
            _bed = ((_bed + step) % Count + Count) % Count;
            return Result.Chose;
        }
        bool everywhere = In.Pressed(Keys.X) && rooms.Count > 0;
        if (!pick && !everywhere && !Yes) return Result.Stay;
        if (rooms.Count == 0) { Say("There's no bed in this house. Make one at a workbench and set it down.", bad: true); return Result.Refused; }
        var bed = Beds.All[_bed];
        bool bought = !Beds.Owned(s, bed);
        if (!Beds.Change(s, room, b.Kind, everywhere ? null : Room, bed.Id))
        {
            Say($"That's {bed.Price}g, and there isn't as much in the purse.", bad: true);
            return Result.Refused;
        }
        Say(everywhere && rooms.Count > 1 ? "Every bed in the house." : bought ? "Yours now, for every bed there is." : "Freshly made.");
        return Result.Bedded;
    }

    // ───────────────────────── Windows ─────────────────────────

    /// <summary>The room the cursor is over, and where in it, in half tiles.</summary>
    (RoomFit? Fit, int X) Under(Building b)
    {
        foreach (var fit in HomePlans.Of(b).Rooms)
        {
            var (x, w) = HomePlans.Inner(b.Kind, fit.Wing);
            if (_cursor > x * 2 && _cursor < (x + w) * 2) return (fit, _cursor - x * 2);
        }
        return (null, 0);
    }

    RoomWindow? Pointed(Building b)
    {
        var (fit, x) = Under(b);
        return fit?.Windows.FirstOrDefault(w => Math.Abs(w.X - x) * 8 <= HomePlans.Window(w.Style).W / 2);
    }

    /// <summary>Whether the cursor is on a window (for the self-play).</summary>
    public bool OverWindow(Building b) => Pointed(b) != null;

    /// <summary>A window that was picked up and not put down again goes back where it was.</summary>
    void PutBack(Building b)
    {
        if (_carried == null) return;
        _carried.X = _windowFrom;
        HomePlans.Edit(b).Of(_fromWing)?.Windows.Add(_carried);
        _carried = null;
    }

    Result Hang(Building b, World room, Vector2 mouse)
    {
        if (In.MouseIdle < 0.05f && In.MouseInView && !Box.Contains(In.Mouse)) _mouseLeads = true;
        int step = (In.MenuRight ? 1 : 0) - (In.MenuLeft ? 1 : 0), was = _cursor;
        if (step != 0) _mouseLeads = false;
        if (_mouseLeads && !Box.Contains(In.Mouse)) _cursor = (int)MathF.Round(mouse.X / 8);
        _cursor += step;
        // Kept to the walls there are: past the end of one it goes on in the next room.
        var walls = HomePlans.Of(b).Rooms.Select(r => HomePlans.Inner(b.Kind, r.Wing)).OrderBy(r => r.X).ToList();
        _cursor = Math.Clamp(_cursor, walls[0].X * 2 + 1, (walls[^1].X + walls[^1].W) * 2 - 1);
        for (int i = 0; i + 1 < walls.Count; i++)
        {
            int end = (walls[i].X + walls[i].W) * 2, next = walls[i + 1].X * 2;
            if (_cursor >= end && _cursor <= next) _cursor = step < 0 || step == 0 && _cursor < (end + next) / 2 ? end - 1 : next + 1;
        }
        if (Under(b).Fit is { } here) Room = here.Wing;

        int style = (In.MenuDown ? 1 : 0) - (In.MenuUp ? 1 : 0) - In.Wheel;
        bool onStrip = false;
        if (In.LeftPressed && Strip.Contains(In.Mouse))
            for (int i = 0; i < Count; i++) if (CellAt(i).Contains(In.Mouse)) { style = i - _style; onStrip = true; }
        if (style != 0)
        {
            _style = (_style + style + Count * 8) % Count;
            if (_carried != null) _carried.Style = HomePlans.Windows[_style].Id;
            return Result.Chose;
        }
        bool click = In.LeftPressed && !onStrip && In.MouseInView && !Box.Contains(In.Mouse) && mouse.Y < HomePlans.WallRows * World.Tile + 8;
        if (In.Pressed(Keys.X) || In.Pressed(Keys.Delete) || In.Pressed(Keys.Back) || In.RightPressed)
        {
            if (_carried != null) { _carried = null; Say("Taken away."); return Result.TookDown; }
            if (Pointed(b) is { } gone)
            {
                int gx = gone.X;
                HomePlans.Edit(b).Of(Room)!.Windows.RemoveAll(w => w.X == gx);
                Say("Bricked up, as if there'd never been one.");
                return Result.TookDown;
            }
            if (In.RightPressed) return Result.Close;
            return Result.Stay;
        }
        if (!Yes && !click) return _cursor != was && step != 0 ? Result.Chose : Result.Stay;
        if (_carried == null && Pointed(b) is { } old)
        {
            // Picked up, to be put down somewhere else.
            (_fromWing, _windowFrom) = (Room, old.X);
            HomePlans.Edit(b).Of(Room)!.Windows.RemoveAll(w => w.X == _windowFrom);
            _carried = new RoomWindow { X = _windowFrom, Style = old.Style };
            _style = Math.Max(0, HomePlans.Windows.ToList().FindIndex(w => w.Id == old.Style));
            Say("Now where should it go?");
            return Result.TookUp;
        }
        var (fit, x) = Under(b);
        var window = new RoomWindow { X = x, Style = HomePlans.Windows[_style].Id };
        if (fit == null || Why(b, room, fit, window) is { } why && Refuse(why)) return Result.Refused;
        HomePlans.Edit(b).Of(fit.Wing)!.Windows.Add(window);
        Say(_carried != null ? "There. Much better." : "A new view.");
        _carried = null;
        return Result.Hung;
    }

    bool Refuse(string why)
    {
        Say(why, bad: true);
        return true;
    }

    static string? Why(Building b, World room, RoomFit fit, RoomWindow window) =>
        fit.Windows.Count >= HomePlans.MostWindows(b.Kind, fit.Wing) ? "That's as many windows as this wall can take."
        : !HomePlans.Fits(b.Kind, fit, window) ? "There isn't room for it there."
        : HomePlans.Blocked(room, b.Kind, fit.Wing, window) ? "Something hangs on the wall there." : null;

    // ───────────────────────── New rooms ─────────────────────────

    /// <summary>The room that has just been built.</summary>
    public Wing Fresh { get; private set; }

    Result Plan(GameState s, Building b, World room)
    {
        var wings = HomePlans.Wings(b.Kind).OrderBy(w => HomePlans.Inner(b.Kind, w).X).ToList();
        var now = HomePlans.Wings(b.Kind)[_plan];
        int step = (In.MenuRight || In.MenuDown ? 1 : 0) - (In.MenuLeft || In.MenuUp ? 1 : 0) - In.Wheel;
        bool pick = false;
        if (In.LeftPressed)
            foreach (var w in wings)
                if (PlanRoom(b, w).Contains(In.Mouse)) { if (w == now) pick = true; else step = wings.IndexOf(w) - wings.IndexOf(now); }
        if (In.LeftPressed && BuildButton.Contains(In.Mouse)) pick = true;
        if (step != 0)
        {
            var next = wings[(wings.IndexOf(now) + step + wings.Count * 4) % wings.Count];
            _plan = HomePlans.Wings(b.Kind).ToList().IndexOf(next);
            _note = "";
            return Result.Chose;
        }
        if (!pick && !Yes) return Result.Stay;
        if (HomePlans.Of(b).Of(now) != null) { Say($"The {HomePlans.Name(b.Kind, now).ToLowerInvariant()} is there already.", bad: true); return Result.Refused; }
        if (HomePlans.CantBuild(s, b, now, room) is { } why) { Say(why, bad: true); return Result.Refused; }
        HomePlans.Build(s, b, now, room);
        Fresh = Room = now;
        Say($"The {HomePlans.Name(b.Kind, now).ToLowerInvariant()} is ready!");
        return Result.Built;
    }

    // ───────────────────────── Drawing ─────────────────────────

    /// <summary>In the room itself: the window in hand, and a frame round the one the cursor's on.</summary>
    public void DrawInRoom(SpriteBatch sb, GameState s, World room, Vector2 cam)
    {
        if (Now != Page.Windows || House(s) is not { } b) return;
        var (fit, x) = Under(b);
        if (fit == null) return;
        int left = HomePlans.Inner(b.Kind, fit.Wing).X * World.Tile - (int)cam.X, top = -(int)cam.Y;
        float pulse = 0.7f + 0.3f * MathF.Sin(_t * 6);
        if (_carried == null && Pointed(b) is { } on)
        {
            var r = Sprites.HousePane(on);
            r.Offset(left, top);
            r.Inflate(6, 5);
            Corners(sb, r, Gfx.Gold * pulse);
            return;
        }
        var window = new RoomWindow { X = x, Style = HomePlans.Windows[_style].Id };
        bool ok = Why(b, room, fit, window) == null;
        var pane = Sprites.HousePane(window);
        pane.Offset(left, top);
        var pic = Sprites.HouseWindow(window.Style);
        sb.Draw(pic, new Vector2(pane.Center.X - pic.Width / 2, pane.Y - Sprites.HouseWindowRim), (ok ? Color.White : new Color(255, 120, 110)) * (ok ? 0.86f : 0.7f));
        pane.Inflate(6, 5);
        Corners(sb, pane, (ok ? new Color(150, 255, 160) : new Color(255, 120, 100)) * pulse);
    }

    static void Corners(SpriteBatch sb, Rectangle r, Color c)
    {
        const int n = 5;
        foreach (var (x, y, dx, dy) in new[] { (r.X, r.Y, 1, 1), (r.Right - 1, r.Y, -1, 1), (r.X, r.Bottom - 1, 1, -1), (r.Right - 1, r.Bottom - 1, -1, -1) })
        {
            sb.Fill(dx > 0 ? x : x - n + 1, y, n, 1, c);
            sb.Fill(x, dy > 0 ? y : y - n + 1, 1, n, c);
        }
    }

    public void Draw(SpriteBatch sb, GameState s, World room)
    {
        if (House(s) is not { } b) return;
        var f = Gfx.Font;
        var box = Box;
        float rise = 1 - MathF.Pow(1 - Math.Clamp(_t / 0.22f, 0, 1), 3);
        int down = (int)MathF.Round((1 - rise) * (BoxH + 30));
        box.Y += down;
        for (int i = 0; i < Names.Length; i++)
        {
            var tab = TabAt(i);
            tab.Y += down + (i == (int)Now ? 0 : 2);
            sb.Fill(new Rectangle(tab.X, tab.Y + 1, tab.Width, tab.Height), Hex(0x170C08));
            sb.Fill(new Rectangle(tab.X + 1, tab.Y, tab.Width - 2, tab.Height), Hex(0x170C08));
            sb.Fill(new Rectangle(tab.X + 1, tab.Y + 1, tab.Width - 2, tab.Height), i == (int)Now ? Gfx.Parchment : Hex(0x6E4426));
            if (i != (int)Now) sb.Fill(new Rectangle(tab.X + 1, tab.Y + 1, tab.Width - 2, 1), Hex(0x9A6A3C));
            f.DrawCentered(sb, Names[i], new Vector2(tab.Center.X, tab.Y + 4), i == (int)Now ? Gfx.TextDark : Hex(0xF4E4C1));
        }
        sb.Panel(box);
        // Whose room it is, on a plank at the right end.
        string where = Now == Page.Rooms ? $"{s.Gold}g" : HomePlans.Name(b.Kind, Room);
        int ww = f.Measure(where) + 14;
        var sign = new Rectangle(box.Right - ww - 8, box.Y - 18, ww, 14);
        Ui.Plank(sb, sign);
        f.Draw(sb, where, new Vector2(sign.X + 7, sign.Y + 3), Hex(0xFFF3D6));

        if (Now == Page.Rooms) DrawPlan(sb, s, b, room, box, down);
        else DrawStrip(sb, s, b, box, down);
        if (_note.Length > 0 && _noteT > 0)
            f.DrawCentered(sb, _note, new Vector2(box.Center.X, box.Bottom - 15), (_noteBad ? Hex(0xB5452F) : Hex(0x3F8236)) * Math.Min(1, _noteT * 2));

        int y = HighmeadowGame.ViewH - 14 + down;
        int right = box.Right - 4;
        bool more = HomePlans.Of(b).Rooms.Count > 1;
        switch (Now)
        {
            case Page.Windows when _carried != null: Ui.Hints(sb, right, y, ("C", "put it here"), ("W S", "other kind"), ("X", "take away"), ("Esc", "put back")); break;
            case Page.Windows when Pointed(b) != null: Ui.Hints(sb, right, y, ("A D", "along the wall"), ("C", "pick up"), ("X", "take away"), ("Q E", "pages"), ("Esc", "done")); break;
            case Page.Windows: Ui.Hints(sb, right, y, ("A D", "along the wall"), ("W S", "kind"), ("C", "put one in"), ("Q E", "pages"), ("Esc", "done")); break;
            case Page.Beds when _room != null && Beds.In(_room, b.Kind).Count > 1: Ui.Hints(sb, right, y, ("A D", "choose"), ("C", "this bed"), ("X", "every bed"), ("W S", "next room"), ("Q E", "pages"), ("Esc", "done")); break;
            case Page.Beds: Ui.Hints(sb, right, y, ("A D", "choose"), ("C", "take it"), ("Q E", "pages"), ("Esc", "done")); break;
            case Page.Rooms: Ui.Hints(sb, right, y, ("A D", "choose"), ("C", "build"), ("Q E", "pages"), ("Esc", "done")); break;
            default:
                if (more) Ui.Hints(sb, right, y, ("A D", "choose"), ("C", "this room"), ("X", "every room"), ("W S", "next room"), ("Q E", "pages"), ("Esc", "done"));
                else Ui.Hints(sb, right, y, ("A D", "choose"), ("C", Now == Page.Paper ? "put it up" : "lay it"), ("Q E", "pages"), ("Esc", "done"));
                break;
        }
    }

    void DrawStrip(SpriteBatch sb, GameState s, Building b, Rectangle box, int down)
    {
        var f = Gfx.Font;
        var strip = Strip;
        strip.Y += down;
        sb.Fill(strip, Gfx.ParchmentDark);
        sb.Fill(new Rectangle(strip.X, strip.Y, strip.Width, 1), Hex(0xC9AE7C));
        var fit = HomePlans.Of(b).Of(Room);
        string? bedNow = Now == Page.Beds ? BedNow(b) : null;
        Scroller.BeginClip(sb, strip);
        for (int i = 0; i < Count; i++)
        {
            var r = CellAt(i);
            r.Y += down;
            if (r.Right < strip.X - 4 || r.X > strip.Right + 4) continue;
            bool chosen = i == Chosen;
            if (Now == Page.Windows)
            {
                var pic = Sprites.HouseWindow(HomePlans.Windows[i].Id);
                if (chosen) sb.Fill(new Rectangle(r.X - 2, strip.Y + 2, r.Width + 4, strip.Height - 4), Gfx.Parchment);
                sb.Draw(pic, new Vector2(r.Center.X - pic.Width / 2, r.Center.Y - pic.Height / 2), Color.White * (chosen ? 1 : 0.8f));
                if (chosen) sb.Border(new Rectangle(r.X - 3, strip.Y + 1, r.Width + 6, strip.Height - 2), Hex(0xD9502F));
                continue;
            }
            if (Now == Page.Beds)
            {
                var pic = Sprites.Placed[Beds.All[i].Id][0];
                if (chosen) sb.Fill(new Rectangle(r.X - 2, strip.Y + 2, r.Width + 4, strip.Height - 4), Gfx.Parchment);
                sb.Draw(pic, new Vector2(r.Center.X - pic.Width / 2, strip.Bottom - 3 - pic.Height), Color.White * (chosen ? 1 : 0.85f));
                if (chosen) sb.Border(new Rectangle(r.X - 3, strip.Y + 1, r.Width + 6, strip.Height - 2), Hex(0xD9502F));
                if (Beds.All[i].Id == bedNow) Tick(sb, r);
                continue;
            }
            var p = Now == Page.Paper ? HomePlans.Papers[i] : HomePlans.Floors[i];
            sb.Fill(new Rectangle(r.X - 1, r.Y, r.Width + 2, r.Height), Hex(0x5A3A22));
            sb.Draw(Sprites.HouseSwatch(Now == Page.Floor, p.Id), new Vector2(r.X, r.Y + 1), Color.White);
            if (chosen)
            {
                sb.Border(new Rectangle(r.X - 2, r.Y - 1, r.Width + 4, r.Height + 2), Hex(0xD9502F));
                sb.Border(new Rectangle(r.X - 3, r.Y - 2, r.Width + 6, r.Height + 4), Gfx.Gold);
            }
            if (fit != null && p.Id == (Now == Page.Paper ? fit.Paper : fit.Floor))
                Tick(sb, r);
        }
        Scroller.EndClip(sb);
        int y = strip.Bottom + 5;
        if (Now == Page.Windows)
        {
            var kind = HomePlans.Windows[_style];
            f.Draw(sb, kind.Name, new Vector2(box.X + 10, y), Gfx.TextDark);
            var note = $"{fit?.Windows.Count ?? 0} of {HomePlans.MostWindows(b.Kind, Room)} in this wall";
            f.Draw(sb, note, new Vector2(box.Right - 10 - f.Measure(note), y), Gfx.TextMid);
            return;
        }
        var now = Now == Page.Beds ? Beds.All[_bed] : Now == Page.Paper ? HomePlans.Papers[_sel] : HomePlans.Floors[_sel];
        f.Draw(sb, now.Name, new Vector2(box.X + 10, y), Gfx.TextDark);
        bool owned = HomePlans.Owned(s, Now switch { Page.Beds => "bed", Page.Paper => "paper", _ => "floor" }, now);
        string every = Now == Page.Beds ? "every bed" : "every room";
        string price = now.Price == 0 ? "costs nothing" : owned ? $"yours, for {every}" : $"{now.Price}g, then yours for {every}";
        int px = box.Right - 10 - f.Measure(price);
        if (!owned) sb.Draw(Sprites.Coin, new Vector2(px - 13, y), Color.White);
        f.Draw(sb, price, new Vector2(px, y), owned || s.Gold >= now.Price ? owned ? Gfx.TextMid : Hex(0x3F8236) : Hex(0xB5452F));
    }

    /// <summary>What's there now has a tick on it.</summary>
    static void Tick(SpriteBatch sb, Rectangle r)
    {
        sb.Fill(new Rectangle(r.Right - 10, r.Y + 2, 9, 9), Hex(0x3F8236));
        for (int k = 0; k < 3; k++) sb.Fill(r.Right - 8 + k, r.Y + 6 + k, 1, 2, Color.White);
        for (int k = 0; k < 4; k++) sb.Fill(r.Right - 6 + k, r.Y + 8 - k, 1, 2, Color.White);
    }

    // The plan of the house: four pixels to a tile.
    const int PlanScale = 4;
    static int PlanLeft => Box.X + 12;

    /// <summary>A room on the plan. A house without its outer rooms isn't drawn any narrower: they're there in dots.</summary>
    Rectangle PlanRoom(Building b, Wing wing)
    {
        var wings = HomePlans.Wings(b.Kind);
        int scale = PlanScale, from = wings.Contains(Wing.FarWest) ? 0 : HomePlans.SideW;
        if (b.Kind == BuildingKind.Workshop) scale = 3;
        var (x, w) = HomePlans.Inner(b.Kind, wing);
        return new Rectangle(PlanLeft + (x - from) * scale, Box.Y + 14, w * scale, HomePlans.MapH(b.Kind) * scale - 4);
    }

    static Rectangle BuildButton => new(Box.Right - 66, Box.Bottom - 24, 56, 16);

    void DrawPlan(SpriteBatch sb, GameState s, Building b, World room, Rectangle box, int down)
    {
        var f = Gfx.Font;
        var plan = HomePlans.Of(b);
        var chosen = HomePlans.Wings(b.Kind)[_plan];
        // Blue paper with a white grid, like a builder's drawing.
        var first = PlanRoom(b, HomePlans.Wings(b.Kind).OrderBy(w => HomePlans.Inner(b.Kind, w).X).First());
        var last = PlanRoom(b, HomePlans.Wings(b.Kind).OrderBy(w => HomePlans.Inner(b.Kind, w).X).Last());
        var sheet = new Rectangle(first.X - 6, first.Y - 6 + down, last.Right - first.X + 12, first.Height + 12);
        sb.Fill(sheet, Hex(0x2E5A8A));
        for (int x = sheet.X + 4; x < sheet.Right; x += 8) sb.Fill(x, sheet.Y, 1, sheet.Height, Color.White * 0.07f);
        for (int y = sheet.Y + 4; y < sheet.Bottom; y += 8) sb.Fill(sheet.X, y, sheet.Width, 1, Color.White * 0.07f);
        foreach (var wing in HomePlans.Wings(b.Kind).Append(Wing.Main))
        {
            var r = PlanRoom(b, wing);
            r.Y += down;
            bool there = plan.Of(wing) != null, sel = wing == chosen;
            if (there)
            {
                sb.Fill(r, Color.White * (sel ? 0.34f : 0.2f));
                sb.Border(r, Color.White);
                foreach (var w in plan.Of(wing)!.Windows) sb.Fill(r.X + w.X * r.Width / (HomePlans.Inner(b.Kind, wing).W * 2) - 2, r.Y - 1, 5, 3, Hex(0x9AD0F4));
                if (wing == Wing.Main) sb.Fill(r.Center.X, r.Bottom - 1, 5, 2, Hex(0x2E5A8A));
            }
            else
            {
                var c = Color.White * (sel ? 0.95f : 0.5f);
                for (int x = r.X; x < r.Right; x += 4) { sb.Fill(x, r.Y, 2, 1, c); sb.Fill(x, r.Bottom - 1, 2, 1, c); }
                for (int y = r.Y; y < r.Bottom; y += 4) { sb.Fill(r.X, y, 1, 2, c); sb.Fill(r.Right - 1, y, 1, 2, c); }
                sb.Fill(r.Center.X - 3, r.Center.Y, 7, 1, c); sb.Fill(r.Center.X, r.Center.Y - 3, 1, 7, c);
            }
            if (sel) sb.Border(new Rectangle(r.X - 2, r.Y - 2, r.Width + 4, r.Height + 4), Gfx.Gold * (0.75f + 0.25f * MathF.Sin(_t * 5)));
        }
        // What the chosen one is, and what it takes.
        int tx = sheet.Right + 10, ty = box.Y + 9;
        f.Draw(sb, HomePlans.Name(b.Kind, chosen), new Vector2(tx, ty), Gfx.TextDark);
        if (plan.Of(chosen) != null) { f.Draw(sb, "It's built.", new Vector2(tx, ty + 12), Gfx.TextMid); return; }
        if (plan.Of(HomePlans.Through(chosen)) == null)
        {
            f.Draw(sb, $"after the {HomePlans.Name(b.Kind, HomePlans.Through(chosen)).ToLowerInvariant()}", new Vector2(tx, ty + 12), Gfx.TextMid);
            return;
        }
        var (gold, needs) = HomePlans.Cost(b.Kind, plan.Extra);
        sb.Draw(Sprites.Coin, new Vector2(tx, ty + 12), Color.White);
        f.Draw(sb, $"{gold}g", new Vector2(tx + 13, ty + 12), s.IsCreative || s.Gold >= gold ? Hex(0x3F8236) : Hex(0xB5452F));
        for (int i = 0; i < needs.Length; i++)
        {
            int nx = tx + i % 2 * 62, ny = ty + 25 + i / 2 * 17, have = s.Inventory.Count(needs[i]);
            sb.Draw(Sprites.Icon(needs[i].Item), new Vector2(nx - 2, ny - 3), Color.White);
            f.Draw(sb, $"{Math.Min(have, 999)}/{needs[i].Count}", new Vector2(nx + 16, ny + 2), s.IsCreative || have >= needs[i].Count ? Hex(0x3F8236) : Hex(0xB5452F));
        }
        if (_note.Length > 0 && _noteT > 0) return;
        bool can = HomePlans.CantBuild(s, b, chosen, room) == null;
        var button = BuildButton;
        button.Y += down;
        sb.Fill(button, can ? Hex(0x2A170D) : Hex(0x8E7E66));
        sb.Fill(new Rectangle(button.X + 1, button.Y + 1, button.Width - 2, button.Height - 2), can ? Hex(0x4E8A46) : Hex(0xA89A80));
        if (can) sb.Fill(new Rectangle(button.X + 1, button.Y + 1, button.Width - 2, 1), Hex(0x86BE6A));
        f.DrawCentered(sb, "Build", new Vector2(button.Center.X, button.Y + 5), can ? Color.White : Hex(0xD8CDB4));
    }
}
