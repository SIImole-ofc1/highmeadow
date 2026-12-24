using Highmeadow.Core;
using Highmeadow.Play;
using Microsoft.Xna.Framework;

namespace Highmeadow.Scenes;

/// <summary>
/// The sounds of the valley around the farmer: footsteps on each kind of ground, birds that change with
/// the place, the season and the hour, owls and frogs at night, thunder far off on stormy days,
/// water lapping and leaves rustling nearby, rain on the roof indoors, and the wild animals.
/// </summary>
public sealed partial class PlayScene
{
    readonly Wildlife _wild = new();
    World? _wildFor;
    SoundAt? _wildSound;
    float _birdT = 2, _owlT = 8, _cuckooT = 12, _frogT = 3, _thunderT = 30, _probeT, _herdT;
    readonly List<(float Wait, float Far)> _thunderQueue = new();
    float _waterNear, _leavesNear;
    bool _stepLeft;
    (string Name, float At, float Volume, float Pitch, float Pan)? _answer;

    float Rand(float a, float b) => a + (float)_rng.NextDouble() * (b - a);

    /// <summary>A sound from a spot in the world: quieter further away, and panned to its side.</summary>
    void SfxAt(string name, Vector2 at, float volume, float jitter = 0.08f)
    {
        float v = NearPlayer(at, volume);
        if (v < 0.01f) return;
        float pan = Math.Clamp((at.X - _player.Pos.X) / 240f, -0.8f, 0.8f);
        _g.Audio.PlayAt(name, v, Rand(-jitter, jitter), pan);
    }

    void OnStep(Ground g)
    {
        _s.Signal("walked");
        bool outside = !_s.World.IsInterior;
        bool soft = g is Ground.Grass or Ground.Path or Ground.Tilled or Ground.Sand;
        bool snowy = outside && soft && (_s.Clock.Season == Season.Winter || SeasonLook.For(_s.Clock).SnowCover > 0.5f);
        bool wet = outside && _s.Weather == Weather.Rain && g is Ground.Grass or Ground.Path or Ground.Tilled;
        var feet = _player.Tile;
        bool bridge = _s.World.HasBridge(feet.X, feet.Y);
        bool wading = g == Ground.Water && !bridge && !_player.WaterFrozen;
        if (wading) Parts.Splash(_player.Pos, 2);
        string surface = bridge ? "wood" : wading ? "water" : g == Ground.Water ? "stone" : snowy ? "snow" : wet ? "wet" : g switch
        {
            Ground.Path => "dirt",
            Ground.Floor => "wood",
            Ground.Stairs => "stone",
            Ground.Sand => "sand",
            Ground.Tilled => "soil",
            _ => "grass",
        };
        // Prints where the ground takes them: snow, sand, mud in the rain, and dug soil.
        Footprints.Kind? print = wading || bridge ? null : snowy ? Footprints.Kind.Snow : g == Ground.Sand ? Footprints.Kind.Sand
            : g == Ground.Tilled ? Footprints.Kind.Soil : wet && g == Ground.Path ? Footprints.Kind.Mud : null;
        if (print is { } pk && _player.Z <= 0.5f && !_puddles.In(_s.World, _player.Pos)) _prints.Step(_s.World, _player.Pos, _player.Velocity, pk);
        _stepLeft = !_stepLeft;
        float vol = surface is "grass" or "sand" ? 0.3f : surface == "water" ? 0.4f : 0.34f;
        if (In.RunHeld) vol *= 1.25f;
        _g.Audio.PlayAt("step_" + surface + (_stepLeft ? "" : "2"), vol, Rand(-0.06f, 0.06f), _stepLeft ? -0.06f : 0.06f);
    }

    Rectangle ViewRect()
    {
        var cam = BaseCam;
        return new Rectangle((int)cam.X, (int)cam.Y, HighmeadowGame.ViewW, HighmeadowGame.ViewH);
    }

    void UpdateWildlife(float dt, float hour)
    {
        var w = _s.World;
        if (w.IsInterior)
        {
            _wild.Clear();
            _wildFor = null;
            return;
        }
        _wild.BoarWanted ??= () => Quests.Wanted(_s, "hunted:boar");
        if (_wildFor != w)
        {
            _wildFor = w;
            _wild.Populate(w, ViewRect(), _player.Pos, _s.Clock, _s.Weather, hour);
        }
        _wildSound ??= (name, at, vol) => SfxAt(name, at, vol);
        if (Frozen) return;   // boars and wolves wait too
        Critter.Hush = 1 - Math.Min(0.8f, _s.Gear(Boost.SoftStep));   // (Brannock's boots)
        _wild.Update(dt, w, ViewRect(), _player.Pos, In.RunHeld && _player.Moving, _s.Clock, _s.Weather, hour, _wildSound);
        UpdateBoars(dt);
    }

    void AddWildActors()
    {
        var view = ViewRect();
        view.Inflate(40, 40);
        foreach (var c in _wild.All)
            if (view.Contains((int)c.Pos.X, (int)c.Pos.Y)) _actors.Add(c);
    }

    /// <summary>Birdsong, night calls, thunder, and the footsteps of the farm animals and villagers nearby.</summary>
    float _ruinNoise = 4;

    float _ruinScream = 30;

    /// <summary>Screams heard far off in the ruins (for the bot).</summary>
    public int RuinScreamsHeard { get; private set; }

    /// <summary>
    /// Now and then down in the ruins, something far off: a drip, a groan, chains, a rumble, a sigh of
    /// wind. Rarer still, a scream somewhere deep in the halls, or a moan from below. Mostly, quiet.
    /// </summary>
    void RuinNoises(float dt)
    {
        _ruinScream -= dt;
        if (_ruinScream <= 0)
        {
            _ruinScream = Rand(40, 90);
            bool scream = _rng.NextDouble() < 0.6;
            _g.Audio.PlayAt(scream ? "farscream" : "farmoan", scream ? Rand(0.1f, 0.17f) : Rand(0.14f, 0.22f), Rand(-0.25f, 0.05f), Rand(-0.9f, 0.9f));
            RuinScreamsHeard++;
        }
        _ruinNoise -= dt;
        if (_ruinNoise > 0) return;
        _ruinNoise = Rand(10, 22);
        string[] noises = { "drip", "drip", "distantgroan", "chains", "farrumble", "whisperwind" };
        string pick = noises[_rng.Next(noises.Length)];
        float vol = pick == "drip" ? Rand(0.14f, 0.24f) : Rand(0.1f, 0.18f);
        _g.Audio.PlayAt(pick, vol, Rand(-0.2f, 0.1f), Rand(-0.8f, 0.8f));
        RuinNoisesHeard++;
    }

    public int RuinNoisesHeard { get; private set; }

    void UpdateSoundscape(float dt, float hour)
    {
        if (_s.World.IsDungeon) RuinNoises(dt);
        bool inside = _s.World.IsInterior;
        var season = _s.Clock.Season;
        var weather = _s.Weather;
        var biome = inside ? Biome.Meadow : _s.World.Layout.BiomeAt(_player.Tile.X);
        bool forest = biome is Biome.PineForest or Biome.BirchGrove or Biome.OakWood or Biome.MapleWood or Biome.BlossomGrove;

        // Every half second, look around for water and trees close by.
        _probeT -= dt;
        if (_probeT <= 0)
        {
            _probeT = 0.5f;
            Probe();
        }

        // A bird answering another one a moment later, from the other side.
        if (_answer is { } ans)
        {
            float at = ans.At - dt;
            if (at <= 0)
            {
                _answer = null;
                if (!inside) _g.Audio.PlayAt(ans.Name, ans.Volume, ans.Pitch, ans.Pan);
            }
            else _answer = (ans.Name, at, ans.Volume, ans.Pitch, ans.Pan);
        }

        // Daytime birds.
        _birdT -= dt;
        if (_birdT <= 0)
        {
            float rate = BirdRate(hour, season, weather, biome);
            _birdT = rate <= 0 ? 4 : Rand(3, 9) / rate;
            if (rate > 0 && !inside) SingBird(season, forest);
        }

        // A cuckoo, somewhere off in the trees: he calls, and calls, and you can't help counting.
        _cuckooT -= dt;
        if (_cuckooT <= 0)
        {
            if (_cuckoo is { Left: > 0 } c)
            {
                if (!inside && weather != Weather.Rain) { _g.Audio.PlayAt("cuckoo", c.Volume, c.Pitch, c.Pan); CuckoosHeard++; }
                _cuckoo = c with { Left = c.Left - 1 };
                _cuckooT = c.Left > 1 ? Rand(1.28f, 1.42f) : CuckooRest(season, forest);
            }
            else if (!inside && CuckooSings(hour, season, weather, biome))
            {
                // Another one, further off, often answers the first from the other side.
                bool answers = _cuckoo.Pan != 0 && _rng.NextDouble() < 0.4;
                float pan = answers ? -_cuckoo.Pan : Rand(0.25f, 0.9f) * (_rng.Next(2) == 0 ? 1 : -1);
                _cuckoo = new(_rng.Next(3, 12), answers ? 0.08f : Rand(0.13f, 0.24f) * (forest ? 1 : 0.7f), answers ? _cuckoo.Pitch - 0.06f : Rand(-0.07f, 0.07f), pan);
            }
            else _cuckooT = 6;
        }

        // Owls in the woods at night.
        _owlT -= dt;
        if (_owlT <= 0)
        {
            _owlT = Rand(14, 32);
            bool dark = hour >= 20.5f || hour < 4.8f;
            if (!inside && dark && (forest || _leavesNear > 0.3f) && weather != Weather.Rain)
            {
                float pan = Rand(-0.8f, 0.8f);
                _g.Audio.PlayAt("owl", Rand(0.14f, 0.22f), Rand(-0.05f, 0.05f), pan);
                if (_rng.NextDouble() < 0.4) _answer = ("owl", Rand(2, 3.2f), 0.09f, -0.12f, -pan * 0.8f);
            }
        }

        // Frogs by the water on warm evenings, and whenever it rains.
        _frogT -= dt;
        if (_frogT <= 0)
        {
            _frogT = Rand(1.2f, 4.5f);
            bool evening = hour >= 19 || hour < 4;
            bool warm = season is Season.Spring or Season.Summer;
            if (!inside && _waterNear > 0.05f && warm && (evening || weather == Weather.Rain))
                _g.Audio.PlayAt("frog", 0.28f * _waterNear, Rand(-0.35f, 0.3f), Rand(-0.6f, 0.6f));
        }

        // Thunder rolling round the hills, far away, on some rainy days.
        _thunderT -= dt;
        if (_thunderT <= 0)
        {
            _thunderT = Rand(45, 110);
            // On a storm day the far-off rumbles come between the strikes too.
            if (Skies.Stormy(_s)) _g.Audio.PlayAt("thunder", inside ? 0.15f : 0.22f, Rand(-0.3f, 0), Rand(-0.5f, 0.5f));
        }
        // Each lightning strike is followed by its thunder: a sharp crack right after a close one,
        // a long low roll a few seconds after a far one.
        if (_view.Ambient.TakeStrike() is float far)
            _thunderQueue.Add((0.25f + far * 2.6f, far));
        for (int i = _thunderQueue.Count - 1; i >= 0; i--)
        {
            var (wait, dist) = _thunderQueue[i];
            wait -= dt;
            if (wait > 0)
            {
                _thunderQueue[i] = (wait, dist);
                continue;
            }
            _thunderQueue.RemoveAt(i);
            float loud = (inside ? 0.5f : 1) * (0.75f - dist * 0.4f);
            if (dist < 0.4f) _g.Audio.PlayAt("thunderclap", loud, Rand(-0.1f, 0.05f), Rand(-0.6f, 0.6f));
            _g.Audio.PlayAt("thunder", loud * 0.9f, Rand(-0.15f, 0.05f), Rand(-0.5f, 0.5f));
            if (dist < 0.35f) _shake = Math.Max(_shake, 0.12f);
        }

        // Hooves and feet: farm animals and villagers walking past.
        _herdT -= dt;
        if (_herdT <= 0 && !inside)
        {
            _herdT = 0.34f;
            FarmAnimal? near = null;
            float best = 110;
            if (_animalsOut)
                foreach (var a in _animals)
                {
                    float d = Vector2.Distance(a.Pos, _player.Pos);
                    if (a.Moving && d < best)
                    {
                        best = d;
                        near = a;
                    }
                }
            if (near != null)
                SfxAt(near.Data.Kind == AnimalKind.Chicken ? "peck" : "hoof", near.Pos, near.Data.Kind == AnimalKind.Cow ? 0.16f : 0.1f);
            foreach (var v in _villagerActors)
                if (v.Visible && v.Moving && Vector2.Distance(v.Pos, _player.Pos) < 100)
                {
                    var t = new Point((int)MathF.Floor(v.Pos.X / World.Tile), (int)MathF.Floor(v.Pos.Y / World.Tile));
                    SfxAt(_s.World.GroundAt(t.X, t.Y) == Ground.Path ? "step_dirt2" : "step_grass2", v.Pos, 0.12f);
                    break;
                }
        }
    }

    /// <summary>The cuckoo that's calling now: how often still, how loud, how high and from where.</summary>
    readonly record struct CuckooCall(int Left, float Volume, float Pitch, float Pan);
    CuckooCall _cuckoo;

    /// <summary>How many times one has called (for the bot).</summary>
    public int CuckoosHeard { get; private set; }

    /// <summary>They come in spring and are gone by autumn; they call by day, and not over bare rock.</summary>
    static bool CuckooSings(float hour, Season season, Weather weather, Biome biome) =>
        season is Season.Spring or Season.Summer && hour is > 5 and < 21 && weather != Weather.Rain && biome != Biome.Quarry;

    /// <summary>How long it's quiet after one has finished, in seconds: least in the woods in spring.</summary>
    float CuckooRest(Season season, bool forest) => Rand(16, 40) * (forest ? 0.8f : 1.4f) * (season == Season.Spring ? 1 : 1.5f);

    static float BirdRate(float hour, Season season, Weather weather, Biome biome)
    {
        if (weather == Weather.Rain || hour < 5.3f || hour > 20.5f) return 0;
        float time = hour < 8.5f ? 1.8f : hour < 17 ? 1 : 0.7f; // the dawn chorus
        float s = season switch { Season.Spring => 1.3f, Season.Summer => 1, Season.Fall => 0.7f, _ => 0.4f };
        float place = biome switch
        {
            Biome.PineForest or Biome.BirchGrove or Biome.OakWood or Biome.MapleWood => 1.3f,
            Biome.Flowerfield or Biome.BlossomGrove => 1.2f,
            Biome.Marsh => 0.8f,
            Biome.Highlands => 0.6f,
            Biome.Quarry => 0.3f,
            _ => 1,
        };
        return time * s * place * (weather == Weather.Snow ? 0.4f : 1);
    }

    void SingBird(Season season, bool forest)
    {
        var choices = new List<(string Name, float Weight)>();
        void Add(string n, float wgt)
        {
            if (wgt > 0) choices.Add((n, wgt));
        }
        switch (season)
        {
            case Season.Winter:
                Add("bird_whistle", 3); Add("crow", 2); Add("chirp", 1); Add("woodpecker", forest ? 1 : 0);
                break;
            case Season.Fall:
                Add("crow", 2); Add("chirp", 2); Add("bird_trill", 1); Add("bird_whistle", 1); Add("bird_coo", 1);
                Add("woodpecker", forest ? 1 : 0);
                break;
            default:
                Add("bird_song", 3); Add("bird_trill", 2); Add("chirp", 2); Add("bird_coo", forest ? 2 : 1);
                Add("bird_whistle", 1); Add("woodpecker", forest ? 1.2f : 0);
                break;
        }
        float total = choices.Sum(c => c.Weight), pick = Rand(0, total);
        string name = choices[^1].Name;
        foreach (var (n, wgt) in choices)
            if ((pick -= wgt) < 0)
            {
                name = n;
                break;
            }
        float vol = Rand(0.1f, 0.24f), pitch = Rand(-0.08f, 0.08f), pan = Rand(-0.85f, 0.85f);
        _g.Audio.PlayAt(name, vol, pitch, pan);
        if (name is not ("woodpecker" or "crow") && _rng.NextDouble() < 0.35)
            _answer = (name, Rand(0.8f, 1.7f), vol * 0.7f, pitch - 0.05f, -pan * 0.9f);
    }

    /// <summary>How close the nearest water is, and how many trees stand around, for the loops.</summary>
    void Probe()
    {
        var w = _s.World;
        if (w.IsInterior)
        {
            _waterNear = _leavesNear = 0;
            return;
        }
        var me = _player.Tile;
        float nearest = float.MaxValue;
        int trees = 0;
        for (int y = me.Y - 7; y <= me.Y + 7; y++)
            for (int x = me.X - 7; x <= me.X + 7; x++)
            {
                if (!w.InBounds(x, y)) continue;
                if (w.GroundAt(x, y) == Ground.Water)
                    nearest = Math.Min(nearest, Vector2.Distance(TileCenter(new Point(x, y)), _player.Pos));
                if (Math.Abs(x - me.X) <= 5 && Math.Abs(y - me.Y) <= 5 && Critter.IsTree(w, x, y)) trees++;
            }
        _waterNear = nearest == float.MaxValue ? 0 : Math.Clamp(1 - (nearest - 16) / 100f, 0, 1);
        _leavesNear = Math.Clamp(trees / 10f, 0, 1);
    }

    /// <summary>Asks for the loops that belong to this spot: water, leaves, and rain on the roof.</summary>
    void AskLoops(float hour, bool asleep)
    {
        if (asleep) return;
        if (_s.World.IsDungeon)
        {
            // The air of the ruins: wind in a castle's halls, a deeper hum in a crypt.
            _g.Audio.Loop(_s.Inside?.Kind == BuildingKind.Castle ? "castleair" : "cryptair", 0.14f);
            return;
        }
        bool inside = _s.World.IsInterior;
        var season = _s.Clock.Season;
        if (_s.Weather == Weather.Rain && inside)
        {
            _g.Audio.Loop("roofrain", 0.45f);
            _g.Audio.Loop("rain", 0.06f);
        }
        if (inside) return;
        _g.Audio.Loop("water", 0.3f * _waterNear * (season == Season.Winter ? 0.5f : 1));
        if (season != Season.Winter && _s.Weather != Weather.Rain)
        {
            bool night = hour >= 20.5f || hour < 5;
            _g.Audio.Loop("leaves", 0.16f * _leavesNear * (season == Season.Fall ? 1.2f : 1) * (night ? 0.6f : 1));
        }
    }
}
