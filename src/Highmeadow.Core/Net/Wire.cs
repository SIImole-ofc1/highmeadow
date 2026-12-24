using System.IO.Compression;
using System.Text;

namespace Highmeadow.Core.Net;

/// <summary>
/// Multiplayer: what the game's messages are. Every message is one byte saying what it is, then its body.
/// The host is in charge of the world; friends (guests) send what they change, and the host passes it on.
/// </summary>
public enum Op : byte
{
    /// <summary>Guest to host: protocol, game version, name, the guest's id on this computer.</summary>
    Hello = 1,
    /// <summary>Host to guest: you're in. The world's name, the host's name, and your saved farmer if you've been before.</summary>
    Accept,
    /// <summary>Host to guest: you can't come in, and why.</summary>
    Reject,
    /// <summary>Guest to host: the farmer is made; send the world. Name and look.</summary>
    Ready,
    /// <summary>Host to guest: a piece of a big message (the world, or a room), compressed.</summary>
    Blob,
    /// <summary>Guest to host: where my farmer is and what they're doing, several times a second.</summary>
    Player,
    /// <summary>Host to guests: every farmer's whereabouts at once.</summary>
    Players,
    /// <summary>Host to guests: a farmer's name and look, when they arrive or change clothes.</summary>
    PlayerInfo,
    /// <summary>Host to guests: a farmer went home.</summary>
    PlayerLeft,
    /// <summary>Host to guests: the time and weather.</summary>
    Clock,
    /// <summary>Both ways: tiles that changed (soil, crops, trees, rocks, placed things).</summary>
    Tiles,
    /// <summary>Both ways: what's in a chest now.</summary>
    Chest,
    /// <summary>Both ways: the things lying on the ground in one place.</summary>
    Drops,
    /// <summary>Both ways: the buildings and the land bought.</summary>
    Buildings,
    /// <summary>Host to guests: the valley grew at one end.</summary>
    Grow,
    /// <summary>Guest to host: send me the inside of this building.</summary>
    MapRequest,
    /// <summary>Guest to host: I'm in bed (or got up again).</summary>
    Sleep,
    /// <summary>Host to guests: how many are in bed.</summary>
    SleepCount,
    /// <summary>Host to guests: the night is over; here's the new day's weather and merchant.</summary>
    Dawn,
    /// <summary>Both ways: a line of chat.</summary>
    Chat,
    /// <summary>Guest to host: my farmer, to keep with the world until I come back.</summary>
    Profile,
    /// <summary>Host to all: the night's monsters in the valley, where they are and how hurt.</summary>
    Monsters,
    /// <summary>Guest to host: I hit this monster.</summary>
    MonsterHit,
    /// <summary>Host to all: the farm animals' details (names, hearts, age), as JSON.</summary>
    Animals,
    /// <summary>Host to all: where the farm animals are standing.</summary>
    AnimalSpots,
    /// <summary>Guest to host: I petted this animal.</summary>
    PetAnimal,
    /// <summary>The owner's game to the host: do this owner's command (see <see cref="AdminAction"/>).</summary>
    Admin,
    /// <summary>Host to one friend: the owner did this for you (gold, an item, a power, a trip).</summary>
    AdminDo,
    /// <summary>Host to all: a line for everyone's chat (with the owner's crown when it's their doing).</summary>
    Notice,
    /// <summary>Both ways: a moment of someone's voice, as Opus. Who it is, then the packet.</summary>
    Voice,
    /// <summary>Host to each friend: who holds which summoning item and which called bosses are up, each marked if it's theirs.</summary>
    Summons,
    /// <summary>Guest to host: I made this summoning item.</summary>
    SummonClaim,
    /// <summary>Host to a friend: somebody else has that summoning item already; yours comes apart again. The item, and why.</summary>
    SummonDenied,
    /// <summary>Guest to host: I lifted this summoning item up here: call its boss.</summary>
    Summon,
    /// <summary>Guest to host: my farmer has come up from this level to that one (the shops grow with the one who has come furthest).</summary>
    Level,
    /// <summary>Host to all: how far the shops have come, as JSON.</summary>
    Standings,
    /// <summary>Guest to host: I went looking where something was sitting on it: bring these guards (or, with no number, wake the great one asleep there).</summary>
    Wake,
    /// <summary>Guest to host: gold for one of the village's works (which, how much, and whose look and name, for the statue). Host to all: how far they are, as JSON.</summary>
    Works,
    /// <summary>Both ways: somebody shook the eleven bells, where, and in which place (0 is the valley): whatever's near has to dance.</summary>
    Bells,
    /// <summary>Either way: a farmer has used a superpower. Who, where, which, how strong, and what it struck.</summary>
    Power,
    /// <summary>Either way: a note that somebody plays, a horn, or a lullaby (see <see cref="Tones"/>).</summary>
    Music,
}

/// <summary>What there is to hear in a <see cref="Op.Music"/>.</summary>
public enum Tones : byte { On, Off, Horn, Lullaby }

/// <summary>What the owner can do from the Admin tab of the cheat window.</summary>
public enum AdminAction : byte
{
    Gold = 1, Give, Power, Heal, LevelUp, Spawn, Bring, Kick, Hour, Weather, StopClock, NoMonsters, GrowCrops, Announce,
}

/// <summary>The powers the owner can hand out, one at a time.</summary>
public enum AdminPower : byte { Fly, Fast, Unhurt, Cheats }

/// <summary>What a big message pieced together from <see cref="Op.Blob"/>s holds.</summary>
public enum BlobKind : byte { World = 1, Room = 2 }

public static class Wire
{
    /// <summary>Changes whenever the messages change: only games speaking the same version play together.</summary>
    public const int Protocol = 17;

    /// <summary>The most farmers in one world: the host and seven friends.</summary>
    public const int MaxPlayers = 8;

    /// <summary>Big messages go in pieces no bigger than this (the relay takes up to 1 MiB a message).</summary>
    public const int BlobPiece = 200 * 1024;

    public static byte[] Message(Op op, Action<BinaryWriter> body)
    {
        using var ms = new MemoryStream();
        using (var w = new BinaryWriter(ms, Encoding.UTF8, leaveOpen: true))
        {
            w.Write((byte)op);
            body(w);
        }
        return ms.ToArray();
    }

    public static void WriteStr(this BinaryWriter w, string? s)
    {
        w.Write(s != null);
        if (s != null) w.Write(s);
    }

    public static string? ReadStr(this BinaryReader r) => r.ReadBoolean() ? r.ReadString() : null;

    public static byte[] Compress(string text)
    {
        using var ms = new MemoryStream();
        using (var z = new BrotliStream(ms, CompressionLevel.Fastest, leaveOpen: true))
            z.Write(Encoding.UTF8.GetBytes(text));
        return ms.ToArray();
    }

    public static string Decompress(byte[] data)
    {
        using var z = new BrotliStream(new MemoryStream(data), CompressionMode.Decompress);
        using var sr = new StreamReader(z, Encoding.UTF8);
        return sr.ReadToEnd();
    }

    /// <summary>Splits a big text into compressed <see cref="Op.Blob"/> messages.</summary>
    public static List<byte[]> Blobs(BlobKind kind, int id, string text)
    {
        var data = Compress(text);
        int count = Math.Max(1, (data.Length + BlobPiece - 1) / BlobPiece);
        var list = new List<byte[]>(count);
        for (int i = 0; i < count; i++)
        {
            int from = i * BlobPiece, n = Math.Min(BlobPiece, data.Length - from);
            list.Add(Message(Op.Blob, w =>
            {
                w.Write((byte)kind);
                w.Write(id);
                w.Write(i);
                w.Write(count);
                w.Write(n);
                w.Write(data, from, n);
            }));
        }
        return list;
    }
}

/// <summary>Pieces <see cref="Op.Blob"/>s back together.</summary>
public sealed class BlobAssembler
{
    readonly Dictionary<(BlobKind, int), byte[]?[]> _parts = new();

    /// <summary>Takes one piece; returns the whole text once the last piece is in.</summary>
    public (BlobKind Kind, int Id, string Text)? Add(BinaryReader r)
    {
        var kind = (BlobKind)r.ReadByte();
        int id = r.ReadInt32(), index = r.ReadInt32(), count = r.ReadInt32(), n = r.ReadInt32();
        var piece = r.ReadBytes(n);
        if (count <= 0 || index < 0 || index >= count) return null;
        if (!_parts.TryGetValue((kind, id), out var parts) || parts.Length != count)
            _parts[(kind, id)] = parts = new byte[]?[count];
        parts[index] = piece;
        if (parts.Any(p => p == null)) return null;
        _parts.Remove((kind, id));
        var all = new byte[parts.Sum(p => p!.Length)];
        int at = 0;
        foreach (var p in parts)
        {
            p!.CopyTo(all, at);
            at += p.Length;
        }
        return (kind, id, Wire.Decompress(all));
    }
}

/// <summary>A farmer as other players see them: where they are and what they're doing.</summary>
public struct PlayerState
{
    [Flags]
    public enum Bits : byte { Moving = 1, Running = 2, InAir = 4, Rolling = 8, TorchLit = 16, Sitting = 32, Lying = 64, Hurt = 128 }

    /// <summary>0 outdoors, or the id of the building they're inside.</summary>
    public int Location;
    public float X, Y;
    public byte Dir;
    public Bits Flags;
    /// <summary>The tool or item in their hand, or null.</summary>
    public string? Holding;
    /// <summary>Counts up each time they swing, so a new swing is seen even if the item is the same.</summary>
    public byte SwingCount;
    public string? SwingItem;
    public byte SwingTool;
    public byte Health, MaxHealth;
    /// <summary>The emote they're acting out (0 none) and a count that ticks up with each new one.</summary>
    public byte Emote, EmoteCount;
    /// <summary>1: a cigarette between the lips. 2: tipsy. 4: the little moon is up. 8: on the broom. 16: a badger at their heels. 32: a new level, just now.</summary>
    public byte Extra;
    /// <summary>Their horse: "colour,armour" under them, or "colour,armour,x,y" where it's standing; null if it's nowhere about.</summary>
    public string? Horse;
    /// <summary>The cats and dogs at their heels, by breed, with commas between.</summary>
    public string? Pets;

    public readonly void Write(BinaryWriter w)
    {
        w.Write(Location);
        w.Write(X);
        w.Write(Y);
        w.Write(Dir);
        w.Write((byte)Flags);
        w.WriteStr(Holding);
        w.Write(SwingCount);
        w.WriteStr(SwingItem);
        w.Write(SwingTool);
        w.Write(Health);
        w.Write(MaxHealth);
        w.Write(Emote);
        w.Write(EmoteCount);
        w.Write(Extra);
        w.WriteStr(Horse);
        w.WriteStr(Pets);
    }

    public static PlayerState Read(BinaryReader r) => new()
    {
        Location = r.ReadInt32(),
        X = r.ReadSingle(),
        Y = r.ReadSingle(),
        Dir = r.ReadByte(),
        Flags = (Bits)r.ReadByte(),
        Holding = r.ReadStr(),
        SwingCount = r.ReadByte(),
        SwingItem = r.ReadStr(),
        SwingTool = r.ReadByte(),
        Health = r.ReadByte(),
        MaxHealth = r.ReadByte(),
        Emote = r.ReadByte(),
        EmoteCount = r.ReadByte(),
        Extra = r.ReadByte(),
        Horse = r.ReadStr(),
        Pets = r.ReadStr(),
    };
}

/// <summary>
/// Join codes: six letters and digits, without the ones easily mixed up (0/O, 1/I/L). The host's world
/// keeps its code, so friends can use the same one next time.
/// </summary>
public static class JoinCode
{
    public const string Alphabet = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";
    public const int Length = 6;

    /// <summary>What someone typed, as a code: capitals, without spaces or dashes. Null if it can't be one.</summary>
    public static string? Clean(string typed)
    {
        var sb = new StringBuilder();
        foreach (char ch in typed.ToUpperInvariant())
        {
            if (char.IsWhiteSpace(ch) || ch == '-') continue;
            if (!Alphabet.Contains(ch)) return null;
            sb.Append(ch);
        }
        return sb.Length == Length ? sb.ToString() : null;
    }

    /// <summary>A random code.</summary>
    public static string Random(Random rng)
    {
        var c = new char[Length];
        for (int i = 0; i < Length; i++) c[i] = Alphabet[rng.Next(Alphabet.Length)];
        return new string(c);
    }

    /// <summary>The code as a number (it fits in an int), to keep with the world.</summary>
    public static int ToNumber(string code)
    {
        int n = 0;
        foreach (char c in code) n = n * Alphabet.Length + Alphabet.IndexOf(c);
        return n + 1;   // 0 means none
    }

    public static string? FromNumber(int n)
    {
        if (n <= 0) return null;
        n--;
        var c = new char[Length];
        for (int i = Length - 1; i >= 0; i--)
        {
            c[i] = Alphabet[n % Alphabet.Length];
            n /= Alphabet.Length;
        }
        return new string(c);
    }

    /// <summary>The code split for reading out: ABC-DEF.</summary>
    public static string Pretty(string code) => code.Length == Length ? code[..3] + "-" + code[3..] : code;
}
