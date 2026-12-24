using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

/// <summary>Colours that change with the seasons.</summary>
public sealed class SeasonPalette
{
    public required Color GrassDark, Grass, GrassLight, GrassHi;
    public required Color LeafDark, Leaf, LeafLight;
    public required Color PineDark, Pine, PineLight;
    public required Color[] Flowers;
    public bool Snow;
}

/// <summary>
/// Every sprite in the game, painted in code at startup. Split across several files by theme.
/// </summary>
public static partial class Sprites
{
    public static readonly SeasonPalette[] Pal =
    {
        new() // Spring
        {
            GrassDark = Hex(0x4B8F3F), Grass = Hex(0x62A848), GrassLight = Hex(0x7DBD55), GrassHi = Hex(0xA3D46E),
            LeafDark = Hex(0x4F8E3A), Leaf = Hex(0x6FB04A), LeafLight = Hex(0x9BD06A),
            PineDark = Hex(0x1E4A3B), Pine = Hex(0x2A5F47), PineLight = Hex(0x3D7A55),
            Flowers = new[] { Hex(0xF2D14B), Hex(0x4A6FD1), Hex(0xF7F4EA), Hex(0xEC7FA4) },
        },
        new() // Summer
        {
            GrassDark = Hex(0x3F8236), Grass = Hex(0x569A3F), GrassLight = Hex(0x6FB04B), GrassHi = Hex(0x93C862),
            LeafDark = Hex(0x3A7430), Leaf = Hex(0x529A3C), LeafLight = Hex(0x78BA52),
            PineDark = Hex(0x1C4536), Pine = Hex(0x275A43), PineLight = Hex(0x387350),
            Flowers = new[] { Hex(0xE0533D), Hex(0x9067D6), Hex(0xF5C842), Hex(0xF7F4EA) },
        },
        new() // Fall
        {
            GrassDark = Hex(0x6E7434), Grass = Hex(0x8A8A3E), GrassLight = Hex(0xA69C4B), GrassHi = Hex(0xC4B464),
            LeafDark = Hex(0xB0582A), Leaf = Hex(0xD9822E), LeafLight = Hex(0xF0B04A),
            PineDark = Hex(0x1F4536), Pine = Hex(0x2B5A43), PineLight = Hex(0x3B7050),
            Flowers = new[] { Hex(0x8E6AC8), Hex(0xE08A3A), Hex(0xC9453A), Hex(0xE8B83E) },
        },
        new() // Winter
        {
            GrassDark = Hex(0xB9C8DC), Grass = Hex(0xDCE6F1), GrassLight = Hex(0xEEF3F9), GrassHi = Hex(0xFFFFFF),
            LeafDark = Hex(0x6B5444), Leaf = Hex(0x85695A), LeafLight = Hex(0x9C8070),
            PineDark = Hex(0x22463D), Pine = Hex(0x2E5A4A), PineLight = Hex(0x406E58),
            Flowers = new[] { Hex(0xFFFFFF), Hex(0xFFFFFF), Hex(0xFFFFFF), Hex(0xFFFFFF) },
            Snow = true,
        },
    };

    // Shared materials
    public static readonly Color Outline = Hex(0x2A1E22);
    public static readonly Color WoodDark = Hex(0x5E3A20), Wood = Hex(0x8A5A33), WoodLight = Hex(0xA8723F), WoodHi = Hex(0xC79058);
    public static readonly Color StoneDark = Hex(0x5E5F6B), Stone = Hex(0x8A8C98), StoneLight = Hex(0xAEB0BB), StoneHi = Hex(0xCDCFD8);
    public static readonly Color MetalDark = Hex(0x5D6672), Metal = Hex(0x9AA4B0), MetalLight = Hex(0xD4DBE3);
    public static readonly Color Snow = Hex(0xF4F8FC), SnowShade = Hex(0xC6D4E6);

    static GraphicsDevice _gd = null!;

    /// <summary>All sprites with names, for the debug sprite sheet.</summary>
    public static readonly List<(string Name, Sprite Tex)> Catalog = new();

    static Sprite Bake(Canvas c, string name)
    {
        if (CutOff != null) LookForCuts(c, name);
        var t = c.ToTexture(_gd);
        Catalog.Add((name, t));
        return t;
    }

    /// <summary>Paints a picture with room round it, so that nothing that reaches over its edges is cut off there: not an eave, not the top of a tree, and not its outline.</summary>
    static Sprite Whole(Func<Canvas> paint, string name, int room = 6) => Bake(Canvas.WithRoom(room, paint), name);

    /// <summary>For --sheet: the pictures that end in mid-air, with their paint running straight into the edge of the picture and no outline there.</summary>
    public static List<string>? CutOff;

    static void LookForCuts(Canvas c, string name)
    {
        bool Bare(int x, int y) => c.Get(x, y) is { A: > 200 } p && p.R + p.G + p.B > 190;
        int left = 0, right = 0, top = 0, bottom = 0;
        for (int y = c.Y0; y < c.Y1; y++) { if (Bare(c.X0, y)) left++; if (Bare(c.X1 - 1, y)) right++; }
        for (int x = c.X0; x < c.X1; x++) { if (Bare(x, c.Y0)) top++; if (Bare(x, c.Y1 - 1)) bottom++; }
        if (left + right + top + bottom > 2) CutOff!.Add($"{name} {c.W}x{c.H}: left {left}, right {right}, top {top}, bottom {bottom}");
    }

    public static void Build(GraphicsDevice gd)
    {
        foreach (var _ in BuildSteps(gd, prewarm: false)) { }
    }

    /// <summary>How many steps BuildSteps takes, for a progress bar.</summary>
    public const int BuildStepCount = 19 + TallSteps + 4 * 5;

    /// <summary>
    /// Paints all the art one part at a time, so a loading screen can keep moving in between.
    /// With prewarm, it also paints every season's mountains and near meadow now, instead of the
    /// first time each is seen.
    /// </summary>
    public static IEnumerable<string> BuildSteps(GraphicsDevice gd, bool prewarm = true)
    {
        _gd = gd;
        Catalog.Clear();
        BuildTerrain(); yield return "terrain";
        BuildNature(); yield return "trees";
        BuildWilds(); yield return "the wilds";
        BuildLand(); yield return "cliffs";
        BuildBuildings(); yield return "houses";
        BuildFarmhouses(); BuildHomestead(); BuildGlassRoom(); yield return "barns";
        foreach (var _ in BuildTallCottages()) yield return "the villages";
        BuildDungeons(); BuildWitch(); yield return "castles";
        BuildCharacters(); yield return "people";
        BuildCreatures(); yield return "animals";
        BuildItems(); yield return "tools";
        BuildMoreItems(); BuildWitchcraftIcons(); BuildHeirloomIcons(); BuildHeirloomFigures(); BuildPowerArt(); BuildQuestIcon(); BuildFurnishingIcons(); yield return "food";
        BuildVarietyItems(); BuildBerries(); BuildTreasures(); BuildFineWares(); yield return "sweets";
        BuildHuntItems(); BuildPastimes(); BuildMusic(); yield return "hunt";
        BuildMagicItems(); BuildSpiderIcons(); BuildSummonIcons(); yield return "magic";
        Canvas.Roomy(3, BuildPlaceables); Canvas.Roomy(3, BuildYard); BuildPaving(); yield return "furniture";
        BuildCrops(); yield return "crops";
        BuildSky(); yield return "sky";
        BuildUi(); PortraitFrame(2); PrepareSigns(); PrepareQuests(); yield return "menus";
        PrepareFaces(); yield return "depth";
        Play.DeathTape.GetReady(); Play.OverlookView.GetReady(); yield return "farmer";
        yield return "ready";
        if (!prewarm) yield break;
        for (int s = 0; s < 4; s++)
        {
            for (int layer = 0; layer < 4; layer++)
            {
                Mountain(s, layer);
                yield return "mountains";
            }
            Meadow(s);
            yield return "meadow";
        }
    }

    static float H(int x, int y, int seed) => Noise.Hash(x, y, seed);
}
