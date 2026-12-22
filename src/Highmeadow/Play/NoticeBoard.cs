using Highmeadow.Art;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Highmeadow.Play;

/// <summary>
/// What the pages of the menus are pinned to: a board of rough poles (see <see cref="Notices"/>), let down on two ropes.
/// It falls till the ropes catch it, one a little before the other, gives, and swings to and fro until it hangs still;
/// when its page is left, it's pulled up again. While it moves, the page is drawn on a layer and turned in space
/// together with the board; as soon as it's still, the page is drawn as it is.
/// A page only calls <see cref="Hang"/> while it's open. The scene calls <see cref="Finish"/> after all its pages, for
/// those boards that are on their way up.
/// </summary>
sealed class NoticeBoard
{
    const float Step = 1 / 240f, Down = 0.15f;

    /// <summary>All that hang there just now, the last one in front.</summary>
    static readonly List<NoticeBoard> Out = new();
    /// <summary>What grows on them (or lies on them): the season, or -1 for nothing.</summary>
    public static int Season = -1;

    readonly string _title;
    readonly Layer _layer = new();
    readonly Solid _solid = new() { Eye = 640 };
    readonly Random _rng = new();
    bool _open, _leaving, _caught, _hung, _kept, _over;
    float _t, _left, _idle, _dark;
    float _y, _v, _x, _vx, _roll, _vRoll, _pitch, _vPitch;
    Rectangle _box;
    Action _page = () => { };
    string? _say;

    public NoticeBoard(string title) => _title = title;

    // ───────────────────────── Its pictures ─────────────────────────

    static readonly Dictionary<string, Print> Prints = new();

    static Print Of(string key, Func<Canvas> paint)
    {
        lock (Prints)
        {
            if (!Prints.TryGetValue(key, out var p)) Prints[key] = p = new Print(paint, ahead: true);
            return p;
        }
    }

    static Print Picture(string title, int w, int h, int season) => Of($"{title} {w} {h} {season}", () => Notices.Board(w, h, title, season));
    static Print Rope() => Of("rope", Notices.RopePiece);

    /// <summary>Has a page's board painted ahead, on another thread, for when it's opened.</summary>
    public static void GetReady(string title, Rectangle box)
    {
        var sheet = Sheet(box);
        Rope();
        Picture(title, sheet.Width, sheet.Height, Season);
    }

    /// <summary>The paper of a page with this box: its name takes the place of a heading.</summary>
    static Rectangle Sheet(Rectangle box) => new(box.X, box.Y + 9, box.Width, box.Height - 9);

    // ───────────────────────── Hanging there ─────────────────────────

    bool Still => _caught && !_leaving && _y == 0 && _x == 0 && _roll == 0 && _pitch == 0;

    /// <summary>
    /// One frame of an open page: the board with its box, and then the page itself, drawn at its place in the view. A page
    /// that comes over another one (over) darkens that one too.
    /// </summary>
    public void Hang(SpriteBatch sb, Rectangle box, Action page, float dark = 0.55f, bool over = false)
    {
        (_box, _page, _dark, _over) = (box, page, dark, over);
        _hung = true;
        _idle = 0;
        if (!_open || _leaving) Come();
        Draw(sb);
    }

    /// <summary>After all the pages of a frame: the boards whose page wasn't among them are pulled up.</summary>
    public static void Finish(SpriteBatch sb)
    {
        for (int i = 0; i < Out.Count; i++)
        {
            var b = Out[i];
            if (b._hung) { b._hung = false; continue; }
            if (!b._leaving) b.Go();
            b.Draw(sb);
        }
    }

    /// <summary>Whether one is still there, or on its way up.</summary>
    public static bool Any => Out.Count > 0;

    void Come()
    {
        bool back = _open;      // it was only just on its way up
        _open = true;
        _leaving = _caught = _kept = false;
        _t = _left = 0;
        if (!back)
        {
            float far = _box.Bottom + Notices.Below + 6, g = PackPhysics.G;
            (_y, _v) = (-far, (far - 0.5f * g * Down * Down) / Down);
            (_x, _vx) = (0, 0);
            // Its foot trails behind as it falls.
            (_pitch, _vPitch) = (-0.42f, 0.6f);
            (_roll, _vRoll) = ((_rng.Next(2) == 0 ? 1 : -1) * 0.045f, 0);
            Out.Remove(this);
            Out.Add(this);
        }
        else _v = 900;
        _say = "boarddown";
    }

    void Go()
    {
        _leaving = true;
        _kept = false;
        _t = 0;
        _v = -160;
        _vPitch = 1.4f;
        _vRoll = (_rng.Next(2) == 0 ? 1 : -1) * 0.35f;
        _say = "boardup";
    }

    // ───────────────────────── What moves it ─────────────────────────

    /// <summary>Every frame of the game.</summary>
    public static void Update(float dt, Action<string, float> sound)
    {
        for (int i = Out.Count - 1; i >= 0; i--)
        {
            var b = Out[i];
            if (b._say is { } name) { sound(name, 0.6f); b._say = null; }
            b._left = Math.Min(b._left + dt, 12 * Step);
            while (b._left >= Step) { b._left -= Step; b.Move(Step); }
            // Out of sight, or left behind by a scene that has gone.
            if ((b._idle += dt) > 0.5f || b._leaving && b._y < -(b._box.Bottom + Notices.Below + 6))
            {
                b._open = b._leaving = b._hung = false;
                b._page = () => { };
                Out.RemoveAt(i);
            }
        }
    }

    void Move(float h)
    {
        _t += h;
        if (_leaving)
        {
            _v -= 13000 * h;
            _y += _v * h;
            _pitch += _vPitch * h;
            _roll += _vRoll * h;
            return;
        }
        if (!_caught)
        {
            _v += PackPhysics.G * h;
            _y += _v * h;
            _pitch += _vPitch * h;
            if (_y >= 0) Catch();
            return;
        }
        PackPhysics.Spring(ref _y, ref _v, 0, 1500, 27, 0.4f, h);
        PackPhysics.Spring(ref _x, ref _vx, 0, 95, 9, 0.5f, h);
        PackPhysics.Spring(ref _roll, ref _vRoll, 0, 700, 15, 0.0014f, h);
        PackPhysics.Spring(ref _pitch, ref _vPitch, 0, 105, 10.5f, 0.012f, h);
    }

    /// <summary>The ropes are at their end: one catches it first, it gives, and swings through under its pole.</summary>
    void Catch()
    {
        _caught = true;
        _y = 0;
        _v = 290;
        float side = _roll == 0 ? 1 : MathF.Sign(_roll);
        _vRoll -= side * 1.5f;
        _vPitch += 3.6f;
        _vx = side * (55 + 30 * (float)_rng.NextDouble());
    }

    // ───────────────────────── Drawing it ─────────────────────────

    void Draw(SpriteBatch sb)
    {
        float shown = _leaving ? Math.Max(0, 1 - _t / 0.2f) : Math.Min(1, _t / 0.12f);
        if (_over) Ui.Dim(sb, _dark * shown);
        else Ui.Shade(sb, _dark * shown);
        var sheet = Sheet(_box);
        var pic = Picture(_title, sheet.Width, sheet.Height, Season).Now;
        var at = new Rectangle(sheet.X - Notices.Side, sheet.Y - Notices.Above, pic.Width, pic.Height);
        float pole = sheet.Y - 9;
        if (Still)
        {
            Ropes(sb, sheet, pole);
            sb.Draw(pic, new Vector2(at.X + 3, at.Y + 5), Color.Black * 0.26f);
            sb.Draw(pic, new Vector2(at.X, at.Y), Color.White);
            _page();
            return;
        }
        // On its way up, the page is kept as it was when it was left.
        if (!_leaving || !_kept || _layer.Tex == null)
            _layer.Paint(sb, () =>
            {
                sb.Draw(pic, new Vector2(at.X, at.Y), Color.White);
                _page();
            });
        _kept = _leaving;
        var layer = _layer.Tex!;
        int dx = (int)MathF.Floor(_x + 0.5f), dy = (int)MathF.Floor(_y + 0.5f);
        Ropes(sb, sheet, pole);
        if (_roll == 0 && _pitch == 0)
        {
            sb.Draw(layer, new Vector2(at.X + dx + 3, at.Y + dy + 5), at, Color.Black * 0.26f);
            sb.Draw(layer, new Vector2(at.X + dx, at.Y + dy), at, Color.White);
            return;
        }
        sb.End();
        _solid.Middle = new Vector2(sheet.Center.X, HighmeadowGame.ViewH / 2f);
        Vector3 P(float x, float y) => Turned(new Vector2(x, y), sheet, pole);
        Vector3 tl = P(at.X, at.Y), tr = P(at.Right, at.Y), br = P(at.Right, at.Bottom), bl = P(at.X, at.Bottom);
        // Its shadow, further away the more it swings out towards us.
        const int m = Notices.Side - 10;
        Vector2 S(Vector3 p, float x, float y) { var q = _solid.See(p); return new Vector2(q.X + x + 3 + Math.Max(0, p.Z) * 0.12f, q.Y + y + 5 + Math.Max(0, p.Z) * 0.2f); }
        _solid.Shade(S(tl, m, m), S(tr, -m, m), S(br, -m, -m), S(bl, m, -m), 0.26f, 0.26f, 0.20f, 0.20f);
        _solid.Draw(sb.GraphicsDevice, layer);
        float w = layer.Width, h = layer.Height;
        _solid.Face(tl, tr, br, bl, 1 + _pitch * 0.55f, 10, 10, at.X / w, at.Y / h, at.Right / w, at.Bottom / h);
        _solid.Draw(sb.GraphicsDevice, layer);
        sb.Begin(samplerState: SamplerState.PointClamp);
    }

    /// <summary>Where a spot of the view (as it is when the board hangs still) is in space just now.</summary>
    Vector3 Turned(Vector2 p, Rectangle sheet, float pole)
    {
        float x = p.X - sheet.Center.X, y = p.Y - pole, z = 0;
        (y, z) = (y * MathF.Cos(_pitch), y * MathF.Sin(_pitch));
        (x, y) = (x * MathF.Cos(_roll) - y * MathF.Sin(_roll), x * MathF.Sin(_roll) + y * MathF.Cos(_roll));
        return new Vector3(sheet.Center.X + x + _x, pole + y + _y, z);
    }

    /// <summary>The two ropes, from somewhere up above to the pole.</summary>
    void Ropes(SpriteBatch sb, Rectangle sheet, float pole)
    {
        var rope = Rope().Now;
        foreach (float side in new[] { Notices.RopeAt, 1 - Notices.RopeAt })
        {
            float x = sheet.X + (int)(sheet.Width * side);
            var end = Turned(new Vector2(x, pole), sheet, pole);
            if (end.Y < 0) continue;
            int len = Math.Min(rope.Height, (int)end.Y + 12);
            float lean = Still ? 0 : -MathF.Atan2(end.X - x, end.Y + 60);
            sb.Draw(rope, new Vector2(MathF.Floor(end.X + 0.5f), MathF.Floor(end.Y + 0.5f)), new Rectangle(0, rope.Height - len, rope.Width, len), Color.White, lean, new Vector2(rope.Width / 2, len), 1, SpriteEffects.None, 0);
        }
    }
}
