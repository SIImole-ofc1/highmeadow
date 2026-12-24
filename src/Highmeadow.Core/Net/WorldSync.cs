using System.Text.Json;

namespace Highmeadow.Core.Net;

/// <summary>Everything about one tile that other players need to see the same: soil, water, what stands there, the crop.</summary>
public struct TileState : IEquatable<TileState>
{
    public Ground Ground;
    public byte Level;
    public bool Watered;
    public WorldObject Obj;
    public string? CropId;
    public short Stage, DaysInStage;
    public bool Dead;

    public static TileState Of(World w, int i)
    {
        var c = w.Crops[i];
        return new TileState
        {
            Ground = w.Ground[i],
            Level = w.Level[i],
            Watered = w.Watered[i],
            Obj = w.Objects[i],
            CropId = c?.CropId,
            Stage = (short)(c?.Stage ?? 0),
            DaysInStage = (short)(c?.DaysInStage ?? 0),
            Dead = c?.Dead ?? false,
        };
    }

    public readonly void Put(World w, int i)
    {
        w.Ground[i] = Ground;
        w.Level[i] = Level;
        w.Watered[i] = Watered;
        w.Objects[i] = Obj;
        if (CropId == null)
        {
            w.Crops[i] = null;
            return;
        }
        var c = w.Crops[i];
        if (c == null || c.CropId != CropId) w.Crops[i] = c = new Crop(CropId);
        c.Stage = Stage;
        c.DaysInStage = DaysInStage;
        c.Dead = Dead;
    }

    public readonly bool Equals(TileState o) =>
        Ground == o.Ground && Level == o.Level && Watered == o.Watered &&
        Obj.Type == o.Obj.Type && Obj.Variant == o.Obj.Variant && Obj.Hp == o.Obj.Hp && string.Equals(Obj.Item, o.Obj.Item) &&
        string.Equals(CropId, o.CropId) && Stage == o.Stage && DaysInStage == o.DaysInStage && Dead == o.Dead;

    public override readonly bool Equals(object? obj) => obj is TileState t && Equals(t);
    public override readonly int GetHashCode() => HashCode.Combine(Ground, Level, Watered, Obj.Type, Obj.Variant, Obj.Item, CropId, Stage);

    public readonly void Write(BinaryWriter w)
    {
        w.Write((byte)Ground);
        w.Write(Level);
        w.Write(Watered);
        w.Write((byte)Obj.Type);
        w.Write(Obj.Variant);
        w.Write(Obj.Hp);
        w.WriteStr(Obj.Item);
        w.WriteStr(CropId);
        if (CropId == null) return;
        w.Write(Stage);
        w.Write(DaysInStage);
        w.Write(Dead);
    }

    public static TileState Read(BinaryReader r)
    {
        var t = new TileState
        {
            Ground = (Ground)r.ReadByte(),
            Level = r.ReadByte(),
            Watered = r.ReadBoolean(),
            Obj = new WorldObject { Type = (ObjType)r.ReadByte(), Variant = r.ReadByte(), Hp = r.ReadSByte(), Item = r.ReadStr() },
            CropId = r.ReadStr(),
        };
        if (t.CropId == null) return t;
        t.Stage = r.ReadInt16();
        t.DaysInStage = r.ReadInt16();
        t.Dead = r.ReadBoolean();
        return t;
    }
}

public readonly record struct TilePatch(int X, int Y, TileState State);

/// <summary>
/// What one map looked like when it was last shared with the other players. Comparing the map with it
/// finds what changed since, however it changed: a hoe, a seed, an axe, rain, a crop growing overnight.
/// </summary>
public sealed class WorldShadow
{
    int _minX, _span, _height;
    TileState[] _tiles = Array.Empty<TileState>();

    public WorldShadow(World w) => Capture(w);

    /// <summary>Takes the map as it is now as already shared.</summary>
    public void Capture(World w)
    {
        _minX = w.MinX;
        _span = w.Span;
        _height = w.Height;
        _tiles = new TileState[w.Ground.Length];
        for (int i = 0; i < _tiles.Length; i++) _tiles[i] = TileState.Of(w, i);
    }

    /// <summary>
    /// The valley grew. Every player grows the same land from the same seed, the new stretch and the
    /// touched-up edge of the old one alike, so the whole map counts as shared again.
    /// </summary>
    void Fit(World w)
    {
        if (w.MinX != _minX || w.Span != _span || w.Height != _height) Capture(w);
    }

    /// <summary>
    /// The tiles that changed since they were last shared, within <paramref name="area"/> (in tiles) or
    /// everywhere; they count as shared from now on.
    /// </summary>
    public List<TilePatch> Changes(World w, (int X0, int Y0, int X1, int Y1)? area = null)
    {
        Fit(w);
        var list = new List<TilePatch>();
        int x0 = w.MinX, y0 = 0, x1 = w.Width - 1, y1 = w.Height - 1;
        if (area is { } a)
        {
            x0 = Math.Max(x0, a.X0);
            y0 = Math.Max(y0, a.Y0);
            x1 = Math.Min(x1, a.X1);
            y1 = Math.Min(y1, a.Y1);
        }
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                int i = w.Idx(x, y);
                var now = TileState.Of(w, i);
                if (now.Equals(_tiles[i])) continue;
                _tiles[i] = now;
                list.Add(new TilePatch(x, y, now));
            }
        return list;
    }

    /// <summary>Puts tiles another player changed onto the map, and counts them as shared.</summary>
    public void Apply(World w, IEnumerable<TilePatch> patches)
    {
        Fit(w);
        foreach (var p in patches)
        {
            if (!w.InBounds(p.X, p.Y)) continue;
            int i = w.Idx(p.X, p.Y);
            p.State.Put(w, i);
            _tiles[i] = p.State;
        }
    }
}

/// <summary>
/// Keeps one player's copy of the world in step with the others': the tiles of every map, the chests,
/// the things on the ground, and the buildings. Each kind of thing is compared with what was last shared.
/// </summary>
public sealed class WorldSync
{
    readonly Dictionary<int, WorldShadow> _tiles = new();
    readonly Dictionary<int, Dictionary<(int, int), string>> _chests = new();
    readonly Dictionary<int, string> _drops = new();
    string? _buildings;

    static int Key(World w) => w.BuildingId;

    WorldShadow Shadow(World w)
    {
        if (!_tiles.TryGetValue(Key(w), out var s)) _tiles[Key(w)] = s = new WorldShadow(w);
        return s;
    }

    /// <summary>Takes a map as it is now as already shared (it just arrived whole from the host).</summary>
    public void Reset(World w)
    {
        _tiles[Key(w)] = new WorldShadow(w);
        _chests[Key(w)] = ChestTexts(w);
        _drops[Key(w)] = DropsText(w);
        if (!w.IsInterior) _buildings = BuildingsText(w);
    }

    public void Forget(int buildingId)
    {
        _tiles.Remove(buildingId);
        _chests.Remove(buildingId);
        _drops.Remove(buildingId);
    }

    // ───────────────────────── Tiles ─────────────────────────

    public List<TilePatch> TileChanges(World w, (int X0, int Y0, int X1, int Y1)? area = null)
    {
        bool fresh = !_tiles.ContainsKey(Key(w));
        var s = Shadow(w);
        return fresh ? new List<TilePatch>() : s.Changes(w, area);
    }

    public void ApplyTiles(World w, IEnumerable<TilePatch> patches) => Shadow(w).Apply(w, patches);

    public static byte[] TilesMessage(byte origin, int location, List<TilePatch> patches) => Wire.Message(Op.Tiles, w =>
    {
        w.Write(origin);
        w.Write(location);
        w.Write(patches.Count);
        foreach (var p in patches)
        {
            w.Write(p.X);
            w.Write((short)p.Y);
            p.State.Write(w);
        }
    });

    public static (byte Origin, int Location, List<TilePatch> Patches) ReadTiles(BinaryReader r)
    {
        byte origin = r.ReadByte();
        int location = r.ReadInt32(), n = r.ReadInt32();
        var list = new List<TilePatch>(n);
        for (int i = 0; i < n; i++)
        {
            int x = r.ReadInt32(), y = r.ReadInt16();
            list.Add(new TilePatch(x, y, TileState.Read(r)));
        }
        return (origin, location, list);
    }

    // ───────────────────────── Chests ─────────────────────────

    static Dictionary<(int, int), string> ChestTexts(World w) =>
        w.Chests.ToDictionary(c => (w.XOf(c.Key), w.YOf(c.Key)), c => JsonSerializer.Serialize(c.Value, SaveSystem.Options));

    /// <summary>Chests whose contents changed, by tile, with what's in them now (null: the chest is gone).</summary>
    public List<(int X, int Y, string? Json)> ChestChanges(World w)
    {
        var now = ChestTexts(w);
        if (!_chests.TryGetValue(Key(w), out var before))
        {
            _chests[Key(w)] = now;
            return new();
        }
        var list = new List<(int, int, string?)>();
        foreach (var (at, json) in now)
            if (!before.TryGetValue(at, out var old) || old != json) list.Add((at.Item1, at.Item2, json));
        foreach (var at in before.Keys)
            if (!now.ContainsKey(at)) list.Add((at.Item1, at.Item2, null));
        _chests[Key(w)] = now;
        return list;
    }

    public void ApplyChest(World w, int x, int y, string? json)
    {
        if (!w.InBounds(x, y)) return;
        int i = w.Idx(x, y);
        if (json == null) w.Chests.Remove(i);
        else if (JsonSerializer.Deserialize<ItemStack?[]>(json, SaveSystem.Options) is { } slots)
        {
            // Keep the same array when it's the same size, so an open chest window shows the change.
            if (w.Chests.TryGetValue(i, out var have) && have.Length == slots.Length) Array.Copy(slots, have, slots.Length);
            else w.Chests[i] = slots;
        }
        if (!_chests.TryGetValue(Key(w), out var known)) _chests[Key(w)] = known = new();
        if (json == null) known.Remove((x, y));
        else known[(x, y)] = json;
    }

    // ───────────────────────── Things on the ground ─────────────────────────

    static string DropsText(World w) => JsonSerializer.Serialize(w.Drops, SaveSystem.Options);

    /// <summary>The things on the ground, if they changed since last shared.</summary>
    public string? DropsChange(World w)
    {
        var now = DropsText(w);
        if (_drops.TryGetValue(Key(w), out var before) && before == now) return null;
        bool first = !_drops.ContainsKey(Key(w));
        _drops[Key(w)] = now;
        return first ? null : now;
    }

    public void ApplyDrops(World w, string json)
    {
        var list = JsonSerializer.Deserialize<List<GroundDrop>>(json, SaveSystem.Options) ?? new();
        w.Drops.Clear();
        w.Drops.AddRange(list);
        _drops[Key(w)] = json;
    }

    // ───────────────────────── Buildings ─────────────────────────

    sealed class BuildingsData
    {
        public List<Building> Buildings { get; set; } = new();
        public List<TileRect> Owned { get; set; } = new();
        public List<string> Fittings { get; set; } = new();
    }

    static string BuildingsText(World outdoors) =>
        JsonSerializer.Serialize(new BuildingsData { Buildings = outdoors.Buildings, Owned = outdoors.Layout.Owned, Fittings = outdoors.Layout.Fittings }, SaveSystem.Options);

    /// <summary>The valley's buildings and bought land, if they changed since last shared.</summary>
    public string? BuildingsChange(World outdoors)
    {
        var now = BuildingsText(outdoors);
        if (_buildings == now) return null;
        bool first = _buildings == null;
        _buildings = now;
        return first ? null : now;
    }

    public void ApplyBuildings(World outdoors, string json)
    {
        var d = JsonSerializer.Deserialize<BuildingsData>(json, SaveSystem.Options);
        if (d == null) return;
        foreach (var b in d.Buildings) b.Home = HomePlans.Checked(b.Home, b.Kind);
        outdoors.SetBuildings(d.Buildings);
        outdoors.Layout.Owned = d.Owned;
        outdoors.Layout.Fittings = d.Fittings;
        _buildings = json;
    }
}
