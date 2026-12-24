namespace Highmeadow.Core;

public enum PetKind { Cat, Dog }

/// <summary>A kind of cat or dog there is: what it's called, what it costs at the horse stand, and a line about it.</summary>
public sealed record PetBreed(string Id, PetKind Kind, string Name, int Price, string About);

/// <summary>Somebody's cat or dog. It belongs to its farmer: every farmer in a world has their own.</summary>
public sealed class Pet
{
    public int Id { get; set; }
    public string Breed { get; set; } = "";
    public string Name { get; set; } = "";
    /// <summary>0 to 100: ten hearts.</summary>
    public int Love { get; set; }
    /// <summary>It goes where its farmer goes. Otherwise it's at home, round the cabin.</summary>
    public bool Along { get; set; } = true;
    /// <summary>The day it was last stroked (<see cref="GameClock.TotalDays"/>).</summary>
    public int Stroked { get; set; } = -1;

    [System.Text.Json.Serialization.JsonIgnore] public PetBreed Def => Pets.Of(Breed);
    [System.Text.Json.Serialization.JsonIgnore] public int Hearts => Love / 10;
}

/// <summary>
/// Cats and dogs: twenty kinds of each. They come from the horse stand in any village, they follow their farmer if they're
/// asked to and stay round the house if not, and one that's fond enough of its farmer brings them something now and then.
/// </summary>
public static class Pets
{
    /// <summary>So many can come along at once; and so many can a farmer have.</summary>
    public const int MostAlong = 3, Most = 12;

    public static readonly IReadOnlyList<PetBreed> All = new PetBreed[]
    {
        new("cat_tabby", PetKind.Cat, "Tabby", 400, "Stripes, an M on the forehead, and opinions."),
        new("cat_ginger", PetKind.Cat, "Ginger Tom", 400, "He has been fed. Whatever he tells you."),
        new("cat_black", PetKind.Cat, "Black Cat", 500, "Good luck from the left. From the right, too."),
        new("cat_white", PetKind.Cat, "Snow Cat", 500, "Lost every winter, found every spring."),
        new("cat_tuxedo", PetKind.Cat, "Tuxedo Cat", 600, "Dressed for the opera. Went after a vole instead."),
        new("cat_calico", PetKind.Cat, "Calico", 600, "Three colours, and nobody else has them just so."),
        new("cat_tortie", PetKind.Cat, "Tortoiseshell", 600, "Like embers in a grate, and as easy to hold."),
        new("cat_blue", PetKind.Cat, "Russian Blue", 900, "Grey, he'd say, is for donkeys."),
        new("cat_siamese", PetKind.Cat, "Siamese", 900, "Will talk to you. At length."),
        new("cat_silver", PetKind.Cat, "Silver Tabby", 900, "A tabby by moonlight, all day long."),
        new("cat_cow", PetKind.Cat, "Dairy Cat", 700, "White with black patches. The cow is flattered."),
        new("cat_chocolate", PetKind.Cat, "Chocolate Cat", 900, "Brown all through. Don't check."),
        new("cat_fold", PetKind.Cat, "Folded-Ear Cat", 1200, "Looks like an owl, and is as easy to impress."),
        new("cat_forest", PetKind.Cat, "Forest Cat", 1200, "Mostly fur. The weather is its own affair."),
        new("cat_persian", PetKind.Cat, "Persian", 1500, "Cream, flat-faced and disappointed in you."),
        new("cat_ragdoll", PetKind.Cat, "Ragdoll", 1500, "Pick her up and she goes limp, like washing."),
        new("cat_smoke", PetKind.Cat, "Smoke Cat", 1500, "Black on top and silver underneath, like the end of a fire."),
        new("cat_bald", PetKind.Cat, "Bald Cat", 1800, "Warm as a bun. Would like your jumper."),
        new("cat_leopard", PetKind.Cat, "Leopard Cat", 2200, "Spots, and big plans."),
        new("cat_witch", PetKind.Cat, "Witch's Cat", 3000, "Dark violet, with stars in the fur. She was Baba Yaga's idea."),

        new("dog_mutt", PetKind.Dog, "Village Mutt", 400, "A bit of everything, and all of it pleased to see you."),
        new("dog_beagle", PetKind.Dog, "Beagle", 600, "A nose with a dog tied to it."),
        new("dog_terrier", PetKind.Dog, "Terrier", 600, "Small. Hasn't been told."),
        new("dog_collie", PetKind.Dog, "Sheepdog", 800, "Will have you all in one corner by supper."),
        new("dog_labrador", PetKind.Dog, "Black Labrador", 800, "Has never once turned down a biscuit."),
        new("dog_retriever", PetKind.Dog, "Golden Retriever", 900, "Brings everything back. Even what you threw out."),
        new("dog_dachshund", PetKind.Dog, "Dachshund", 800, "Goes round a corner in two halves."),
        new("dog_corgi", PetKind.Dog, "Corgi", 1000, "Short legs, high connections."),
        new("dog_dalmatian", PetKind.Dog, "Dalmatian", 1000, "Somebody has counted the spots, and lost count."),
        new("dog_spaniel", PetKind.Dog, "Spaniel", 900, "Mostly ears. The ears have been in the soup."),
        new("dog_shepherd", PetKind.Dog, "Shepherd Dog", 1200, "On duty. Always. You may carry on."),
        new("dog_pug", PetKind.Dog, "Pug", 1000, "Snores standing up."),
        new("dog_bulldog", PetKind.Dog, "Little Bulldog", 1200, "Bat ears, and a face like Monday."),
        new("dog_poodle", PetKind.Dog, "Poodle", 1400, "Has been to the hairdresser, and you haven't."),
        new("dog_shiba", PetKind.Dog, "Fox Dog", 1500, "Smiles a lot, and does as he likes."),
        new("dog_husky", PetKind.Dog, "Husky", 1600, "Blue eyes. Sings along with wolves."),
        new("dog_samoyed", PetKind.Dog, "Cloud Dog", 1800, "White, warm, and gets on everything."),
        new("dog_greyhound", PetKind.Dog, "Greyhound", 1500, "Very fast, for four minutes a day."),
        new("dog_bernard", PetKind.Dog, "Mountain Dog", 2000, "Finds people in the snow, and sits on them."),
        new("dog_wolf", PetKind.Dog, "Tame Wolf", 3000, "Came down to a campfire one winter, and stayed."),
    };

    static readonly Dictionary<string, PetBreed> ById = All.ToDictionary(b => b.Id);
    public static IEnumerable<PetBreed> Kind(PetKind kind) => All.Where(b => b.Kind == kind);
    public static PetBreed Of(string id) => ById.GetValueOrDefault(id) ?? All[0];
    public static bool Exists(string id) => ById.ContainsKey(id);

    static readonly string[] CatNames = { "Miso", "Tilly", "Smudge", "Olive", "Pickle", "Marble", "Dot", "Figaro", "Saffy", "Beans", "Minka", "Sooty", "Crumpet", "Nettle", "Mouse", "Duchess" };
    static readonly string[] DogNames = { "Rufus", "Bramble", "Otto", "Biscuit", "Hazel", "Pepper", "Moss", "Bruna", "Teddy", "Waffle", "Finn", "Greta", "Button", "Rolo", "Scout", "Juno" };

    /// <summary>A name none of the others has.</summary>
    public static string NameFor(GameState s, PetKind kind)
    {
        var free = (kind == PetKind.Cat ? CatNames : DogNames).Where(n => s.Pets.All(p => p.Name != n)).ToList();
        return free.Count > 0 ? free[s.Rng.Next(free.Count)] : kind == PetKind.Cat ? "Puss" : "Rex";
    }

    /// <summary>Takes one home. Null if there isn't the gold for it, or there are enough of them already.</summary>
    public static Pet? Buy(GameState s, PetBreed breed)
    {
        if (s.Pets.Count >= Most || !s.IsCreative && s.Gold < breed.Price) return null;
        if (!s.IsCreative) s.Gold -= breed.Price;
        var pet = new Pet { Id = s.Pets.Select(p => p.Id).DefaultIfEmpty(0).Max() + 1, Breed = breed.Id, Name = NameFor(s, breed.Kind), Along = s.Pets.Count(p => p.Along) < MostAlong };
        s.Pets.Add(pet);
        return pet;
    }

    /// <summary>Asks it to come along or to stay at home. False if there are enough at the farmer's heels already.</summary>
    public static bool Ask(GameState s, Pet pet, bool along)
    {
        if (along && !pet.Along && s.Pets.Count(p => p.Along) >= MostAlong) return false;
        pet.Along = along;
        return true;
    }

    /// <summary>A stroke. True for the first one of the day, which is the one that counts.</summary>
    public static bool Stroke(GameState s, Pet pet)
    {
        if (pet.Stroked == s.Clock.TotalDays) return false;
        pet.Stroked = s.Clock.TotalDays;
        pet.Love = Math.Min(100, pet.Love + 6);
        return true;
    }

    static readonly string[] CatFinds = { "perch", "carp", "trout", "fiber", "wool", "silk" };
    static readonly string[] DogFinds = { "bone", "wood", "morel", "hazelnut", "pine_cone", "quartz" };

    /// <summary>In the morning: whoever has three hearts or more may have brought something. Returns what the farmer wakes up to.</summary>
    public static List<string> Morning(GameState s)
    {
        var news = new List<string>();
        foreach (var pet in s.Pets)
        {
            if (pet.Hearts < 3 || s.Rng.NextDouble() > 0.08 + pet.Hearts * 0.02) continue;
            var finds = pet.Def.Kind == PetKind.Cat ? CatFinds : DogFinds;
            string find = finds[s.Rng.Next(finds.Length)];
            if (s.Inventory.Add(find, 1) == 0) news.Add($"{pet.Name} has brought you {Hearsay.A(ItemDb.Get(find))}.");
        }
        return news;
    }
}
