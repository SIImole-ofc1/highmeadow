using System.Reflection;
using System.Text.Json;

namespace Highmeadow.Core.Net;

/// <summary>A friend's farmer, kept with the host's world so it's there when they come back.</summary>
public sealed class FarmhandFile
{
    public string ClientId { get; set; } = "";
    public string Name { get; set; } = "";
    public DateTime LastPlayed { get; set; }
    /// <summary>Only the farmer's own parts are filled in: see <see cref="Farmhands.FarmerFields"/>.</summary>
    public SaveData Farmer { get; set; } = new();
}

/// <summary>
/// Multiplayer saves. The world (land, buildings, crops, animals, villagers, time) is the host's. Each
/// farmer has their own bag, gold, energy, hearts, clothes, level, friendships and achievements: the host keeps a
/// friend's farmer in the world's folder, under farmhands/.
/// </summary>
public static class Farmhands
{
    /// <summary>The parts of a save that belong to the farmer rather than to the world.</summary>
    public static readonly string[] FarmerFields =
    {
        nameof(SaveData.Gold), nameof(SaveData.Energy), nameof(SaveData.MaxEnergy), nameof(SaveData.Health),
        nameof(SaveData.Mana), nameof(SaveData.MaxHealth), nameof(SaveData.Water), nameof(SaveData.CanCapacity),
        nameof(SaveData.Selected), nameof(SaveData.Slots), nameof(SaveData.Torch), nameof(SaveData.Shipped),
        nameof(SaveData.Look), nameof(SaveData.OwnedClothes), nameof(SaveData.Favourites), nameof(SaveData.FishCaught),
        nameof(SaveData.SlimesDefeated), nameof(SaveData.TotalEarned), nameof(SaveData.Counters), nameof(SaveData.Cheats),
        nameof(SaveData.Brews), nameof(SaveData.Achieved), nameof(SaveData.Visited), nameof(SaveData.Level),
        nameof(SaveData.Xp), nameof(SaveData.SkillPoints), nameof(SaveData.Perks), nameof(SaveData.Bonds),
        nameof(SaveData.Powers), nameof(SaveData.PowerSlots), nameof(SaveData.Pets), nameof(SaveData.Steeds), nameof(SaveData.SteedNow),
        nameof(SaveData.Location), nameof(SaveData.PlayerX), nameof(SaveData.PlayerY),
    };

    static readonly PropertyInfo[] Props = FarmerFields.Select(n => typeof(SaveData).GetProperty(n)!).ToArray();

    /// <summary>Copies the farmer's own parts from one save to another (deep copies, nothing shared).</summary>
    public static void CopyFarmer(SaveData from, SaveData to)
    {
        var copy = JsonSerializer.Deserialize<SaveData>(JsonSerializer.Serialize(from, SaveSystem.Options), SaveSystem.Options)!;
        foreach (var p in Props) p.SetValue(to, p.GetValue(copy));
    }

    /// <summary>Only the farmer from a game: their own parts, standing at <paramref name="spot"/>.</summary>
    public static SaveData FarmerOf(GameState s, SavedSpot spot)
    {
        var all = SaveSystem.ToData(s, spot);
        var only = new SaveData();
        CopyFarmer(all, only);
        return only;
    }

    /// <summary>A brand new farmer for a world with these rules, as a save holding only the farmer.</summary>
    public static SaveData NewFarmer(WorldRules rules, Appearance look)
    {
        var s = new GameState(new World(1, 1, 0), 0);
        s.GiveStarterKit(rules.Clone(), look);
        return FarmerOf(s, new SavedSpot(0, -1, -1));
    }

    /// <summary>
    /// The world as sent to a friend joining: everything outdoors, with the host's farmer in it (the friend's
    /// own goes over it). Rooms are left out; they're sent when the friend walks into one.
    /// </summary>
    public static string WorldForGuest(GameState host)
    {
        var d = SaveSystem.ToData(host);
        d.Interiors = new List<MapData>();
        return JsonSerializer.Serialize(d, SaveSystem.Options);
    }

    /// <summary>A friend's copy of the world: the host's world with the friend's farmer in it, and where they stand.</summary>
    public static GameState GuestGame(string worldJson, SaveData farmer, out SavedSpot? spot)
    {
        var d = JsonSerializer.Deserialize<SaveData>(worldJson, SaveSystem.Options) ?? throw new InvalidDataException("The world didn't arrive whole.");
        CopyFarmer(farmer, d);
        d.Bonds ??= new(); // (a farmer from before friendships were kept starts without any, not with the host's)
        return SaveSystem.FromData(d, out spot);
    }

    // ───────────────────────── Keeping friends' farmers ─────────────────────────

    static string Folder(string worldId) => Path.Combine(Worlds.Root, worldId, "farmhands");

    static string FileFor(string worldId, string clientId)
    {
        var safe = new string(clientId.Where(c => char.IsLetterOrDigit(c) || c == '-').Take(64).ToArray());
        return Path.Combine(Folder(worldId), (safe.Length > 0 ? safe : "friend") + ".json");
    }

    public static FarmhandFile? Load(string worldId, string clientId)
    {
        try
        {
            var path = FileFor(worldId, clientId);
            return File.Exists(path) ? JsonSerializer.Deserialize<FarmhandFile>(File.ReadAllText(path), SaveSystem.Options) : null;
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    public static void Save(string worldId, FarmhandFile f)
    {
        var path = FileFor(worldId, f.ClientId);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var tmp = path + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(f, SaveSystem.Options));
        File.Move(tmp, path, overwrite: true);
    }
}
