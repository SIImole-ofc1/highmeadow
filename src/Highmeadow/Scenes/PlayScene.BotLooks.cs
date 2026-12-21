using Highmeadow.Art;
using Highmeadow.Core;

namespace Highmeadow.Scenes;

public sealed partial class PlayScene
{
    /// <summary>
    /// The bot tries on every hair style for a frame, half of them as a female farmer in make-up
    /// with freckles or a beauty mark, under a hat and without, then puts its own look back.
    /// </summary>
    IEnumerable<float> BotLooks()
    {
        var own = _s.Look.Clone();
        int painted = 0;
        for (int style = 0; style < Appearance.HairStyleCount; style++)
        {
            var look = own.Clone();
            look.HairStyle = style;
            look.HairColor = style % Appearance.HairColorCount;
            look.Body = style % 2;
            look.Lips = style % Appearance.LipCount;
            look.Shadow = (style + 1) % Appearance.ShadowCount;
            look.Blush = style % Appearance.BlushCount;
            look.Marks = style % Appearance.MarkCount;
            look.Hat = style % 3 == 0 ? "" : "straw_hat";
            _s.Look = look;
            _player.Look = look;
            yield return 0.02f;
            var sheet = Sprites.FarmerSheet(look);
            if (sheet.Width == Sprites.FarmerW * Sprites.FarmerFrames) painted++;
        }
        BotCheck(painted == Appearance.HairStyleCount, $"wore all {Appearance.HairStyleCount} hair styles ({painted})");
        BotCheck(Sprites.HairStyleNames.Length == Appearance.HairStyleCount && Sprites.HairColorNames.Length == Appearance.HairColorCount
            && Sprites.LipNames.Length == Appearance.LipCount && Sprites.ShadowNames.Length == Appearance.ShadowCount
            && Sprites.BlushNames.Length == Appearance.BlushCount && Sprites.MarkNames.Length == Appearance.MarkCount,
            "every look choice has a name");
        _s.Look = own;
        _player.Look = own;

        // Every accessory, worn for a frame and taken off again, walking so the capes swing.
        var accessories = ClothingDb.All.Where(c => c.Accessory).ToList();
        int tried = 0;
        foreach (var acc in accessories)
        {
            bool had = _s.OwnedClothes.Contains(acc.Id);
            _s.OwnedClothes.Add(acc.Id);
            _s.Wear(acc.Id, _ev);
            _player.Look = _s.Look;
            if (_s.Look.Worn(acc.Slot) == acc.Id) tried++;
            yield return 0.02f;
            _s.Wear(acc.Id, _ev);
            if (!had) _s.OwnedClothes.Remove(acc.Id);
        }
        HandleEvents();
        _player.Look = _s.Look;
        BotCheck(tried == accessories.Count && _s.Look.Key == own.Key, $"tried on all {accessories.Count} accessories ({tried}) and took them off");

        // Two of the witch's: the owl spectacles light the dark, the dragonfly wings glide.
        _s.OwnedClothes.Add("owl_specs");
        _s.OwnedClothes.Add("dragonfly_wings");
        _s.Wear("owl_specs", _ev);
        _s.Wear("dragonfly_wings", _ev);
        BotCheck(_s.Gear(Boost.NightSight) > 0 && _s.Gear(Boost.Glide) > 0, "owl spectacles and dragonfly wings work");
        _s.Wear("owl_specs", _ev);
        _s.Wear("dragonfly_wings", _ev);
        _s.OwnedClothes.Remove("owl_specs");
        _s.OwnedClothes.Remove("dragonfly_wings");
        _player.Look = _s.Look;
        HandleEvents();

        // Two hundred strangers' looks, more than the sheets kept: the ones drawn longest ago give up
        // their place and their patch of the atlas, so the atlas doesn't grow past the cache, and the
        // farmer's own sheet, drawn all along, stays where it was.
        long area = Engine.Atlas.PackedArea;
        var mine = Sprites.FarmerSheet(_s.Look);
        for (int i = 0; i < 200; i++)
        {
            Sprites.FarmerSheet(Appearance.Random(new Random(5000 + i)));
            if (i % 20 == 19)
            {
                Sprites.FarmerSheet(_s.Look);
                yield return 0;
            }
        }
        var still = Sprites.FarmerSheet(_s.Look);
        long patch = (long)Sprites.FarmerW * Sprites.FarmerFrames * Sprites.FarmerH * 3, grew = Engine.Atlas.PackedArea - area;
        BotCheck(grew <= patch * 170 && still.Texture == mine.Texture && still.Src == mine.Src,
            $"painted 200 looks into {grew / patch} new patches of the atlas, the farmer's own kept");
        BotCheck(Prepaint.Painted > 0, $"{Prepaint.Painted} people, portraits and backdrops painted ahead of time");
    }
}
