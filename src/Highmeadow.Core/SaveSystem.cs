using System.Text.Json;

namespace Highmeadow.Core;

public sealed class SaveData
{
    public int Version { get; set; } = 1;
    public int Seed { get; set; }
    public int Year { get; set; }
    public Season Season { get; set; }
    public int Day { get; set; }
    public int Gold { get; set; }
    public float Energy { get; set; }
    public int MaxEnergy { get; set; }
    public int Water { get; set; }
    public int CanCapacity { get; set; }
    public Weather Weather { get; set; }
    public int GoatHearts { get; set; }
    public bool GoatPettedToday { get; set; }
    public int Selected { get; set; }
    public List<ItemStack?> Slots { get; set; } = new();
    public List<ItemStack> Shipped { get; set; } = new();

    public int Width { get; set; }
    public int Height { get; set; }
    public int Horizon { get; set; }
    public TileRect Farm { get; set; }
    public string Ground { get; set; } = "";
    public string Watered { get; set; } = "";
    public List<SavedObject> Objects { get; set; } = new();
    public List<SavedCrop> Crops { get; set; } = new();
    public List<Building> Buildings { get; set; } = new();
}

public sealed record SavedObject(int I, ObjType Type, byte Variant, sbyte Hp, string? Item);

public sealed record SavedCrop(int I, string CropId, int Stage, int DaysInStage, bool Dead);

/// <summary>Saves the farm as JSON. The game saves every night when the farmer goes to bed.</summary>
public static class SaveSystem
{
    static readonly JsonSerializerOptions Options = new() { WriteIndented = false };

    public static string DefaultPath
    {
        get
        {
            var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Highmeadow");
            return Path.Combine(dir, "save.json");
        }
    }

    public static bool Exists(string? path = null) => File.Exists(path ?? DefaultPath);

    public static void Save(GameState s, string? path = null)
    {
        path ??= DefaultPath;
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var json = JsonSerializer.Serialize(ToData(s), Options);
        var tmp = path + ".tmp";
        File.WriteAllText(tmp, json);
        File.Move(tmp, path, overwrite: true);
    }

    public static GameState Load(string? path = null)
    {
        path ??= DefaultPath;
        var data = JsonSerializer.Deserialize<SaveData>(File.ReadAllText(path), Options)
                   ?? throw new InvalidDataException("Save file is empty.");
        return FromData(data);
    }

    public static SaveData ToData(GameState s)
    {
        var w = s.World;
        var d = new SaveData
        {
            Seed = s.Seed,
            Year = s.Clock.Year,
            Season = s.Clock.Season,
            Day = s.Clock.Day,
            Gold = s.Gold,
            Energy = s.Energy,
            MaxEnergy = s.MaxEnergy,
            Water = s.Water,
            CanCapacity = s.CanCapacity,
            Weather = s.Weather,
            GoatHearts = s.GoatHearts,
            GoatPettedToday = s.GoatPettedToday,
            Selected = s.Inventory.Selected,
            Slots = s.Inventory.Slots.Select(x => x == null ? null : new ItemStack(x.Id, x.Count)).ToList(),
            Shipped = s.Shipped.Select(x => new ItemStack(x.Id, x.Count)).ToList(),
            Width = w.Width,
            Height = w.Height,
            Horizon = w.Horizon,
            Farm = w.Farm,
            Ground = Convert.ToBase64String(w.Ground.Select(g => (byte)g).ToArray()),
            Watered = Convert.ToBase64String(w.Watered.Select(b => b ? (byte)1 : (byte)0).ToArray()),
            Buildings = w.Buildings.Select(b => new Building(b.Kind, b.X, b.Y, b.W, b.H)).ToList(),
        };
        for (int i = 0; i < w.Objects.Length; i++)
        {
            var o = w.Objects[i];
            if (!o.IsEmpty) d.Objects.Add(new SavedObject(i, o.Type, o.Variant, o.Hp, o.Item));
            var c = w.Crops[i];
            if (c != null) d.Crops.Add(new SavedCrop(i, c.CropId, c.Stage, c.DaysInStage, c.Dead));
        }
        return d;
    }

    public static GameState FromData(SaveData d)
    {
        var w = new World(d.Width, d.Height, d.Horizon) { Farm = d.Farm };
        var ground = Convert.FromBase64String(d.Ground);
        var watered = Convert.FromBase64String(d.Watered);
        if (ground.Length != w.Ground.Length || watered.Length != w.Watered.Length)
            throw new InvalidDataException("Save file map size does not match.");
        for (int i = 0; i < ground.Length; i++)
        {
            w.Ground[i] = (Ground)ground[i];
            w.Watered[i] = watered[i] != 0;
        }
        foreach (var o in d.Objects)
            w.Objects[o.I] = new WorldObject { Type = o.Type, Variant = o.Variant, Hp = o.Hp, Item = o.Item };
        foreach (var c in d.Crops.Where(c => CropDb.Exists(c.CropId)))
            w.Crops[c.I] = new Crop(c.CropId) { Stage = c.Stage, DaysInStage = c.DaysInStage, Dead = c.Dead };
        foreach (var b in d.Buildings) w.AddBuilding(new Building(b.Kind, b.X, b.Y, b.W, b.H));

        var s = new GameState(w, d.Seed)
        {
            Gold = d.Gold,
            Energy = d.Energy,
            MaxEnergy = d.MaxEnergy,
            Water = d.Water,
            CanCapacity = d.CanCapacity,
            Weather = d.Weather,
            GoatHearts = d.GoatHearts,
            GoatPettedToday = d.GoatPettedToday,
        };
        s.Clock.Year = d.Year;
        s.Clock.Season = d.Season;
        s.Clock.Day = d.Day;
        for (int i = 0; i < Inventory.Size && i < d.Slots.Count; i++)
        {
            var slot = d.Slots[i];
            if (slot != null && ItemDb.Exists(slot.Id) && slot.Count > 0)
                s.Inventory.Slots[i] = new ItemStack(slot.Id, slot.Count);
        }
        s.Inventory.Selected = d.Selected;
        foreach (var st in d.Shipped.Where(st => ItemDb.Exists(st.Id))) s.Shipped.Add(new ItemStack(st.Id, st.Count));
        s.ReseedRng();
        return s;
    }
}
