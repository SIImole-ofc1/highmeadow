using Highmeadow.Art;
using Highmeadow.Art.Scenery;
using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Play;

/// <summary>
/// The book of beasts, as it lies open over the backpack: it's dropped there shut, falls open, and its pages bend as they're
/// turned. First what's in it, a little picture of each; then two pages for every beast. On the left its name, a picture of
/// it going to and fro where it lives, and its numbers in this world; on the right where it's met, how to beat it and what
/// it leaves. A picture is in ink only until one of them has been beaten; then colour runs into it each time it's opened.
/// </summary>
public sealed partial class Journal
{
    static IReadOnlyList<BeastPage> All => Bestiary.All;

    /// <summary>Where its parts begin: what's in it, the beasts, the lords of the ruins, those that are called.</summary>
    static readonly int[] Parts = { 0, 1, 1 + All.TakeWhile(p => !p.Boss).Count(), 1 + All.TakeWhile(p => !Summons.IsSummoned(p.Kind)).Count() };

    // It falls, its cover opens, and three leaves follow it over.
    const float Fall = 0.17f, Cover = 0.28f, LeafAfter = 0.10f, LeafGap = 0.05f, LeafOpening = 0.27f;
    const float Settled = Fall + LeafAfter + 2 * LeafGap + LeafOpening;
    // Turning: one leaf, or a few one after another.
    const float LeafTime = 0.36f, Gap = 0.055f;
    const float Gone = 0.27f;

    readonly HighmeadowGame _g;
    readonly Layer _before = new(), _after = new(), _dye = new();
    readonly Solid _solid = new(), _back = new();

    int _top;
    float _time, _t = -1, _gone = -1, _turn = -1, _open;
    int _at, _from, _leaves, _pick;
    bool _snapped, _thumped;
    float _read, _readTo;
    int _more;
    float _wheelRest;

    void Sfx(string n, float v = 1) => _g.Audio.Play(n, v);

    /// <summary>It's lying there (or on its way down).</summary>
    public bool Lying => _t >= 0 && _gone < 0;

    /// <summary>True once, when it has landed on the pack.</summary>
    public bool Thumped { get { bool t = _thumped; _thumped = false; return t; } }

    public Journal(HighmeadowGame g) => _g = g;

    // ───────────────────────── What it's made of ─────────────────────────

    sealed class Pieces
    {
        public readonly TomePlan Plan;
        public readonly Print Open, Frame, Vine, Front, Inside, Small;
        public Pieces(TomePlan p)
        {
            Plan = p;
            Print Do(Func<Canvas> f) => new(f, ahead: true);
            Open = Do(() => Tome.Open(p));
            Frame = Do(() => Tome.Frame(p));
            Vine = Do(() => Tome.Vine(p.InR.Height + 4));
            Front = Do(() => Tome.Front(p));
            Inside = Do(() => Tome.Inside(p));
            Small = Do(() => Minis(p));
        }
        public void Dispose() { foreach (var p in new[] { Open, Frame, Vine, Front, Inside, Small }) p.Dispose(); }
    }

    static Pieces? _made;
    static Print? _seal, _link, _linkEdge;
    static Print[]? _marks, _drawings;

    /// <summary>As big as there's room for under the backpack's tabs.</summary>
    static (int W, int H) Size(int top)
    {
        int h = Math.Clamp((HighmeadowGame.ViewH - top - 14) / 4 * 4, 200, 280);
        return (Math.Clamp((int)(h * 1.87f) / 4 * 4, 412, Math.Min(500, Math.Max(412, HighmeadowGame.ViewW - 48))), h);
    }

    /// <summary>Has the book painted ahead of time, to lie with its upper edge at this height.</summary>
    public static void GetReady(int top)
    {
        Print Do(Func<Canvas> f) => new(f, ahead: true);
        _seal ??= Do(Tome.Seal);
        _link ??= Do(() => Tome.Link(false));
        _linkEdge ??= Do(() => Tome.Link(true));
        _marks ??= Enumerable.Range(0, 4).Select(i => Do(() => Tome.Mark(i))).ToArray();
        _drawings ??= Enumerable.Range(0, 4).Select(i => Do(() => Tome.Drawing(i))).ToArray();
        var (w, h) = Size(top);
        if (_made is { } have && have.Plan.W == w && have.Plan.H == h) return;
        _made?.Dispose();
        _made = new Pieces(new TomePlan(w, h));
    }

    TomePlan Plan => _made!.Plan;

    /// <summary>Where the corner of its boards is when it lies open.</summary>
    Point Corner => new((HighmeadowGame.ViewW - Plan.W) / 2, _top);

    /// <summary>Where the key hints go: under it, from its right edge.</summary>
    public Point HintsAt => new(Corner.X + Plan.W - 14, Math.Min(Corner.Y + Plan.H + 3, HighmeadowGame.ViewH - 14));

    public Rectangle Bounds => new(Corner.X - 6, Corner.Y - 4, Plan.W + 24, Plan.H + 8);

    // ───────────────────────── Its life ─────────────────────────

    /// <summary>here: it should be lying open, with its upper edge at top.</summary>
    public void Update(float dt, GameState s, Input input, bool here, int top)
    {
        _top = top;
        if (here && !Lying) PutDown();
        if (!here && Lying) TakeAway();
        Settle(dt);
        if (Lying) Read(dt, s, input);
    }

    void PutDown()
    {
        GetReady(_top);
        (_t, _gone, _turn, _open, _thumped) = (0, -1, -1, 0, false);
        (_read, _readTo) = (0, 0);
        _dust.Clear();
        _ribbon.Hang(RibbonAt);
        _chain.Hang(ChainAt);
        Ahead(_at);
        Sfx("tomefall", 0.8f);
    }

    public void TakeAway()
    {
        if (!Lying) return;
        (_gone, _snapped, _turn) = (0, false, -1);
        Sfx("tomeaway", 0.55f);
    }

    /// <summary>Runs on what moves by itself: also while it's falling out of sight.</summary>
    public void Settle(float dt)
    {
        _time += dt;
        if (_t < 0) return;
        if (_gone >= 0)
        {
            _gone += dt;
            if (_gone > Gone) (_t, _gone) = (-1, -1);
            return;
        }
        float was = _t;
        _t += dt;
        if (was < Fall && _t >= Fall)
        {
            _thumped = true;
            _ribbon.Push(new Vector2(90, -260));
            _chain.Push(new Vector2(-150, -300));
            Puff();
        }
        if (_t < Settled) _open = 0;
        else if (_turn < 0) _open += dt;
        if (_turn >= 0)
        {
            _turn += dt;
            if (_turn >= LeafTime + (_leaves - 1) * Gap) _turn = -1;
        }
        _readTo = Math.Clamp(_readTo, 0, _more);
        _read += (_readTo - _read) * Math.Min(1, dt * 18);
        if (MathF.Abs(_read - _readTo) < 0.3f) _read = _readTo;
        _wheelRest -= dt;
        if (_devTo >= 0 && _open > 0.1f) { int to = _devTo; _devTo = -1; Go(to); }
        _ribbon.Move(RibbonAt, dt);
        _chain.Move(ChainAt, dt);
        MoveDust(dt);
        foreach (var sc in _scenes.Values) if (sc.Shown) { sc.Colour?.Update(dt); sc.Shown = false; }
    }

    /// <summary>For a film: turns to this page as soon as it's lying open.</summary>
    public void DevTurn(int to) => _devTo = to;
    int _devTo = -1;

    /// <summary>For a picture: open it at a beast's page (or at what's in it).</summary>
    public void Show(string id) => _at = _from = 1 + All.ToList().FindIndex(p => p.Id == id);

    void Go(int to)
    {
        to = Math.Clamp(to, 0, All.Count);
        if (to == _at || _t < Fall + 0.1f) return;
        (_from, _at, _turn, _snapped, _open) = (_at, to, 0, false, 0);
        (_wasRead, _read, _readTo) = (_read, 0, 0);
        _leaves = Math.Clamp(1 + Math.Abs(to - _from) / 4, 1, 5);
        if (to > 0) _pick = to - 1;
        float way = to > _from ? -1 : 1;
        _ribbon.Push(new Vector2(way * 130, -40));
        _chain.Push(new Vector2(way * 26, 0));
        Ahead(to);
        Sfx(_leaves > 1 ? "tomepages" : to % 2 == 0 ? "tomepage" : "tomepage2", 0.6f);
    }

    float _wasRead;

    // ───────────────────────── Reading it ─────────────────────────

    int Part => _at >= Parts[3] ? 3 : _at >= Parts[2] ? 2 : _at >= 1 ? 1 : 0;

    Rectangle MarkRect(int i)
    {
        bool out_ = Part == i;
        return new Rectangle(Corner.X + Plan.W - TomePlan.Board - (out_ ? 6 : 10), Corner.Y + 34 + i * 21, Tome.MarkW, Tome.MarkH);
    }

    Rectangle Next => new(Corner.X + Plan.InR.Right - 22, Corner.Y + Plan.PageR.Bottom - 22, 30, 20);
    Rectangle Back => new(Corner.X + Plan.PageL.X - 3, Corner.Y + Plan.PageL.Bottom - 20, 30, 20);

    void Read(float dt, GameState s, Input input)
    {
        var m = input.Mouse;
        bool moved = input.MouseInView && input.MouseIdle < 0.1f;
        for (int i = 0; i < 4; i++)
            if (input.LeftPressed && MarkRect(i).Contains(m)) { Go(Parts[i]); return; }
        if (input.Pressed(Keys.Home) || input.Pressed(Keys.Back) || input.PadPressed(Buttons.Y)) { Go(0); return; }
        if (_at == 0)
        {
            if (moved || input.LeftPressed)
                for (int i = 0; i < All.Count; i++)
                    if (Cell(i).Contains(m))
                    {
                        if (_pick != i && !input.LeftPressed) Sfx("select", 0.14f);
                        _pick = i;
                        if (input.LeftPressed) { Go(i + 1); return; }
                    }
            int was = _pick;
            if (input.MenuLeft) _pick = Math.Max(0, _pick - 1);
            if (input.MenuRight) _pick = Math.Min(All.Count - 1, _pick + 1);
            if (input.MenuUp) _pick = Beside(-1);
            if (input.MenuDown) _pick = Beside(1);
            if (was != _pick) Sfx("select", 0.4f);
            if (input.Confirm) { Go(_pick + 1); return; }
            if (input.LeftPressed && Next.Contains(m) || Turned(input) > 0 || input.Pressed(Keys.PageDown)) Go(1);
            return;
        }
        int by = 0;
        if (input.MenuRight || input.MenuDown || input.LeftPressed && Next.Contains(m)) by = 1;
        if (input.MenuLeft || input.MenuUp || input.LeftPressed && Back.Contains(m)) by = -1;
        // The wheel reads on where there's more to read, and turns the pages otherwise.
        if (input.Wheel != 0 && _more > 0 && m.X > Corner.X + Plan.Mid) _readTo = Math.Clamp(_readTo - input.Wheel * 20, 0, _more);
        else if (Turned(input) is var t && t != 0) by = t;
        if (input.Pressed(Keys.PageDown)) { if (_readTo < _more) _readTo = Math.Min(_more, _readTo + 60); else { Go(Part < 3 ? Parts[Part + 1] : All.Count); return; } }
        if (input.Pressed(Keys.PageUp)) { if (_readTo > 0) _readTo = Math.Max(0, _readTo - 60); else { Go(_at > Parts[Part] ? Parts[Part] : Parts[Part - 1]); return; } }
        if (by != 0) Go(_at + by);
    }

    /// <summary>The wheel turns one page at a time, however fast it's spun.</summary>
    int Turned(Input input)
    {
        if (input.Wheel == 0 || _wheelRest > 0) return 0;
        _wheelRest = 0.13f;
        return input.Wheel > 0 ? -1 : 1;
    }

    /// <summary>The nearest little picture in the row above or below the chosen one.</summary>
    int Beside(int dir)
    {
        var from = Cell(_pick).Center;
        int best = _pick;
        float near = float.MaxValue;
        for (int i = 0; i < All.Count; i++)
        {
            var c = Cell(i).Center;
            float down = (c.Y - from.Y) * dir;
            if (down < 6) continue;
            float far = down * 3 + Math.Abs(c.X - from.X);
            if (far < near) (near, best) = (far, i);
        }
        return best;
    }

    // ───────────────────────── The ribbon, the chain and the dust ─────────────────────────

    readonly Strand _ribbon = new(8, 5, 1100, 3.4f), _chain = new(8, 6, 2200, 1.3f);
    Vector2 RibbonAt => new(Corner.X + Plan.Mid + 3, Corner.Y + Plan.H - TomePlan.Board - 2);
    Vector2 ChainAt => new(Corner.X + 9, Corner.Y + Plan.H - 5);

    struct Mote { public Vector2 P, V; public float Age, Life, Size; public Color C; }
    readonly List<Mote> _dust = new();
    readonly Random _rng = new();
    float Any => (float)_rng.NextDouble();

    void Puff()
    {
        var o = Corner;
        for (int i = 0; i < 26; i++)
        {
            float side = i % 2 == 0 ? -1 : 1;
            _dust.Add(new Mote
            {
                P = new Vector2(HighmeadowGame.ViewW / 2f + side * Plan.Mid * (0.3f + 0.24f * Any), o.Y + Plan.H * (0.55f + 0.42f * Any)),
                V = new Vector2(side * (60 + 190 * Any), -14 - 50 * Any), Life = 0.3f + 0.5f * Any, Size = 1 + 2.4f * Any, C = Hex(i % 3 == 0 ? 0xB79A72u : 0x8C7050u),
            });
        }
    }

    void MoveDust(float dt)
    {
        for (int i = _dust.Count - 1; i >= 0; i--)
        {
            var d = _dust[i];
            d.Age += dt;
            if (d.Age >= d.Life) { _dust.RemoveAt(i); continue; }
            d.V *= 1 - Math.Min(0.9f, 4.5f * dt);
            d.V.Y += 30 * dt;
            d.P += d.V * dt;
            _dust[i] = d;
        }
    }

    // ───────────────────────── The pictures ─────────────────────────

    sealed class Scene
    {
        public readonly Task<(Picture Place, List<Color[]> Ink, Canvas Strip, int Many)> Job;
        public PicturePane? Colour, Ink;
        public Texture2D? Beast;
        public bool Shown;
        public Scene(BeastPage of, int w, int h) => Job = Task.Run(() =>
        {
            var place = Lairs.Of(Home(of), w, h);
            var (strip, many) = Big(of, w, h);
            return (place, Tome.Engrave(place), strip, many);
        });

        /// <summary>Hangs one more of its sheets; false while there's nothing to be seen yet.</summary>
        public bool Ready()
        {
            if (Beast != null) return true;
            if (!Job.IsCompletedSuccessfully) return false;
            var (place, ink, strip, _) = Job.Result;
            Colour = new PicturePane(place);
            Ink = new PicturePane(place, ink, Tome.Inked);
            Beast = new Texture2D(Gfx.Device, strip.W, strip.H);
            GlUpload.Set(Beast, null, strip.Premultiplied());
            return true;
        }
    }

    readonly Dictionary<(string, int), Scene> _scenes = new();

    Scene SceneOf(BeastPage p)
    {
        var key = (p.Id, Plan.Pic.Width);
        if (!_scenes.TryGetValue(key, out var sc)) _scenes[key] = sc = new Scene(p, Plan.Pic.Width, Plan.Pic.Height);
        return sc;
    }

    /// <summary>Has the pictures of these pages painted, and of the ones beside them.</summary>
    void Ahead(int at)
    {
        foreach (int i in new[] { at, at + 1, at - 1 })
            if (i >= 1 && i <= All.Count) SceneOf(All[i - 1]);
    }

    /// <summary>The place a beast is pictured in: a boss has a lair of its own, the others share them.</summary>
    static MonsterKind Home(BeastPage p) => p.Kind switch
    {
        MonsterKind.Slime => MonsterKind.ShadowStag,
        MonsterKind.Gnome => MonsterKind.PumpkinKing,
        MonsterKind.Skeleton => p.Skeleton switch { SkeletonType.Knife => MonsterKind.BoneColossus, SkeletonType.Shield => MonsterKind.Golem, SkeletonType.Archer => MonsterKind.King, SkeletonType.Brute => MonsterKind.BoneColossus, _ => MonsterKind.WraithLord },
        MonsterKind.Bat => MonsterKind.MoonMoth,
        MonsterKind.Wolf => MonsterKind.DireAlpha,
        MonsterKind.Ghost => MonsterKind.WraithLord,
        MonsterKind.Mage => MonsterKind.Archmage,
        MonsterKind.Mimic => MonsterKind.Golem,
        MonsterKind.Spider => MonsterKind.BroodQueen,
        MonsterKind.Weaver => MonsterKind.VenomMother,
        var boss => boss,
    };

    static bool Flies(MonsterKind kind) => kind is MonsterKind.Bat or MonsterKind.Ghost or MonsterKind.StormRoc or MonsterKind.MoonMoth or MonsterKind.HiveEmpress or MonsterKind.WraithLord;

    /// <summary>All of a beast's frames cut to where there's something of it in any of them.</summary>
    static Canvas[] Cut(BeastPage of)
    {
        var all = Sprites.BeastFrames(of.Kind, of.Skeleton);
        int x0 = 999, y0 = 999, x1 = 0, y1 = 0;
        foreach (var f in all)
        {
            var (a, b, c, d) = Storybook.Bounds(f);
            (x0, y0, x1, y1) = (Math.Min(x0, a), Math.Min(y0, b), Math.Max(x1, c), Math.Max(y1, d));
        }
        return all.Select(f =>
        {
            var o = new Canvas(x1 - x0, y1 - y0);
            for (int y = 0; y < o.H; y++) for (int x = 0; x < o.W; x++) o.Set(x, y, f.Get(x0 + x, y0 + y));
            return o;
        }).ToArray();
    }

    /// <summary>A beast's frames side by side, as big as its picture has room for.</summary>
    static (Canvas Strip, int Many) Big(BeastPage of, int w, int h)
    {
        var frames = Cut(of);
        int k = Math.Min(of.Boss ? 3 : 4, Cutouts.Fit(frames[0].W + 2, frames[0].H + 2, w * 0.80f, h * (of.Boss ? 0.92f : 0.62f)));
        var big = frames.Select(f => Cutouts.Of(f, k, 0)).ToArray();
        var strip = new Canvas(big[0].W * big.Length, big[0].H);
        for (int i = 0; i < big.Length; i++) strip.Blit(big[i], i * big[0].W, 0);
        return (strip, big.Length);
    }

    /// <summary>All the little pictures for the page that says what's in the book, one row, each in a box this big.</summary>
    static Canvas Minis(TomePlan p)
    {
        var (w, h) = MiniBox(p);
        var sheet = new Canvas(w * All.Count, h);
        Parallel.For(0, All.Count, Easel.Hands, i =>
        {
            var f = Cut(All[i])[0];
            int bw = CellSize(p, i).X - 6, bh = CellSize(p, i).Y - 7;
            Canvas small;
            float fit = Math.Min((bw - 2) / (float)f.W, (bh - 2) / (float)f.H);
            if (fit >= 1) small = Cutouts.Of(f, Math.Min(3, (int)fit), 0);
            else
            {
                // Shrunk: every pixel the middle colour of those it stands for.
                int sw = Math.Max(1, (int)(f.W * fit)), sh = Math.Max(1, (int)(f.H * fit));
                small = new Canvas(sw + 2, sh + 2);
                for (int y = 0; y < sh; y++)
                    for (int x = 0; x < sw; x++)
                    {
                        Vector3 sum = default;
                        int n = 0, all = 0;
                        for (int yy = (int)(y / fit); yy < Math.Min(f.H, (int)MathF.Ceiling((y + 1) / fit)); yy++)
                            for (int xx = (int)(x / fit); xx < Math.Min(f.W, (int)MathF.Ceiling((x + 1) / fit)); xx++)
                            {
                                all++;
                                if (f.Get(xx, yy) is { A: > 0 } c) { sum += c.ToVector3(); n++; }
                            }
                        if (n * 2 > all) small.Set(x + 1, y + 1, new Color(sum / n));
                    }
                small.Outline(Hex(0x2A1712));
            }
            for (int y = 0; y < small.H; y++)
                for (int x = 0; x < small.W; x++)
                    if (small.Get(x, y) is { A: > 0 } c && h - small.H + y is >= 0 and var ty && (w - small.W) / 2 + x is >= 0 and var tx && tx < w) sheet.Px[ty * sheet.W + i * w + tx] = c;
        });
        return sheet;
    }

    static (int W, int H) MiniBox(TomePlan p) => (Math.Max(CellSize(p, 0).X, CellSize(p, All.Count - 1).X), Math.Max(CellSize(p, 0).Y, CellSize(p, All.Count - 1).Y));

    const int TitleH = 38, PartH = 18;

    static Point CellSize(TomePlan p, int i) => i < Parts[2] - 1
        ? new Point(p.InL.Width / 5, Math.Min(46, (p.InL.Height - TitleH - 16) / 3))
        : new Point(p.InR.Width / 6, Math.Min(36, (p.InR.Height - 2 * PartH - 13) / 5));

    /// <summary>Where a beast's little picture is on the page that says what's in the book.</summary>
    Rectangle Cell(int i)
    {
        var p = Plan;
        var size = CellSize(p, i);
        int lords = Parts[2] - 1, called = Parts[3] - 1;
        var (room, first, count, cols, top) = i < lords ? (p.InL, 0, lords, 5, p.InL.Y + TitleH)
            : i < called ? (p.InR, lords, called - lords, 6, p.InR.Y + PartH) : (p.InR, called, All.Count - called, 6, p.InR.Y + 2 * PartH + 2 * size.Y);
        int k = i - first, row = k / cols, inRow = Math.Min(cols, count - row * cols);
        return new Rectangle(Corner.X + room.X + (room.Width - inRow * size.X) / 2 + k % cols * size.X, Corner.Y + top + row * size.Y, size.X, size.Y);
    }

    // ───────────────────────── Numbers and things ─────────────────────────

    /// <summary>How tough one is in this world just now: the year, the world's rules, and the farmer's level if monsters grow.</summary>
    static (int Hp, int Hit) Numbers(GameState s, BeastPage p)
    {
        int level = s.Rules.GrowingMonsters ? s.Level : 0;
        float tough = s.Rules.MonsterToughness * Monsters.HealthGrowth(level) * (p.Skeleton is { } t ? Monsters.Toughness(t) : 1);
        int hp = Math.Max(1, (int)MathF.Round(Monsters.MaxHp(p.Kind, s.Clock.Year) * tough));
        int hit = p.Skeleton is { } t2 ? Monsters.Damage(t2) : Monsters.Damage(p.Kind);
        return (hp, Math.Max(1, (int)MathF.Round(hit * Monsters.DamageGrowth(level))));
    }

    /// <summary>The things a line of the book speaks of, in the order it does ("a lump of coal", "bones").</summary>
    public static List<ItemDef> Things(string text)
    {
        var words = text.ToLowerInvariant().ToCharArray();
        var found = new List<(int At, ItemDef Def)>();
        foreach (var d in ItemDb.All.OrderByDescending(d => d.Name.Length))
        {
            string name = d.Name.ToLowerInvariant();
            // ("Silk" is spider silk and "eyes" are a spider's; "a purse of gold" and such are money, not things.)
            foreach (string call in d.Id switch { "silk" => new[] { name, "silk" }, "spider_eye" => new[] { name, "eye" }, _ => new[] { name } })
            {
                int at = new string(words).IndexOf(call, StringComparison.Ordinal);
                if (at < 0 || at > 0 && char.IsLetter(words[at - 1])) continue;
                int end = at + call.Length;
                if (end < words.Length && char.IsLetter(words[end]) && !(words[end] == 's' && (end + 1 == words.Length || !char.IsLetter(words[end + 1])))) continue;
                if (found.All(f => f.Def != d)) found.Add((at, d));
                Array.Fill(words, '#', at, call.Length);
            }
        }
        return found.OrderBy(f => f.At).Select(f => f.Def).Take(8).ToList();
    }
}
