using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Core.Net;
using Highmeadow.Engine;
using Highmeadow.Play;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Scenes;

/// <summary>
/// Friends out of sight: for each other farmer who isn't on the screen, their head in a little frame
/// (in their name's colour, gold for the owner) at the edge of the screen, with an arrow on its side
/// pointing the way to them. A farmer inside a building is pointed to at its door, and when the door
/// is in view their head floats over it; from indoors, farmers who are elsewhere are shown at the way
/// out. The heads keep clear of the clock, the bars, the hotbar and the map, and of each other.
/// </summary>
public sealed partial class PlayScene
{
    sealed class EdgeMark
    {
        public float A;          // how much it shows: fades in and out
        public Vector2 At;       // the middle of the framed head, in view pixels
        public float Angle;      // which way the arrow points
        public bool OverDoor;    // floating over a door in view, rather than at the edge
    }

    readonly Dictionary<byte, EdgeMark> _marks = new();

    const int MarkHalf = 8;      // half the framed head's size
    const int MarkPad = 15;      // how far the heads stay in from the screen's edges, with room for the arrow

    /// <summary>The face from the farmer's sheet: a little lower than the chat's, so the chin shows.</summary>
    static readonly Rectangle MarkFace = new(2, 5, 12, 12);

    /// <summary>
    /// Where to point for another farmer, in world pixels: at them when they're here; at the door of the
    /// building they're in, from outdoors; at the way out, from indoors. Null when there's nowhere.
    /// </summary>
    (Vector2 At, bool Door)? MarkTarget(Farmhand f)
    {
        if (!f.Ready || f.State.X < -9000) return null;
        var w = _s.World;
        if (f.State.Location == w.BuildingId)
            return f.Placed ? (f.Actor.Pos - new Vector2(0, 12 + f.Actor.Z), false) : null;
        if (!w.IsInterior)
        {
            if (_s.Outdoors.BuildingById(f.State.Location) is not { } b) return null;
            var o = Doorways.Opening(b);
            return (new Vector2(o.Center.X, o.Top), true);
        }
        var (ex, ey) = WorldGen.RoomExit(w);
        return (new Vector2(ex * World.Tile + 8, ey * World.Tile), true);
    }

    void UpdateMarkers(float dt)
    {
        foreach (var id in _marks.Keys.ToList())
            if (!_farmers.ContainsKey(id)) _marks.Remove(id);
        if (_farmers.Count == 0) return;
        int vw = HighmeadowGame.ViewW, vh = HighmeadowGame.ViewH;
        var cam = BaseCam;
        var inner = new Rectangle(MarkPad, MarkPad, vw - 2 * MarkPad, vh - 2 * MarkPad);
        var me = _player.Pos - cam - new Vector2(0, 12);
        var panels = Hud.MinimapShown ? _hud.EdgePanels().Append(Minimap.Box).ToList() : _hud.EdgePanels().ToList();
        if (!_questBox.IsEmpty) panels.Add(_questBox);
        var placed = new List<Vector2>();
        var targets = _farmers.Values.OrderBy(f => f.Id).Select(f => (F: f, T: MarkTarget(f))).ToList();
        foreach (var (f, target) in targets)
        {
            if (!_marks.TryGetValue(f.Id, out var m)) _marks[f.Id] = m = new EdgeMark();
            bool show = false;
            if (target is { } g)
            {
                var s = g.At - cam;
                bool inView = s.X > 2 && s.X < vw - 2 && s.Y > -4 && s.Y < vh + 8;
                if (!inView)
                {
                    show = true;
                    var at = KeepClear(EdgePoint(me, s, inner), panels, inner, placed);
                    if (m.A <= 0.01f || m.OverDoor) m.At = at;
                    else m.At = Vector2.Lerp(m.At, at, Math.Min(1, dt * 14)); // glides round the edge rather than jumping
                    var d = s - m.At;
                    m.Angle = MathF.Atan2(d.Y, d.X);
                    m.OverDoor = false;
                    placed.Add(m.At);
                }
                else if (g.Door)
                {
                    // In view: over the door, side by side with anyone else in there.
                    var inside = targets.Where(o => o.T is { Door: true } t && t.At == g.At).Select(o => o.F).ToList();
                    float slot = inside.IndexOf(f) - (inside.Count - 1) / 2f;
                    show = true;
                    m.At = s + new Vector2(MathF.Round(slot * (2 * MarkHalf + 3)), -MarkHalf - 7);
                    m.Angle = MathHelper.PiOver2;
                    m.OverDoor = true;
                }
            }
            m.A = Math.Clamp(m.A + (show ? dt : -dt) * 5, 0, 1);
        }
    }

    /// <summary>Where the way from the farmer on the screen to a point off it crosses the edge of <paramref name="r"/>.</summary>
    static Vector2 EdgePoint(Vector2 from, Vector2 to, Rectangle r)
    {
        from = new Vector2(Math.Clamp(from.X, r.Left, r.Right), Math.Clamp(from.Y, r.Top, r.Bottom));
        var d = to - from;
        float k = 1;
        if (d.X > 0) k = Math.Min(k, (r.Right - from.X) / d.X);
        else if (d.X < 0) k = Math.Min(k, (r.Left - from.X) / d.X);
        if (d.Y > 0) k = Math.Min(k, (r.Bottom - from.Y) / d.Y);
        else if (d.Y < 0) k = Math.Min(k, (r.Top - from.Y) / d.Y);
        return from + d * Math.Max(0, k);
    }

    /// <summary>
    /// The nearest place along the edge of <paramref name="inner"/> to <paramref name="p"/> (a point on it)
    /// that is clear of the panels and of the heads already placed: it slides round the edge, either way,
    /// corners and all, until it finds room.
    /// </summary>
    static Vector2 KeepClear(Vector2 p, List<Rectangle> panels, Rectangle inner, List<Vector2> placed)
    {
        float s0 = EdgeLength(inner, p), around = 2f * (inner.Width + inner.Height);
        for (float k = 0; k <= around / 2; k += 2)
        {
            foreach (int sign in new[] { 1, -1 })
            {
                var q = EdgeAt(inner, s0 + sign * k);
                if (Clear(q, panels, placed)) return q;
                if (k == 0) break;
            }
        }
        return p;
    }

    static bool Clear(Vector2 q, List<Rectangle> panels, List<Vector2> placed)
    {
        foreach (var panel in panels)
        {
            var r = panel;
            r.Inflate(MarkHalf + 2, MarkHalf + 2);
            if (q.X > r.Left && q.X < r.Right && q.Y > r.Top && q.Y < r.Bottom) return false;
        }
        float gap = 2 * MarkHalf + 5; // room for an arrow pointing at the next one along
        foreach (var o in placed)
            if (MathF.Abs(q.X - o.X) < gap && MathF.Abs(q.Y - o.Y) < gap) return false;
        return true;
    }

    /// <summary>The point that far round the edge of <paramref name="r"/>, clockwise from its top left corner.</summary>
    static Vector2 EdgeAt(Rectangle r, float s)
    {
        float w = r.Width, h = r.Height, all = 2 * (w + h);
        s = (s % all + all) % all;
        if (s < w) return new Vector2(r.Left + s, r.Top);
        s -= w;
        if (s < h) return new Vector2(r.Right, r.Top + s);
        s -= h;
        if (s < w) return new Vector2(r.Right - s, r.Bottom);
        s -= w;
        return new Vector2(r.Left, r.Bottom - s);
    }

    /// <summary>How far round the edge of <paramref name="r"/> the point on it nearest <paramref name="p"/> is.</summary>
    static float EdgeLength(Rectangle r, Vector2 p)
    {
        float x = Math.Clamp(p.X, r.Left, r.Right), y = Math.Clamp(p.Y, r.Top, r.Bottom);
        float top = y - r.Top, right = r.Right - x, bottom = r.Bottom - y, left = x - r.Left;
        float near = Math.Min(Math.Min(top, right), Math.Min(bottom, left));
        if (near == top) return x - r.Left;
        if (near == right) return r.Width + (y - r.Top);
        if (near == bottom) return r.Width + r.Height + (r.Right - x);
        return 2 * r.Width + r.Height + (r.Bottom - y);
    }

    void DrawMarkers(SpriteBatch sb, float t)
    {
        if (_marks.Count == 0) return;
        var ink = Hex(0x2A1E22);
        foreach (var (id, m) in _marks)
        {
            if (m.A <= 0.01f || !_farmers.TryGetValue(id, out var f)) continue;
            float a = m.A * m.A * (3 - 2 * m.A);
            var ring = f.Owner ? Hex(0xF2C14E) : NameColors.Of(f.NameColor);
            var dir = new Vector2(MathF.Cos(m.Angle), MathF.Sin(m.Angle));
            // A little nudge toward them now and then.
            float nudge = MathF.Max(0, MathF.Sin(t * 3.2f + id * 1.7f)) * 1.5f;
            var c = m.At + dir * nudge;
            int x = (int)MathF.Round(c.X) - MarkHalf, y = (int)MathF.Round(c.Y) - MarkHalf;
            var plate = new Rectangle(x, y, 2 * MarkHalf, 2 * MarkHalf);
            // The arrow's base sits under the frame's rim (further out toward a corner), its point clear of it.
            float rim = MarkHalf / MathF.Max(MathF.Abs(dir.X), MathF.Abs(dir.Y));
            DrawMarkArrow(sb, new Vector2(x + MarkHalf, y + MarkHalf) + dir * (rim - 1), dir, ring * a, Hex(0x463439) * a);
            Plate(sb, plate, ink * (0.9f * a), 2);
            Plate(sb, new Rectangle(x + 1, y + 1, plate.Width - 2, plate.Height - 2), ring * a, 1);
            Plate(sb, new Rectangle(x + 2, y + 2, plate.Width - 4, plate.Height - 4), Hex(0x3A2A30) * a, 1);
            var frame = Sprites.FarmerFrame(0, 0);
            var src = new Rectangle(frame.X + MarkFace.X, frame.Y + MarkFace.Y, MarkFace.Width, MarkFace.Height);
            sb.Draw(Sprites.FarmerSheet(f.Look), new Rectangle(x + 2, y + 2, MarkFace.Width, MarkFace.Height), src, Color.White * a);
            if (f.Owner) AccountPanel.Crown(sb, x + MarkHalf - 4, y - 5, t, 1, a);
        }
    }

    /// <summary>
    /// The arrow on a head's side, a pixel at a time at its own angle so it stays crisp at any heading:
    /// a solid point in the ring's colour with a dark rim, its base at <paramref name="foot"/>.
    /// </summary>
    static void DrawMarkArrow(SpriteBatch sb, Vector2 foot, Vector2 dir, Color fill, Color rim)
    {
        const float Long = 5f, Half = 4f, RimLong = Long + 1.6f, RimHalf = Half + 1.2f;
        var side = new Vector2(-dir.Y, dir.X);
        int x0 = (int)MathF.Floor(foot.X - RimLong - 1), x1 = (int)MathF.Ceiling(foot.X + RimLong + 1);
        int y0 = (int)MathF.Floor(foot.Y - RimLong - 1), y1 = (int)MathF.Ceiling(foot.Y + RimLong + 1);
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                var p = new Vector2(x + 0.5f, y + 0.5f) - foot;
                float u = Vector2.Dot(p, dir), v = MathF.Abs(Vector2.Dot(p, side));
                if (u < -0.5f || u > RimLong || v > RimHalf * (1 - u / RimLong)) continue;
                bool inside = u >= 0 && u <= Long && v <= Half * (1 - u / Long);
                sb.Fill(new Rectangle(x, y, 1, 1), inside ? fill : rim);
            }
    }

    /// <summary>For screenshots: friends off the screen all round, the owner among them, and one inside the cabin.</summary>
    void DevMarkers()
    {
        _s.Clock.Minutes = 11 * 60;
        var looks = new[]
        {
            new Appearance { Body = 1, HairStyle = 6, HairColor = 4, Skin = 0, Hat = "", Top = "dress_blue" },
            new Appearance { HairStyle = 2, HairColor = 9, Skin = 3, Hat = "straw_hat", Top = "overalls" },
            new Appearance { HairStyle = 11, HairColor = 0, Skin = 2, Hat = "", Top = "tunic_green", Cloak = "cape_red" },
            new Appearance { Body = 1, HairStyle = 3, HairColor = 2, Skin = 1, Hat = "", Top = "overalls" },
            new Appearance { HairStyle = 5, HairColor = 6, Skin = 4, Hat = "straw_hat", Top = "tunic_green" },
            new Appearance { HairStyle = 8, HairColor = 1, Skin = 2, Hat = "", Top = "overalls" },
        };
        var me = _player.Pos;
        var cabin = _s.Outdoors.FindBuilding(BuildingKind.Cabin);
        var who = new (string Name, int Color, bool Owner, Vector2 At, int Location)[]
        {
            ("Wren", 1, false, me + new Vector2(-700, -60), 0),
            ("Bramble", 5, false, me + new Vector2(520, -420), 0),
            ("Admin", 0, true, me + new Vector2(40, 600), 0),
            ("Juniper", 3, false, new Vector2(80, 80), cabin?.Id ?? 0),
            ("Moss", 2, false, me + new Vector2(-660, -40), 0),
            ("Rowan", 4, false, new Vector2(96, 80), cabin?.Id ?? 0),
        };
        for (int i = 0; i < who.Length; i++)
        {
            var (name, color, owner, at, location) = who[i];
            var f = new Farmhand
            {
                Id = (byte)(i + 1), Name = name, NameColor = color, Owner = owner, Look = looks[i], Ready = true,
                State = new PlayerState { Location = location, X = at.X, Y = at.Y, Dir = 0 },
            };
            _farmers[f.Id] = f;
        }
        UpdateFarmers(0);
        for (int i = 0; i < 40; i++) UpdateMarkers(1 / 60f);
    }
}
