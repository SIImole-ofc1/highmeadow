using System.Text.Json;
using Highmeadow.Core;
using Highmeadow.Core.Net;
using Highmeadow.Play;
using Microsoft.Xna.Framework;

namespace Highmeadow.Scenes;

/// <summary>
/// The villagers getting on, in the scene: the board that comes down in the morning, what they say about it, and (playing
/// together) one standing for everybody: friends tell the host what they've done for a shop, and the host tells all how
/// far each has come.
/// </summary>
public sealed partial class PlayScene
{
    readonly ShopNews _shopNews = new();
    readonly HashSet<string> _proud = new();
    bool _standingsChanged;
    float _standingsIn;

    /// <summary>The farmer is up: boards for whoever has grown overnight, those nearest home first.</summary>
    void TellShopNews(IReadOnlyList<Villager> grown)
    {
        foreach (var v in grown.Take(3)) _shopNews.Add(v, _s.Clock.TotalDays);
        // (More than three at once is an old world catching up: the rest in a line.)
        if (grown.Count > 3) _hud.Notice($"And there's more: {string.Join(", ", grown.Skip(3).Select(v => v.Name))} got on in the world as well.", 6f);
    }

    /// <summary>What somebody says first: on the day their shop has grown that's all they can talk about, once.</summary>
    string Greeting(Villager v, Func<string> usual)
    {
        int before = _ev.Count;
        string said = usual();
        bool gave = _ev.Skip(before).Any(e => e.Kind == Fx.Pickup);
        return !gave && ShopGrowth.OpensAgain(v, _s.Clock.TotalDays) && _proud.Add($"{v.BondKey}:{_s.Clock.TotalDays}") ? ShopGrowth.Proud(v) : said;
    }

    // ───────────────────────── The music box ─────────────────────────

    /// <summary>How long the box plays when it's been wound (as long as its sound does).</summary>
    const float BoxPlays = 9.2f;
    float _boxLeft, _boxNote;
    Point _boxAt;

    void WindMusicBox(int x, int y)
    {
        // (It's wound again when it has run down.)
        if (_boxLeft > 0) return;
        (_boxLeft, _boxNote, _boxAt) = (BoxPlays, 0.6f, new Point(x, y));
        _player.Reach(0.4f);
        Sfx("musicbox", 0.8f);
    }

    /// <summary>The dancer turns and notes come up as long as it plays, and the other music waits. Returns how loud that may be.</summary>
    float MusicBoxTick(float dt)
    {
        var r = _view.Renderer;
        r.BoxDancing = null;
        if (_boxLeft <= 0) return 1;
        _boxLeft -= dt;
        if (_s.World.InBounds(_boxAt.X, _boxAt.Y) && _s.World.ObjectAt(_boxAt.X, _boxAt.Y) is { Type: ObjType.Placed, Item: ShopGrowth.MusicBox })
        {
            r.BoxDancing = _boxAt;
            if ((_boxNote -= dt) <= 0)
            {
                _boxNote = 0.62f;
                Parts.Note(new Vector2(_boxAt.X * 16 + 8, _boxAt.Y * 16 - 6), new[] { new Color(255, 226, 140), new Color(255, 170, 190), new Color(170, 214, 255) }[_rng.Next(3)]);
            }
        }
        return Math.Clamp(Math.Max(1 - _boxLeft * 2, _boxLeft - BoxPlays + 1), 0.12f, 1);
    }

    // ───────────────────────── Playing together ─────────────────────────

    /// <summary>Something was done for somebody's trade in this game.</summary>
    void TradeCounted(GameEvent e)
    {
        if (e.ItemId == null) return;
        if (IsGuest) _net!.Send(Wire.Message(Op.Trade, w =>
        {
            w.Write(e.ItemId);
            w.Write(e.Amount);
        }));
        else _standingsChanged = true;
    }

    /// <summary>A friend did something for somebody: the host counts it.</summary>
    void HostTrade(BinaryReader r)
    {
        string who = r.ReadString();
        int points = Math.Clamp(r.ReadInt32(), 0, ShopGrowth.ForQuest);
        if (_s.Everybody.FirstOrDefault(v => v.BondKey == who) is not { } v) return;
        ShopGrowth.Add(v, points, null);
        _standingsChanged = true;
    }

    static readonly Dictionary<string, Standing> NoStandings = new();

    string StandingsJson() => JsonSerializer.Serialize(_s.Everybody.Where(ShopGrowth.Has).DistinctBy(v => v.BondKey).ToDictionary(v => v.BondKey, v => v.Standing), SaveSystem.Options);

    /// <summary>The host's word on how far everybody has come (what this farmer has traded today stays their own).</summary>
    void TakeStandings(string json)
    {
        var all = JsonSerializer.Deserialize<Dictionary<string, Standing>>(json, SaveSystem.Options) ?? NoStandings;
        foreach (var v in _s.Everybody)
            if (all.TryGetValue(v.BondKey, out var st) && st != null)
                (v.Standing.Rank, v.Standing.Points, v.Standing.GrewOn, v.Standing.Begun) = (Math.Clamp(st.Rank, 1, ShopGrowth.MaxRank), Math.Max(0, st.Points), st.GrewOn, true);
    }

    /// <summary>The host passes on what has changed, now and then.</summary>
    void StandingsTick(float dt)
    {
        if (!IsHosting) return;
        _standingsIn -= dt;
        if (!_standingsChanged || _standingsIn > 0) return;
        _standingsChanged = false;
        _standingsIn = 2;
        string json = StandingsJson();
        _net!.Broadcast(Wire.Message(Op.Standings, w => w.Write(json)));
    }

    // ───────────────────────── For screenshots ─────────────────────────

    /// <summary>--menu shopfront:WHO: the farmer in front of somebody's shop or stand (a home villager's key, or bruno).</summary>
    void DevShopfront(string who)
    {
        var o = _s.Outdoors;
        var b = who == "bruno" ? o.FindBuilding(BuildingKind.Stall) : who == "tobiah" ? o.FindBuilding(BuildingKind.ShippingBin)
            : _s.Villagers.FirstOrDefault(v => v.Folk == who) is { } v ? o.BuildingById(v.HomeId) : null;
        if (b == null) return;
        for (int dy = 2; dy < 6; dy++)
            for (int dx = 0; dx < 4; dx++)
                if (!o.IsSolid(b.X + b.W / 2 + dx, b.Y + b.H + dy))
                {
                    _player.PlaceAt(b.X + b.W / 2 + dx, b.Y + b.H + dy, 1);
                    SnapCamera();
                    return;
                }
    }

    /// <summary>--menu shopnews:WHO[:SECONDS] (with --shops N): the board of somebody whose shop has just come up to rank N, that long after it let go.</summary>
    void DevShopNews(string menu)
    {
        var part = menu.Split(':');
        string who = part.Length > 1 ? part[1] : "hanne";
        if (_s.Everybody.FirstOrDefault(v => v.Folk == who) is not { } v) return;
        if (v.Standing.Rank < 2) v.Standing.Rank = 2;
        v.Standing.GrewOn = _s.Clock.TotalDays;
        _shopNews.Add(v, _s.Clock.TotalDays);
        if (part.Length > 2 && float.TryParse(part[2], System.Globalization.CultureInfo.InvariantCulture, out float when)) _shopNews.Skip(when);
    }
}
