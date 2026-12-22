using Highmeadow.Core;
using Highmeadow.Play;
using Microsoft.Xna.Framework;

namespace Highmeadow.Scenes;

/// <summary>
/// Going through doors. In: the door swings open, the farmer walks slowly up into the doorway and
/// fades into its dark, and the screen breaks into bigger and bigger pixels from the bottom up and
/// goes dark. The room then clears again from the bottom up while the farmer takes a step in from the
/// door. Out is the same the other way: a step down through the room's door, the dark, then the
/// farmer walks out of the open doorway and the door swings shut behind them.
/// </summary>
public sealed partial class PlayScene
{
    Building? _doorAt;        // the building whose door it is (outdoors); null: just the dark
    bool _doorIn;             // going in, or coming out
    bool _doorSwitched;       // the other side has been reached
    float _doorSwitchAt, _doorClearAt, _doorEnd;

    // The walk on each side of the door: feet positions at times (seconds into the door).
    readonly List<(float T, Vector2 At)> _doorPath = new();

    const float CoverTime = 0.45f, DarkHold = 0.16f, ClearTime = 0.5f;
    const float DoorStepDown = 12;   // how far the farmer walks down out of a room, or up into it

    void DoorTransition(Action change, string? label, Building? at, bool goingIn)
    {
        _doorLabel = label;
        _doorAction = change;
        _doorT = 0;
        _doorAt = at;
        _doorIn = goingIn;
        _doorSwitched = false;
        _doorPath.Clear();
        _mode = Mode.Door;
        StopFishing();
        _player.PlaceAtPixel(_player.Pos, _player.Dir);
        var from = _player.Pos;

        if (goingIn && at != null)
        {
            var o = Doorways.Opening(at);
            float foot = Doorways.WallFoot(at);
            bool opens = Doorways.Opens(at);
            if (opens)
            {
                _view.Renderer.SwingDoor(at.Id, true, time: Doorways.OpenTime(at));
                if (Doorways.Lifts(at)) Sfx("chains", 0.45f);
                else Sfx("door", 0.6f);
            }
            // Up to the door (while it opens), then slowly in. Already there, they just turn to it.
            var front = new Vector2(o.Center.X, foot + 7);
            if (Vector2.Distance(from, front) < 4) from = front;
            _player.Dir = 1;
            float wait = !opens ? 0.1f : Doorways.Lifts(at) ? 0.5f : 0.32f;
            float line = Math.Max(Math.Clamp(Vector2.Distance(from, front) / 45f, 0.1f, 0.45f), wait);
            float walked = line + 0.75f;
            _doorPath.Add((0, from));
            _doorPath.Add((line, front));
            _doorPath.Add((walked, new Vector2(o.Center.X, foot - 10)));
            _doorSwitchAt = walked + 0.05f;
        }
        else if (!goingIn)
        {
            // A step down through the room's door, into the dark.
            _doorPath.Add((0, from));
            _doorPath.Add((0.45f, from + new Vector2(0, DoorStepDown)));
            _doorSwitchAt = 0.08f + CoverTime;
            Sfx("door", 0.6f);
        }
        else
        {
            _doorSwitchAt = CoverTime;
            Sfx("door", 0.6f);
        }
        _doorClearAt = _doorSwitchAt + DarkHold;
        _doorEnd = _doorClearAt + ClearTime;
        PlaceDoorWalker();
    }

    void UpdateDoor(float dt)
    {
        _s.Clock.Advance(dt);
        _doorT += dt;
        if (!_doorSwitched && _doorT >= _doorSwitchAt)
        {
            if (_doorAction != null && WaitingForRoom(dt))
            {
                _doorT = _doorSwitchAt;
                return;
            }
            _doorSwitched = true;
            _doorAction?.Invoke();
            _doorAction = null;
            _placeName = CurrentPlace(); // arriving doesn't announce the place again
            OtherSide();
        }
        PlaceDoorWalker();
        if (_doorT >= _doorEnd) FinishDoor();
    }

    /// <summary>Just through: where the farmer walks on the other side, and the door they come out of.</summary>
    void OtherSide()
    {
        _doorPath.Clear();
        var at = _player.Pos;
        if (_doorIn)
        {
            // A step into the room from its door, while it clears.
            _doorPath.Add((_doorClearAt - 0.05f, at + new Vector2(0, DoorStepDown - 2)));
            _doorPath.Add((_doorClearAt + 0.55f, at));
            _doorEnd = Math.Max(_doorEnd, _doorClearAt + 0.55f);
        }
        else if (_doorAt is { } b && !_s.World.IsInterior)
        {
            // Out of the open doorway, down onto the step, and the door swings to behind.
            var o = Doorways.Opening(b);
            float foot = Doorways.WallFoot(b);
            if (Doorways.Opens(b)) _view.Renderer.SwingDoor(b.Id, true, instantly: true);
            _doorPath.Add((_doorClearAt + 0.05f, new Vector2(o.Center.X, foot - 10)));
            _doorPath.Add((_doorClearAt + 0.8f, new Vector2(o.Center.X, foot + 9)));
            _doorEnd = Math.Max(_doorEnd, _doorClearAt + 0.8f);
        }
        if (_doorPath.Count > 0) _player.PlaceAtPixel(_doorPath[0].At, _doorIn ? 1 : 0);
        SnapCamera();
    }

    /// <summary>Puts the farmer where the walk has them now, facing the way they go, in step.</summary>
    void PlaceDoorWalker()
    {
        if (_doorPath.Count == 0)
        {
            _player.Doorway = null;
            return;
        }
        float t = _doorT;
        var pos = _doorPath[0].At;
        var heading = Vector2.Zero;
        for (int i = 1; i < _doorPath.Count; i++)
        {
            var (t0, a) = _doorPath[i - 1];
            var (t1, b) = _doorPath[i];
            if (t < t0) break;
            float k = t1 > t0 ? Math.Clamp((t - t0) / (t1 - t0), 0, 1) : 1;
            pos = Vector2.Lerp(a, b, k);
            if (k < 1 && b != a) heading = b - a;
        }
        _player.Pos = pos;
        bool walking = heading != Vector2.Zero;
        if (walking)
            _player.Dir = MathF.Abs(heading.X) > MathF.Abs(heading.Y) ? (heading.X < 0 ? 2 : 3) : heading.Y < 0 ? 1 : 0;
        int frame = walking ? ((int)(_doorT * 6) % 4) switch { 0 => 1, 2 => 2, _ => 0 } : 0;

        float depth;
        float? wall = null;
        if (!_s.World.IsInterior && _doorAt is { } at)
        {
            // Outdoors: fading into (or out of) the dark of the doorway past the foot of the wall.
            float foot = Doorways.WallFoot(at);
            depth = Math.Clamp((foot + 1 - pos.Y) / 11f, 0, 1);
            wall = foot;
        }
        else
        {
            // Indoors: fading out through the room's door at the bottom, or in from it.
            var start = _doorIn ? _doorPath[^1].At : _doorPath[0].At;
            depth = Math.Clamp((pos.Y - start.Y) / DoorStepDown, 0, 1) * 0.9f;
        }
        _player.Doorway = new Player.DoorStep(frame, depth, wall);
    }

    void FinishDoor()
    {
        if (!_doorIn && _doorAt is { } b && Doorways.Opens(b))
        {
            // Shut behind them: the door swings to, the portcullis rattles down.
            bool lifts = Doorways.Lifts(b);
            _view.Renderer.SwingDoor(b.Id, false, time: lifts ? 0.4f : 0.28f);
            Sfx(lifts ? "chains" : "door", 0.3f);
        }
        _player.Doorway = null;
        _player.PlaceAtPixel(_player.Pos, _player.Dir);
        _doorPath.Clear();
        _doorAt = null;
        _mode = Mode.Playing;
    }

    /// <summary>How much of the screen the door's pixels cover just now (0 to 1).</summary>
    float DoorCover => !_doorSwitched
        ? Math.Clamp((_doorT - (_doorSwitchAt - CoverTime)) / CoverTime, 0, 1)
        : 1 - Math.Clamp((_doorT - _doorClearAt) / ClearTime, 0, 1);

    /// <summary>Hands the pixel wipe and the door's words to the game for this frame.</summary>
    void DoorWipe()
    {
        if (_mode != Mode.Door) return;
        float t = _doorT;
        _g.Wipe = DoorCover;
        _g.WipeClearing = _doorSwitched;
        if (_doorLabel != null)
        {
            float rise = Math.Clamp((t - (_doorSwitchAt - 0.15f)) / 0.15f, 0, 1);
            float fall = _doorSwitched ? Math.Clamp(1 - (t - _doorClearAt) / 0.2f, 0, 1) : 1;
            _g.WipeLabel = _doorLabel;
            _g.WipeLabelAlpha = Math.Min(rise, fall);
        }
        _g.WipeNote = _roomWanted != 0 && _roomWaitT > 0.6f ? "Fetching the room from the host..." : null;
    }

    /// <summary>
    /// For dev shots: going into a building from just outside its door, or out of it from inside: the
    /// cabin, the nearest castle or crypt, or a house (built beside the farm for the shot if there is
    /// none; a screenshot never saves).
    /// </summary>
    void DevDoor(bool goingIn, BuildingKind kind = BuildingKind.Cabin)
    {
        var b = kind switch
        {
            BuildingKind.Castle or BuildingKind.Crypt => FindDungeon(kind),
            BuildingKind.House => _s.Outdoors.FindBuilding(kind) ?? DevHouse(),
            // (The nearest shop, which has to be open.)
            BuildingKind.VillagerHouse => _s.Outdoors.Buildings.Where(x => _s.ShopKeeperOf(x) != null).MinBy(x => Math.Abs(x.X * 16 - _player.Pos.X)),
            _ => _s.Outdoors.FindBuilding(kind),
        };
        if (b == null) return;
        if (kind == BuildingKind.VillagerHouse) _s.Clock.Minutes = 11 * 60;
        if (goingIn)
        {
            if (_s.World.IsInterior) _s.GoOutside();
            _player.PlaceAt(b.DoorFront.X, b.DoorFront.Y, 1);
            _player.Pos.Y -= 4;
            SnapCamera();
            _view.Ambient.Reset(_cam);
            EnterBuilding(b);
        }
        else
        {
            if (!_s.World.IsInterior) _s.Enter(b);
            var e = WorldGen.RoomEntry(_s.World);
            _player.PlaceAt(e.X, e.Y, 0);
            MonstersFollowWorld();
            SnapCamera();
            ExitBuilding();
        }
    }

    Building? DevHouse()
    {
        var bp = BlueprintDb.Get(BuildingKind.House);
        var (cx, cy) = _s.Outdoors.Layout.CabinDoorFront;
        for (int r = 2; r < 30; r++)
            for (int dy = -r; dy <= r; dy++)
                for (int dx = -r; dx <= r; dx++)
                {
                    if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != r) continue;
                    int x = cx + dx, y = cy + dy;
                    if (_s.CantBuild(bp, x, y) != null) continue;
                    var b = new Building(bp.Kind, x, y, bp.W, bp.H);
                    _s.Outdoors.AddBuilding(b);
                    return b;
                }
        return null;
    }

    /// <summary>For dev shots: the door's dark, with its words, held.</summary>
    void DevDoorDark()
    {
        _doorLabel = "Your cabin";
        _doorAt = null;
        _doorPath.Clear();
        _doorSwitched = true;
        _doorSwitchAt = 0;
        _doorClearAt = _doorEnd = 1e6f;
        _doorT = 1;
        _mode = Mode.Door;
    }
}
