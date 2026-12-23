using Highmeadow.Core;
using Highmeadow.Play;
using Microsoft.Xna.Framework;

namespace Highmeadow.Scenes;

/// <summary>The bot's checks of hunting (sneaking up, stunning, meat, a boar's charge) and of cooking the meat.</summary>
public sealed partial class PlayScene
{
    IEnumerable<float> BotHunt()
    {
        _monsters.Clear();
        ClearHostile();
        _s.Clock.Minutes = 10 * 60;
        StandAtFightSpot();
        SnapCamera();
        _s.Health = _s.MaxHealth;
        var w = _s.Outdoors;
        _wildFor = w;
        _wild.Clear();
        yield return 0.1f;

        // Walking softly, the farmer can stand close to a rabbit; much closer and it bolts.
        var calm = _wild.Spawn(CritterKind.Rabbit, w, _player.Pos + new Vector2(30, 0));
        var jumpy = _wild.Spawn(CritterKind.Rabbit, w, _player.Pos + new Vector2(-14, 0));
        yield return 0.15f;
        BotCheck(!calm.Fleeing && jumpy.Fleeing, $"a rabbit 30 px off stayed put ({!calm.Fleeing}), one 14 px off bolted ({jumpy.Fleeing})");
        _wild.Clear();

        // A blow brings down a rabbit and leaves its meat.
        int meat = _s.Inventory.Count("rabbit_meat");
        var rabbit = _wild.Spawn(CritterKind.Rabbit, w, _player.Pos + new Vector2(20, 0));
        HitCritters(2, rabbit.Body, 4, _player.Pos);
        BotCheck(rabbit.Dead && _s.Inventory.Count("rabbit_meat") > meat, $"hunted a rabbit: {_s.Inventory.Count("rabbit_meat") - meat} rabbit meat");

        // A deer shrugs off a light blow, stunned for a moment, then runs.
        var deer = _wild.Spawn(CritterKind.Deer, w, _player.Pos + new Vector2(40, 0));
        HitCritters(2, deer.Body, 4, _player.Pos);
        BotCheck(!deer.Dead && deer.Dazed, $"a deer took a light blow and is stunned ({deer.Hp} left)");
        yield return 0.9f;
        BotCheck(deer.Fleeing || deer.Gone, "then it ran");
        int venison = _s.Inventory.Count("venison");
        var deer2 = _wild.Spawn(CritterKind.Deer, w, _player.Pos + new Vector2(-40, 0));
        HitCritters(GameState.GameHealth("deer"), deer2.Body, 4, _player.Pos);
        BotCheck(deer2.Dead && _s.Inventory.Count("venison") - venison >= 2, $"hunted a deer: {_s.Inventory.Count("venison") - venison} venison");
        _wild.Clear();

        // A spell in flight stops at an animal it meets.
        var target = _wild.Spawn(CritterKind.Rabbit, w, _player.Pos + new Vector2(60, 0));
        BotCheck(CritterAt(target.Body) == target, "a spell would stop at a rabbit in its path");
        _wild.Clear();

        // There are boar enough to hunt: in the woods most of the time, and now and then out in the open; more for a hunter.
        int Boars(Func<Biome, bool> land)
        {
            // The widest stretch of such land, away from the road; two minutes there, in steps of a tenth of a second.
            var (at, wide) = (0, 0);
            for (int x = w.MinX, from = x; x < w.Width; x++)
                if (!land(w.Layout.BiomeAt(x))) from = x + 1;
                else if (x - from > wide) (at, wide) = ((x + from) / 2, x - from);
            int top = Math.Max(w.Horizon + 1, w.Height - 18), with = 0;
            var view = new Rectangle(at * 16 - 220, top * 16, 440, 270);
            _wild.Populate(w, view, new Vector2(-9999), _s.Clock, Weather.Sunny, 10);
            for (int i = 0; i < 1200; i++)
            {
                _wild.Update(0.1f, w, view, new Vector2(-9999), false, _s.Clock, Weather.Sunny, 10, (_, _, _) => { });
                if (_wild.All.Any(c => c.Kind == CritterKind.Boar)) with++;
            }
            _wild.Clear();
            return with / 12;
        }
        var asked = _wild.BoarWanted;
        _wild.BoarWanted = null;
        int woods = Boars(Wildlife.Woods), open = Boars(b => b is Biome.Meadow or Biome.Flowerfield or Biome.Highlands);
        _wild.BoarWanted = () => true;
        // (Three times two minutes: whether one turns up is a matter of luck.)
        int hunted = Enumerable.Range(0, 3).Sum(_ => Boars(b => b is Biome.Meadow or Biome.Flowerfield or Biome.Highlands)) / 3;
        _wild.BoarWanted = asked;
        BotCheck(woods >= 60 && open >= 5 && hunted >= 20, $"boar about: {woods}% of the time in the woods, {open}% out in the open, and {hunted}% there for somebody who's been asked to hunt them");

        // A wild boar doesn't run: hit it with the sword and it charges.
        var boar = _wild.Spawn(CritterKind.Boar, w, _player.Pos + new Vector2(16, 0));
        boar.Hp = 40; // tough enough to survive whatever sword perks the bot has learned
        int boarHp = boar.Hp;
        _player.FaceToward(boar.Body);
        Slash(ItemDb.Get("iron_sword"));
        yield return 0.25f;
        BotCheck(boar.Hp < boarHp && boar.Angry, $"the sword hit the boar ({boarHp} to {boar.Hp}) and it's angry");
        int health = _s.Health;
        bool pawed = false, charged = false;
        for (float t = 0; t < 5 && _s.Health == health; t += 0.05f)
        {
            pawed |= boar.Pawing;
            charged |= boar.Charging;
            yield return 0.05f;
        }
        BotCheck(pawed && charged && _s.Health < health, $"it pawed the ground ({pawed}), charged ({charged}) and gored the farmer ({health} to {_s.Health})");
        int boarMeat = _s.Inventory.Count("boar_meat");
        if (!boar.Dead) HitCritters(boar.Hp, boar.Body, 4, _player.Pos);
        BotCheck(boar.Dead && _s.Inventory.Count("boar_meat") > boarMeat, $"brought the boar down: {_s.Inventory.Count("boar_meat") - boarMeat} boar meat");
        _wild.Clear();
        _s.Health = _s.MaxHealth;

        // The meat cooks into new dishes, and the Craft tab sorts them under food.
        _s.Inventory.Add("bread", 1);
        _s.Inventory.Add("tomato", 1);
        var near = new HashSet<Station> { Station.Campfire };
        int burgers = _s.Inventory.Count("burger");
        _s.Craft(RecipeDb.All.First(r => r.Output == "burger"), near, _ev);
        BotCheck(_s.Inventory.Count("burger") == burgers + 1, "cooked a burger from the hunt");
        var food = RecipeDb.Of(RecipeDb.Crafting, CraftCat.Food);
        BotCheck(food.Any(r => r.Output == "burger") && food.All(r => r.Output != "iron_axe"), $"the Food sort lists {food.Count} recipes, burger in, axe out");
        Console.WriteLine($"bot: hunted {_hunted} animals");
    }
}
