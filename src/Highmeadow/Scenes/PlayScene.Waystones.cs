using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Engine;
using Highmeadow.Play;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Scenes;

/// <summary>
/// Travelling by waystone. Press E at a stone to open the list; choosing another stone lifts the
/// farmer away in a column of light, the screen flashes pale, and they step out of a beam
/// beside the other stone.
/// </summary>
public sealed partial class PlayScene
{
    readonly WaystoneMenu _stones = new();
    Waystone? _tpTo;
    Point _tpLand;
    float _tpT, _tpMote;
    bool _tpMoved;

    // The journey, in seconds: fade out, flash and move, step out, done.
    const float TpGone = 0.9f, TpMove = 1.05f, TpBack = 1.3f, TpArrived = 1.95f, TpEnd = 2.15f;
    static readonly Color Beam = new(150, 228, 255), Flash = new(214, 246, 255);

    void OpenWaystones(Point at)
    {
        var here = Waystones.At(_s, at.X, at.Y);
        if (here == null)
        {
            Waystones.Sync(_s);
            here = Waystones.At(_s, at.X, at.Y);
        }
        if (_player.Sitting) _player.StandUp();
        _stones.Open(_s, here);
        _mode = Mode.Waystones;
        Sfx("open", 0.5f);
        Parts.Sparkle(StoneRune(at), Sprites.RuneBright, 5);
    }

    /// <summary>Where a stone's rune is, in the world.</summary>
    static Vector2 StoneRune(Point stone) => new Vector2(stone.X * 16, (stone.Y + 1) * 16 - 30) + Sprites.RuneCentre;

    void UpdateWaystoneMenu(float dt)
    {
        Idle(dt);
        _s.Clock.Advance(dt * 0.25f);
        var r = _stones.Update(dt, In, (n, v) => Sfx(n, v),
            ws =>
            {
                bool ok = _s.RemoveWaystone(ws, _ev);
                HandleEvents();
                return ok;
            },
            msg => _hud.Notice(msg, 2f));
        _g.Typing = _stones.Renaming && r == WaystoneMenu.Result.Open;
        if (r == WaystoneMenu.Result.Open) return;
        _useLocked = true;
        _interactUsed = true;
        if (r == WaystoneMenu.Result.Travel && _stones.Chosen is { } to) StartTeleport(to);
        else _mode = Mode.Playing;
    }

    void StartTeleport(Waystone to)
    {
        if (_player.Sitting) _player.StandUp();
        _tpTo = to;
        var (lx, ly) = Waystones.Landing(_s.Outdoors, to);
        _tpLand = new Point(lx, ly);
        _tpT = 0;
        _tpMote = 0;
        _tpMoved = false;
        _mode = Mode.Teleport;
        Sfx("teleport");
        _s.Bump("teleports");
    }

    static float Smooth(float a, float b, float x)
    {
        float t = Math.Clamp((x - a) / (b - a), 0, 1);
        return t * t * (3 - 2 * t);
    }

    /// <summary>How strong the column of light is, 0 to 1.</summary>
    float BeamStrength => _mode != Mode.Teleport ? 0
        : _tpT < TpMove ? Smooth(0, 0.35f, _tpT) * (1 - Smooth(TpGone, TpMove, _tpT) * 0.6f)
        : 1 - Smooth(TpArrived - 0.2f, TpEnd, _tpT);

    /// <summary>The pale flash while the farmer is between stones.</summary>
    float FlashStrength => _mode != Mode.Teleport ? 0 : Smooth(0.7f, TpMove, _tpT) * (1 - Smooth(TpMove + 0.05f, TpBack + 0.2f, _tpT));

    void UpdateTeleport(float dt)
    {
        Idle(dt);
        _s.Clock.Advance(dt);
        _tpT += dt;

        _player.Vanish = _tpT < TpMove ? Smooth(0.2f, TpGone, _tpT) : 1 - Smooth(TpBack, TpArrived, _tpT);

        // Motes of light: rising around the farmer as they go, drifting down as they arrive.
        _tpMote += dt * (BeamStrength * 60);
        while (_tpMote >= 1)
        {
            _tpMote -= 1;
            bool leaving = _tpT < TpMove;
            Parts.Mote(_player.Pos + new Vector2(Rand(-9, 9), Rand(-4, 2)), leaving ? Beam : Sprites.RuneBright, leaving);
        }

        if (!_tpMoved && _tpT >= TpMove && _tpTo is { } to)
        {
            _tpMoved = true;
            // The stone in the pocket works from anywhere, out of a cellar as well.
            if (_s.World.IsInterior)
            {
                _s.GoOutside();
                MonstersFollowWorld();
            }
            _player.PlaceAt(_tpLand.X, _tpLand.Y, 0);
            _player.Vanish = 1;
            SnapCamera();
            // Arriving doesn't announce the place again: the card already said where.
            _shownPlace = _placeName = CurrentPlace();
            _placeT = 99;
            _placeTitle.Drop();
            Sfx("arrive", 0.8f);
            Parts.Sparkle(StoneRune(new Point(to.X, to.Y)), Sprites.RuneBright, 8);
        }

        if (_tpT >= TpEnd)
        {
            _player.Vanish = 0;
            _mode = Mode.Playing;
            _useLocked = true;
        }
    }

    /// <summary>The column of light, in the world, around wherever the farmer is.</summary>
    void DrawTeleportBeam(SpriteBatch sb, Vector2 cam, float t)
    {
        float k = BeamStrength;
        if (k <= 0.01f) return;
        var feet = _player.Pos - cam;
        float wobble = 1 + 0.08f * MathF.Sin(t * 23);
        int h = 96, w = (int)(26 * wobble);
        sb.Draw(Gfx.Glow, new Rectangle((int)feet.X - w / 2, (int)feet.Y - h + 6, w, h), Beam * (0.55f * k));
        sb.Draw(Gfx.Glow, new Rectangle((int)feet.X - 4, (int)feet.Y - h + 10, 8, h - 6), Color.White * (0.75f * k));
        // A ring of light on the ground, opening out.
        float ring = 22 + 10 * k;
        sb.Draw(Gfx.Glow, new Rectangle((int)(feet.X - ring), (int)feet.Y - 5, (int)(ring * 2), 10), Beam * (0.7f * k));
    }

    void AddTeleportLight(Lights lights, Vector2 cam)
    {
        float k = BeamStrength;
        if (k <= 0.01f) return;
        lights.Add(_player.Pos - cam - new Vector2(0, 18), 110 * k, Beam * k, 0.9f * k);
    }

    /// <summary>The pale flash and the name of the stone the farmer is heading for.</summary>
    void DrawTeleportFlash(SpriteBatch sb)
    {
        if (_mode != Mode.Teleport || _tpTo == null) return;
        int vw = HighmeadowGame.ViewW, vh = HighmeadowGame.ViewH;
        float flash = FlashStrength;
        if (flash > 0) sb.Fill(new Rectangle(0, 0, vw, vh), Flash * (0.9f * flash));
        float card = Smooth(0.75f, 1.0f, _tpT) * (1 - Smooth(1.6f, 1.95f, _tpT));
        if (card <= 0) return;
        var f = Gfx.Font;
        float y = vh / 2f - 40 - (1 - card) * 4;
        int tw = f.Measure(_tpTo.Name) * 2;
        sb.Draw(Gfx.Glow, new Rectangle(vw / 2 - tw / 2 - 34, (int)y - 12, tw + 68, 38), Hex(0x14202A) * (0.55f * card));
        f.DrawCentered(sb, _tpTo.Name, new Vector2(vw / 2f + 1, y + 1), Hex(0x14202A) * (0.8f * card), 2);
        f.DrawCentered(sb, _tpTo.Name, new Vector2(vw / 2f, y), Hex(0xEFFFFB) * card, 2);
        int lw = (int)((tw + 16) * card);
        sb.Fill(vw / 2 - lw / 2, y + 17, lw, 1, Sprites.RuneMid * card);
    }

    // ───────────────────────── For screenshots and the bot ─────────────────────────

    /// <summary>A few more stones up and down the valley, so the list has something in it.</summary>
    void DevWaystones()
    {
        var w = _s.Outdoors;
        var home = _s.Waystones.FirstOrDefault() ?? Waystones.PlaceHome(_s);
        if (home == null) return;
        foreach (var v in w.Layout.Villages.Take(3))
            DevStone(v.X + 3, v.Y);
        DevStone(home.X + 60, home.Y + 6);
        if (_s.Waystones.Count > 2) _s.Waystones[2].Starred = true;
        _player.PlaceAt(home.X, home.Y + 1, 1);
        SnapCamera();
        OpenWaystones(new Point(home.X, home.Y));
    }

    void DevStone(int x, int y)
    {
        var w = _s.Outdoors;
        for (int r = 0; r < 12; r++)
            for (int dy = -r; dy <= r; dy++)
                for (int dx = -r; dx <= r; dx++)
                {
                    int tx = x + dx, ty = y + dy;
                    if (!w.InBounds(tx, ty) || w.GroundAt(tx, ty) is not (Ground.Grass or Ground.Path) || !w.IsClear(tx, ty)) continue;
                    if (!w.InBounds(tx, ty + 1) || w.IsSolid(tx, ty + 1)) continue;
                    w.ObjectAt(tx, ty) = WorldObject.Placed(Waystones.Id);
                    _s.Waystones.Add(new Waystone { X = tx, Y = ty, Name = Waystones.DefaultName(_s, tx, ty) });
                    return;
                }
    }
}
