using Highmeadow.Core;
using Highmeadow.Play;
using Microsoft.Xna.Framework;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Scenes;

/// <summary>
/// Hunting: the sword, the super swing and spells also land on the wild animals. Each blow stuns one
/// for a moment; brought down, it leaves its meat. A wild boar fights back: it paws the ground, glowing
/// red, then charges.
/// </summary>
public sealed partial class PlayScene
{
    /// <summary>A boar's tusks: a whole heart.</summary>
    public const int BoarDamage = 10;

    int _hunted;

    /// <summary>Wild animals hit by a blow or a spell. Returns how many were hit.</summary>
    int HitCritters(int damage, Vector2 center, float reach, Vector2 from, HashSet<object>? once = null)
    {
        if (_s.World.IsInterior || _s.World.IsDungeon) return 0;
        _wildSound ??= (name, at, vol) => SfxAt(name, at, vol);
        int hits = 0;
        foreach (var c in _wild.All)
        {
            if (!c.Hittable || Vector2.Distance(c.Body, center) > reach + c.BodyRadius) continue;
            if (once != null && !once.Add(c)) continue;
            hits++;
            var body = c.Body;
            _popups.Add((body - new Vector2(0, 12), damage.ToString(), Hex(0xFFF3D6), 0));
            Parts.Burst(body, c.Fur, 6, 45, 40, 1);
            if (c.Hit(damage, from, _wildSound)) Hunted(c);
            else
            {
                Sfx("hit", 0.6f, 0.1f);
                if (c.JustAngered)
                {
                    c.JustAngered = false;
                    _popups.Add((body - new Vector2(0, 22), "!", Hex(0xFF5A4A), 0));
                }
            }
        }
        return hits;
    }

    /// <summary>The first wild animal a spell in flight runs into, if any.</summary>
    Critter? CritterAt(Vector2 air) =>
        _s.World.IsInterior || _s.World.IsDungeon ? null
            : _wild.All.FirstOrDefault(c => c.Hittable && Vector2.Distance(c.Body, air) < c.BodyRadius + 4);

    void Hunted(Critter c)
    {
        _hunted++;
        var body = c.Body;
        SfxAt("critterdown", c.Pos, 0.8f);
        Parts.Burst(body, c.Fur, 14, 60, 50, 2);
        Parts.Burst(body, Hex(0xF2EADC), 6, 40, 50, 1);
        Parts.Smoke(c.Pos, c.Kind is CritterKind.Deer or CritterKind.Boar ? 1 : 0.5f);
        _eventOrigin = body;
        string meat = _s.Hunted(c.Name, _ev);
        Parts.ItemPop(body, meat);
        if (c.Kind == CritterKind.Boar) _shake = Math.Max(_shake, 0.2f);
    }

    /// <summary>An angry boar: dust while it paws, and its tusks if its charge reaches the farmer.</summary>
    void UpdateBoars(float dt)
    {
        foreach (var c in _wild.All)
        {
            if (c.Kind != CritterKind.Boar || !c.Angry) continue;
            if (c.Pawing && _rng.NextDouble() < dt * 10) Parts.Dust(c.Pos + new Vector2(_rng.Next(-6, 7), 0), Hex(0xB8A27E), 0.6f);
            if (c.Charging && _rng.NextDouble() < dt * 14) Parts.Dust(c.Pos, Hex(0xB8A27E), 0.8f);
            if (c.Charging && FarmerOpen && Vector2.Distance(c.Pos, _player.Pos) < 13)
            {
                HurtFrom(c.Pos, BoarDamage, knock: 220, shake: 0.25f);
                c.Recoil(_player.Pos);
                SfxAt("boarhurt", c.Pos, 0.5f);
            }
        }
    }
}
