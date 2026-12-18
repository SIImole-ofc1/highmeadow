using System.Text.Json;
using Highmeadow.Core;
using Highmeadow.Core.Net;

namespace Highmeadow.Core.Tests;

/// <summary>Multiplayer: join codes, messages, keeping two copies of a world in step, and friends' farmers.</summary>
public class MultiplayerTests
{
    /// <summary>A host's world and a friend's copy of it, made the way joining makes it.</summary>
    static (GameState Host, GameState Guest) TwoCopies(int seed = 4242)
    {
        var host = GameState.NewGame(seed, "Shared");
        var farmer = Farmhands.NewFarmer(host.Rules, new Appearance { Top = "tunic_blue" });
        var guest = Farmhands.GuestGame(Farmhands.WorldForGuest(host), farmer, out _);
        return (host, guest);
    }

    static byte[] RoundTrip(byte[] msg, out BinaryReader r)
    {
        r = new BinaryReader(new MemoryStream(msg));
        Assert.True(r.ReadByte() > 0);
        return msg;
    }

    [Fact]
    public void Join_codes_ignore_case_spaces_and_dashes_and_refuse_lookalikes()
    {
        Assert.Equal("ABC234", JoinCode.Clean(" abc-234 "));
        Assert.Null(JoinCode.Clean("ABC23"));        // too short
        Assert.Null(JoinCode.Clean("ABC2O4"));       // O is never in a code
        Assert.Null(JoinCode.Clean("ABC214"));       // nor 1
        var code = JoinCode.Random(new Random(1));
        Assert.Equal(code, JoinCode.Clean(JoinCode.Pretty(code)));
    }

    [Fact]
    public void A_tool_used_by_the_guest_shows_up_in_the_hosts_world()
    {
        var (host, guest) = TwoCopies();
        var hs = new WorldSync();
        var gs = new WorldSync();
        hs.Reset(host.Outdoors);
        gs.Reset(guest.Outdoors);

        // The guest tills and plants a tile beside the cabin.
        var door = guest.Outdoors.Layout.CabinDoorFront;
        int x = door.X + 3, y = door.Y + 2;
        guest.Outdoors.SetGround(x, y, Ground.Tilled);
        guest.Outdoors.Crops[guest.Outdoors.Idx(x, y)] = new Crop("radish") { Stage = 1 };
        guest.Outdoors.Watered[guest.Outdoors.Idx(x, y)] = true;

        var changes = gs.TileChanges(guest.Outdoors, (x - 5, y - 5, x + 5, y + 5));
        Assert.Single(changes);
        Assert.Empty(gs.TileChanges(guest.Outdoors));    // once shared, not again

        // Over the wire and into the host's world.
        RoundTrip(WorldSync.TilesMessage(3, 0, changes), out var r);
        var (origin, location, patches) = WorldSync.ReadTiles(r);
        Assert.Equal(3, origin);
        Assert.Equal(0, location);
        hs.ApplyTiles(host.Outdoors, patches);

        Assert.Equal(Ground.Tilled, host.Outdoors.GroundAt(x, y));
        Assert.Equal("radish", host.Outdoors.CropAt(x, y)?.CropId);
        Assert.Equal(1, host.Outdoors.CropAt(x, y)?.Stage);
        Assert.True(host.Outdoors.IsWatered(x, y));
        // The host doesn't send the guest's own change back as new.
        Assert.Empty(hs.TileChanges(host.Outdoors));
    }

    [Fact]
    public void A_night_of_growth_on_the_host_reaches_the_guest()
    {
        var (host, guest) = TwoCopies();
        var hs = new WorldSync();
        var gs = new WorldSync();
        hs.Reset(host.Outdoors);
        gs.Reset(guest.Outdoors);
        var pre = host.Outdoors.Layout.PreTilled;
        int x = pre.X, y = pre.Y, i = host.Outdoors.Idx(x, y);
        host.Outdoors.Crops[i] = new Crop("radish");
        host.Outdoors.Watered[i] = true;
        DayCycle.EndDay(host, passedOut: false);

        gs.ApplyTiles(guest.Outdoors, hs.TileChanges(host.Outdoors));
        Assert.Equal(host.Outdoors.CropAt(x, y)?.DaysInStage, guest.Outdoors.CropAt(x, y)?.DaysInStage);
        Assert.False(guest.Outdoors.IsWatered(x, y) && !host.Outdoors.IsWatered(x, y));
    }

    [Fact]
    public void When_the_valley_grows_the_shared_tiles_keep_their_place()
    {
        var (host, guest) = TwoCopies(77);
        var hs = new WorldSync();
        hs.Reset(host.Outdoors);
        var gs = new WorldSync();
        gs.Reset(guest.Outdoors);

        // Both grow east the same way (the host tells the guest to).
        int before = host.Outdoors.Width;
        Assert.True(host.GrowValleyNear(host.Outdoors.Width - 10));
        guest.GrowValleyAsHost(east: true, times: (host.Outdoors.Width - before) / WorldGen.Stretch);
        Assert.Equal(host.Outdoors.Width, guest.Outdoors.Width);
        Assert.Empty(hs.TileChanges(host.Outdoors));     // new land isn't news: everyone grows the same

        var door = host.Outdoors.Layout.CabinDoorFront;
        host.Outdoors.SetGround(door.X + 4, door.Y + 3, Ground.Tilled);
        var patches = hs.TileChanges(host.Outdoors);
        Assert.Single(patches);
        gs.ApplyTiles(guest.Outdoors, patches);
        Assert.Equal(Ground.Tilled, guest.Outdoors.GroundAt(door.X + 4, door.Y + 3));
    }

    [Fact]
    public void Chests_drops_and_buildings_are_shared()
    {
        var (host, guest) = TwoCopies();
        var hs = new WorldSync();
        var gs = new WorldSync();
        hs.Reset(host.Outdoors);
        gs.Reset(guest.Outdoors);
        var door = host.Outdoors.Layout.CabinDoorFront;

        host.Outdoors.Chests[host.Outdoors.Idx(door.X + 2, door.Y + 1)] = new ItemStack?[] { new("wood", 7), null };
        foreach (var (x, y, json) in hs.ChestChanges(host.Outdoors)) gs.ApplyChest(guest.Outdoors, x, y, json);
        Assert.Equal(7, guest.Outdoors.Chests[guest.Outdoors.Idx(door.X + 2, door.Y + 1)][0]?.Count);

        guest.Outdoors.Drops.Add(new GroundDrop { Id = "stone", Count = 3, X = 100, Y = 120 });
        var drops = gs.DropsChange(guest.Outdoors);
        Assert.NotNull(drops);
        hs.ApplyDrops(host.Outdoors, drops!);
        Assert.Contains(host.Outdoors.Drops, d => d.Id == "stone" && d.Count == 3);
        Assert.Null(hs.DropsChange(host.Outdoors));

        host.Outdoors.AddBuilding(new Building(BuildingKind.Coop, door.X + 6, door.Y + 4, 4, 3));
        var built = hs.BuildingsChange(host.Outdoors);
        Assert.NotNull(built);
        gs.ApplyBuildings(guest.Outdoors, built!);
        Assert.NotNull(guest.Outdoors.BuildingAt(door.X + 7, door.Y + 5));
        Assert.Equal(host.Outdoors.Buildings.Count, guest.Outdoors.Buildings.Count);
    }

    [Fact]
    public void A_friends_farmer_is_their_own_and_comes_back_next_time()
    {
        var host = GameState.NewGame(9, "Shared");
        host.Gold = 12345;
        host.Inventory.Add("diamond", 3);

        var farmer = Farmhands.NewFarmer(host.Rules, new Appearance { Hat = "", Top = "tunic_blue" });
        var guest = Farmhands.GuestGame(Farmhands.WorldForGuest(host), farmer, out _);
        Assert.Equal(host.Rules.StartGold, guest.Gold);
        Assert.Equal(0, guest.Inventory.Count("diamond"));
        Assert.Equal(1, guest.Inventory.Count("hoe"));
        Assert.Equal("tunic_blue", guest.Look.Top);
        Assert.Equal(host.Outdoors.Width, guest.Outdoors.Width);
        Assert.Empty(guest.Interiors);                 // rooms come when the friend walks in

        // They earn some gold and come back another day: the farmer is kept, not the world.
        guest.Gold += 250;
        guest.Level = 3;
        var kept = Farmhands.FarmerOf(guest, new SavedSpot(0, 160, 200));
        var file = new FarmhandFile { ClientId = "abc", Name = "Robin", Farmer = kept };
        var reread = JsonSerializer.Deserialize<FarmhandFile>(JsonSerializer.Serialize(file, SaveSystem.Options), SaveSystem.Options)!;
        var again = Farmhands.GuestGame(Farmhands.WorldForGuest(host), reread.Farmer, out var spot);
        Assert.Equal(host.Rules.StartGold + 250, again.Gold);
        Assert.Equal(3, again.Level);
        Assert.Equal(160, spot?.X);
        // And the host's own farmer is untouched.
        Assert.Equal(12345, host.Gold);
    }

    [Fact]
    public void Big_messages_go_in_pieces_and_come_back_whole()
    {
        var text = string.Concat(Enumerable.Range(0, 60000).Select(i => (char)('a' + i * 7919 % 26)));
        var parts = Wire.Blobs(BlobKind.World, 5, text);
        var asm = new BlobAssembler();
        (BlobKind, int, string)? whole = null;
        foreach (var p in parts.AsEnumerable().Reverse())
        {
            RoundTrip(p, out var r);
            whole = asm.Add(r) ?? whole;
        }
        Assert.Equal((BlobKind.World, 5, text), whole);
    }

    [Fact]
    public void A_farmers_whereabouts_survive_the_wire()
    {
        var p = new PlayerState
        {
            Location = 12, X = 340.5f, Y = 98.25f, Dir = 3, Holding = "copper_hoe",
            Flags = PlayerState.Bits.Moving | PlayerState.Bits.TorchLit, SwingCount = 9, SwingItem = "axe", SwingTool = 2,
            Health = 70, MaxHealth = 100, Emote = 5, EmoteCount = 3, Extra = 1,
        };
        var msg = Wire.Message(Op.Player, w => p.Write(w));
        RoundTrip(msg, out var r);
        var back = PlayerState.Read(r);
        Assert.Equal(p.Location, back.Location);
        Assert.Equal(p.X, back.X);
        Assert.Equal(p.Holding, back.Holding);
        Assert.Equal(p.Flags, back.Flags);
        Assert.Equal(p.SwingItem, back.SwingItem);
        Assert.Equal(p.Health, back.Health);
        Assert.Equal(p.Emote, back.Emote);
        Assert.Equal(p.EmoteCount, back.EmoteCount);
        Assert.Equal(p.Extra, back.Extra);
    }
}
