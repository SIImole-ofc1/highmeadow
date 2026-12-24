using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

/// <summary>A beard on a bust, from a few days' stubble to one down to the chest.</summary>
public enum Beard { None, Stubble, Moustache, Short, Full, Long }

/// <summary>What's behind someone in their portrait: their shop, their stall, the marsh; and for the neighbours, somewhere about the village.</summary>
public enum BustScene
{
    Village, Hall, Bakery, Smithy, Butcher, Florist, Tackle, Store, Garden, Market, Stall, Marsh, Wagon, Adventurer,
    Lane, Orchard, Kitchen, Riverside, Barn, Evening,
}

/// <summary>
/// Someone drawn head and shoulders for their portrait: their look, and what the little walking figure can't
/// show (a beard, the years in their face, flour on the nose).
/// </summary>
public sealed record BustLook(string Key, Appearance Look, BustScene Scene)
{
    public Beard Beard { get; init; }
    /// <summary>0xRRGGBB, or 0 for the colour of their hair.</summary>
    public uint BeardColor { get; init; }
    /// <summary>0 young, 1 grown, 2 old: lines round the eyes and mouth.</summary>
    public int Age { get; init; }
    /// <summary>A witch's long hooked nose, with a wart.</summary>
    public bool Hooked { get; init; }
    /// <summary>0 none, 1 flour, 2 soot.</summary>
    public int Smudge { get; init; }
    /// <summary>0 none, 1 a baker's white apron, 2 a butcher's striped one, 3 a smith's leather one.</summary>
    public int Apron { get; init; }
    /// <summary>Braces over the shirt, 0xRRGGBB (0 for none).</summary>
    public uint Suspenders { get; init; }
    /// <summary>An old scar through the right eyebrow.</summary>
    public bool Scar { get; init; }
    /// <summary>Red cheeks from the wind and the ovens.</summary>
    public bool Rosy { get; init; }
    /// <summary>A shirt that isn't among the clothes anyone can buy (Bruno's).</summary>
    public ClothingDef? Shirt { get; init; }
    /// <summary>A hat of their own, likewise.</summary>
    public ClothingDef? OwnHat { get; init; }

    public string SheetKey => $"{Key}|{Look.Key}|{Beard}{BeardColor}{Age}{Hooked}{Smudge}{Apron}{Suspenders}{Scar}{Rosy}{Shirt?.Id}{OwnHat?.Id}";
}

/// <summary>
/// Portraits: a person head and shoulders, 40 by 54, painted from their look (skin, eyes, make-up, every hair
/// style, every hat, top, cloak, pair of glasses, necklace and pack). There's a sheet of six frames for each mood
/// they can be in: at rest, blinking, three shapes of a talking mouth, and glancing aside. Behind them, a picture
/// of where they work or live.
/// </summary>
public static partial class Sprites
{
    public const int BustW = 40, BustH = 54, BustFrames = 6;

    /// <summary>The frames of a portrait sheet.</summary>
    public const int BustRest = 0, BustBlink = 1, BustSmall = 2, BustWide = 3, BustRound = 4, BustGlance = 5;

    static readonly PaintedCache BustSheets = new(110);
    static readonly Dictionary<BustScene, Sprite> BustBacks = new();

    public static string BustKey(BustLook b, Mood mood) => $"{b.SheetKey}#{(int)mood}";

    /// <summary>Someone's portrait in a mood, six frames across.</summary>
    public static Sprite Bust(BustLook b, Mood mood = Mood.Calm)
    {
        string key = BustKey(b, mood);
        return BustSheets.TryGet(key, out var have) ? have : BustSheets.Keep(_gd, key, PaintBust(b, mood));
    }

    /// <summary>
    /// Someone's portrait in a mood without holding the game up: while that mood is still being painted on another
    /// core, their calm face (which is painted here and now only if it isn't there either).
    /// </summary>
    public static Sprite BustNow(BustLook b, Mood mood)
    {
        if (mood == Mood.Calm || HasBust(b, mood)) return Bust(b, mood);
        Prepaint.Bust(b, mood);
        return Bust(b);
    }

    public static bool HasBust(BustLook b, Mood mood = Mood.Calm) => BustSheets.Has(BustKey(b, mood));

    /// <summary>Paints a portrait sheet; like a farmer sheet it can be painted on a worker thread.</summary>
    public static Canvas PaintBust(BustLook b, Mood mood)
    {
        var sheet = new Canvas(BustW * BustFrames, BustH);
        for (int f = 0; f < BustFrames; f++) sheet.Blit(new BustPainter(b, mood, f).Paint(), f * BustW, 0);
        return sheet;
    }

    public static void KeepBust(string key, Canvas sheet) => BustSheets.Keep(_gd, key, sheet);

    /// <summary>What's behind someone in their portrait.</summary>
    public static Sprite BustBackdrop(BustScene scene)
    {
        if (BustBacks.TryGetValue(scene, out var tex)) return tex;
        tex = PaintBustScene(scene).ToTexture(_gd);
        BustBacks[scene] = tex;
        return tex;
    }

    public static bool HasBustBackdrop(BustScene scene) => BustBacks.ContainsKey(scene);

    public static void KeepBustBackdrop(BustScene scene, Canvas picture)
    {
        if (!BustBacks.ContainsKey(scene)) BustBacks[scene] = picture.ToTexture(_gd);
    }

    /// <summary>For checking looks: a bust over its backdrop, one row for each mood given, all its frames across.</summary>
    public static Sprite BustPreview(BustLook b, params Mood[] moods)
    {
        if (moods.Length == 0) moods = new[] { Mood.Calm };
        var c = new Canvas((BustW + 2) * BustFrames - 2, (BustH + 2) * moods.Length - 2);
        var back = PaintBustScene(b.Scene);
        for (int m = 0; m < moods.Length; m++)
            for (int f = 0; f < BustFrames; f++)
            {
                c.Blit(back, f * (BustW + 2), m * (BustH + 2));
                c.Blit(new BustPainter(b, moods[m], f).Paint(), f * (BustW + 2), m * (BustH + 2));
            }
        return c.ToTexture(_gd);
    }

    static float Lum(Color c) => (0.3f * c.R + 0.59f * c.G + 0.11f * c.B) / 255f;

    /// <summary>Paints one frame of a bust, layer by layer from the back: hair behind, the body and clothes, the head and face, hair in front, the hat and the glasses.</summary>
    sealed class BustPainter
    {
        const int W = BustW, H = BustH, FaceTop = 12, FaceBottom = 35, BodyTop = 37;

        // How many pixels each side of the middle, row by row: a soft face and a squarer one, and the shoulders.
        static readonly int[] SoftFace = { 6, 7, 8, 9, 9, 9, 9, 9, 9, 9, 9, 9, 9, 9, 9, 9, 8, 8, 7, 7, 6, 5, 4, 2 };
        static readonly int[] SquareFace = { 6, 7, 8, 9, 9, 9, 9, 9, 9, 9, 9, 9, 9, 9, 9, 9, 9, 8, 8, 8, 7, 6, 5, 3 };
        static readonly int[] SoftBody = { 5, 7, 10, 12, 14, 15, 16, 17, 18, 18, 18, 18, 18, 18, 18, 18, 18 };
        static readonly int[] SquareBody = { 6, 8, 11, 13, 15, 16, 17, 18, 19, 19, 19, 19, 19, 19, 19, 19, 19 };

        // The U a necklace hangs in.
        static readonly (int X, int Y)[] Necklace =
            { (15, 37), (15, 38), (16, 39), (16, 40), (17, 41), (18, 42), (19, 42), (20, 42), (21, 42), (22, 41), (23, 40), (23, 39), (24, 38), (24, 37) };

        static readonly Color White = Hex(0xF4F0EA), Inside = Hex(0x4A1E24), Tongue = Hex(0xC8606A), Gold = Hex(0xF2C14E), Blouse = Hex(0xF4F0E6);

        readonly Canvas _c = new(W, H);
        readonly BustLook _b;
        readonly Appearance _a;
        readonly bool _blink, _male;
        readonly Mood _mood;
        readonly Lips _lips;
        readonly int _glance;
        // The open mouth, which a beard grows round.
        readonly HashSet<(int X, int Y)> _mouthAt = new();
        readonly int _style;
        readonly Color _s, _sL, _sS, _sD, _h, _hL, _hS, _hD, _lash, _brow, _mouth;
        readonly ClothingDef? _hat, _top, _cloak, _glasses, _neck, _back;

        public BustPainter(BustLook b, Mood mood, int frame)
        {
            _b = b;
            _a = b.Look;
            _mood = mood;
            _blink = frame == BustBlink;
            _lips = frame switch { BustSmall => Lips.Small, BustWide => Lips.Wide, BustRound => Lips.Round, _ => Lips.Rest };
            _glance = frame == BustGlance ? 1 : 0;
            _male = !_a.Female;
            _style = Math.Clamp(_a.HairStyle, 0, Appearance.HairStyleCount - 1);
            _s = SkinTones[Math.Clamp(_a.Skin, 0, SkinTones.Length - 1)];
            _sL = Color.Lerp(_s, Color.White, 0.2f);
            _sS = _s.Mul(0.86f);
            _sD = _s.Mul(0.72f);
            _h = HairColors[Math.Clamp(_a.HairColor, 0, HairColors.Length - 1)];
            _hL = Color.Lerp(_h, Color.White, 0.3f);
            _hS = _h.Mul(0.8f);
            _hD = _h.Mul(0.6f);
            _lash = Color.Lerp(_h.Mul(0.4f), Outline, 0.65f);
            _brow = Lum(_h) > 0.6f ? _h.Mul(0.68f) : _h.Mul(0.82f);
            _mouth = Color.Lerp(_s.Mul(0.55f), Hex(0x9A3A40), 0.45f);
            _hat = b.OwnHat ?? ClothingDb.Get(_a.Hat);
            _top = b.Shirt ?? ClothingDb.Get(_a.Top);
            _cloak = ClothingDb.Get(_a.Cloak);
            _glasses = ClothingDb.Get(_a.Glasses);
            _neck = ClothingDb.Get(_a.Neck);
            _back = ClothingDb.Get(_a.Back);
        }

        static int L(int n) => 20 - n;
        static int R(int n) => 19 + n;
        int FaceN(int y) => y < FaceTop || y > FaceBottom ? -1 : (_male ? SquareFace : SoftFace)[y - FaceTop];
        int BodyN(int y) => y < BodyTop ? -1 : (_male ? SquareBody : SoftBody)[Math.Min(y - BodyTop, 16)];
        int NeckN => _male ? 5 : 4;
        bool Bald => _style is 8 or 14 or 19;
        bool HatOn => _hat != null;

        void Set(int x, int y, Color c) => _c.Set(x, y, c);
        void Blend(int x, int y, Color c, float a) => _c.Set(x, y, Color.Lerp(_c.Get(x, y), c, a));

        public Canvas Paint()
        {
            BackHair();
            BackItem(behind: true);
            CloakBehind();
            Neck();
            Torso();
            Apron();
            BackItem(behind: false);
            CloakFront();
            NeckWear();
            Head();
            Face();
            Beards();
            FrontHair();
            Hat();
            Glasses();
            _c.Outline(Outline);
            return _c;
        }

        // ───────────────────────── Body and clothes ─────────────────────────

        void Neck()
        {
            int n = NeckN;
            for (int y = 31; y < BodyTop + 8; y++)
                for (int x = L(n); x <= R(n); x++)
                    Set(x, y, y <= 36 || x >= R(n) - 1 ? _sD : _sS);
        }

        /// <summary>Cloth in the light from the upper left: the left shoulder catches it, the right side is in shade, the arms hang at the sides.</summary>
        Color Cloth(Color m, int x, int y)
        {
            int n = BodyN(y);
            if (x >= R(n) - 2) return m.Mul(0.8f);
            if (x <= L(n) + 2 && y <= 46) return Color.Lerp(m, Color.White, 0.14f);
            if (y >= 46 && (x == L(n) + 6 || x == R(n) - 6)) return m.Mul(0.82f);
            if (y >= 49 && (x == L(n) + 7 || x == R(n) - 7)) return m.Mul(0.9f);
            return m;
        }

        void Body(Color m)
        {
            for (int y = BodyTop; y < H; y++)
            {
                int n = BodyN(y);
                for (int x = L(n); x <= R(n); x++) Set(x, y, Cloth(m, x, y));
            }
        }

        bool OnBody(int x, int y) => y >= BodyTop && y < H && x >= L(BodyN(y)) && x <= R(BodyN(y));

        /// <summary>Bare skin at the neck of the clothes: row by row, how far each side of the middle.</summary>
        void Opening(int top, params int[] widths)
        {
            for (int i = 0; i < widths.Length; i++)
                for (int x = L(widths[i]); x <= R(widths[i]); x++) Set(x, top + i, x >= 21 ? _sD : _sS);
        }

        void Torso()
        {
            var m = _top != null ? Hex(_top.Main) : Hex(0x5C8F3E);
            var t = _top != null ? Hex(_top.Trim) : Hex(0xE8E0CF);
            int nk = NeckN;
            switch (_top?.Style ?? ClothingDb.Tunic)
            {
                case ClothingDb.Sweater:
                    Body(m);
                    // A knitted texture, a ribbed collar, and a band of pattern across the chest.
                    for (int y = BodyTop + 3; y < H; y++)
                        for (int x = 0; x < W; x++)
                            if (OnBody(x, y) && y % 3 == 0 && x % 2 == 0) Set(x, y, _c.Get(x, y).Mul(0.93f));
                    Opening(BodyTop, nk - 1, nk - 2);
                    for (int y = BodyTop; y <= BodyTop + 2; y++)
                    {
                        int n = nk + y - BodyTop;
                        for (int x = L(n); x <= R(n); x++)
                            if (y == BodyTop + 2 || x <= L(n - 1) || x >= R(n - 1) || (y == BodyTop + 1 && (x <= L(nk - 1) || x >= R(nk - 1))))
                                Set(x, y, x % 2 == 0 ? t : t.Mul(0.86f));
                    }
                    if (MathF.Abs(Lum(t) - Lum(m)) > 0.2f)
                        for (int x = 0; x < W; x++)
                        {
                            if (OnBody(x, 45) && x % 4 == 0) Set(x, 45, t);
                            if (OnBody(x, 46) && x % 2 == 1) Set(x, 46, t);
                            if (OnBody(x, 47) && x % 4 == 2) Set(x, 47, t);
                        }
                    break;

                case ClothingDb.Vest:
                    // A shirt (the trim colour) under the vest: collar points, sleeves at the sides.
                    Body(t);
                    for (int y = 39; y < H; y++)
                    {
                        int n = BodyN(y), gap = Math.Max(0, (46 - y) / 2);
                        for (int x = L(n) + 5; x <= R(n) - 5; x++)
                            if (x < 20 - gap || x > 19 + gap) Set(x, y, Cloth(m, x, y));
                    }
                    Opening(BodyTop, nk - 1, nk - 2, 1);
                    Collar(t);
                    var button = Lum(m) < 0.3f ? Gold : Hex(0x3A2A22);
                    Set(18, 47, button);
                    Set(18, 50, button);
                    break;

                case ClothingDb.Robe:
                    Body(m);
                    Opening(BodyTop, nk - 1, nk - 1, nk - 2, nk - 2, 2, 1);
                    // Wide lapels crossing, left over right, and a sash.
                    for (int y = BodyTop; y <= 46; y++)
                    {
                        int lx = 14 + (y - BodyTop) * 6 / 9, rx = 25 - (y - BodyTop) * 6 / 9;
                        Set(rx, y, t.Mul(0.85f));
                        Set(rx + 1, y, t.Mul(0.75f));
                        Set(lx, y, t);
                        Set(lx - 1, y, Color.Lerp(t, Color.White, 0.2f));
                    }
                    for (int x = 0; x < W; x++)
                    {
                        if (OnBody(x, 50)) Set(x, 50, t.Mul(0.9f));
                        if (OnBody(x, 51)) Set(x, 51, t.Mul(0.75f));
                    }
                    break;

                case ClothingDb.Dress:
                    Body(m);
                    Opening(BodyTop, nk + 1, nk + 2, nk + 2, nk + 1, nk - 1);
                    // Lace along the neckline, and puffed sleeves.
                    int[] scoop = { nk + 1, nk + 2, nk + 2, nk + 1, nk - 1 };
                    for (int i = 0; i < scoop.Length; i++)
                    {
                        Set(L(scoop[i]) - 1, BodyTop + i, t);
                        Set(R(scoop[i]) + 1, BodyTop + i, t);
                    }
                    for (int x = L(nk - 1); x <= R(nk - 1); x++) Set(x, BodyTop + scoop.Length, x % 2 == 0 ? t : t.Mul(0.9f));
                    Puffs(Color.Lerp(m, Color.White, 0.12f), t);
                    break;

                case ClothingDb.Jerkin:
                    Body(m);
                    Opening(BodyTop, nk - 1, nk - 2);
                    // Shoulder pieces, stitching, and laces down the front.
                    for (int y = 39; y <= 43; y++)
                    {
                        int n = BodyN(y);
                        for (int x = L(n); x <= L(n) + 4; x++) Set(x, y, Cloth(m.Mul(0.86f), x, y));
                        for (int x = R(n) - 4; x <= R(n); x++) Set(x, y, Cloth(m.Mul(0.86f), x, y));
                        Set(L(n) + 5, y, t);
                        Set(R(n) - 5, y, t);
                    }
                    for (int y = 39; y <= 48; y++)
                    {
                        Set(19, y, m.Mul(0.55f));
                        Set(20, y, m.Mul(0.55f));
                        if (y % 2 == 0)
                        {
                            Set(18, y, t);
                            Set(21, y, t);
                        }
                        else
                        {
                            Set(19, y, t);
                            Set(20, y, t);
                        }
                    }
                    break;

                case ClothingDb.Embroidered:
                    Body(m);
                    Opening(BodyTop, 2, 2, 1);
                    // A stitched band round the collar and down the front, and at the shoulders.
                    for (int x = L(nk + 2); x <= R(nk + 2); x++)
                        if (x < 18 || x > 21) Set(x, BodyTop + 1, (x % 2 == 0) ? t : m);
                    for (int y = 40; y < H; y++)
                    {
                        Set(17, y, t);
                        Set(22, y, t.Mul(0.85f));
                        Set(18, y, y % 3 == 0 ? t : m.Mul(0.95f));
                        Set(21, y, y % 3 == 1 ? t : m.Mul(0.9f));
                        Set(19, y, y % 3 == 1 ? t : m);
                        Set(20, y, y % 3 == 2 ? t : m.Mul(0.95f));
                    }
                    for (int y = 41; y <= 42; y++)
                    {
                        int n = BodyN(y);
                        for (int x = L(n) + 2; x <= L(n) + 6; x++) if ((x + y) % 2 == 0) Set(x, y, t);
                        for (int x = R(n) - 6; x <= R(n) - 2; x++) if ((x + y) % 2 == 0) Set(x, y, t.Mul(0.85f));
                    }
                    break;

                case ClothingDb.Overalls:
                    // A shirt (the trim colour) under a bib with straps and two brass buttons.
                    Body(t);
                    Opening(BodyTop, nk - 1, nk - 2, 1);
                    Collar(t);
                    for (int y = 44; y < H; y++)
                        for (int x = 12; x <= 27; x++) Set(x, y, Cloth(y == 44 ? m.Mul(0.85f) : m, x, y));
                    for (int x = 16; x <= 23; x++) { Set(x, 47, m.Mul(0.78f)); }
                    for (int y = 47; y <= 50; y++) { Set(16, y, m.Mul(0.78f)); Set(23, y, m.Mul(0.78f)); }
                    for (int y = 39; y <= 44; y++)
                    {
                        int lx = 9 + (y - 39) * 3 / 5, rx = 30 - (y - 39) * 3 / 5;
                        Set(lx, y, m);
                        Set(lx + 1, y, m.Mul(0.9f));
                        Set(rx, y, m.Mul(0.8f));
                        Set(rx - 1, y, m.Mul(0.75f));
                    }
                    Set(13, 44, Gold);
                    Set(26, 44, Gold);
                    break;

                case ClothingDb.Apron:
                    // A shirt (the trim colour) with the sleeves rolled, and the apron over it: straps, a hem, and two pockets of different sizes.
                    Body(t);
                    Opening(BodyTop, nk - 1, nk - 2, 1);
                    Collar(t);
                    for (int y = 42; y < H; y++)
                    {
                        int wide = y < 45 ? 8 : 9 + (y - 45) / 2;
                        for (int x = 20 - wide; x <= 19 + wide; x++)
                            if (OnBody(x, y)) Set(x, y, y == 42 ? m.Mul(0.86f) : Cloth(m, x, y));
                    }
                    for (int y = 38; y <= 42; y++)
                    {
                        int lx = 11 + (y - 38) / 3, rx = 28 - (y - 38) / 3;
                        Set(lx, y, m);
                        Set(lx + 1, y, m.Mul(0.9f));
                        Set(rx, y, m.Mul(0.82f));
                        Set(rx - 1, y, m.Mul(0.78f));
                    }
                    void Pocket(int x0, int x1, int y0)
                    {
                        for (int x = x0; x <= x1; x++) Set(x, y0, m.Mul(0.72f));
                        for (int y = y0; y < H; y++) { Set(x0, y, m.Mul(0.8f)); Set(x1, y, m.Mul(0.74f)); }
                    }
                    Pocket(11, 18, 48);
                    Pocket(22, 27, 49);
                    // A dusting of flour.
                    foreach (var (x, y) in new[] { (15, 45), (17, 46), (24, 45), (21, 44), (13, 47) }) Set(x, y, Color.White);
                    break;

                case ClothingDb.StarMail:
                {
                    // Pale plates off a fallen star, layered at the shoulders, and the star itself on the chest.
                    Body(m);
                    for (int y = BodyTop; y < H; y++)
                        for (int x = 0; x < W; x++)
                            if (OnBody(x, y) && (y + (Math.Abs(x * 2 - 39) / 2) / 3) % 4 == 0) Set(x, y, _c.Get(x, y).Mul(0.86f));
                    for (int y = 39; y <= 46; y++)
                    {
                        int n = BodyN(y);
                        for (int k = 0; k <= 6 - (y - 39) / 3; k++)
                        {
                            bool rim = (y - 39) % 3 == 2;
                            Set(L(n) + k, y, rim ? m.Mul(0.66f) : Color.Lerp(m, Color.White, 0.42f - k * 0.04f));
                            Set(R(n) - k, y, rim ? m.Mul(0.56f) : Color.Lerp(m, Color.White, 0.12f));
                        }
                    }
                    for (int x = L(nk + 1); x <= R(nk + 1); x++) { Set(x, BodyTop, t.Mul(0.8f)); Set(x, BodyTop + 1, t); }
                    float cx = 19.5f, cy = 46.5f;
                    for (int y = 40; y < H; y++)
                        for (int x = 12; x <= 27; x++)
                        {
                            // An eight-pointed star: long arms up, down and across, short ones between.
                            float dx = MathF.Abs(x - cx), dy = MathF.Abs(y - cy);
                            bool arm = dx * 3.2f + dy < 6.2f || dy * 3.2f + dx < 6.8f, between = dx + dy < 5.2f && MathF.Abs(dx - dy) < 1.2f;
                            if (arm || between) Set(x, y, dx + dy < 2.2f ? Color.White : x < cx ? Color.Lerp(t, Color.White, 0.35f) : t);
                        }
                    break;
                }

                case ClothingDb.Bodice:
                    // A white blouse with puffed sleeves under a laced bodice.
                    Body(t);
                    Opening(BodyTop, nk + 1, nk + 1, nk, nk - 1);
                    for (int x = L(nk); x <= R(nk); x++) Set(x, 41, x % 2 == 0 ? t : t.Mul(0.9f));
                    Puffs(t, t.Mul(0.85f));
                    for (int y = 43; y < H; y++)
                    {
                        int n = BodyN(y), dip = y == 43 ? 3 : 0;
                        for (int x = L(n) + 6; x <= R(n) - 6; x++)
                            if (y > 43 || Math.Abs(x * 2 - 39) > dip * 4) Set(x, y, Cloth(m, x, y));
                    }
                    for (int y = 44; y < H; y += 2)
                    {
                        Set(18, y, t);
                        Set(21, y, t);
                        Set(19, y + 1, t.Mul(0.9f));
                        Set(20, y + 1, t.Mul(0.9f));
                    }
                    break;

                default:
                    // A tunic: a laced V at the neck, edged in the trim colour.
                    Body(m);
                    int[] v = { nk - 1, nk - 1, nk - 2, nk - 2, 2, 1, 1, 0 };
                    Opening(BodyTop, v);
                    for (int i = 0; i < v.Length; i++)
                    {
                        Set(L(v[i]) - 1, BodyTop + i, t);
                        Set(R(v[i]) + 1, BodyTop + i, t.Mul(0.85f));
                    }
                    for (int x = L(v[3]); x <= R(v[3]); x++) Set(x, BodyTop + 3, t.Mul(0.9f));
                    break;
            }
        }

        /// <summary>Shirt collar points either side of the neck.</summary>
        void Collar(Color t)
        {
            var c = Color.Lerp(t, Color.White, 0.25f);
            int nk = NeckN;
            for (int i = 0; i < 3; i++)
            {
                Set(L(nk) + i, BodyTop + i, c);
                Set(L(nk) + i + 1, BodyTop + i, c);
                Set(R(nk) - i, BodyTop + i, t.Mul(0.9f));
                Set(R(nk) - i - 1, BodyTop + i, t.Mul(0.9f));
            }
        }

        /// <summary>Puffed sleeves at the shoulders.</summary>
        void Puffs(Color m, Color edge)
        {
            for (int y = 39; y <= 47; y++)
                for (int x = 0; x < W; x++)
                {
                    if (!OnBody(x, y)) continue;
                    float dl = ((x - 6.5f) / 6.5f) * ((x - 6.5f) / 6.5f) + ((y - 43f) / 4.5f) * ((y - 43f) / 4.5f);
                    float dr = ((x - 32.5f) / 6.5f) * ((x - 32.5f) / 6.5f) + ((y - 43f) / 4.5f) * ((y - 43f) / 4.5f);
                    if (dl <= 1) Set(x, y, y >= 46 ? edge : y <= 40 ? Color.Lerp(m, Color.White, 0.2f) : m);
                    else if (dr <= 1) Set(x, y, y >= 46 ? edge.Mul(0.85f) : m.Mul(0.86f));
                }
        }

        void Apron()
        {
            if (_b.Suspenders != 0)
            {
                // Braces over the shirt, with brass buttons.
                var br = Hex(_b.Suspenders);
                for (int y = 39; y < H; y++)
                {
                    int lx = y < 42 ? 13 + (42 - y) / 2 : 13, rx = 39 - lx;
                    Set(lx - 1, y, br);
                    Set(lx, y, br.Mul(0.85f));
                    Set(rx, y, br.Mul(0.8f));
                    Set(rx + 1, y, br.Mul(0.7f));
                }
                Set(12, 50, Gold);
                Set(27, 50, Gold.Mul(0.85f));
            }
            if (_b.Apron == 0) return;
            var a = _b.Apron switch { 1 => Hex(0xF2EEE4), 2 => Hex(0xF0ECE2), _ => Hex(0x6A4A32) };
            int top = _b.Apron == 3 ? 42 : 43, half = _b.Apron == 3 ? 9 : 7;
            for (int y = top; y < H; y++)
                for (int x = L(half); x <= R(half); x++)
                {
                    var c = Cloth(a, x, y);
                    if (_b.Apron == 2 && (x - L(half)) % 3 == 1) c = Cloth(Hex(0x3E5A9A), x, y);
                    if (_b.Apron == 3 && (x == L(half) + 1 || x == R(half) - 1) && y % 2 == 0) c = Hex(0xC9922E);
                    Set(x, y, c);
                }
            // The strap round the neck, and a pocket.
            var strap = _b.Apron == 3 ? Hex(0x4A3222) : a.Mul(0.9f);
            for (int y = BodyTop; y < top; y++)
            {
                Set(L(NeckN) - (y - BodyTop) / 3, y, strap);
                Set(R(NeckN) + (y - BodyTop) / 3, y, strap.Mul(0.85f));
            }
            for (int x = 17; x <= 22; x++) Set(x, 48, a.Mul(0.8f));
            if (_b.Apron == 1)
            {
                Blend(14, 46, Hex(0xE8DCC0), 0.8f);
                Blend(23, 51, Hex(0xE8DCC0), 0.8f);
            }
        }

        // ───────────────────────── What's worn on the back ─────────────────────────

        void BackItem(bool behind)
        {
            if (_back is not { } bk) return;
            var m = Hex(bk.Main);
            var t = Hex(bk.Trim);
            switch (bk.Style)
            {
                case ClothingDb.Rucksack:
                case ClothingDb.Basket:
                    if (behind)
                    {
                        bool basket = bk.Style == ClothingDb.Basket;
                        int top = basket ? 31 : 34;
                        for (int y = top; y <= 42; y++)
                            for (int x = basket ? 6 : 8; x <= (basket ? 33 : 31); x++)
                            {
                                if (y == top && (x < 10 || x > 29)) continue;
                                var c = basket ? ((x + y) % 2 == 0 ? m : t) : (x > 24 ? m.Mul(0.82f) : m);
                                if (y == top + 1 && basket) c = t.Mul(0.8f);
                                Set(x, y, c);
                            }
                        return;
                    }
                    for (int y = 39; y < H; y++)
                    {
                        Set(10, y, t);
                        Set(11, y, t.Mul(0.85f));
                        Set(28, y, t.Mul(0.85f));
                        Set(29, y, t.Mul(0.7f));
                    }
                    Set(10, 47, Gold);
                    Set(28, 47, Gold.Mul(0.8f));
                    break;

                case ClothingDb.Bedroll:
                    if (!behind) return;
                    for (int y = 33; y <= 39; y++)
                        for (int x = 3; x <= 36; x++)
                            Set(x, y, y == 33 ? Color.Lerp(m, Color.White, 0.2f) : y >= 38 ? m.Mul(0.72f) : x % 6 == 0 ? m.Mul(0.86f) : m);
                    for (int y = 33; y <= 39; y++)
                    {
                        Set(10, y, t);
                        Set(29, y, t.Mul(0.85f));
                        Set(3, y, m.Mul(0.65f));
                        Set(36, y, m.Mul(0.6f));
                    }
                    break;

                case ClothingDb.Quiver:
                    if (behind)
                    {
                        for (int y = 31; y <= 42; y++)
                            for (int x = 29 + (42 - y) / 4; x <= 33 + (42 - y) / 4; x++) Set(x, y, x == 29 + (42 - y) / 4 ? m.Mul(1.1f) : m.Mul(0.85f));
                        for (int i = 0; i < 3; i++)
                        {
                            int ax = 31 + i * 2;
                            for (int y = 22 + i; y <= 31; y++) Set(ax + (31 - y) / 5, y, Hex(0x8A6A3A));
                            for (int y = 22 + i; y <= 24 + i; y++)
                            {
                                Set(ax + (31 - y) / 5 - 1, y, t);
                                Set(ax + (31 - y) / 5 + 1, y, t.Mul(0.85f));
                            }
                        }
                        return;
                    }
                    Strap(31, 39, 8, 53, m);
                    break;

                case ClothingDb.Satchel:
                    if (!behind) Strap(29, 39, 9, 53, m);
                    break;

                case ClothingDb.Lute:
                    if (behind)
                    {
                        for (int y = 26; y <= 42; y++) { Set(5 - (42 - y) / 6, y, m); Set(6 - (42 - y) / 6, y, m.Mul(0.8f)); }
                        for (int y = 22; y <= 26; y++) { Set(2 + (y - 22) / 3, y, t); Set(3 + (y - 22) / 3, y, t.Mul(0.8f)); }
                        Set(1, 23, Gold);
                        Set(4, 24, Gold);
                        return;
                    }
                    Strap(10, 39, 31, 53, t);
                    break;

                case ClothingDb.Wings:
                    if (!behind) return;
                    var wing = m.Alpha(0.75f);
                    _c.Poly(wing, new Vector2(12, 42), new Vector2(3, 24), new Vector2(0, 26), new Vector2(0, 36), new Vector2(7, 44));
                    _c.Poly(wing, new Vector2(28, 42), new Vector2(37, 24), new Vector2(40, 26), new Vector2(40, 36), new Vector2(33, 44));
                    _c.Line(10, 41, 3, 27, t.Alpha(0.9f));
                    _c.Line(29, 41, 36, 27, t.Alpha(0.9f));
                    break;
            }
        }

        void Strap(int x0, int y0, int x1, int y1, Color c)
        {
            _c.Line(x0, y0, x1, y1, c, 2);
            _c.Line(x0 + 1, y0, x1 + 1, y1, c.Mul(0.8f));
        }

        // ───────────────────────── Cloaks and capes ─────────────────────────

        void CloakBehind()
        {
            if (_cloak is not { } ck) return;
            var m = Hex(ck.Main);
            var t = Hex(ck.Trim);
            switch (ck.Style)
            {
                case ClothingDb.HoodedCape:
                    // The hood down, lying behind the neck.
                    for (int y = 29; y <= 41; y++)
                        for (int x = 8; x <= 31; x++)
                        {
                            float dx = (x + 0.5f - 20) / 12f, dy = (y + 0.5f - 41f) / 12f;
                            if (dx * dx + dy * dy <= 1) Set(x, y, dy < -0.7f ? Color.Lerp(m, Color.White, 0.12f) : x > 24 ? m.Mul(0.8f) : m);
                        }
                    for (int x = 13; x <= 26; x++) Set(x, 31, t.Mul(0.8f));
                    break;
                case ClothingDb.LongCape:
                case ClothingDb.NightCape:
                case ClothingDb.FurMantle:
                    // A high collar standing up behind the neck.
                    for (int y = 30; y <= 38; y++)
                        for (int x = 11; x <= 28; x++)
                            Set(x, y, y == 30 ? Color.Lerp(m, Color.White, 0.15f) : x is > 13 and < 26 ? t.Mul(0.75f) : m);
                    break;
                case ClothingDb.Cloak:
                    for (int y = 34; y <= 38; y++)
                        for (int x = 12; x <= 27; x++) Set(x, y, x is > 13 and < 26 ? t : m);
                    break;
            }
        }

        void CloakFront()
        {
            if (_cloak is not { } ck) return;
            var m = Hex(ck.Main);
            var t = Hex(ck.Trim);
            bool shortCape = ck.Style == ClothingDb.ShortCape, fur = ck.Style == ClothingDb.FurMantle, torn = ck.Style == ClothingDb.Tattered;
            int bottom = shortCape ? 47 : H - 1;
            for (int y = BodyTop + 1; y <= bottom; y++)
            {
                int n = BodyN(y);
                int edge = Math.Max(9, 16 - (y - BodyTop - 1) * 3 / 2);   // it hangs open down the front
                for (int x = L(n); x <= R(n); x++)
                {
                    bool left = x <= edge, right = x >= 39 - edge;
                    if (!left && !right) continue;
                    if (torn && y > H - 6 && (x * 7 + y) % 5 < 2) continue;
                    if (shortCape && y == bottom) { Set(x, y, t); continue; }
                    bool inner = x == edge || x == 39 - edge;
                    Set(x, y, inner ? t : Cloth(m, x, y));
                }
            }
            if (fur)
            {
                // A thick fur collar over the shoulders (spotted ermine when it's white).
                for (int y = BodyTop; y <= 44; y++)
                {
                    int n = BodyN(y);
                    for (int x = L(n); x <= R(n); x++)
                    {
                        if (y <= 40 && x > 15 && x < 24) continue;
                        if (y == 44 && (x % 3 == 0)) continue;
                        var c = (x + y * 3) % 5 == 0 ? t.Mul(0.88f) : t;
                        if (Lum(t) > 0.8f && (x * 3 + y * 5) % 11 == 0) c = Hex(0x2A2428);
                        Set(x, y, x >= R(n) - 2 ? c.Mul(0.85f) : c);
                    }
                }
            }
            else if (!shortCape && !torn)
            {
                if (ck.Style == ClothingDb.NightCape)
                    // The stars in it, each with a bit of light round it.
                    foreach (var (sx, sy) in new[] { (7, 45), (4, 52), (9, 56), (33, 44), (36, 50), (31, 54), (34, 58), (6, 60) })
                        if (sy < H - 1)
                        {
                            Set(sx, sy, t);
                            foreach (var (ox, oy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) }) if ((sx + sy) % 2 == 0) Set(sx + ox, sy + oy, Color.Lerp(m, t, 0.4f));
                        }
                // A clasp at the throat.
                Set(15, BodyTop + 2, Gold);
                Set(24, BodyTop + 2, Gold.Mul(0.85f));
                for (int x = 16; x <= 23; x++) if (x % 2 == 0) Set(x, BodyTop + 3, Gold.Mul(0.9f));
            }
        }

        // ───────────────────────── At the neck ─────────────────────────

        void NeckWear()
        {
            if (_neck is not { } nw) return;
            var m = Hex(nw.Main);
            var t = Hex(nw.Trim);
            var light = Color.Lerp(m, Color.White, 0.35f);
            switch (nw.Style)
            {
                case ClothingDb.Scarf:
                    bool stripes = nw.Id.Contains("striped");
                    for (int y = 33; y <= 39; y++)
                    {
                        int n = NeckN + 2 + (y > 35 ? 1 : 0) - (y == 33 ? 1 : 0);
                        for (int x = L(n); x <= R(n); x++)
                        {
                            var c = stripes && y % 2 == 0 ? t : m;
                            if (y == 33 || x == L(n)) c = Color.Lerp(c, Color.White, 0.18f);
                            if (x >= R(n) - 1 || y == 39) c = c.Mul(0.78f);
                            if ((x + y) % 5 == 0) c = c.Mul(0.9f);
                            Set(x, y, c);
                        }
                    }
                    for (int y = 40; y <= 49; y++)
                        for (int x = 21; x <= 24; x++)
                        {
                            if (y == 49 && x % 2 == 1) continue;   // a fringe at the end
                            Set(x, y, y == 49 ? t : stripes && y % 3 == 0 ? t : x == 24 ? m.Mul(0.75f) : m);
                        }
                    break;
                case ClothingDb.Torc:
                    for (int x = L(NeckN); x <= R(NeckN); x++)
                    {
                        if (x is 19 or 20) continue;
                        Set(x, 36, x < 20 ? light : m);
                        Set(x, 37, m.Mul(0.75f));
                    }
                    Set(18, 36, t);
                    Set(21, 36, t);
                    break;
                case ClothingDb.Pearls:
                case ClothingDb.Beads:
                    for (int i = 0; i < Necklace.Length; i++)
                    {
                        var (x, y) = Necklace[i];
                        Set(x, y, nw.Style == ClothingDb.Pearls ? (i % 2 == 0 ? light : m) : (i % 2 == 0 ? m : t));
                    }
                    break;
                default:
                    // A chain, with a pendant, an amulet or a locket hanging from it.
                    for (int i = 0; i < Necklace.Length; i++)
                    {
                        var (x, y) = Necklace[i];
                        Set(x, y, i % 2 == 0 ? m : light);
                    }
                    switch (nw.Style)
                    {
                        case ClothingDb.Pendant:
                            Set(19, 43, Color.Lerp(t, Color.White, 0.4f));
                            Set(20, 43, t);
                            Set(19, 44, t);
                            Set(20, 44, t.Mul(0.7f));
                            break;
                        case ClothingDb.Amulet:
                            for (int y = 43; y <= 46; y++)
                                for (int x = 18; x <= 21; x++)
                                {
                                    bool corner = (x is 18 or 21) && (y is 43 or 46);
                                    if (corner) continue;
                                    bool middle = x is 19 or 20 && y is 44 or 45;
                                    Set(x, y, middle ? (x == 19 && y == 44 ? Color.Lerp(t, Color.White, 0.4f) : t) : (x < 20 ? light : m.Mul(0.8f)));
                                }
                            break;
                        case ClothingDb.Locket:
                            Set(19, 43, light);
                            Set(20, 43, m);
                            Set(19, 44, m);
                            Set(20, 44, m.Mul(0.75f));
                            Set(19, 45, m.Mul(0.8f));
                            Set(20, 45, m.Mul(0.7f));
                            break;
                    }
                    break;
            }
        }

        // ───────────────────────── The head ─────────────────────────

        Color HairTone(float dx, float dy)
        {
            float l = -(dx * 0.55f + dy * 0.75f);
            return l > 0.48f ? _hL : l < -0.55f ? _hD : l < -0.12f ? _hS : _h;
        }

        Color Strand(int x, int y, Color c) => (x * 3 + y) % 7 == 0 && c != _hL ? Color.Lerp(c, _hD, 0.4f) : c;

        /// <summary>An oval of hair, lit from the upper left, with strands through it.</summary>
        void HairBlob(float cx, float cy, float rx, float ry, int maxY = 99, Func<int, int, bool>? skip = null)
        {
            for (int y = (int)MathF.Floor(cy - ry); y <= (int)MathF.Ceiling(cy + ry); y++)
            {
                if (y > maxY) break;
                for (int x = (int)MathF.Floor(cx - rx); x <= (int)MathF.Ceiling(cx + rx); x++)
                {
                    float dx = (x + 0.5f - cx) / rx, dy = (y + 0.5f - cy) / ry;
                    if (dx * dx + dy * dy > 1f || skip?.Invoke(x, y) == true) continue;
                    Set(x, y, Strand(x, y, HairTone(dx, dy)));
                }
            }
        }

        /// <summary>A lock of hair falling past the face, tapering at the end.</summary>
        void Lock(int x0, int x1, int y0, int y1, bool left, int wave = 0)
        {
            for (int y = y0; y <= y1; y++)
            {
                int taper = Math.Max(0, y - (y1 - 3));
                int shift = wave == 0 ? 0 : (int)MathF.Round(MathF.Sin(y * 0.55f) * wave);
                int a = x0 + shift + (left ? taper : 0), b = x1 + shift - (left ? 0 : taper);
                for (int x = a; x <= b; x++)
                {
                    var c = _h;
                    if (x == a) c = left ? _hS : _hD;
                    else if (x == b) c = left ? _hD : _hS;
                    else if (x == a + 1 && left && y < y0 + 14) c = _hL;
                    else if (x == b - 1 && !left && y < y0 + 10) c = Color.Lerp(_h, _hL, 0.5f);
                    if ((x + y * 2) % 9 == 0) c = Color.Lerp(c, _hD, 0.35f);
                    Set(x, y, c);
                }
            }
        }

        /// <summary>A plait: three strands crossing, tied off at the end.</summary>
        void Braid(int x0, int y0, int y1)
        {
            for (int y = y0; y <= y1; y++)
            {
                int k = (y - y0) % 3;
                Color[] row = k switch
                {
                    0 => new[] { _hS, _hL, _h, _hS },
                    1 => new[] { _hS, _h, _hL, _hS },
                    _ => new[] { _hD, _hS, _hS, _hD },
                };
                for (int i = 0; i < 4; i++) Set(x0 + i, y, row[i]);
            }
            var ribbon = Hex(0xC0392B);
            Set(x0, y1 + 1, ribbon);
            Set(x0 + 1, y1 + 1, ribbon);
            Set(x0 + 2, y1 + 1, ribbon.Mul(0.8f));
            Set(x0 + 3, y1 + 1, ribbon.Mul(0.8f));
            Set(x0 + 1, y1 + 2, _h);
            Set(x0 + 2, y1 + 2, _hS);
            Set(x0 + 1, y1 + 3, _hS);
        }

        /// <summary>Hair that hangs behind the shoulders and neck.</summary>
        void BackHair()
        {
            switch (_style)
            {
                case 1: // long
                case 11: // wavy
                    HairBlob(19.5f, 30, 11.5f, 12, 44);
                    break;
                case 12: // very long
                    HairBlob(19.5f, 34, 13, 20, H);
                    break;
                case 7: // bob
                    HairBlob(19.5f, 26, 11, 8, 33);
                    break;
                case 2: // ponytail, swinging out behind on one side
                    if (!HatHides(_hat, 2)) HairBlob(31.5f, 25, 3, 11);
                    else HairBlob(31.5f, 27, 2.5f, 8);
                    break;
                case 13: // afro
                    HairBlob(19.5f, 15, 15.5f, 13.5f);
                    break;
                case 6: // curly
                    HairBlob(19.5f, 21, 13, 13, 33);
                    break;
            }
        }

        static bool HatHides(ClothingDef? hat, int what) => hat != null && hat.Style is not (ClothingDb.Circlet or ClothingDb.Wreath or ClothingDb.Crown);

        void Head()
        {
            if (Bald)
            {
                // A bare head: the skull, lit from the upper left; buzzed or shaved hair over it.
                for (int y = 6; y <= 24; y++)
                    for (int x = 8; x <= 31; x++)
                    {
                        float dx = (x + 0.5f - 19.5f) / 10.5f, dy = (y + 0.5f - 17.5f) / 11f;
                        if (dx * dx + dy * dy > 1) continue;
                        float l = -(dx * 0.55f + dy * 0.75f);
                        var c = l > 0.55f ? _sL : l < -0.2f ? _sS : _s;
                        if (_style == 14 && y <= 18) c = Color.Lerp(c, _h, (x + y) % 2 == 0 ? 0.6f : 0.45f);
                        if (_style == 8 && y <= 18 && (x < 16 || x > 23)) c = Color.Lerp(c, _h, (x + y) % 2 == 0 ? 0.32f : 0.22f);
                        Set(x, y, c);
                    }
            }
            else
            {
                float rx = _style is 3 or 15 ? 10.5f : _style == 6 ? 12.5f : 11f, ry = _style == 6 ? 11.5f : 10.5f;
                int bottom = _style switch { 1 or 11 or 12 or 5 or 10 or 18 => 22, 7 => 24, 6 => 28, 16 => 21, _ => 20 };
                HairBlob(19.5f, 17, rx, ry, bottom);
            }

            // The face, shaded: light on the left of the brow and cheek, shadow down the right and under the jaw.
            for (int y = FaceTop; y <= FaceBottom; y++)
            {
                int n = FaceN(y);
                for (int x = L(n); x <= R(n); x++)
                {
                    var c = _s;
                    if (x >= R(n) - 1) c = x == R(n) ? _sD : _sS;
                    else if (y >= 31 && x == L(n)) c = _sS;
                    else if ((y is 13 or 14 && x >= L(n) + 2 && x <= L(n) + 5) || (y is >= 20 and <= 26 && x == L(n) + 1)) c = _sL;
                    if (y == FaceBottom) c = _sS;
                    Set(x, y, c);
                }
            }
            // Ears.
            foreach (var (x, y) in new[] { (10, 20), (9, 21), (10, 21), (9, 22), (10, 22), (9, 23), (10, 23), (9, 24), (10, 24), (10, 25) })
            {
                Set(x, y, x == 10 && y is 22 or 23 ? _sS : _s);
                Set(39 - x, y, x == 10 && y is 22 or 23 ? _sD : _sS);
            }
        }

        // ───────────────────────── The face ─────────────────────────

        void Face()
        {
            AgeLines();
            Brows();
            if (_a.ShadowShown > 0)
            {
                var sh = ShadowColors[_a.ShadowShown];
                for (int x = 14; x <= 17; x++)
                {
                    Blend(x, 20, sh, 0.7f);
                    Blend(39 - x, 20, sh, 0.7f);
                }
            }
            Eye(14, true);
            Eye(22, false);
            Nose();
            Cheeks();
            Mouth();
            Marks();
        }

        /// <summary>The years, under everything else.</summary>
        void AgeLines()
        {
            if (_b.Age >= 1)
            {
                Set(17, 28, _sS);
                Set(22, 28, _sS);
            }
            if (_b.Age < 2) return;
            Set(12, 23, _sS);
            Set(27, 23, _sD);
            Set(15, 25, _sS);
            Set(16, 25, _sS);
            Set(23, 25, _sS);
            Set(24, 25, _sS);
            Set(16, 29, _sS);
            Set(23, 29, _sS);
            for (int x = 15; x <= 24; x++) if (x is not 19 and not 20) Set(x, 16, _sS);
        }

        /// <summary>
        /// Eyebrows: arched, thicker on a man, bushy and pale when old. They do half the work of a mood: up when
        /// surprised or pleased, drawn down to the nose when cross, up in the middle when sad.
        /// </summary>
        void Brows()
        {
            var brow = _b.Age >= 2 && Lum(_h) > 0.6f ? Color.Lerp(_h, Color.White, 0.2f) : _brow;
            // How far the outer and the inner end move, for the left brow and the right one.
            var (lo, li, ro, ri) = _mood switch
            {
                Mood.Happy => (0, -1, 0, -1),
                Mood.Laugh => (0, -1, 0, -1),
                Mood.Sad => (1, -2, 1, -2),
                Mood.Surprised => (-1, -2, -1, -2),
                Mood.Cross => (-1, 3, -1, 3),
                Mood.Shy => (0, -2, 0, -2),
                Mood.Thinking => (-1, -2, 2, 2),
                Mood.Sleepy => (1, 1, 1, 1),
                Mood.Wink => (-1, -2, 2, 1),
                _ => (0, 0, 0, 0),
            };
            bool thick = _male || _b.Age >= 2;
            for (int i = 0; i < 5; i++)
            {
                // From the outer tip (which hangs a pixel lower) in toward the nose.
                int Row(int outer, int inner) => (i == 0 ? 19 : 18) + (int)MathF.Round(outer + (inner - outer) * i / 4f);
                int ly = Row(lo, li), ry = Row(ro, ri);
                Set(13 + i, ly, brow);
                Set(26 - i, ry, brow);
                if (thick && i is 1 or 2 && _mood != Mood.Surprised)
                {
                    Set(13 + i, ly + 1, brow.Mul(0.9f));
                    Set(26 - i, ry + 1, brow.Mul(0.9f));
                }
            }
            if (_b.Age >= 2)
            {
                Set(13, 18 + lo, brow);
                Set(26, 18 + ro, brow);
            }
            // The crease between them.
            if (_mood == Mood.Cross)
            {
                Set(19, 19, _sD);
                Set(20, 19, _sD);
                Set(19, 20, _sS);
                Set(20, 20, _sS);
            }
        }

        /// <summary>
        /// An eye four pixels wide from x and three tall under its lid: whites either side of the iris, the pupil in the
        /// middle of it, and a highlight up and to the left.
        /// </summary>
        void Eye(int x, bool left)
        {
            var iris = EyeColors[Math.Clamp(_a.Eyes, 0, EyeColors.Length - 1)];
            var deep = iris.Mul(0.42f);
            var shade = Color.Lerp(White, _sS, 0.45f);
            // Along the eye from the outer corner (0) to the inner one (3).
            int At(int i) => left ? x + i : x + 3 - i;
            void Lid(int y, int i0 = 0, int i1 = 3)
            {
                for (int i = i0; i <= i1; i++) Set(At(i), y, _lash);
            }
            // The lashes flick up at the outer corner.
            void Lashes(int y)
            {
                if (_male) return;
                Set(At(-1), y, _lash);
                Set(At(-1), y - 1, _lash);
            }
            void Smiling(int y)
            {
                Set(x, y + 1, _lash);
                Set(x + 1, y, _lash);
                Set(x + 2, y, _lash);
                Set(x + 3, y + 1, _lash);
                if (!_male) Set(At(-1), y, _lash);
            }
            // Laughing, winking: a shut eye that smiles.
            if (_mood == Mood.Laugh && _glance == 0 || _mood == Mood.Wink && !left || _mood == Mood.Happy && _blink)
            {
                Smiling(22);
                return;
            }
            if (_blink)
            {
                Lid(23);
                Set(At(0), 24, _lash);
                Lashes(23);
                return;
            }
            // Where the iris sits: in the middle, or looking to one side.
            int look = _glance != 0 ? 1 : _mood switch { Mood.Thinking => 1, Mood.Shy => -1, _ => 0 };
            int a = x + 1 + look;
            // A row of the eye: its top, its middle or its foot.
            void Row(int y, int part)
            {
                for (int i = x; i <= x + 3; i++) Set(i, y, part == 2 ? shade : White);
                Set(a, y, part switch { 0 => Color.Lerp(iris, Color.White, 0.72f), 1 => deep, _ => iris });
                Set(a + 1, y, part switch { 0 => deep, 1 => Color.Lerp(deep, Outline, 0.5f), _ => Color.Lerp(iris, Color.White, 0.18f) });
            }
            switch (_mood)
            {
                case Mood.Surprised:
                    // Wide open, the white showing all round.
                    Lid(20);
                    for (int i = 0; i < 4; i++) Set(x + i, 21, White);
                    Row(22, 0);
                    Row(23, 1);
                    for (int i = 0; i < 4; i++) Set(x + i, 24, White);
                    for (int i = 1; i < 3; i++) Set(x + i, 25, shade);
                    Lashes(20);
                    break;
                case Mood.Sleepy:
                    for (int y = 21; y <= 22; y++) for (int i = 0; i < 4; i++) Set(x + i, y, _sS);
                    Lid(23);
                    Row(24, 2);
                    Lashes(23);
                    break;
                case Mood.Shy:
                    // Looking down and away.
                    for (int i = 0; i < 4; i++) Set(x + i, 21, _sS);
                    Lid(22);
                    for (int i = 0; i < 4; i++) Set(x + i, 23, White);
                    Row(24, 1);
                    Set(a, 23, iris);
                    Set(a + 1, 23, iris);
                    Lashes(22);
                    break;
                case Mood.Cross:
                    // The lid comes down toward the nose.
                    Row(22, 0);
                    Row(23, 1);
                    Row(24, 2);
                    Set(At(0), 21, _lash);
                    Set(At(1), 21, _lash);
                    Set(At(1), 22, _lash);
                    Set(At(2), 22, _lash);
                    Set(At(3), 22, _lash);
                    Set(At(3), 23, _lash);
                    Lashes(21);
                    break;
                case Mood.Sad:
                    // The lid hangs at the outer corner, and the eye is wet.
                    Row(22, 0);
                    Row(23, 1);
                    Row(24, 2);
                    Set(At(3), 20, _lash);
                    Set(At(2), 21, _lash);
                    Set(At(1), 21, _lash);
                    Set(At(0), 22, _lash);
                    Set(At(3), 21, White);
                    Set(a, 24, Color.Lerp(iris, Color.White, 0.6f));
                    Set(a + 1, 24, Color.Lerp(iris, Color.White, 0.4f));
                    for (int i = 0; i < 4; i++) Blend(x + i, 25, Hex(0xBFE0F2), 0.4f);
                    Lashes(23);
                    break;
                case Mood.Thinking when !left:
                    // One eye narrowed at the thought.
                    for (int i = 0; i < 4; i++) Set(x + i, 21, _sS);
                    Lid(22);
                    Row(23, 1);
                    Row(24, 2);
                    Lashes(22);
                    break;
                case Mood.Happy or Mood.Wink:
                    // A pleased eye creases from below.
                    Lid(21);
                    Row(22, 0);
                    Row(23, 1);
                    for (int i = 0; i < 4; i++) Set(x + i, 24, i is 0 or 3 ? _sD : _sS);
                    Lashes(21);
                    break;
                default:
                    Lid(21);
                    Row(22, 0);
                    Row(23, 1);
                    Row(24, 2);
                    Lashes(21);
                    break;
            }
        }

        /// <summary>The nose: shadow down its right side and under it, a glint on the tip.</summary>
        void Nose()
        {
            if (_b.Hooked)
            {
                for (int y = 23; y <= 27; y++)
                {
                    Set(19, y, _sL);
                    Set(20, y, _sS);
                }
                Set(21, 26, _sS);
                for (int x = 18; x <= 21; x++) Set(x, 28, x == 18 ? _s : x == 21 ? _sD : _sS);
                Set(19, 29, _sD);
                Set(20, 29, _sD);
                Set(21, 29, _sD);
                // A wart on the chin.
                Set(21, 33, Hex(0x8A7A5A));
                Set(22, 33, Hex(0x6E6048));
                Set(21, 32, Hex(0xA89878));
                return;
            }
            Set(20, 25, _sS);
            Set(20, 26, _sS);
            Set(18, 26, _sL);
            Set(19, 27, _sS);
            Set(20, 27, _sD);
            if (_male || _b.Age >= 1)
            {
                Set(18, 27, _sS);
                Set(21, 27, _sS);
                Set(20, 24, _sS);
            }
        }

        /// <summary>Cheeks: blush, rosy from the wind, going pink with pleasure or shyness; freckles, a beauty mark.</summary>
        void Cheeks()
        {
            if (_a.BlushShown > 0 || _b.Rosy)
            {
                var bl = _a.BlushShown > 0 ? BlushColors[_a.BlushShown] : Hex(0xE0705E);
                float k = _a.BlushShown > 0 ? 0.55f : 0.42f;
                foreach (var (x, y) in new[] { (14, 27), (15, 27), (24, 27), (25, 27), (14, 28), (25, 28) })
                    Blend(x, y, bl, y == 28 ? k * 0.6f : k);
            }
            float glow = _mood switch { Mood.Shy => 0.55f, Mood.Laugh => 0.4f, Mood.Happy => 0.3f, _ => 0 };
            if (glow > 0)
                foreach (var (x, y) in new[] { (13, 26), (14, 26), (15, 26), (13, 27), (14, 27), (15, 27), (16, 27), (14, 28), (15, 28) })
                {
                    Blend(x, y, Hex(0xE8685E), glow);
                    Blend(39 - x, y, Hex(0xE8685E), glow);
                }
            if (_a.Marks is 1 or 3)
                foreach (var (x, y) in new[] { (15, 26), (17, 27), (14, 28), (22, 27), (24, 26), (25, 28) })
                    Blend(x, y, Hex(0x8A4A2A), 0.42f);
            if (_a.Marks is 2 or 3) Set(24, 30, Hex(0x3A2224));
        }

        /// <summary>The mouth: at rest as the mood has it, or shaping a sound.</summary>
        void Mouth()
        {
            int lips = _a.LipsShown;
            var lip = lips > 0 ? LipColors[lips] : Color.Lerp(_s, _mouth, 0.4f);
            var line = lips > 0 ? LipColors[lips].Mul(0.75f) : _mouth;
            var teeth = Color.Lerp(White, _s, 0.12f);
            void Row(int y, int x0, int x1, Color c)
            {
                for (int x = x0; x <= x1; x++) Dot(x, y, c);
            }
            void Dot(int x, int y, Color c)
            {
                Set(x, y, c);
                _mouthAt.Add((x, y));
            }
            bool merry = _mood is Mood.Happy or Mood.Laugh or Mood.Wink;
            switch (_lips)
            {
                case Lips.Small:
                    Row(29, merry ? 17 : 18, merry ? 22 : 21, line);
                    Row(30, 18, 21, Inside);
                    Row(30, 19, 20, teeth);
                    Row(31, 18, 21, lip);
                    return;
                case Lips.Wide when merry:
                    Row(29, 16, 23, line);
                    Row(30, 17, 22, teeth);
                    Row(31, 17, 22, Inside);
                    Row(32, 18, 21, Inside);
                    Row(32, 19, 20, Tongue);
                    Row(33, 18, 21, lip);
                    return;
                case Lips.Wide when _mood == Mood.Cross:
                    Row(29, 17, 22, line);
                    Row(30, 17, 22, teeth);
                    Row(31, 17, 22, Inside);
                    Row(32, 18, 21, lip);
                    return;
                case Lips.Wide:
                    Row(29, 18, 21, line);
                    Row(30, 18, 21, Inside);
                    Row(31, 18, 21, Inside);
                    Row(31, 19, 20, Tongue);
                    Row(32, 19, 20, lip);
                    return;
                case Lips.Round:
                    Row(29, 19, 20, line);
                    Row(30, 18, 21, line);
                    Row(30, 19, 20, Inside);
                    Row(31, 18, 21, line);
                    Row(31, 19, 20, Inside);
                    Row(32, 19, 20, lip);
                    return;
            }
            switch (_mood)
            {
                case Mood.Happy:
                    Dot(16, 29, line);
                    Dot(23, 29, line);
                    Row(30, 17, 22, line);
                    Row(31, 18, 21, lip);
                    break;
                case Mood.Laugh:
                    Row(29, 16, 23, line);
                    Row(30, 17, 22, teeth);
                    Row(31, 17, 22, Inside);
                    Row(32, 18, 21, Inside);
                    Row(32, 19, 20, Tongue);
                    Row(33, 18, 21, lip);
                    break;
                case Mood.Sad:
                    Row(30, 18, 21, line);
                    Dot(17, 31, line);
                    Dot(22, 31, line);
                    Row(31, 19, 20, lip);
                    break;
                case Mood.Surprised:
                    Row(29, 19, 20, line);
                    Row(30, 18, 21, line);
                    Row(30, 19, 20, Inside);
                    Row(31, 18, 21, line);
                    Row(31, 19, 20, Inside);
                    Row(32, 19, 20, lip);
                    break;
                case Mood.Cross:
                    Row(30, 17, 22, line);
                    Dot(16, 31, line);
                    Dot(23, 31, line);
                    Row(32, 19, 20, _sS);
                    break;
                case Mood.Shy:
                    Dot(18, 30, line);
                    Dot(19, 31, line);
                    Dot(20, 30, line);
                    Dot(21, 31, line);
                    break;
                case Mood.Thinking:
                    Row(30, 19, 22, line);
                    Dot(23, 29, line);
                    Row(31, 20, 21, lip);
                    break;
                case Mood.Sleepy:
                    Row(30, 19, 21, line);
                    Row(31, 19, 20, lip);
                    break;
                case Mood.Wink:
                    Row(30, 17, 21, line);
                    Dot(22, 29, line);
                    Dot(23, 28, line);
                    Row(31, 19, 20, lip);
                    break;
                default:
                    // At rest, the least bit of a smile.
                    Set(17, 29, Color.Lerp(_s, line, 0.55f));
                    Set(22, 29, Color.Lerp(_s, line, 0.55f));
                    Row(30, 18, 21, line);
                    Row(31, 19, 20, lip);
                    if (_b.Hooked)
                    {
                        Set(17, 29, _mouth);
                        Set(22, 29, _mouth);
                    }
                    break;
            }
        }

        /// <summary>Flour on the nose, soot on the cheek, an old scar through the brow.</summary>
        void Marks()
        {
            if (_b.Smudge == 1)
                foreach (var (x, y) in new[] { (18, 26), (19, 26), (13, 26), (14, 27), (24, 17), (25, 17) })
                    Blend(x, y, Hex(0xFBF7EE), 0.8f);
            else if (_b.Smudge == 2)
                foreach (var (x, y) in new[] { (24, 27), (25, 26), (25, 28), (26, 27), (15, 16), (16, 16) })
                    Blend(x, y, Hex(0x3A3434), 0.6f);
            if (_b.Scar)
                foreach (var (x, y) in new[] { (24, 18), (24, 19), (25, 20), (25, 21), (26, 25), (26, 26) })
                    Set(x, y, Color.Lerp(_s, Hex(0xF4D8C8), 0.6f));
        }

        // ───────────────────────── Beards ─────────────────────────

        void Beards()
        {
            if (_b.Beard == Beard.None) return;
            var bc = _b.BeardColor != 0 ? Hex(_b.BeardColor) : _h;
            Color Tone(int x, int y)
            {
                var c = x <= 17 ? Color.Lerp(bc, Color.White, 0.15f) : x >= 23 ? bc.Mul(0.8f) : bc;
                if (x % 3 == 1 && y % 2 == 0) c = c.Mul(0.86f);
                return c;
            }
            bool Mouth(int x, int y) => y >= 30 && _mouthAt.Contains((x, y));

            if (_b.Beard == Beard.Stubble)
            {
                for (int y = 26; y <= FaceBottom; y++)
                {
                    int n = FaceN(y);
                    for (int x = L(n); x <= R(n); x++)
                    {
                        bool jaw = y >= 29 || x <= L(n) + 1 || x >= R(n) - 1;
                        if (!jaw || Mouth(x, y) || (x + y) % 2 != 0) continue;
                        Blend(x, y, bc.Mul(0.75f), 0.4f);
                    }
                }
                return;
            }

            // Every beard but stubble has a moustache.
            for (int x = 16; x <= 23; x++)
            {
                if (x > 16 && x < 23) Set(x, 28, Tone(x, 28));
                Set(x, 29, Tone(x, 29).Mul(0.92f));
            }
            Set(15, 30, Tone(15, 30));
            Set(24, 30, Tone(24, 30).Mul(0.85f));
            if (_b.Beard == Beard.Moustache) return;

            int extra = _b.Beard switch { Beard.Short => 1, Beard.Full => 4, _ => 13 };
            for (int y = 22; y <= FaceBottom + extra; y++)
            {
                int n = y <= FaceBottom ? FaceN(y) : _b.Beard == Beard.Long ? Math.Max(1, 7 - (y - FaceBottom) / 2) : Math.Max(2, 6 - (y - FaceBottom));
                for (int x = L(n) - (y > 26 && y <= FaceBottom ? 1 : 0); x <= R(n) + (y > 26 && y <= FaceBottom ? 1 : 0); x++)
                {
                    bool side = x <= L(n) + 1 || x >= R(n) - 1;
                    if (y < 29 && !side) continue;     // sideburns down the cheeks, then the whole jaw
                    if (y < 27 && x > L(n) + 1 && x < R(n) - 1) continue;
                    if (Mouth(x, y)) continue;
                    if (y == 29 && x is > 16 and < 23) continue;
                    Set(x, y, Tone(x, y));
                }
            }
        }

        // ───────────────────────── Hair in front ─────────────────────────

        void Fringe(string kind)
        {
            int[][] rows = kind switch
            {
                // per row from y=12: [from, to] (inclusive), or more pairs
                "swept" => new[] { new[] { 12, 27 }, new[] { 11, 27 }, new[] { 11, 25 }, new[] { 11, 23 }, new[] { 11, 19 }, new[] { 11, 15 }, new[] { 11, 12 } },
                "back" => new[] { new[] { 13, 26 }, new[] { 11, 12, 27, 28 } },
                "wisp" => new[] { new[] { 12, 27 }, new[] { 11, 27 }, new[] { 11, 22 }, new[] { 11, 18 }, new[] { 11, 15 }, new[] { 11, 13 }, new[] { 11, 12 }, new[] { 11, 11 } },
                "blunt" => new[] { new[] { 11, 28 }, new[] { 11, 28 }, new[] { 11, 28 }, new[] { 11, 28 }, new[] { 11, 28 }, new[] { 11, 13, 15, 18, 21, 24, 26, 28 } },
                "parted" => new[] { new[] { 12, 18, 21, 27 }, new[] { 11, 17, 22, 28 }, new[] { 11, 15, 24, 28 }, new[] { 11, 13, 26, 28 }, new[] { 11, 12, 27, 28 }, new[] { 11, 12, 27, 28 }, new[] { 11, 11, 28, 28 } },
                "spiky" => new[] { new[] { 11, 28 }, new[] { 11, 28 }, new[] { 11, 28 }, new[] { 11, 13, 15, 17, 19, 21, 23, 25, 27, 28 }, new[] { 12, 12, 16, 16, 20, 20, 24, 24 } },
                "curly" => new[] { new[] { 11, 28 }, new[] { 11, 28 }, new[] { 11, 28 }, new[] { 11, 12, 14, 15, 17, 18, 20, 21, 23, 24, 26, 28 }, new[] { 11, 11, 28, 28 } },
                _ => new[] { new[] { 13, 26 }, new[] { 11, 12, 27, 28 } },
            };
            for (int i = 0; i < rows.Length; i++)
            {
                int y = FaceTop + i;
                var r = rows[i];
                for (int k = 0; k + 1 < r.Length; k += 2)
                    for (int x = r[k]; x <= r[k + 1]; x++)
                    {
                        bool lastRow = i == rows.Length - 1 || !Covered(rows[i + 1], x);
                        var c = lastRow ? _hD : i <= 1 && x < 17 ? _hL : _h;
                        if (kind == "swept" && x == 24 - i * 2) c = _hL;
                        if (kind == "curly" && (x + i) % 3 == 0) c = _hL;
                        Set(x, y, Strand(x, y, c));
                    }
            }
        }

        static bool Covered(int[] r, int x)
        {
            for (int k = 0; k + 1 < r.Length; k += 2) if (x >= r[k] && x <= r[k + 1]) return true;
            return false;
        }

        void FrontHair()
        {
            bool hat = HatOn;
            switch (_style)
            {
                case 0: // short
                    Fringe("swept");
                    for (int y = 17; y <= 21; y++) { Set(10, y, _hS); Set(11, y, y < 20 ? _h : _hS); Set(29, y, _hD); Set(28, y, y < 20 ? _hS : _hD); }
                    break;
                case 1: // long
                    Fringe("parted");
                    Lock(7, 11, 14, 44, true);
                    Lock(28, 32, 14, 44, false);
                    break;
                case 2: // ponytail
                    Fringe("swept");
                    if (!hat) { Set(29, 13, Hex(0xC0392B)); Set(30, 13, Hex(0xC0392B)); }
                    break;
                case 3: // bun
                    Fringe("back");
                    if (!hat)
                    {
                        HairBlob(19.5f, 5.5f, 5, 4);
                        for (int x = 16; x <= 23; x++) Set(x, 9, _hD);
                    }
                    Lock(10, 11, 14, 22, true);
                    Lock(28, 29, 14, 22, false);
                    break;
                case 4: // spiky
                    if (!hat)
                        for (int i = 0; i < 6; i++)
                        {
                            int sx = 9 + i * 4;
                            _c.Poly(i < 3 ? _h : _hS, new Vector2(sx - 1, 10), new Vector2(sx + 4, 10), new Vector2(sx + (i < 3 ? 0 : 3), 2 + (i % 2) * 2));
                        }
                    Fringe("spiky");
                    break;
                case 5: // braids
                    Fringe("parted");
                    Braid(8, 18, 46);
                    Braid(28, 18, 46);
                    break;
                case 6: // curly
                    Fringe("curly");
                    for (int y = 12; y <= 30; y += 3)
                    {
                        Set(9, y, _hL);
                        Set(30, y + 1, _hS);
                    }
                    break;
                case 7: // bob
                    Fringe("blunt");
                    Lock(8, 11, 14, 33, true);
                    Lock(28, 31, 14, 33, false);
                    for (int x = 9; x <= 11; x++) Set(x, 33, _hD);
                    for (int x = 28; x <= 30; x++) Set(x, 33, _hD);
                    break;
                case 8: // mohawk
                    if (!hat)
                        for (int y = 1; y <= 13; y++)
                            for (int x = 17; x <= 22; x++)
                            {
                                if (y < 4 && (x + y) % 2 == 0) continue;
                                Set(x, y, x <= 18 ? _hL : x >= 21 ? _hS : _h);
                            }
                    break;
                case 9: // pixie
                    Fringe("wisp");
                    break;
                case 10: // pigtails
                    Fringe("parted");
                    HairBlob(6, 26, 3.5f, 9);
                    HairBlob(33, 26, 3.5f, 9);
                    Set(8, 18, Hex(0xD9435E));
                    Set(9, 18, Hex(0xD9435E));
                    Set(30, 18, Hex(0xD9435E));
                    Set(31, 18, Hex(0xD9435E));
                    break;
                case 11: // wavy
                    Fringe("swept");
                    Lock(7, 11, 14, 42, true, 1);
                    Lock(28, 32, 14, 42, false, 1);
                    break;
                case 12: // very long
                    Fringe("parted");
                    Lock(6, 11, 14, H - 1, true);
                    Lock(28, 33, 14, H - 1, false);
                    break;
                case 13: // afro
                    Fringe("curly");
                    break;
                case 15: // top knot
                    Fringe("back");
                    if (!hat)
                    {
                        HairBlob(19.5f, 4.5f, 3.5f, 3);
                        for (int x = 17; x <= 22; x++) Set(x, 7, _hD);
                    }
                    break;
                case 16: // side braid
                    Fringe("swept");
                    Braid(27, 18, 48);
                    break;
                case 17: // swept back, with a quiff
                    if (!hat) HairBlob(17, 8, 9, 4.5f);
                    Fringe("back");
                    break;
                case 18: // space buns
                    Fringe("parted");
                    if (!hat)
                    {
                        HairBlob(10.5f, 7, 4, 4);
                        HairBlob(28.5f, 7, 4, 4);
                    }
                    break;
                case 19: // bald: a little grey round the sides when old
                    if (_b.Age >= 2)
                        for (int y = 17; y <= 22; y++)
                        {
                            Set(9, y, _hS);
                            Set(10, y, _h);
                            Set(29, y, _hS);
                            Set(30, y, _hD);
                        }
                    break;
            }
        }

        // ───────────────────────── Hats ─────────────────────────

        /// <summary>The shade a brim casts on the face below it.</summary>
        void BrimShadow(int y0, int y1)
        {
            for (int y = y0; y <= y1; y++)
                for (int x = 0; x < W; x++)
                    if (_c.Has(x, y)) Set(x, y, _c.Get(x, y).Mul(y == y0 ? 0.78f : 0.88f));
        }

        Color HatTone(Color m, float dx, float dy)
        {
            float l = -(dx * 0.55f + dy * 0.75f);
            return l > 0.45f ? Color.Lerp(m, Color.White, 0.2f) : l < -0.45f ? m.Mul(0.72f) : l < -0.1f ? m.Mul(0.86f) : m;
        }

        void HatBlob(Color m, float cx, float cy, float rx, float ry, int maxY = 99, int minY = -99)
        {
            for (int y = (int)MathF.Floor(cy - ry); y <= (int)MathF.Ceiling(cy + ry); y++)
            {
                if (y > maxY || y < minY) continue;
                for (int x = (int)MathF.Floor(cx - rx); x <= (int)MathF.Ceiling(cx + rx); x++)
                {
                    float dx = (x + 0.5f - cx) / rx, dy = (y + 0.5f - cy) / ry;
                    if (dx * dx + dy * dy <= 1f) Set(x, y, HatTone(m, dx, dy));
                }
            }
        }

        void Hat()
        {
            if (_hat is not { } hat) return;
            var m = Hex(hat.Main);
            var t = Hex(hat.Trim);
            switch (hat.Style)
            {
                case ClothingDb.Cap:
                    BrimShadow(15, 16);
                    HatBlob(m, 19.5f, 12.5f, 11, 8, 13);
                    for (int y = 6; y <= 12; y++) Set(20, y, m.Mul(0.82f));
                    for (int x = 9; x <= 30; x++)
                    {
                        Set(x, 13, x < 14 ? Color.Lerp(t, Color.White, 0.15f) : t);
                        Set(x, 14, t.Mul(0.85f));
                        if (x is > 10 and < 29) Set(x, 15, t.Mul(0.62f));
                    }
                    Set(19, 4, t);
                    Set(20, 4, t.Mul(0.8f));
                    break;

                case ClothingDb.Beanie:
                    bool stripes = hat.Id == "beanie_red";
                    HatBlob(m, 19.5f, 13, 11.5f, 9, 15);
                    if (stripes)
                        for (int y = 5; y <= 12; y += 3)
                            for (int x = 0; x < W; x++) if (_c.Get(x, y) is var c && c.A > 0 && y < 13 && Math.Abs(x - 19.5f) < 11) Set(x, y, t);
                    for (int x = 8; x <= 31; x++)
                        for (int y = 13; y <= 16; y++)
                            Set(x, y, (x % 2 == 0 ? m.Mul(0.86f) : m.Mul(0.74f)).Mul(y == 16 ? 0.85f : 1f));
                    if (!stripes) HatBlob(t, 19.5f, 3.5f, 3, 2.5f);
                    break;

                case ClothingDb.StrawHat:
                    BrimShadow(15, 17);
                    // A crown, a ribbon, and a wide brim, all in woven straw.
                    for (int y = 2; y <= 11; y++)
                        for (int x = 12; x <= 27; x++)
                        {
                            if (y == 2 && (x < 14 || x > 25)) continue;
                            Set(x, y, Weave(m, x, y, x > 24 ? 0.85f : x < 15 ? 1.08f : 1));
                        }
                    for (int x = 12; x <= 27; x++)
                    {
                        Set(x, 9, x < 16 ? Color.Lerp(t, Color.White, 0.15f) : t);
                        Set(x, 10, t.Mul(0.8f));
                    }
                    for (int y = 9; y <= 15; y++)
                        for (int x = 0; x < W; x++)
                        {
                            float dx = (x + 0.5f - 19.5f) / 19.5f, dy = (y + 0.5f - 12.5f) / 3.5f;
                            if (dx * dx + dy * dy > 1 || (y <= 10 && x >= 12 && x <= 27)) continue;
                            Set(x, y, Weave(m, x, y, y >= 14 ? 0.72f : y <= 10 ? 1.08f : 0.95f));
                        }
                    break;

                case ClothingDb.WizardHat:
                    BrimShadow(15, 16);
                    _c.Poly(m, new Vector2(9.5f, 12.5f), new Vector2(29.5f, 12.5f), new Vector2(22f, 1.5f), new Vector2(18f, 3f));
                    _c.Poly(m.Mul(0.82f), new Vector2(19, 3.5f), new Vector2(23, 0.5f), new Vector2(29, 2.5f), new Vector2(23.5f, 4.5f));
                    for (int y = 3; y <= 12; y++)
                        for (int x = 20; x <= 30; x++) if (_c.Get(x, y) == m && x > 18 + (12 - y) / 3 + 4) Set(x, y, m.Mul(0.84f));
                    // Moonlight catching its left side.
                    for (int y = 1; y <= 11; y++)
                        for (int x = 0; x < W; x++)
                            if (_c.Get(x, y) == m) { Set(x, y, Color.Lerp(m, Color.White, 0.28f)); break; }
                    for (int x = 11; x <= 28; x++) { Set(x, 10, t); Set(x, 11, t.Mul(0.8f)); }
                    foreach (var (x, y) in new[] { (15, 7), (21, 5), (17, 4), (24, 8), (13, 9) }) Set(x, y, Color.Lerp(t, Color.White, 0.3f));
                    for (int y = 11; y <= 15; y++)
                        for (int x = 2; x <= 37; x++)
                        {
                            float dx = (x + 0.5f - 19.5f) / 17f, dy = (y + 0.5f - 13.5f) / 2.5f;
                            if (dx * dx + dy * dy <= 1 && y >= 12) Set(x, y, y == 12 ? Color.Lerp(m, Color.White, 0.12f) : y >= 14 ? m.Mul(0.66f) : m.Mul(0.86f));
                        }
                    break;

                case ClothingDb.FeatherCap:
                    BrimShadow(15, 15);
                    _c.Poly(m, new Vector2(8, 14.5f), new Vector2(32, 14.5f), new Vector2(31, 9), new Vector2(23, 3), new Vector2(13, 5), new Vector2(9, 9));
                    for (int y = 4; y <= 14; y++) for (int x = 24; x <= 32; x++) if (_c.Get(x, y) == m) Set(x, y, m.Mul(0.82f));
                    for (int x = 8; x <= 31; x++) { Set(x, 13, m.Mul(0.75f)); Set(x, 14, m.Mul(0.62f)); }
                    // A long feather sweeping up and back.
                    for (int i = 0; i <= 12; i++)
                    {
                        int fx = 26 + i * 3 / 4, fy = 11 - i;
                        Set(fx, fy, t);
                        Set(fx + 1, fy, t.Mul(0.85f));
                        if (i is > 2 and < 11) Set(fx - 1, fy, Color.Lerp(t, Color.White, 0.3f));
                    }
                    break;

                case ClothingDb.HornedHelm:
                    BrimShadow(16, 16);
                    HatBlob(m, 19.5f, 13.5f, 11.5f, 9.5f, 16);
                    for (int x = 8; x <= 31; x++) for (int y = 14; y <= 16; y++) Set(x, y, y == 14 ? m.Mul(0.9f) : m.Mul(0.72f));
                    for (int x = 10; x <= 29; x += 3) Set(x, 15, Color.Lerp(m, Color.White, 0.5f));
                    for (int y = 16; y <= 25; y++) { Set(19, y, Color.Lerp(m, Color.White, 0.25f)); Set(20, y, m.Mul(0.75f)); }
                    // Two horns curving up and out.
                    var horn = t;
                    _c.Poly(horn, new Vector2(10, 9), new Vector2(10, 13), new Vector2(5, 12), new Vector2(1.5f, 6), new Vector2(2.5f, 2), new Vector2(5, 8));
                    _c.Poly(horn.Mul(0.82f), new Vector2(30, 9), new Vector2(30, 13), new Vector2(35, 12), new Vector2(38.5f, 6), new Vector2(37.5f, 2), new Vector2(35, 8));
                    Set(3, 4, Color.Lerp(horn, Color.White, 0.4f));
                    Set(4, 7, Color.Lerp(horn, Color.White, 0.3f));
                    break;

                case ClothingDb.Circlet:
                    for (int x = 11; x <= 28; x++) Set(x, 14, x % 3 == 0 ? Color.Lerp(m, Color.White, 0.5f) : x > 24 ? m.Mul(0.8f) : m);
                    for (int x = 18; x <= 21; x++) Set(x, 13, m);
                    Set(19, 14, Color.Lerp(t, Color.White, 0.5f));
                    Set(20, 14, t);
                    Set(19, 15, t.Mul(0.8f));
                    Set(20, 15, t.Mul(0.6f));
                    break;

                case ClothingDb.Crown:
                {
                    // Five points with a bead on each, and a band set with red, blue and green.
                    for (int x = 9; x <= 30; x++)
                    {
                        int near = Enumerable.Range(0, 5).Min(i => Math.Abs(x - (10 + i * 19 / 4)));
                        int top = 6 + Math.Min(4, near * 2);
                        for (int y = top; y <= 14; y++)
                        {
                            var g = x < 13 ? Color.Lerp(m, Color.White, 0.4f) : x > 26 ? m.Mul(0.78f) : (x + y) % 5 == 0 ? Color.Lerp(m, Color.White, 0.25f) : m;
                            Set(x, y, y == 14 ? t.Mul(0.8f) : y == 10 ? t : g);
                        }
                        Set(x, 15, t.Mul(0.55f));
                    }
                    for (int i = 0; i < 5; i++) { int px = 10 + i * 19 / 4; Set(px, 5, Color.Lerp(m, Color.White, 0.7f)); }
                    var stones = new[] { Hex(0xD9435E), Hex(0x4E86E0), Hex(0x3FA86A) };
                    for (int i = 0; i < 6; i++)
                    {
                        int sx = 11 + i * 17 / 5;
                        var st = stones[i % 3];
                        Set(sx, 12, Color.Lerp(st, Color.White, 0.55f));
                        Set(sx + 1, 12, st);
                        Set(sx, 13, st);
                        Set(sx + 1, 13, st.Mul(0.7f));
                    }
                    break;
                }

                case ClothingDb.Hood:
                    Hood(m, t, hat.Id == "owl_hood");
                    break;

                case ClothingDb.Wreath:
                    // A ring of leaves round the head, with flowers in it.
                    var flowers = new[] { Hex(0xF4F0E6), Hex(0xF2C14E), Hex(0xE8789A), Hex(0xB39AE0) };
                    for (int y = 8; y <= 15; y++)
                        for (int x = 6; x <= 33; x++)
                        {
                            float dx = (x + 0.5f - 19.5f) / 13f, dy = (y + 0.5f - 11.5f) / 4f;
                            float d = dx * dx + dy * dy;
                            if (d > 1 || d < 0.45f) continue;
                            bool back = y < 11.5f;
                            if (back && _c.Has(x, y) && Math.Abs(x - 19.5f) < 10) continue;   // behind the head
                            Set(x, y, (x + y) % 3 == 0 ? t : (x * 2 + y) % 5 == 0 ? Color.Lerp(m, Color.White, 0.25f) : m);
                        }
                    for (int i = 0; i < 6; i++)
                    {
                        int fx = 8 + i * 5, fy = 13 + (i is 0 or 5 ? -2 : i is 1 or 4 ? 0 : 1);
                        var fc = flowers[i % flowers.Length];
                        Set(fx, fy, fc);
                        Set(fx + 1, fy, fc);
                        Set(fx, fy - 1, fc.Mul(0.9f));
                        Set(fx + 1, fy + 1, fc.Mul(0.85f));
                        Set(fx + 1, fy - 1, Gold);
                    }
                    break;

                case ClothingDb.Headscarf:
                    HatBlob(m, 19.5f, 14, 12, 9.5f, 15);
                    for (int y = 15; y <= 21; y++)
                    {
                        Set(8, y, m.Mul(0.9f));
                        Set(9, y, m);
                        Set(10, y, m.Mul(0.86f));
                        Set(29, y, m.Mul(0.8f));
                        Set(30, y, m.Mul(0.72f));
                        Set(31, y, m.Mul(0.66f));
                    }
                    for (int x = 9; x <= 30; x++) Set(x, 14, x % 3 == 0 ? t : m.Mul(0.82f));
                    foreach (var (x, y) in new[] { (14, 9), (19, 7), (24, 10), (12, 12), (27, 7) }) Set(x, y, t);
                    // The knot at the back.
                    HatBlob(m.Mul(0.85f), 33.5f, 12, 2.5f, 2.5f);
                    HatBlob(m.Mul(0.75f), 35, 16, 2, 3);
                    break;

                case ClothingDb.AlpineHat:
                    BrimShadow(15, 16);
                    _c.Poly(m, new Vector2(11.5f, 11.5f), new Vector2(28.5f, 11.5f), new Vector2(26, 2.5f), new Vector2(21, 1.5f), new Vector2(19, 3), new Vector2(17, 1.5f), new Vector2(13, 2.5f));
                    for (int y = 1; y <= 11; y++) for (int x = 23; x <= 29; x++) if (_c.Get(x, y) == m) Set(x, y, m.Mul(0.82f));
                    for (int y = 2; y <= 5; y++) Set(19, y, m.Mul(0.7f));
                    for (int x = 12; x <= 27; x++) { Set(x, 9, t); Set(x, 10, t.Mul(0.8f)); }
                    for (int y = 10; y <= 14; y++)
                        for (int x = 4; x <= 35; x++)
                        {
                            float dx = (x + 0.5f - 19.5f) / 15.5f, dy = (y + 0.5f - 12f) / 2.2f;
                            if (dx * dx + dy * dy > 1 || (y <= 10 && x >= 12 && x <= 27)) continue;
                            Set(x, y, y >= 13 ? m.Mul(0.66f) : y == 11 ? Color.Lerp(m, Color.White, 0.12f) : m.Mul(0.9f));
                        }
                    Set(4, 11, m.Mul(0.8f));
                    Set(35, 11, m.Mul(0.7f));
                    // A feather (or a sprig of pine) in the band.
                    for (int i = 0; i <= 8; i++)
                    {
                        int fx = 26 + i / 2, fy = 9 - i;
                        Set(fx, fy, t);
                        Set(fx + 1, fy, t.Mul(0.82f));
                    }
                    break;

                case ClothingDb.NightCap:
                    BrimShadow(14, 14);
                    HatBlob(m, 20, 8.5f, 14, 7.5f);
                    for (int x = 8; x <= 31; x++) { Set(x, 13, m.Mul(0.72f)); Set(x, 14, t.Mul(0.8f)); }
                    // The Plough, in silver.
                    foreach (var (sx, sy) in new[] { (10, 5), (14, 4), (18, 5), (22, 7), (22, 11), (28, 11), (29, 6) })
                    {
                        Set(sx, sy, Color.White);
                        Set(sx + 1, sy, Color.Lerp(m, t, 0.6f));
                        Set(sx, sy + 1, Color.Lerp(m, t, 0.35f));
                    }
                    break;

                case ClothingDb.Beret:
                    BrimShadow(15, 15);
                    HatBlob(m, 21, 9.5f, 13, 5.5f);
                    for (int x = 9; x <= 30; x++) { Set(x, 13, m.Mul(0.78f)); Set(x, 14, m.Mul(0.66f)); }
                    Set(21, 3, m.Mul(0.6f));
                    Set(21, 2, m.Mul(0.6f));
                    break;
            }
        }

        static Color Weave(Color m, int x, int y, float shade)
        {
            var c = (x + y) % 3 == 0 ? m.Mul(0.86f) : (x * 2 + y) % 5 == 0 ? Color.Lerp(m, Color.White, 0.2f) : m;
            return c.Mul(shade);
        }

        /// <summary>A hood up over the head, the face peering out of it.</summary>
        void Hood(Color m, Color t, bool owl)
        {
            for (int y = 2; y <= 44; y++)
            {
                float n;
                if (y <= 30)
                {
                    float dy = (y + 0.5f - 18.5f) / 16.5f;
                    n = 13.5f * MathF.Sqrt(Math.Max(0, 1 - dy * dy));
                }
                else n = Math.Min(19, 12.5f + (y - 30) * 0.8f);
                for (int x = 0; x < W; x++)
                {
                    if (Math.Abs(x + 0.5f - 20) > n) continue;
                    int fn = FaceN(y);
                    bool face = fn >= 0 && x >= L(fn + 1) && x <= R(fn + 1) && y >= FaceTop;
                    bool neck = y > FaceBottom && y <= 40 && x >= L(NeckN + 1) && x <= R(NeckN + 1);
                    if (face || neck)
                    {
                        // Its lining shows round the face.
                        bool rim = (fn >= 0 && (x == L(fn + 1) || x == R(fn + 1))) || (neck && (x == L(NeckN + 1) || x == R(NeckN + 1))) || y == FaceTop;
                        if (rim) Set(x, y, t.Mul(0.7f));
                        continue;
                    }
                    float l = -((x + 0.5f - 20) / 14f * 0.6f + (y - 18f) / 18f * 0.8f);
                    Set(x, y, l > 0.45f ? Color.Lerp(m, Color.White, 0.16f) : l < -0.4f ? m.Mul(0.72f) : m);
                }
            }
            if (owl)
                foreach (int ex in new[] { 12, 25 })
                {
                    HatBlob(t, ex + 1.5f, 7.5f, 2.5f, 2.5f);
                    Set(ex + 1, 7, Outline);
                    Set(ex + 2, 7, Outline);
                    Set(ex + 1, 8, Outline);
                }
        }

        // ───────────────────────── Glasses ─────────────────────────

        void Glasses()
        {
            if (_glasses is not { } g) return;
            var f = Hex(g.Main);
            var lens = Hex(g.Trim);
            void Ring(int x0, bool corners, int top = 21, int bottom = 25)
            {
                for (int x = x0 + 1; x <= x0 + 4; x++)
                {
                    if (top <= 21) Set(x, top, f);
                    Set(x, bottom, f.Mul(0.85f));
                }
                for (int y = Math.Max(top, 22); y < bottom; y++)
                {
                    Set(x0, y, f);
                    Set(x0 + 5, y, f.Mul(0.85f));
                }
                if (corners)
                {
                    Set(x0, top, f);
                    Set(x0 + 5, top, f);
                    Set(x0, bottom, f.Mul(0.85f));
                    Set(x0 + 5, bottom, f.Mul(0.85f));
                }
            }
            switch (g.Style)
            {
                case ClothingDb.Monocle:
                    Ring(21, false);
                    for (int i = 0; i < 8; i++) Set(27 + i / 3, 25 + i, i % 2 == 0 ? f : f.Mul(0.8f));
                    break;
                case ClothingDb.HalfMoon:
                    for (int x = 14; x <= 17; x++) { Set(x, 25, f); Set(39 - x, 25, f.Mul(0.85f)); }
                    Set(13, 24, f);
                    Set(18, 24, f);
                    Set(21, 24, f.Mul(0.85f));
                    Set(26, 24, f.Mul(0.85f));
                    Set(19, 24, f);
                    Set(20, 24, f.Mul(0.85f));
                    Set(12, 23, f);
                    Set(27, 23, f.Mul(0.8f));
                    break;
                case ClothingDb.Goggles:
                    for (int y = 21; y <= 25; y++) { Set(8, y, Hex(0x4A3222)); Set(9, y, Hex(0x5A3E2A)); Set(30, y, Hex(0x4A3222)); Set(31, y, Hex(0x3A2618)); }
                    foreach (int x0 in new[] { 12, 21 })
                    {
                        for (int y = 20; y <= 26; y++)
                            for (int x = x0; x <= x0 + 6; x++)
                            {
                                bool edge = y is 20 or 26 || x == x0 || x == x0 + 6 || y is 21 or 25 || x == x0 + 1 || x == x0 + 5;
                                if ((y is 20 or 26) && (x == x0 || x == x0 + 6)) continue;
                                if (edge) Set(x, y, y <= 21 || x <= x0 + 1 ? Color.Lerp(f, Color.White, 0.2f) : f.Mul(0.8f));
                                else Blend(x, y, lens, 0.45f);
                            }
                    }
                    Set(19, 23, f);
                    Set(20, 23, f.Mul(0.85f));
                    break;
                default:
                    bool square = g.Style is ClothingDb.SquareGlasses or ClothingDb.Shades or ClothingDb.StarGlasses;
                    if (g.Style == ClothingDb.Shades)
                        for (int y = 22; y <= 24; y++)
                            for (int x = 14; x <= 17; x++)
                            {
                                Set(x, y, y == 22 && x == 15 ? Color.Lerp(lens, Color.White, 0.5f) : lens);
                                Set(39 - x, y, y == 22 && x == 17 ? Color.Lerp(lens, Color.White, 0.5f) : lens.Mul(0.9f));
                            }
                    Ring(13, square);
                    Ring(21, square);
                    Set(19, 23, f);
                    Set(20, 23, f.Mul(0.85f));
                    Set(12, 22, f);
                    Set(27, 22, f.Mul(0.8f));
                    if (g.Style == ClothingDb.StarGlasses)
                        foreach (var (x, y) in new[] { (12, 20), (19, 20), (12, 26), (19, 26), (20, 20), (27, 20), (20, 26), (27, 26) })
                            Set(x, y, f);
                    break;
            }
        }
    }

    // ───────────────────────── Backdrops ─────────────────────────

    internal static Canvas PaintBustScene(BustScene scene)
    {
        var c = new Canvas(BustW, BustH);
        void Gradient(Color top, Color bottom, int y0 = 0, int y1 = BustH - 1)
        {
            for (int y = y0; y <= y1; y++)
                for (int x = 0; x < BustW; x++) c.Set(x, y, Color.Lerp(top, bottom, (y - y0) / (float)Math.Max(1, y1 - y0)));
        }
        void Shelf(int y, Color wood)
        {
            for (int x = 0; x < BustW; x++) { c.Set(x, y, wood); c.Set(x, y + 1, wood.Mul(0.7f)); }
        }
        void Cloud(int cx, int cy, int r)
        {
            foreach (var (dx, dy, k) in new[] { (0, 0, 1f), (-0.7f, 0.25f, 0.6f), (0.75f, 0.2f, 0.65f) })
                for (int y = cy - r; y <= cy + r / 3; y++)
                    for (int x = cx - r * 2; x <= cx + r * 2; x++)
                    {
                        float ex = (x - cx - dx * r) / (r * k * 1.1f), ey = (y - cy - dy * r) / (r * k * 0.55f);
                        if (ex * ex + ey * ey <= 1) c.Set(x, y, ey > 0.35f ? Hex(0xD4E2EE) : Hex(0xF8FBFC));
                    }
        }
        void Window(int x0, int y0, int w, int h, Color glass)
        {
            for (int y = y0 - 1; y <= y0 + h; y++)
                for (int x = x0 - 1; x <= x0 + w; x++)
                {
                    bool frame = x == x0 - 1 || x == x0 + w || y == y0 - 1 || y == y0 + h || w > 5 && x == x0 + w / 2 || h > 5 && y == y0 + h / 2;
                    c.Set(x, y, frame ? Hex(0x6A4630) : (x - x0 + y - y0) % 7 == 2 ? Color.Lerp(glass, Color.White, 0.5f) : Color.Lerp(glass, Color.White, (y0 + h - y) / (float)h * 0.2f));
                }
        }
        // Clumps of leaves: light at the top left, dark underneath, with ragged edges.
        void Leaves((int X, int Y, int R)[] clumps, Color mid, Color light, Color dark)
        {
            foreach (var (lx, ly, lr) in clumps)
                for (int y = ly - lr; y <= ly + lr; y++)
                    for (int x = lx - lr; x <= lx + lr; x++)
                    {
                        float d = MathF.Sqrt((x - lx) * (x - lx) + (y - ly) * (y - ly) * 1.3f) / lr;
                        int grain = (x * 7 + y * 13 + lx) % 5;
                        if (d > 1 - grain * 0.05f) continue;
                        float lit = (lx - x + (ly - y) * 1.4f) / lr;
                        c.Set(x, y, lit > 0.45f && grain < 3 || grain == 0 && lit > 0 ? light : lit < -0.5f || grain == 4 && lit < 0.1f ? dark : mid);
                    }
        }
        var rng = new Random((int)scene * 7919 + 13);
        switch (scene)
        {
            case BustScene.Hall:
                // Wood panelling, a shelf of old ledgers, a window.
                for (int y = 0; y < BustH; y++)
                    for (int x = 0; x < BustW; x++)
                        c.Set(x, y, x % 7 == 0 ? Hex(0x4A3222) : (x * 3 + y / 9) % 11 == 0 ? Hex(0x6E4E34) : Hex(0x5E4230));
                Shelf(14, Hex(0x3A2618));
                Shelf(30, Hex(0x3A2618));
                var spines = new[] { Hex(0x8A2A22), Hex(0x2E4A6A), Hex(0x3E6A3A), Hex(0x8A6A2A), Hex(0x5A3A6A) };
                for (int x = 0; x < 9; x++)
                    for (int y = 6; y < 14; y++) c.Set(x, y, spines[(x + 1) % spines.Length].Mul(y == 6 ? 1.15f : 1));
                for (int x = 0; x < 8; x++)
                    for (int y = 22; y < 30; y++) c.Set(x, y, spines[(x * 2) % spines.Length].Mul(x % 2 == 0 ? 1 : 0.85f));
                for (int y = 3; y <= 12; y++)
                    for (int x = 30; x <= 37; x++)
                        c.Set(x, y, x == 33 || y == 7 ? Hex(0x3A2618) : Color.Lerp(Hex(0xCFE6F2), Hex(0xF4E8C8), (y - 3) / 9f));
                break;

            case BustScene.Bakery:
                // A warm plastered wall, shelves of loaves.
                Gradient(Hex(0xF2DDB4), Hex(0xE0C08E));
                foreach (int sy in new[] { 13, 31 })
                {
                    Shelf(sy, Hex(0x8A5A2A));
                    for (int i = 0; i < 6; i++)
                    {
                        int lx = 1 + i * 7, ly = sy - 4;
                        if (lx > 9 && lx < 28) continue;
                        for (int y = ly; y < sy; y++)
                            for (int x = lx; x <= lx + 5; x++)
                            {
                                if ((y == ly && (x == lx || x == lx + 5))) continue;
                                c.Set(x, y, y == ly ? Hex(0xE8A85A) : (x + y) % 4 == 0 ? Hex(0xB06A2E) : Hex(0xC8823A));
                            }
                    }
                }
                break;

            case BustScene.Smithy:
                // Soot-dark stone, the forge glowing, sparks, tongs on the wall.
                for (int y = 0; y < BustH; y++)
                    for (int x = 0; x < BustW; x++)
                    {
                        bool mortar = y % 7 == 0 || (x + (y / 7 % 2) * 5) % 10 == 0;
                        var stone = mortar ? Hex(0x2A2426) : Hex(0x403638);
                        float glow = Math.Max(0, 1 - Vector2.Distance(new Vector2(x, y), new Vector2(2, 50)) / 34f);
                        c.Set(x, y, Color.Lerp(stone, Hex(0xF28A3A), glow * 0.75f));
                    }
                for (int i = 0; i < 9; i++) c.Set(rng.Next(0, 14), rng.Next(24, 50), i % 2 == 0 ? Hex(0xF2C14E) : Hex(0xF2A03A));
                for (int y = 6; y <= 20; y++) { c.Set(33, y, Hex(0x1E1A1C)); c.Set(35, y + (y > 15 ? 1 : 0), Hex(0x1E1A1C)); }
                for (int x = 30; x <= 38; x++) c.Set(x, 4, Hex(0x5A4A3A));
                break;

            case BustScene.Butcher:
                // White tiles, and a rail of hanging sausages.
                for (int y = 0; y < BustH; y++)
                    for (int x = 0; x < BustW; x++)
                        c.Set(x, y, y % 6 == 0 || x % 6 == 0 ? Hex(0xBFC8C0) : y > 34 ? Hex(0x8AA894) : Hex(0xEDEBE4));
                for (int x = 0; x < BustW; x++) c.Set(x, 2, Hex(0x6E6A66));
                for (int i = 0; i < 8; i++)
                {
                    int sx = 1 + i * 5;
                    var meat = i % 2 == 0 ? Hex(0xA8322A) : Hex(0x8A4A2A);
                    for (int y = 3; y <= 10 + (i % 3); y++) { c.Set(sx, y, meat); c.Set(sx + 1, y, meat.Mul(0.8f)); }
                }
                break;

            case BustScene.Florist:
                // Green leaves, and flowers everywhere.
                Gradient(Hex(0xA8D09A), Hex(0x7EAE6E));
                var petals = new[] { Hex(0xF4F0E6), Hex(0xF2C14E), Hex(0xE8789A), Hex(0xB39AE0), Hex(0xE85A4A) };
                for (int i = 0; i < 26; i++)
                {
                    int fx = rng.Next(0, BustW), fy = rng.Next(0, BustH);
                    c.Set(fx, fy, Hex(0x4E7A3E));
                    c.Set(fx + 1, fy + 1, Hex(0x5E8A4A));
                    var p = petals[i % petals.Length];
                    c.Set(fx + 1, fy, p);
                    c.Set(fx, fy - 1, p);
                    c.Set(fx + 2, fy, p.Mul(0.85f));
                    c.Set(fx + 1, fy - 1, Hex(0xF2C14E));
                }
                break;

            case BustScene.Tackle:
                // A lake under a pale sky, a net hung up to dry.
                Gradient(Hex(0xBFE0F0), Hex(0xE4F2F6), 0, 24);
                Gradient(Hex(0x5A9AC8), Hex(0x2E6A9E), 25, BustH - 1);
                for (int i = 0; i < 12; i++) { int wx = rng.Next(0, 36), wy = rng.Next(27, 52); for (int k = 0; k < 4; k++) c.Set(wx + k, wy, Hex(0x8AC0E0)); }
                for (int y = 0; y <= 30; y++)
                    for (int x = 0; x <= 9; x++)
                        if ((x + y) % 4 == 0 || (x - y + 40) % 4 == 0) c.Set(x, y, Hex(0x8A7A5A));
                for (int y = 18; y < BustH; y++) { c.Set(35, y, Hex(0x6A4A32)); c.Set(36, y, Hex(0x4A3222)); }
                break;

            case BustScene.Store:
                // Shelves of jars and boxes.
                Gradient(Hex(0xD9C8A4), Hex(0xC4AE88));
                var jars = new[] { Hex(0xC0392B), Hex(0x3E6A9A), Hex(0x6E9A4A), Hex(0xE8B83A), Hex(0x8A5A9A) };
                foreach (int sy in new[] { 11, 25, 39 })
                {
                    Shelf(sy, Hex(0x7A5232));
                    for (int i = 0; i < 6; i++)
                    {
                        int jx = 1 + i * 7;
                        if (jx > 8 && jx < 30 && sy > 11) continue;
                        var jc = jars[(i + sy) % jars.Length];
                        for (int y = sy - 5; y < sy; y++)
                            for (int x = jx; x <= jx + 3; x++) c.Set(x, y, y == sy - 5 ? Hex(0x8A8078) : x == jx ? Color.Lerp(jc, Color.White, 0.3f) : jc);
                    }
                }
                break;

            case BustScene.Garden:
                // Rows of seedlings under the sky, sunflowers at the side.
                Gradient(Hex(0xB8DCF0), Hex(0xE2F0F4), 0, 20);
                Gradient(Hex(0x7EAE5E), Hex(0x5E8A44), 21, BustH - 1);
                for (int y = 24; y < BustH; y += 5)
                    for (int x = 0; x < BustW; x++) { c.Set(x, y, Hex(0x6A4A32)); if (x % 4 == 1) c.Set(x, y - 1, Hex(0x9AD06A)); }
                foreach (int fx in new[] { 3, 35 })
                {
                    for (int y = 8; y < 26; y++) c.Set(fx, y, Hex(0x4E7A3E));
                    for (int y = 4; y <= 9; y++) for (int x = fx - 3; x <= fx + 3; x++) if (Math.Abs(x - fx) + Math.Abs(y - 6.5f) < 4.5f) c.Set(x, y, Hex(0xF2C14E));
                    c.Set(fx, 6, Hex(0x6A4A2A));
                    c.Set(fx + 1, 7, Hex(0x6A4A2A));
                }
                break;

            case BustScene.Market:
            case BustScene.Stall:
                // An awning (green or red stripes), the sky, crates of produce.
                Gradient(Hex(0xBEE0F2), Hex(0xE6F2F2));
                var stripe = scene == BustScene.Stall ? Hex(0xC8463A) : Hex(0x4E8A4A);
                for (int y = 0; y <= 8; y++)
                    for (int x = 0; x < BustW; x++)
                    {
                        if (y == 8 && x % 5 is 0 or 4) continue;
                        c.Set(x, y, (x / 5) % 2 == 0 ? stripe.Mul(y == 0 ? 0.85f : 1) : Hex(0xF4EEE0).Mul(y == 0 ? 0.9f : 1));
                    }
                var produce = scene == BustScene.Stall ? new[] { Hex(0xE8913A), Hex(0x6E9A3A) } : new[] { Hex(0xC0392B), Hex(0xE8B83A) };
                foreach (int bx in new[] { 0, 31 })
                {
                    for (int y = 38; y < BustH; y++) for (int x = bx; x <= bx + 8; x++) c.Set(x, y, y % 5 == 0 ? Hex(0x6A4A2A) : Hex(0x9A7048));
                    for (int i = 0; i < 6; i++) { c.Set(bx + 1 + i % 3 * 3, 36 + i / 3, produce[i % 2]); c.Set(bx + 2 + i % 3 * 3, 36 + i / 3, produce[i % 2].Mul(0.85f)); }
                }
                break;

            case BustScene.Marsh:
                // Night over the marsh: a big moon, willows, fireflies, herbs hung to dry.
                Gradient(Hex(0x1E1830), Hex(0x3A2A4A));
                for (int y = 0; y < 16; y++)
                    for (int x = 22; x < BustW; x++)
                    {
                        float d1 = Vector2.Distance(new Vector2(x, y), new Vector2(31, 8)), d2 = Vector2.Distance(new Vector2(x, y), new Vector2(34, 6));
                        if (d1 < 6 && d2 > 5) c.Set(x, y, Hex(0xF2E6B8));
                        else if (d1 < 8 && d2 > 5) c.Set(x, y, Color.Lerp(c.Get(x, y), Hex(0x8A7AA8), 0.25f));
                    }
                for (int y = 30; y < BustH; y++)
                    for (int x = 0; x < BustW; x++)
                        if (y > 44 - (int)(MathF.Sin(x * 0.4f) * 2)) c.Set(x, y, Hex(0x1A1422));
                for (int i = 0; i < 7; i++) c.Set(rng.Next(0, BustW), rng.Next(18, 50), Hex(0xC8F08A));
                for (int i = 0; i < 4; i++)
                {
                    int hx = 2 + i * 4;
                    for (int y = 0; y <= 4 + i % 2 * 2; y++) c.Set(hx, y, Hex(0x5A7A4A));
                    c.Set(hx - 1, 4 + i % 2 * 2, Hex(0x4A6A3A));
                    c.Set(hx + 1, 5 + i % 2 * 2, Hex(0x6A8A5A));
                }
                break;

            case BustScene.Wagon:
                // Under the wagon's canvas: its ribs, a lantern, bales and crates.
                for (int y = 0; y < BustH; y++)
                    for (int x = 0; x < BustW; x++)
                        c.Set(x, y, x % 13 == 3 ? Hex(0x8A6A44) : (x + y * 2) % 9 == 0 ? Hex(0xD8C8A4) : Hex(0xE6D8B8));
                for (int y = 4; y <= 9; y++) for (int x = 33; x <= 36; x++) c.Set(x, y, y is 4 or 9 ? Hex(0x3A2A22) : Hex(0xF2C14E));
                c.Set(34, 3, Hex(0x3A2A22));
                for (int y = 40; y < BustH; y++) for (int x = 0; x <= 8; x++) c.Set(x, y, (x + y) % 3 == 0 ? Hex(0xC8A858) : Hex(0xD8B868));
                for (int y = 42; y < BustH; y++) for (int x = 31; x < BustW; x++) c.Set(x, y, y % 4 == 0 || x == 31 ? Hex(0x5A3E2A) : Hex(0x8A6A44));
                break;

            case BustScene.Adventurer:
                // A cottage wall under its beams, an old sword and shield hung up for good.
                for (int y = 0; y < BustH; y++)
                    for (int x = 0; x < BustW; x++)
                        c.Set(x, y, y is 5 or 6 || x is 0 or 1 || x is 38 or 39 ? Hex(0x5A3E2A) : (x * 5 + y * 3) % 17 == 0 ? Hex(0xDCCCB0) : Hex(0xE8DAC0));
                for (int y = 9; y <= 22; y++)
                    for (int x = 28; x <= 36; x++)
                    {
                        float d = MathF.Abs(x - 32) / 4.5f + MathF.Max(0, y - 16) / 7f;
                        if (d <= 1) c.Set(x, y, x == 32 ? Hex(0xE8C46A) : Hex(0x7A2A22));
                    }
                for (int i = 0; i < 16; i++) { c.Set(2 + i, 24 - i, Hex(0xC9D3DD)); c.Set(3 + i, 24 - i, Hex(0x8E959C)); }
                for (int x = 3; x <= 7; x++) c.Set(x, 21 + (7 - x) / 2, Hex(0x6A4A32));
                break;

            case BustScene.Lane:
                // A lane between the houses: a timbered gable with a lit window, a lamp post, cobbles.
                Gradient(Hex(0x9ECBE6), Hex(0xE8EED8), 0, 30);
                Cloud(26, 6, 7);
                for (int x = 0; x < BustW; x++)
                    for (int y = 27 + (int)(MathF.Sin(x * 0.2f) * 2); y < BustH; y++) c.Set(x, y, y < 38 ? Hex(0x7EAE5E) : Hex(0x6A9850));
                // The house on the left: a steep roof, white plaster between dark beams.
                for (int y = 4; y < 44; y++)
                    for (int x = 0; x <= 14; x++)
                    {
                        int eave = 4 + Math.Max(0, x - 2);
                        if (y < eave) continue;
                        if (y < eave + 3) { c.Set(x, y, (x + y) % 3 == 0 ? Hex(0x7E3A2E) : Hex(0x9A4A38)); continue; }
                        if (x > 12) continue;
                        bool beam = x is 0 or 6 or 12 || y is 24 or 25 || y - 26 == 12 - x && y > 26;
                        c.Set(x, y, beam ? Hex(0x5A3E2A) : (x * 3 + y * 5) % 13 == 0 ? Hex(0xDCCDB2) : Hex(0xEADFC8));
                    }
                Window(2, 16, 4, 6, Hex(0xF6D98A));
                for (int x = 1; x <= 6; x++) { c.Set(x, 22, Hex(0x5A3E2A)); if (x % 2 == 0) c.Set(x, 21, Hex(0xD9505A)); else c.Set(x, 21, Hex(0x4E8A3E)); }
                // The lamp post on the right.
                for (int y = 14; y < 46; y++) { c.Set(34, y, Hex(0x3A3438)); c.Set(35, y, Hex(0x2A2428)); }
                for (int y = 9; y <= 14; y++) for (int x = 32; x <= 37; x++) c.Set(x, y, y is 9 or 14 || x is 32 or 37 ? Hex(0x3A3438) : Hex(0xF4E0A0));
                for (int x = 33; x <= 36; x++) c.Set(x, 8, Hex(0x3A3438));
                for (int y = 44; y < BustH; y++)
                    for (int x = 0; x < BustW; x++)
                        c.Set(x, y, (x + y / 3 % 2 * 2) % 5 == 0 || y % 3 == 0 ? Hex(0x9A8E78) : (x * 7 + y) % 5 == 0 ? Hex(0xC2B69C) : Hex(0xB2A68C));
                break;

            case BustScene.Orchard:
                // Under the apple trees: leaves overhead with the sky between, red apples, grass in the sun.
                Gradient(Hex(0xBFE2EE), Hex(0xF2F0D0), 0, 34);
                for (int y = 32; y < BustH; y++)
                    for (int x = 0; x < BustW; x++)
                        c.Set(x, y, (x * 5 + y * 3) % 11 == 0 ? Hex(0xA6CC62) : y < 40 ? Hex(0x8CBC58) : Hex(0x76A84C));
                foreach (int tx in new[] { 3, 33 })
                    for (int y = 14; y < 46; y++)
                        for (int x = tx; x <= tx + 3; x++) c.Set(x, y, x == tx ? Hex(0x8A6444) : x == tx + 3 ? Hex(0x4E3626) : Hex(0x6E4E36));
                Leaves(new[] { (4, 6, 9), (15, 3, 7), (26, 3, 7), (36, 7, 9), (0, 16, 5), (39, 17, 5) }, Hex(0x5E9A42), Hex(0x86BE56), Hex(0x3E7234));
                foreach (var (ax, ay) in new[] { (3, 10), (10, 7), (17, 6), (25, 6), (32, 9), (37, 13), (1, 18), (38, 19) })
                {
                    c.Set(ax, ay, Hex(0xD8402E)); c.Set(ax + 1, ay, Hex(0xC03226)); c.Set(ax, ay + 1, Hex(0xB02A22)); c.Set(ax + 1, ay + 1, Hex(0x8E1E1E));
                    c.Set(ax, ay, Hex(0xF07A5A));
                }
                break;

            case BustScene.Kitchen:
                // A cottage kitchen: tiles, copper pans on hooks, a window with a pot of herbs, jars on the shelf.
                for (int y = 0; y < BustH; y++)
                    for (int x = 0; x < BustW; x++)
                        c.Set(x, y, y < 34 ? ((x * 5 + y * 3) % 19 == 0 ? Hex(0xE2CFA8) : Hex(0xEEDDB8)) : y == 34 ? Hex(0x8A5A33) : (x % 6 == 0 || (y - 35) % 6 == 0) ? Hex(0xB8C4C0) : ((x / 6 + (y - 35) / 6) % 2 == 0 ? Hex(0xE8EEEA) : Hex(0x7FA6B8)));
                Window(27, 7, 10, 13, Hex(0xBFE4F2));
                for (int x = 26; x <= 38; x++) c.Set(x, 21, Hex(0x6A4630));
                for (int x = 30; x <= 34; x++) for (int y = 18; y <= 20; y++) c.Set(x, y, Hex(0xB8603A));
                Leaves(new[] { (32, 15, 3) }, Hex(0x5E9A42), Hex(0x8EC65A), Hex(0x3E7234));
                for (int x = 0; x <= 13; x++) c.Set(x, 6, Hex(0x5A3E2A));
                foreach (var (px, pr) in new[] { (3, 3), (10, 2) })
                {
                    for (int y = 7; y < 11; y++) c.Set(px, y, Hex(0x6E4A30));
                    for (int y = -pr; y <= pr; y++) for (int x = -pr; x <= pr; x++)
                        if (x * x + y * y <= pr * pr + 1) c.Set(px + x, 13 + y, x + y < -1 ? Hex(0xF0B074) : x + y > 2 ? Hex(0x8E4E2A) : Hex(0xC8763E));
                }
                Shelf(29, Hex(0x8A5A33));
                foreach (var (jx, jc) in new[] { (1, Hex(0xB83A3A)), (5, Hex(0xE0A83A)), (9, Hex(0x6A8E3A)) })
                    for (int y = 24; y <= 28; y++) for (int x = jx; x <= jx + 2; x++) c.Set(x, y, y == 24 ? Hex(0xE8DCC0) : x == jx ? Color.Lerp(jc, Color.White, 0.35f) : jc);
                break;

            case BustScene.Riverside:
                // By the lake: hills across the water, their reflection, reeds and bulrushes.
                Gradient(Hex(0x8EC6E4), Hex(0xF0E8D0), 0, 24);
                Cloud(8, 7, 6);
                Cloud(30, 11, 5);
                for (int x = 0; x < BustW; x++)
                {
                    int far = 20 + (int)(MathF.Sin(x * 0.18f + 2) * 3), near = 23 + (int)(MathF.Sin(x * 0.33f) * 1.6f);
                    for (int y = far; y < 27; y++) c.Set(x, y, Hex(0x8FB0B4));
                    for (int y = near; y < 27; y++) c.Set(x, y, Hex(0x5E8E5A));
                    for (int y = 27; y < BustH; y++)
                    {
                        var water = Color.Lerp(Hex(0x7FB8CC), Hex(0x3E7A9A), (y - 27) / 26f);
                        if (y < 31) water = Color.Lerp(water, Hex(0x4E7E62), 0.55f);
                        if ((x + y * 5) % 13 < 3 && y % 3 == 0) water = Color.Lerp(water, Color.White, 0.35f);
                        c.Set(x, y, water);
                    }
                }
                foreach (var (rx, top) in new[] { (1, 24), (3, 18), (5, 27), (7, 31), (33, 29), (35, 21), (37, 16), (39, 25) })
                {
                    for (int y = top; y < BustH; y++) c.Set(rx, y, y % 5 == 0 ? Hex(0x8EB04E) : Hex(0x6A923E));
                    if (rx is 3 or 37 or 35) for (int y = top; y < top + 5; y++) { c.Set(rx, y, Hex(0x7A4A2A)); c.Set(rx + (rx < 20 ? 1 : -1), y, Hex(0x5A3420)); }
                }
                break;

            case BustScene.Barn:
                // Inside the barn: planks with the sun between them, hay, a horseshoe, a hurricane lamp.
                for (int y = 0; y < BustH; y++)
                    for (int x = 0; x < BustW; x++)
                    {
                        int board = x / 8, at = x % 8;
                        var wood = at == 0 ? Hex(0xE8C47A) : (y * 3 + board * 17 + at / 3) % 23 == 0 ? Hex(0x6E4A2E) : board % 2 == 0 ? Hex(0x8E623C) : Hex(0x7E5634);
                        if (at == 0 && (y + board * 11) % 19 < 5) wood = Hex(0x5A3C26);
                        c.Set(x, y, y is 8 or 9 ? Hex(0x5A3C26) : wood);
                    }
                foreach (var (hx, hy) in new[] { (30, 14), (30, 15), (30, 16), (31, 17), (31, 13), (32, 18), (33, 18), (34, 17), (34, 13), (35, 14), (35, 15), (35, 16) }) c.Set(hx, hy, Hex(0xB8BEC6));
                for (int y = 10; y <= 13; y++) c.Set(5, y, Hex(0x3A2A22));
                for (int y = 14; y <= 20; y++) for (int x = 3; x <= 7; x++) c.Set(x, y, y is 14 or 20 ? Hex(0x3A3438) : x is 3 or 7 ? Hex(0x6E5A3A) : Color.Lerp(Hex(0xFFE9A0), Hex(0xF2A83A), (y - 15) / 5f));
                for (int y = 38; y < BustH; y++)
                    for (int x = 0; x < BustW; x++)
                    {
                        int top = 40 + (int)(MathF.Sin(x * 0.4f) * 1.5f + MathF.Abs(x - 20) * -0.15f);
                        if (y >= top) c.Set(x, y, ((x * 7 + y * 11) % 9) switch { 0 => Hex(0xF2D27A), 1 or 2 => Hex(0xB88A3A), _ => Hex(0xD8B058) });
                    }
                break;

            case BustScene.Evening:
                // Dusk over the village: a rose sky, the first stars, roofs in shadow with their windows lit.
                Gradient(Hex(0x3E3A6E), Hex(0xC8648A), 0, 18);
                Gradient(Hex(0xC8648A), Hex(0xF8BE7E), 19, 31);
                foreach (var (sx, sy) in new[] { (4, 4), (12, 8), (27, 3), (35, 7), (31, 13), (8, 13) }) c.Set(sx, sy, Hex(0xFFF3D6));
                for (int y = 3; y <= 8; y++) for (int x = 17; x <= 22; x++) if (Vector2.Distance(new Vector2(x, y), new Vector2(19, 5.5f)) < 3 && Vector2.Distance(new Vector2(x, y), new Vector2(21, 4.5f)) > 2.4f) c.Set(x, y, Hex(0xFFF0C8));
                for (int x = 0; x < BustW; x++)
                    for (int y = 30 + (int)(MathF.Sin(x * 0.17f + 1) * 2); y < BustH; y++) c.Set(x, y, Hex(0x5E4468));
                foreach (var (hx, hw, hy) in new[] { (-3, 14, 25), (27, 15, 22) })
                {
                    for (int y = hy; y < BustH; y++)
                        for (int x = hx; x < hx + hw; x++)
                        {
                            int slope = Math.Abs(x * 2 - (hx * 2 + hw - 1)) / 2;
                            if (y < hy + slope) continue;
                            c.Set(x, y, y < hy + slope + 3 ? Hex(0x3A2A46) : Hex(0x4A3654));
                        }
                    for (int wy = 0; wy < 2; wy++)
                        for (int y = 0; y < 4; y++) for (int x = 0; x < 3; x++) c.Set(hx + hw / 2 - 1 + x + (wy == 0 ? 0 : hx < 0 ? 2 : -2), hy + 9 + wy * 8 + y, y == 0 ? Hex(0xFFE9A8) : Hex(0xF6B84E));
                }
                break;

            default:
                // The village: sky, the hills with a little church on one, a hedge in flower.
                Gradient(Hex(0xA6D4EE), Hex(0xE8F2EC), 0, 30);
                Cloud(9, 7, 7);
                Cloud(31, 12, 5);
                for (int x = 0; x < BustW; x++)
                {
                    int far = 24 + (int)(MathF.Sin(x * 0.16f + 2) * 3);
                    for (int y = far; y < BustH; y++) c.Set(x, y, Hex(0xA8CCA0));
                    int hill = 29 + (int)(MathF.Sin(x * 0.25f) * 3 + MathF.Sin(x * 0.11f + 1) * 2);
                    for (int y = hill; y < BustH; y++) c.Set(x, y, y == hill ? Hex(0xB4D884) : (x * 3 + y * 7) % 17 == 0 ? Hex(0x7EAE5A) : Hex(0x8FBF6A));
                }
                for (int y = 17; y <= 24; y++) for (int x = 33; x <= 36; x++) c.Set(x, y, x == 33 ? Hex(0xF4ECDC) : Hex(0xD8CCB8));
                for (int y = 11; y <= 16; y++) for (int x = 33; x <= 36; x++) if (Math.Abs(x * 2 - 69) <= (y - 10)) c.Set(x, y, Hex(0x8A4A3A));
                c.Set(34, 20, Hex(0x5A4A5A));
                for (int y = 41; y < BustH; y++)
                    for (int x = 0; x < BustW; x++)
                        c.Set(x, y, y == 41 && x % 3 == 0 ? c.Get(x, y) : (x * 5 + y * 3) % 7 == 0 ? Hex(0x7EB454) : (x + y * 3) % 5 == 0 ? Hex(0x3E6E34) : Hex(0x558A42));
                foreach (var (fx, fy) in new[] { (2, 44), (6, 48), (35, 45), (38, 50), (3, 51), (33, 51) })
                {
                    c.Set(fx, fy, Hex(0xF2A8C0)); c.Set(fx + 1, fy, Hex(0xE07A9A)); c.Set(fx, fy + 1, Hex(0xE07A9A));
                }
                break;
        }
        // A soft dark edge, so the person stands out from it.
        for (int y = 0; y < BustH; y++)
            for (int x = 0; x < BustW; x++)
            {
                float edge = Math.Min(Math.Min(x, BustW - 1 - x), Math.Min(y, BustH - 1 - y));
                if (edge < 3) c.Set(x, y, c.Get(x, y).Mul(0.82f + edge * 0.06f));
            }
        return c;
    }
}
