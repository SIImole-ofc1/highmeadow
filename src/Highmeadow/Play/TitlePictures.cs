using Highmeadow.Art.Scenery;
using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using static Highmeadow.Engine.ColorX;
using V2 = System.Numerics.Vector2;
using V3 = System.Numerics.Vector3;

namespace Highmeadow.Play;

/// <summary>
/// What can be behind the main menu: the valley, a new picture every time, or any one of the big pictures (see
/// <see cref="Scenery.All"/>). In the settings it's kept by its name, so that it stays the same when more are added.
/// </summary>
public static class TitlePictures
{
    public const string Valley = "", Any = "*";

    public static readonly string[] Names = new[] { "The valley", "A new one every time" }.Concat(Scenery.All.Select(s => s.Name)).ToArray();
    public static int Count => Names.Length;

    public static string Key(int i) => i switch { 0 => Valley, 1 => Any, _ => Names[i] };

    /// <summary>Where it is in the row; the valley if there's no such picture (any more).</summary>
    public static int Index(string key) => key == Any ? 1 : key == Valley ? 0 : Math.Max(0, Array.IndexOf(Names, key, 2));

    /// <summary>Which of the big pictures it is, or -1.</summary>
    public static int Which(string key) => Index(key) is >= 2 and var i ? i - 2 : -1;

    /// <summary>For screenshots: a picture by its number or a part of its name, "any" or "valley".</summary>
    public static string Named(string what) => what == "any" ? Any : int.TryParse(what, out int n) ? Key(Math.Clamp(n + 2, 0, Count - 1)) : Names.Skip(2).FirstOrDefault(s => s.Contains(what, StringComparison.OrdinalIgnoreCase)) ?? Valley;
}

/// <summary>
/// The page on which the picture behind the main menu is chosen: small framed prints of all of them stand on a shelf along
/// the bottom, and the one in the middle is put up behind the shelf at once, whole, so that it can be looked at.
/// </summary>
sealed class PictureShelf
{
    static int VW => HighmeadowGame.ViewW;
    static int VH => HighmeadowGame.ViewH;
    static int High => Math.Clamp((int)(VH * 0.155f), 40, 66);
    static int Wide => (int)(High * 1.6f);
    const int Edge = 4, Gap = 7;
    static int Step => Wide + Edge * 2 + Gap;
    static int ShelfY => VH - 29;

    readonly HighmeadowGame _g;
    readonly TitleStageLook _of;
    int _sel;
    float _at, _shown, _name = 1;
    bool _open;
    string _was = "";

    /// <summary>Whose farmer is in the pictures, and the season of the valley.</summary>
    public readonly record struct TitleStageLook(Appearance Farmer, Season Season);

    public PictureShelf(HighmeadowGame g, TitleStageLook of) => (_g, _of) = (g, of);

    public int Selected => _sel;

    public void Open()
    {
        _was = Settings.Current.TitlePicture;
        _sel = TitlePictures.Index(_was);
        (_at, _open, _name) = (_sel, true, 1);
        if (_g.Dev.IsShot) _shown = 1;
    }

    public void Go(int i)
    {
        int n = TitlePictures.Count, to = ((i % n) + n) % n;
        if (to == _sel) return;
        // (Round the end, the row runs on instead of going all the way back.)
        if (to - _sel > n / 2) _at += n;
        else if (_sel - to > n / 2) _at -= n;
        (_sel, _name) = (to, 0);
        Settings.Current.TitlePicture = TitlePictures.Key(to);
    }

    /// <summary>True as long as the page is open: Enter keeps what's shown, Esc puts back what was there.</summary>
    public bool Update(float dt, bool painting, Action<string, float> sound)
    {
        _shown = Math.Clamp(_shown + (_open ? dt : -dt) * 4, 0, 1);
        _name = Math.Min(1, _name + dt * 5);
        _at += (_sel - _at) * Math.Min(1, dt * 11);
        if (!_open) return false;
        PrintSome(painting);
        var input = _g.Input;
        int was = _sel;
        bool keep = input.Confirm || input.InteractPressed;
        if (input.MenuLeft || input.Wheel > 0) Go(_sel - 1);
        else if (input.MenuRight || input.Wheel < 0) Go(_sel + 1);
        else if (input.Pressed(Keys.PageUp)) Go(_sel - 5);
        else if (input.Pressed(Keys.PageDown)) Go(_sel + 5);
        else if (input.LeftPressed && input.MouseInView)
            for (int d = -8; d <= 8; d++)
                if (Place(_sel + d).Contains(input.Mouse))
                {
                    if (d == 0) keep = true;
                    else Go(_sel + d);
                    break;
                }
        if (_sel != was) sound("lineslip", 0.5f);
        if (!keep && !input.Cancel) return true;
        if (!keep) Settings.Current.TitlePicture = _was;
        Settings.Current.Save();
        sound(keep ? "signpick" : "boardsroll", 0.55f);
        _open = false;
        return false;
    }

    /// <summary>Where a print stands; i counts on past the ends of the row.</summary>
    static Rectangle PlaceAt(float from) => new((int)MathF.Round(VW / 2f + from * Step - Wide / 2f) - Edge, ShelfY - High - Edge * 2, Wide + Edge * 2, High + Edge * 2);
    Rectangle Place(int i) => PlaceAt(i - _at);

    // ───────────────────────── The prints ─────────────────────────

    static readonly Dictionary<string, Print> Prints = new();

    string KeyOf(int i) => $"{i} {Wide}x{High} {(i == 0 ? _of.Season.ToString() : i == 1 ? "" : _of.Farmer.Key)}";

    /// <summary>One after another is painted, those nearest to the middle first; but the big picture that has been chosen comes before all of them.</summary>
    void PrintSome(bool painting)
    {
        if (painting && !_g.Dev.IsShot) return;
        int busy = Prints.Values.Count(p => !p.Done), n = TitlePictures.Count;
        for (int d = 0; d <= n / 2 && busy < 1; d++)
            foreach (int side in new[] { 1, -1 })
            {
                int i = (((_sel + d * side) % n) + n) % n;
                if (busy >= 1 || Prints.ContainsKey(KeyOf(i))) continue;
                int w = Wide, h = High;
                var (look, season) = (_of.Farmer.Clone(), _of.Season);
                Prints[KeyOf(i)] = new Print(() => i switch { 0 => Overlook.Photograph(w, h, season, Daylight.Day), 1 => Surprise(w, h), _ => Small(i - 2, w, h, look) }, now: _g.Dev.IsShot, ahead: true);
                busy = _g.Dev.IsShot ? 0 : busy + 1;
            }
    }

    /// <summary>One of the big pictures as a small print, with whatever moves in it: painted three times as big and made smaller, so that it's as fine as it can be.</summary>
    static Canvas Small(int which, int w, int h, Appearance look)
    {
        const int k = 3;
        var px = Proof.Show(Scenery.Paint(which, w * k, h * k, look), w * k, h * k, 3);
        var o = new Canvas(w, h);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                var sum = V3.Zero;
                for (int q = 0; q < k * k; q++) { var c = px[(y * k + q / k) * w * k + x * k + q % k]; sum += new V3(c.R, c.G, c.B); }
                sum /= k * k;
                o.Px[y * w + (Scenery.All[which].Turned ? w - 1 - x : x)] = new Color((int)sum.X, (int)sum.Y, (int)sum.Z);
            }
        return o;
    }

    /// <summary>For "a new one every time": three prints fanned out on dark cloth, and a question mark.</summary>
    static Canvas Surprise(int w, int h)
    {
        var c = new Canvas(w, h);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++) c.Set(x, y, Hex(0x24304A).Mix(Hex(0x141A2E), y / (float)h).Mul((x + y) % 4 == 0 ? 1.08f : 1));
        (uint Sky, uint Land, float Turn, float X)[] cards = { (0x8A6AB0, 0x3A3050, -0.32f, -0.25f), (0xF0A070, 0x7A3E30, 0.30f, 0.25f), (0x8CC4E8, 0x4E8A3C, 0, 0) };
        foreach (var (sky, land, turn, at) in cards)
        {
            float cw = h * 0.66f, ch = h * 0.52f, cx = w * (0.5f + at), cy = h * (0.54f + MathF.Abs(at) * 0.18f);
            var (s, k) = MathF.SinCos(turn);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float dx = x + 0.5f - cx, dy = y + 0.5f - cy, u = (dx * k + dy * s) / cw * 2, v = (-dx * s + dy * k) / ch * 2;
                    float m = MathF.Max(MathF.Abs(u), MathF.Abs(v));
                    if (m > 1.16f) continue;
                    c.Set(x, y, m > 1.08f ? Hex(0x140E16) : MathF.Max(MathF.Abs(u) * cw, MathF.Abs(v) * ch) > MathF.Min(cw, ch) && m > 0.88f ? Hex(0xF2E4C4) : v > 0.25f + 0.2f * MathF.Sin(u * 4) ? Hex(land) : Hex(sky).Mix(Color.White, (v + 1) * 0.16f));
                }
        }
        var (mark, line) = Lettering.Paint("?", (int)(h * 0.62f), Lettering.Gold);
        c.Blit(mark, (w - mark.W) / 2 + (int)(h * 0.10f), (int)(h * 0.80f) - line);
        return c;
    }

    /// <summary>A frame of wood round a print, or a gilded one, with its shadow on the inside.</summary>
    static Print Frame(bool gilt)
    {
        int w = Wide, h = High;
        string key = $"frame {w}x{h} {gilt}";
        if (Prints.TryGetValue(key, out var p)) return p;
        return Prints[key] = new Print(() =>
        {
            var c = new Canvas(w + Edge * 2, h + Edge * 2);
            uint[] tones = gilt ? new uint[] { 0x5A3410, 0xFFE9A0, 0xE0A63C, 0x7A4A14 } : new uint[] { 0x24140C, 0x9A6A3E, 0x6E4526, 0x351E12 };
            for (int y = 0; y < c.H; y++)
                for (int x = 0; x < c.W; x++)
                {
                    int l = x, t = y, r = c.W - 1 - x, b = c.H - 1 - y, in0 = Math.Min(Math.Min(l, t), Math.Min(r, b));
                    if (in0 >= Edge) continue;
                    bool lit = Math.Min(l, t) <= Math.Min(r, b);
                    var tone = Hex(tones[in0 == 0 ? 0 : in0 == Edge - 1 ? 3 : in0 == 1 ? lit ? 1 : 2 : 2]);
                    c.Set(x, y, in0 is 1 or 2 ? tone.Mul(0.92f + 0.16f * Noise.Smooth(x * 0.35f, y * 0.35f, 5)) : tone);
                }
            return c;
        }, now: true);
    }

    static Print Shelf()
    {
        int w = VW;
        string key = $"shelf {w}";
        if (Prints.TryGetValue(key, out var p)) return p;
        return Prints[key] = new Print(() =>
        {
            const int h = 9;
            var c = new Canvas(w, h);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float grain = Noise.Smooth(x * 0.05f, y * 1.3f, 9) * 0.6f + Noise.Smooth(x * 0.17f, y * 2.1f, 4) * 0.4f;
                    var tone = y switch { 0 => Hex(0xD2A268), 1 or 2 => Hex(0xA87344), 3 => Hex(0x3A2114), h - 1 => Hex(0x1E110B), _ => Hex(0x7A4C2A) };
                    c.Set(x, y, tone.Mul(0.82f + 0.34f * grain));
                }
            return c;
        }, now: true);
    }

    // ───────────────────────── Drawing ─────────────────────────

    /// <summary>In the game's own view; painting: the picture that's been chosen isn't up yet.</summary>
    public void Draw(SpriteBatch sb, bool painting, float time)
    {
        if (_shown <= 0) return;
        float a = _shown * _shown * (3 - 2 * _shown);
        int down = (int)MathF.Round((1 - a) * (High + 60)), n = TitlePictures.Count;
        // The shelf and its shadow under it.
        sb.Fill(new Rectangle(0, ShelfY + 9 + down, VW, VH), Hex(0x140C0C) * 0.55f);
        sb.Draw(Shelf().Now, new Vector2(0, ShelfY + down), Color.White);
        int reach = VW / Step / 2 + 2, mid = (int)MathF.Round(_at);
        for (int i = mid - reach; i <= mid + reach; i++)
        {
            int of = ((i % n) + n) % n;
            bool on = i == _sel;
            var r = PlaceAt(i - _at);
            r.Y += down;
            float near = Math.Clamp(1 - MathF.Abs(i - _at), 0, 1), light = 0.70f + 0.30f * near;
            // It stands on the shelf, and its shadow lies beside it.
            sb.Fill(new Rectangle(r.X + 3, r.Y + 3, r.Width, r.Height - 3), Color.Black * 0.35f);
            var inner = new Rectangle(r.X + Edge, r.Y + Edge, Wide, High);
            if (Prints.TryGetValue(KeyOf(of), out var p) && p.Tex is { } t) sb.Draw(t, inner, new Color(light, light, light));
            else
            {
                // Not painted yet: bare canvas, and a brush of light going over it.
                sb.Fill(inner, Hex(0xCDBB98).Mul(light * 0.8f));
                int x = (int)(time * 46 + of * 17) % (Wide + 16) - 12;
                sb.Fill(Rectangle.Intersect(inner, new Rectangle(inner.X + x, inner.Y, 10, High)), Color.White * 0.14f);
            }
            var frame = Frame(on).Now;
            sb.Draw(frame, new Vector2(r.X, r.Y), new Color(light, light, light));
        }
        // Its name, and how many there are.
        float shown = a * _name;
        string name = TitlePictures.Names[_sel];
        int px = Lettering.Fit(name, VW - 40, Math.Clamp(VH / 15, 18, 27), 12), top = ShelfY - High - Edge * 2 - 9;
        Lettering.Middle(sb, name, VW / 2, top, px, Lettering.Cream, shown);
        string note = painting ? "Painting it" + new string('.', 1 + (int)(time * 3) % 3) : $"{_sel + 1} of {n}";
        var f = Gfx.Font;
        f.DrawOutlined(sb, note, new Vector2(VW / 2 - f.Measure(painting ? "Painting it..." : note) / 2, top - px - 14), Hex(0xFFF3D6) * a, Hex(0x1C1218) * a);
        if (_open) Ui.Hints(sb, VW / 2 + 92, VH - 15, ("◄►", "Look"), ("Enter", "Keep it"), ("Esc", "Back"));
    }
}
