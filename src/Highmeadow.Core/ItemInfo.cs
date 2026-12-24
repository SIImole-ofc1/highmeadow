namespace Highmeadow.Core;

/// <summary>
/// The fuller story of an item for its tooltip: what kind of thing it is, how hard a tool or sword hits
/// (with what the farmer's level-ups add on top), which ores a pickaxe can break, what a material is used for,
/// and so on. Each line is short, to fit a tooltip.
/// </summary>
public static class ItemInfo
{
    /// <summary>A one-line heading under the name: "Diamond pickaxe", "Gem", "Food" and the like.</summary>
    public static string Kind(ItemDef d)
    {
        if (ItemDb.IsUnique(d.Id)) return Heirlooms.GivenBy(d.Id);
        if (d.Tool == ToolType.Sword) return $"Sword, {Tier(d)}";
        if (d.IsStaff) return "Magic staff";
        if (d.Kind == ItemKind.Tool && d.Tool is not (ToolType.FishingRod or ToolType.None))
            return $"{char.ToUpperInvariant(ToolName(d.Tool)[0])}{ToolName(d.Tool)[1..]}, {Tier(d)}";
        if (ItemDb.Gems.Contains(d.Id)) return "Gem";
        if (ItemDb.Ores.Contains(d.Id)) return "Ore";
        if (d.Id.EndsWith("_bar")) return "Metal bar";
        return d.Kind switch
        {
            ItemKind.Seed => "Seeds",
            ItemKind.Crop => "Crop",
            ItemKind.Forage => "Forage",
            ItemKind.Food => "Food",
            ItemKind.Meat => "Raw meat",
            ItemKind.Fish => "Fish",
            ItemKind.AnimalProduct => "Animal product",
            ItemKind.Clothing => "Clothing",
            ItemKind.Placeable => d.Place is { Decor: true } ? "Decoration" : "Furniture",
            ItemKind.Tool => "Tool",
            _ => "Material",
        };
    }

    static string Tier(ItemDef d) => $"{ItemDb.TierName(d.Tier).ToLowerInvariant()} tier ({d.Tier} of 5)";

    static string ToolName(ToolType t) => t switch
    {
        ToolType.WateringCan => "watering can",
        ToolType.FishingRod => "fishing rod",
        _ => t.ToString().ToLowerInvariant(),
    };

    /// <summary>The numbers: damage, power, reach, what it's made into. Empty for plain things.</summary>
    public static List<string> Stats(ItemDef d, GameState? s)
    {
        var lines = new List<string>();
        switch (d.Tool)
        {
            case ToolType.Sword:
            {
                int bonus = s == null ? 0 : (s.Has("swordplay") ? 1 : 0) + (int)s.Bonus(Boost.MeleeDamage);
                int dmg = Math.Max(1, d.Damage);
                lines.Add(bonus > 0 ? $"Damage {dmg} a hit, +{bonus} from your level-ups = {dmg + bonus}" : $"Damage {dmg} a hit");
                if (s?.Knows(Power.Fire) == true) lines.Add($"Fire Whirl: {(int)MathF.Round((Math.Max(6, dmg * 2) + bonus) * Powers.Might(Power.Fire, s.Strength(Power.Fire)))} to everything close by");
                if (d.Id == Heirlooms.Dawn) lines.Add($"First light: {s?.SpellDamage(Spells.Dawn) ?? Spells.Dawn.Damage} to everything in a row, with every swing");
                if (d.Enchant switch
                    {
                        Enchant.Quick => "Strikes nearly twice as fast as other swords",
                        Enchant.Wide => "Sweeps nearly twice as far, but swings slower",
                        Enchant.Frost => $"Whatever it hits moves at half speed for {Spells.ChillSeconds:0} seconds",
                        Enchant.Ember => "Whatever it hits burns for 3 seconds",
                        Enchant.Thorn => "One hit in four gives you back half a heart",
                        Enchant.Sun => "Half as much again to skeletons, ghosts, shadows and kings of the dark",
                        _ => null,
                    } is { } trick) lines.Add(trick);
                if (bonus == 0) lines.Add("Swordplay and the Warrior path add to every hit");
                break;
            }
            case ToolType.Staff when Spells.Get(d.Spell) is { } spell:
            {
                int dmg = s?.SpellDamage(spell) ?? spell.Damage;
                int cost = s?.ManaCost(spell) ?? spell.Cost;
                string hurts = spell.Magic ? "Spell damage" : "Damage";
                if (spell.Damage > 0)
                    lines.Add(dmg > spell.Damage ? $"{hurts} {spell.Damage}, +{dmg - spell.Damage} from your level-ups = {dmg}" : $"{hurts} {spell.Damage}");
                lines.Add(spell.Magic ? $"Costs {cost} mana a cast" : "Costs no mana");
                break;
            }
            case ToolType.Axe:
            {
                int power = 1 + d.Tier + (s?.Has("woodcutter") == true ? 1 : 0);
                lines.Add($"Chopping power {power}" + (s?.Has("woodcutter") == true ? " (Woodcutter +1)" : ""));
                lines.Add($"A pine falls in {Swings(6, power)} swings, an oak in {Swings(8, power)}");
                AddToolLuck(lines, s);
                break;
            }
            case ToolType.Pickaxe:
            {
                int power = 1 + d.Tier;
                lines.Add($"Mining power {power}: a boulder breaks in {Swings(4, power)} swing{(Swings(4, power) == 1 ? "" : "s")}");
                var hardest = ItemDb.Ores.Where(o => WorldGen.OreTier(o) == Math.Min(d.Tier, 4)).Select(o => ItemDb.Get(o).Name.ToLowerInvariant()).ToList();
                if (d.Enchant == Enchant.Ring) lines[^1] = "One blow for whatever it hits, and for the 8 patches round it";
                lines.Add(d.Tier >= 4 ? "Breaks every ore, even mithril" : $"Breaks ores up to {string.Join(", ", hardest)}");
                AddToolLuck(lines, s);
                break;
            }
            case ToolType.Hoe:
                lines.Add("Tills one patch at a stroke");
                if (d.Tier > 0) lines.Add($"Swings {(GameState.HoeSpeed(d) - 1) * 100:0}% quicker than a plain one");
                lines.Add(d.Enchant == Enchant.Dew ? "Costs no energy, and waters what it tills" : $"Costs {GameState.HoeEnergy(d).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture)} energy a stroke");
                break;
            case ToolType.WateringCan:
                lines.Add($"Waters {1 + d.Tier} patch{(d.Tier == 0 ? "" : "es")} at a time");
                if (s != null) lines.Add($"Holds {s.CanCapacity} water");
                break;
            case ToolType.Scythe:
                lines.Add(d.Tier >= 4 ? "Cuts everything within 2 tiles (25 patches)" : d.Tier >= 2 ? "Cuts the patch and the 8 round it" : "Cuts one patch at a time");
                break;
        }

        if (ItemDb.Ores.Contains(d.Id) && d.Id != "coal")
        {
            int tier = WorldGen.OreTier(d.Id);
            lines.Add(tier == 0 ? "Mined with any pickaxe" : $"Needs a {ItemDb.TierName(tier).ToLowerInvariant()} pickaxe or better");
            lines.Add(tier == 0 ? "Found in rocks all over the valley" : "Found on the high ground and in the quarry");
        }
        if (d.Edible && d.Kind != ItemKind.Food && d.Energy > 0) lines.Add($"Restores {d.Energy} energy");
        if (d.Tool == ToolType.FishingRod && d.Tier > 0) lines.Add(d.Tier > 1 ? "Bites come four tenths sooner, and the green part is four tenths bigger" : "Bites come a quarter sooner, and the green part is a quarter bigger");
        if (d.Place is { } p)
        {
            if (p.Light > 0) lines.Add("Gives off light: monsters keep away");
            lines.Add(p.Where switch
            {
                PlaceWhere.Outdoors => "Set it down outdoors",
                PlaceWhere.Indoors => "Set it down indoors",
                PlaceWhere.Wall => "Hangs on a wall",
                PlaceWhere.Water => "Set it on water",
                _ => "Set it down anywhere",
            });
            if (RecipeDb.StationFor(d.Id) is var st && st != Station.Hand) lines.Add($"Crafting station: makes {StationList(st)}");
        }
        if (d.Kind == ItemKind.Clothing)
        {
            var c = ClothingDb.Get(d.Id);
            if (c != null) lines.Add($"Worn as: {c.Slot.ToString().ToLowerInvariant()}" + (c.Sewn ? ", sewn at the loom" : ""));
            if (c is { Magic: true }) lines.Add((c.Earned ? "" : "Magic: ") + c.Gift);
        }

        // What it goes into.
        var uses = RecipeDb.All.Where(r => r.Needs.Any(n => n.Matches(d))).Select(r => r.Def.Name).Distinct().ToList();
        if (uses.Count > 0)
            lines.Add("Used for: " + string.Join(", ", uses.Take(4)) + (uses.Count > 4 ? $" and {uses.Count - 4} more" : ""));
        return lines;
    }

    static int Swings(int hp, int power) => Math.Max(1, (int)MathF.Ceiling(hp / (float)power));

    static void AddToolLuck(List<string> lines, GameState? s)
    {
        float luck = s?.Bonus(Boost.ToolPower) ?? 0;
        if (luck > 0) lines.Add($"{MathF.Round(luck * 100)}% chance a blow counts twice (level-ups)");
    }

    static string StationList(Station st)
    {
        int n = RecipeDb.All.Count(r => r.Station == st);
        return st switch
        {
            Station.Workbench => $"tools, swords and furniture ({n} things)",
            Station.Furnace => $"bars and bricks ({n} things)",
            Station.Campfire => $"meals ({n} recipes)",
            Station.Loom => $"clothes from wool ({n} pieces)",
            Station.Cauldron => $"potions and magic things ({n} brews)",
            Station.Keg => $"beer ({n} brew{(n == 1 ? "" : "s")})",
            _ => $"{n} things",
        };
    }
}
