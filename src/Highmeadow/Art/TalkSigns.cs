using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

/// <summary>The little pictures in front of what the farmer can say: one for each thing a talk can be about.</summary>
public static partial class Sprites
{
    public const int SignW = 11, SignH = 11;

    static readonly Dictionary<char, Color> SignInks = new()
    {
        ['k'] = Hex(0x4A2E1A), ['w'] = Hex(0xFFF8E6), ['r'] = Hex(0xD9402F), ['R'] = Hex(0xA02A22), ['p'] = Hex(0xFFA890),
        ['g'] = Hex(0x74B04A), ['G'] = Hex(0x47803A), ['y'] = Hex(0xF2C14E), ['Y'] = Hex(0xB98328), ['h'] = Hex(0xFFF0B0),
        ['b'] = Hex(0x6AA8D8), ['B'] = Hex(0x3E78A8), ['n'] = Hex(0xB8804A), ['N'] = Hex(0x7A5030), ['s'] = Hex(0xF0C49C), ['l'] = Hex(0xE4E8EC), ['L'] = Hex(0xA8B0B8),
    };

    static readonly Dictionary<Subject, string[]> SignRows = new()
    {
        [Subject.Talk] = new[]
        {
            "...........",
            ".kkkkkkkkk.",
            "kwwwwwwwwwk",
            "kwwwwwwwwwk",
            "kwrwwrwwrwk",
            "kwwwwwwwwwk",
            "kwwwwwwwwwk",
            ".kkkkwwkkk.",
            "....kwk....",
            "....kk.....",
            "...........",
        },
        [Subject.Ask] = new[]
        {
            ".kkkkkkkkk.",
            "kwwwrrrwwwk",
            "kwwrwwwrwwk",
            "kwwwwwrrwwk",
            "kwwwwrrwwwk",
            "kwwwwwwwwwk",
            "kwwwwrrwwwk",
            ".kkkkwwkkk.",
            "....kwk....",
            "....kk.....",
            "...........",
        },
        [Subject.Farm] = new[]
        {
            ".kkk...kkk.",
            "kGggk.kggGk",
            "kgggGkGgggk",
            "kggggkggggk",
            ".kkggkggkk.",
            "...kkgkk...",
            "....kgk....",
            ".kkkkgkkkk.",
            "kNnnNgNnnNk",
            "kNNNNNNNNNk",
            ".kkkkkkkkk.",
        },
        [Subject.Food] = new[]
        {
            "...........",
            "...kkkkk...",
            "..kyyyyyk..",
            ".kyhhyyyyk.",
            "kyhyyNyyNyk",
            "kyyyNyyNyyk",
            "kyyyyyyyyYk",
            "kYyyyyyyYYk",
            ".kYYYYYYYk.",
            "..kkkkkkk..",
            "...........",
        },
        [Subject.Fight] = new[]
        {
            "........kkk",
            ".......kllk",
            "......kllLk",
            ".....kllLk.",
            "....kllLk..",
            "k..kllLk...",
            "kkkllLk....",
            ".kykLk.....",
            ".kNyk......",
            "kNkkyk.....",
            "kk..kk.....",
        },
        [Subject.Sky] = new[]
        {
            "...........",
            "..yyyy.....",
            ".yyhhyykk..",
            ".yhhyykwwk.",
            ".yyykkwwwwk",
            "..ykwwwwwwk",
            "..kwwwwwwwk",
            ".kwwwwwwwLk",
            ".kLwwwwwLLk",
            "..kkkkkkkk.",
            "...........",
        },
        [Subject.Story] = new[]
        {
            "...........",
            ".kkkk.kkkk.",
            "kwwwwkwwwwk",
            "kwLLwkwLLwk",
            "kwwwwkwwwwk",
            "kwLLwkwLLwk",
            "kwwwwkwwwwk",
            "krwwwkwwwrk",
            "krrrrkrrrrk",
            ".kkkkkkkkk.",
            "...........",
        },
        [Subject.Joke] = new[]
        {
            "...kkkkk...",
            "..kyhhyyk..",
            ".kyhyyyyyk.",
            "kyyyyyyyyyk",
            "kyykyyykyyk",
            "kyykyyykyyk",
            "kykyyyyykyk",
            "kyykkkkkyYk",
            ".kyyrrryYk.",
            "..kyyyYYk..",
            "...kkkkk...",
        },
        [Subject.Secret] = new[]
        {
            "...........",
            "..kkk......",
            ".kyhyk.....",
            "kyhkyykkkkk",
            "kyk.kyyyyyk",
            "kyykyYkYkYk",
            ".kyYYk.k.k.",
            "..kkk......",
            "...........",
            "...........",
            "...........",
        },
        [Subject.Trade] = new[]
        {
            "...........",
            "...kkkkk...",
            "..kyhhyyk..",
            ".kyhyyyyYk.",
            ".khyyYyyYk.",
            ".kyyyYyyYk.",
            ".kyyyYyyYk.",
            ".kyyyyyYYk.",
            "..kYYYYYk..",
            "...kkkkk...",
            "...........",
        },
        [Subject.Heart] = new[]
        {
            "...........",
            "..kk...kk..",
            ".krrk.krrk.",
            "krprrkrrrrk",
            "krprrrrrrRk",
            "krrrrrrrrRk",
            ".krrrrrrRk.",
            "..krrrrRk..",
            "...krrRk...",
            "....kRk....",
            ".....k.....",
        },
        [Subject.People] = new[]
        {
            "..kkk......",
            ".kNNNk.kkk.",
            ".ksssNkyyyk",
            ".ksssskyssk",
            "..kssk.kssk",
            ".kkkkkkkkk.",
            "kBbbbkrrrrk",
            "kBbbbbkrrRk",
            "kBbbbbkrrRk",
            "kkkkkkkkkkk",
            "...........",
        },
        [Subject.Place] = new[]
        {
            ".....k.....",
            "....kNk....",
            ".kkkkkkkk..",
            "knnnnnnnnk.",
            "knwwwwwwnnk",
            "knnnnnnnnk.",
            ".kkkkkkkk..",
            "....kNk....",
            "....kNk....",
            "...gkNkg...",
            "..GgggggG..",
        },
    };

    /// <summary>A hand: something that's done, not said.</summary>
    static readonly string[] DeedRows =
    {
        "....kk.kk..",
        "...kssksskk",
        "..kksskssks",
        ".kskssksskk",
        ".ksksskssk.",
        ".kssssssssk",
        "kkkssssssk.",
        "ksskssssk..",
        ".ksssssssk.",
        "..kssssk...",
        "...kkkk....",
    };

    static readonly string[] StarRows =
    {
        "....k....",
        "...khk...",
        "kkkkykkkk",
        "khyyyyyYk",
        ".kyyyyYk.",
        "..kyyYk..",
        ".kyykYYk.",
        ".kykkkYk.",
        ".kk...kk.",
    };

    static readonly Dictionary<Subject, Sprite> Signs = new();
    static Sprite? _newStar, _deed;

    /// <summary>What a thing to say is about, as a picture 11 by 11.</summary>
    public static Sprite SubjectSign(Subject about)
    {
        if (Signs.TryGetValue(about, out var have)) return have;
        var c = new Canvas(SignW, SignH);
        c.Ascii(SignRows[about], SignInks);
        return Signs[about] = c.ToTexture(_gd);
    }

    /// <summary>The picture on something that's done and not said, 11 by 11.</summary>
    public static Sprite DeedSign
    {
        get
        {
            if (_deed != null) return _deed;
            var c = new Canvas(SignW, SignH);
            c.Ascii(DeedRows, SignInks);
            return _deed = c.ToTexture(_gd);
        }
    }

    /// <summary>The star on something that's never been talked about, 9 by 9.</summary>
    public static Sprite NewStar
    {
        get
        {
            if (_newStar != null) return _newStar;
            var c = new Canvas(9, 9);
            c.Ascii(StarRows, SignInks);
            return _newStar = c.ToTexture(_gd);
        }
    }

    /// <summary>All of them painted at the start, so that no talk has to wait for one.</summary>
    static void PrepareSigns()
    {
        foreach (var s in Enum.GetValues<Subject>()) SubjectSign(s);
        _ = NewStar;
        _ = DeedSign;
        PortraitFrame(1);
    }
}
