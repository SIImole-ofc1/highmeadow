using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Engine;
using Highmeadow.Play;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Highmeadow.Scenes;

/// <summary>
/// Meeting people who matter, once each: Baba Yaga by her cauldron, Bruno at his stall, each
/// travelling merchant and every village shopkeeper and baker. The camera closes in on them and
/// they say who they are before their shop opens. (Bosses get theirs in their entrance.)
/// </summary>
public sealed partial class PlayScene
{
    Cutscene? _cut;

    /// <summary>The game holds still for a cutscene or a boss's entrance: monsters, their shots and wild beasts wait, and nothing can hurt the farmer.</summary>
    bool Frozen => _mode is Mode.Cutscene or Mode.BossIntro;

    /// <summary>
    /// The first time the farmer meets someone (by key), their cutscene plays and then <paramref name="then"/>;
    /// every time after, or with cutscenes off in Settings, just <paramref name="then"/>.
    /// </summary>
    void Meet(string key, Func<Cutscene> make, Action then)
    {
        string counter = "met:" + key;
        if (!Settings.Current.Cutscenes || _s.Counter(counter) > 0)
        {
            then();
            return;
        }
        _s.Bump(counter);
        var c = make();
        c.Then = then;
        _cut = c;
        _mode = Mode.Cutscene;
        Sfx("open", 0.35f);
    }

    void UpdateCutscene(float dt)
    {
        Idle(dt);
        if (_cut is not { } c)
        {
            _mode = Mode.Playing;
            return;
        }
        c.Update(dt, In, n => Sfx(n, 0.5f), pitch => _g.Audio.PlayAt($"babble{_rng.Next(5)}", 0.3f, pitch));
        if (!c.Done) return;
        _cut = null;
        _mode = Mode.Playing;
        c.Then?.Invoke();
    }

    /// <summary>Where the camera looks during a cutscene: mostly at the speaker.</summary>
    Vector2 CutsceneFocus(Cutscene c) => Vector2.Lerp(_player.Pos, c.Focus() + new Vector2(0, 18), 0.8f);

    /// <summary>Hands the close-up to the picture: how big, and about the speaker's face on screen.</summary>
    void SetCutsceneZoom(Vector2 cam)
    {
        if (_mode != Mode.Cutscene || _cut is not { } c) return;
        WorldShader.CutZoom = c.Zoom;
        WorldShader.CutFocus = (c.Focus() - cam) * RoomZoom;
    }

    void DrawCutscene(SpriteBatch sb, int vw, int vh, float t)
    {
        if (_mode == Mode.Cutscene) _cut?.Draw(sb, vw, vh, t);
    }

    // ───────────────────────── Who says what ─────────────────────────

    Cutscene WitchScene(WitchActor w)
    {
        bool night = _s.Clock.Minutes >= 20 * 60 || _s.Clock.Minutes < 5 * 60;
        return new Cutscene(WitchHut.Witch, "the witch of the marsh", () => w.Pos - new Vector2(0, 18), -0.35f, Cutscene.Bust(Portraits.Witch),
            night
                ? "Fu-fu-fu! A farmer at my door, in the dead of night, and not even trembling. Bold. I like bold."
                : "Fu-fu-fu! I smell a farmer. A farmer at my door, and not even trembling. Bold. I like bold.",
            "I am Baba Yaga. This old hut has walked the marshes on its chicken legs since before your valley had a name.",
            "I sew spells into cloth. Boots that walk on water. A mantle that rides the wind. A robe that drinks fire.",
            "Gold for magic, little dove, that's my only price. Today. Come, see what my needle has made.")
        { Animate = dt => w.Update(dt, _player.Pos) };
    }

    Cutscene BrunoScene()
    {
        var stall = _s.World.FindBuilding(BuildingKind.Stall);
        var face = stall == null ? _player.Pos - new Vector2(0, 40) : new Vector2(stall.X * World.Tile + 24, (stall.Y + stall.H) * World.Tile - 30);
        return new Cutscene("Bruno", "the seed seller", () => face, -0.2f, Cutscene.Bust(Portraits.Bruno),
            "Well, look at that! The new farmer from the old cabin up the hill. I'm Bruno. I've sold seeds at this stall for thirty years.",
            "Radishes for the impatient, pumpkins for the patient, and frost kale for the stubborn. I'm here from eight every morning.",
            "Plant it, water it, sell it. Then come back and buy more from me. That's farming!");
    }

    Cutscene MerchantScene(MerchantActor m)
    {
        var look = _s.Merchant != null ? Appearance.Random(new Random(_s.Merchant.LookSeed)) : new Appearance();
        return new Cutscene(m.Name, "a travelling merchant", () => m.KeeperPos - new Vector2(0, 18), 0.1f,
            Cutscene.Bust(Portraits.Merchant(look, _s.Merchant?.LookSeed ?? 0)),
            $"Whoa there, friend! {m.Name}, at your service. I drive the high passes with whatever's worth the carrying.",
            "Fine clothes from over the mountains, curios you won't find in any village, and seeds for the season to come.",
            "I'm only here till dusk, then it's on down the road. So have a good look!");
    }

    Cutscene ShopkeeperScene(VillagerActor a)
    {
        var v = a.Data;
        string Bakes() => "Out of the oven this morning: " + string.Join(", ", VillagerDb.TodaysBakes(v, _s.Clock.Season, _s.Clock.TotalDays)
            .Where(ItemDb.Exists).Select(id => ItemDb.Get(id).Name.ToLowerInvariant()).DefaultIfEmpty("bread")) + ". And bread, always bread.";
        // The home village's people say hello in their own words.
        string[]? own = VillagerDb.FolkOf(v) is { } f ? v.Role switch
        {
            VillagerRole.Buyer => new[]
            {
                f.Hello,
                "Here's how it works. Hand me anything and I'll pay you right away. After seven I've gone home, so drop it in the crate and the city cart pays you overnight.",
            },
            VillagerRole.Seeds => new[] { f.Hello, VillagerDb.SowingTip(_s.Clock.Season) },
            VillagerRole.Baker => new[] { f.Hello, Bakes() },
            VillagerRole.Butcher => new[] { f.Hello, "And if you'd rather not hunt for your supper, I've venison, boar and the best salami this side of the mountains." },
            _ => new[] { f.Hello },
        } : null;
        string[] lines = own?.Select(l => l.Replace("{village}", v.Village)).ToArray() ?? v.Role switch
        {
            VillagerRole.Baker => new[]
            {
                $"Mind the flour! Welcome to the {v.Village} bakery. I'm {v.Name}, and I've been up since before the sun.",
                Bakes(),
                "Bring me eggs, milk and good vegetables from your farm, and I'll pay you well for them. Now, what smells good to you?",
            },
            VillagerRole.Smith => new[]
            {
                $"Hah! A new face. {v.Name}, smith of {v.Village}. Mind the sparks.",
                "Tools, blades, bars, hinges for your gates. Bring me ore and coal and I'll make it worth the walk.",
            },
            VillagerRole.Florist => new[]
            {
                $"Oh, hello! Welcome to my flower shop. I'm {v.Name}. Everything here grew in {v.Village}'s own gardens.",
                "Bulbs and blossoms, and seeds for the prettiest beds in the valley. And I'll always buy the flowers you find out wild!",
            },
            VillagerRole.Fisher => new[]
            {
                $"Shh, you'll scare the fish. Ha! Only joking. {v.Name}, of the {v.Village} tackle shop.",
                "Rods, bait, all you need. Bring me your catch, the bigger the better, and I'll pay a fair price.",
            },
            _ => new[]
            {
                $"Welcome, welcome! {v.Name}'s general store, the best in {v.Village}. I've a bit of everything.",
                "And if you've anything to sell, I'll take most things. Not for much, mind!",
            },
        };
        return new Cutscene(v.Name, $"the {v.Village} {v.ShopName.ToLowerInvariant()}", () => a.Pos - new Vector2(0, 18), v.Voice,
            Portraits.Of(v, a.Look) is { } bust ? Cutscene.Bust(bust) : Cutscene.Person(a.Look), lines)
        { Animate = _ => a.Chat(_player.Pos) };
    }

    /// <summary>
    /// For screenshots: "cutwitch", "cutbruno", "cutmerchant" and "cutbaker" start that cutscene (the
    /// shot is taken partway through it). A screenshot never saves.
    /// </summary>
    void DevCutscene(string menu)
    {
        switch (menu)
        {
            case "cutwitch":
                DevWitch("witch");
                if (_witch is { } w) Meet("witch", () => WitchScene(w), OpenWitchShop);
                break;
            case "cutbruno":
                if (_s.World.FindBuilding(BuildingKind.Stall) is { } stall)
                {
                    _s.Clock.Minutes = 10 * 60;
                    _player.PlaceAt(stall.X + 1, stall.Y + stall.H + 1, 1);
                    SnapCamera();
                }
                Meet("bruno", BrunoScene, () => OpenShop(null));
                break;
            case "cutmerchant":
                _s.Merchant ??= MerchantVisit.Roll(new Random(7), 99, _s.OwnedClothes, _s.Clock.Season);
                if (SyncMerchant() is { } m) Meet("merchant:" + m.Name, () => MerchantScene(m), () => OpenShop(m));
                break;
            case "cutbaker":
                if (_villagerActors.Where(v => v.Data.Role == VillagerRole.Baker).OrderBy(v => Vector2.Distance(v.Pos, _player.Pos)).FirstOrDefault() is { } baker)
                {
                    baker.ComeOut();
                    _player.PlaceAt((int)(baker.Pos.X / 16), (int)(baker.Pos.Y / 16) + 2, 1);
                    SnapCamera();
                    Meet("v" + baker.Data.Id, () => ShopkeeperScene(baker), () => TalkTo(baker));
                }
                break;
        }
    }
}
