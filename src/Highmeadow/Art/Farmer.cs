using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

/// <summary>
/// The farmer (and the travelling merchants), built in layers from an <see cref="Appearance"/>:
/// body and face, hair, then clothes. Each look is painted once and kept.
/// A sheet has its frames across (stand, step A, step B, then the poses: sitting, two of waving,
/// crouching, blinking and the rest below) and 3 directions (down, up, right) down; each frame is 16x28 with the
/// feet at the bottom.
/// </summary>
public static partial class Sprites
{
    public const int FarmerW = 16, FarmerH = 28;

    /// <summary>Frames on a farmer sheet after the three walking ones.</summary>
    public const int PoseSit = 3, PoseWaveA = 4, PoseWaveB = 5, PoseCrouch = 6, PoseBlink = 7;

    /// <summary>The three walking frames again with an arm held out in front, to carry a torch (side view).</summary>
    public const int PoseTorch = 8;

    /// <summary>How many rows lower than usual the head sits in a frame: seated, crouched, bowing, or at the bottom of a step.</summary>
    public static int HeadSink(int frame) => frame switch { PoseSit => 4, PoseCrouch => 3, PoseBow => 2, 1 or 2 or PoseTorch + 1 or PoseTorch + 2 or PoseMouthA or PoseMouthB or PoseHoldA or PoseHoldB => 1, _ => 0 };

    /// <summary>Coming down from a jump: knees drawn up under the body.</summary>
    public const int PoseAir = 11;

    /// <summary>
    /// Emote poses (see Play.Emotes): both arms up (two ways), clapping (hands together and apart),
    /// hands on hips, a hand at the mouth, a hand at the brow, two dance steps, a shrug, a bow,
    /// flexing, and holding something in front (a guitar).
    /// </summary>
    public const int PoseCheerA = 12, PoseCheerB = 13, PoseClap = 14, PoseClapOpen = 15, PoseHips = 16, PoseMouth = 17,
        PoseBrow = 18, PoseDanceA = 19, PoseDanceB = 20, PoseShrug = 21, PoseBow = 22, PoseFlex = 23, PoseHold = 24;

    /// <summary>A hand at the mouth while the feet go on: the two steps, and in the air (to eat, drink or smoke on the run).</summary>
    public const int PoseMouthA = 25, PoseMouthB = 26, PoseMouthAir = 27;

    /// <summary>Whether a hand is at the mouth in this frame.</summary>
    public static bool HandAtMouth(int frame) => frame is PoseMouth or PoseMouthA or PoseMouthB or PoseMouthAir;

    /// <summary>The same with both hands in front: an instrument, played on the run.</summary>
    public const int PoseHoldA = 28, PoseHoldB = 29, PoseHoldAir = 30;

    /// <summary>
    /// On horseback, upright with a hand on the reins: the body down to the hips, and (a frame of its own, because there's more
    /// leg than room below) the legs astride, from the hips in its first row to the boots in the stirrups.
    /// </summary>
    public const int PoseRide = 31, PoseRideLegs = 32;

    /// <summary>The row of a frame where the hips are, for sitting the rider down on something.</summary>
    public const int RiderHips = Top + 19;

    public const int FarmerFrames = 33;

    /// <summary>Rows above the old 24-pixel frame, so tall hats fit.</summary>
    const int Top = 4;

    public static readonly Color[] SkinTones =
    {
        Hex(0xF7D7C0), Hex(0xF2C29B), Hex(0xD9A577), Hex(0xB97E52), Hex(0x8E5A3A), Hex(0x5E3A26),
    };

    public static readonly Color[] HairColors =
    {
        Hex(0x2B2329), Hex(0x6B4226), Hex(0x9A6A3A), Hex(0xD9B45C), Hex(0xC0612E), Hex(0x7E2F28), Hex(0xD3D6DD), Hex(0x6A3F7A),
        Hex(0x3A5A8A), Hex(0xE07A9A), Hex(0x4A7A4A),   // and the dyed: blue, rose and moss green
        Hex(0xF4EAD0), Hex(0xC8963E), Hex(0x8A8078), Hex(0x8A4A2A),  // platinum, honey, ash, chestnut
        Hex(0xB3263E), Hex(0x2E8C8C), Hex(0x8ED4B4), Hex(0xB39AE0), Hex(0x7FB8E8), // cherry, teal, mint, lilac, sky
    };

    public static readonly string[] HairColorNames =
    {
        "Black", "Dark brown", "Brown", "Blond", "Ginger", "Russet", "Silver", "Plum", "Blue", "Rose", "Moss",
        "Platinum", "Honey", "Ash", "Chestnut", "Cherry", "Teal", "Mint", "Lilac", "Sky",
    };

    // Make-up: the first of each is "none" and has no colour.
    public static readonly string[] LipNames = { "None", "Rose", "Red", "Berry", "Coral", "Plum", "Nude", "Pink gloss" };
    public static readonly Color[] LipColors =
        { default, Hex(0xD9607A), Hex(0xC8283A), Hex(0x8E2450), Hex(0xF07A5E), Hex(0x6E3A6A), Hex(0xC98A78), Hex(0xF2A0B8) };
    public static readonly string[] ShadowNames = { "None", "Lilac", "Sky", "Moss", "Gold", "Smoke", "Rose", "Teal" };
    public static readonly Color[] ShadowColors =
        { default, Hex(0x9E7AC8), Hex(0x6FA8DC), Hex(0x6E9A5A), Hex(0xD9B45C), Hex(0x5A5560), Hex(0xD98AA0), Hex(0x3F8F8F) };
    public static readonly string[] BlushNames = { "None", "Pink", "Peach", "Rose", "Coral" };
    public static readonly Color[] BlushColors = { default, Hex(0xF29AAE), Hex(0xF2AE8A), Hex(0xE07A8A), Hex(0xF08A70) };
    public static readonly string[] MarkNames = { "None", "Freckles", "Beauty mark", "Both" };

    public static readonly Color[] EyeColors = { Hex(0x2B1D2E), Hex(0x3A6FB8), Hex(0x3E8A4A), Hex(0x8A6A2E), Hex(0x6E7A86) };

    public static readonly string[] HairStyleNames =
    {
        "Short", "Long", "Ponytail", "Bun", "Spiky", "Braids", "Curly", "Bob", "Mohawk",
        "Pixie", "Pigtails", "Wavy", "Very long", "Afro", "Buzz", "Top knot", "Side braid", "Swept", "Space buns", "Bald",
    };

    /// <summary>Painted farmer sheets by look; see <see cref="PaintedCache"/>.</summary>
    static readonly PaintedCache FarmerSheets = new(160);

    /// <summary>Source rectangle on a farmer sheet. dir: 0 down, 1 up, 2 left, 3 right (left is drawn flipped).</summary>
    public static Rectangle FarmerFrame(int dir, int frame)
    {
        int row = dir switch { 0 => 0, 1 => 1, _ => 2 };
        return new Rectangle(frame * FarmerW, row * FarmerH, FarmerW, FarmerH);
    }

    /// <summary>For checking looks: the farmer standing, facing down, up and sideways, side by side.</summary>
    public static Sprite FarmerPreview(Appearance look)
    {
        var c = new Canvas(FarmerW * 3, FarmerH);
        for (int dir = 0; dir < 3; dir++) c.Blit(PaintFarmer(look, dir, 0), dir * FarmerW, 0);
        return c.ToTexture(_gd);
    }

    public static Sprite FarmerSheet(Appearance look)
    {
        var key = look.Key;
        return FarmerSheets.TryGet(key, out var have) ? have : FarmerSheets.Keep(_gd, key, PaintFarmerSheet(look));
    }

    /// <summary>Whether this look's sheet is painted already (so drawing it costs nothing).</summary>
    public static bool HasFarmerSheet(string key) => FarmerSheets.Has(key);

    /// <summary>
    /// Paints a whole sheet into a canvas. It touches nothing shared, so it can run on a worker
    /// thread; <see cref="KeepFarmerSheet"/> then uploads it.
    /// </summary>
    public static Canvas PaintFarmerSheet(Appearance look)
    {
        var sheet = new Canvas(FarmerW * FarmerFrames, FarmerH * 3);
        for (int dir = 0; dir < 3; dir++)
            for (int frame = 0; frame < FarmerFrames; frame++)
                sheet.Blit(PaintFarmer(look, dir, frame), frame * FarmerW, dir * FarmerH);
        return sheet;
    }

    /// <summary>Uploads a sheet painted ahead of time (unless that look got painted meanwhile).</summary>
    public static void KeepFarmerSheet(string key, Canvas sheet) => FarmerSheets.Keep(_gd, key, sheet);

    // ───────────────────────── Palettes ─────────────────────────

    static Dictionary<char, Color> BodyPal(Appearance a)
    {
        var skin = SkinTones[Math.Clamp(a.Skin, 0, SkinTones.Length - 1)];
        var hair = HairColors[Math.Clamp(a.HairColor, 0, HairColors.Length - 1)];
        return new Dictionary<char, Color>
        {
            ['s'] = skin, ['S'] = skin.Mul(0.86f), ['k'] = Color.Lerp(skin, Hex(0xE0605A), 0.35f),
            ['e'] = EyeColors[Math.Clamp(a.Eyes, 0, EyeColors.Length - 1)],
            ['h'] = hair, ['H'] = hair.Mul(0.72f), ['g'] = Color.Lerp(hair, Color.White, 0.3f),
        };
    }

    static Dictionary<char, Color> ClothPal(ClothingDef? c, Color skin)
    {
        var main = c != null ? Rgb(c.Main) : Hex(0x5C8F3E);
        var trim = c != null ? Rgb(c.Trim) : Hex(0xE8E0CF);
        return new Dictionary<char, Color>
        {
            ['m'] = main, ['M'] = main.Mul(0.74f), ['l'] = Color.Lerp(main, Color.White, 0.25f),
            ['n'] = trim, ['N'] = trim.Mul(0.74f),
            ['s'] = skin, ['S'] = skin.Mul(0.86f),
            // Fixed colours for flowers and lacing.
            ['w'] = Hex(0xF4F0E6), ['y'] = Hex(0xF2C14E), ['r'] = Hex(0xD9435E), ['b'] = Hex(0x6A8FE0), ['g'] = Hex(0x4FAE6A),
        };
    }

    static Color Rgb(uint rgb) => Hex(rgb);

    // ───────────────────────── Painting one frame ─────────────────────────

    static Canvas PaintFarmer(Appearance a, int dir, int frame)
    {
        var c = new Canvas(FarmerW, FarmerH);
        if (frame == PoseRideLegs) return PaintRidersLegs(c, a, dir);
        bool rides = frame == PoseRide;
        var body = BodyPal(a);
        var skin = body['s'];
        bool sit = frame == PoseSit, crouch = frame == PoseCrouch, wave = frame is PoseWaveA or PoseWaveB;
        bool torch = frame is >= PoseTorch and < PoseAir, air = frame is PoseAir or PoseMouthAir or PoseHoldAir;
        int walk = torch ? frame - PoseTorch : frame <= 2 ? frame : frame is PoseMouthA or PoseHoldA ? 1 : frame is PoseMouthB or PoseHoldB ? 2 : 0; // the walking frame the clothes are drawn from
        bool emote = frame >= PoseCheerA;
        int drop = sit ? 4 : crouch ? 3 : frame == PoseBow ? 2 : 0; // how far the upper body sinks
        int bob = walk == 0 ? 0 : 1;
        int head = Top + bob + drop;

        var hat = ClothingDb.Get(a.Hat);
        var top = ClothingDb.Get(a.Top);
        var bottom = ClothingDb.Get(a.Bottom);
        var shoes = ClothingDb.Get(a.Shoes);
        var cloak = ClothingDb.Get(a.Cloak);
        var glasses = ClothingDb.Get(a.Glasses);
        var neck = ClothingDb.Get(a.Neck);
        var wrist = ClothingDb.Get(a.Wrist);
        var pack = ClothingDb.Get(a.Back);
        int shoulders = Top + 12 + bob + drop;
        var topPal = ClothPal(top, skin);
        int topStyle = top?.Style ?? ClothingDb.Tunic;
        bool longTop = topStyle is ClothingDb.Robe or ClothingDb.Dress;

        // Behind everything: the cloak hanging down the back (seen from the front and side), and a pack.
        if (cloak != null && dir != 1) PaintCape(c, cloak, dir, walk, air, shoulders, over: false);
        if (pack != null) PaintBack(c, pack, dir, shoulders, behind: true);

        // Legs and shoes. Sitting, the knees come forward over the lap, so they're drawn after the top.
        var legPal = ClothPal(bottom, skin);
        var shoePal = ClothPal(shoes, skin);
        int legStyle = bottom?.Style ?? 0;
        if (crouch)
        {
            c.Ascii(BentLegs(CrouchLegs, dir, legStyle), legPal, 0, Top + 20);
            c.Ascii(dir >= 2 ? CrouchShoesSide : CrouchShoesFront, shoePal, 0, Top + 23);
        }
        else if (air)
        {
            // Tucked: the knees come up and out, and the shoes hang a row higher.
            c.Ascii(BentLegs(CrouchLegs, dir, legStyle), legPal, 0, Top + 19);
            c.Ascii(dir >= 2 ? CrouchShoesSide : CrouchShoesFront, shoePal, 0, Top + 22);
        }
        else if (rides) c.Ascii(new[] { dir >= 2 ? ".....mmmmmm....." : "....mmmmmmmm...." }, legPal, 0, Top + 19);
        else if (!sit)
        {
            c.Ascii(Legs(dir, walk, legStyle), legPal, 0, Top + 19);
            c.Ascii(Shoes(dir, walk, shoes?.Style ?? 0), shoePal, 0, Top + 19);
        }

        // Upper body.
        c.Ascii(TopRows(dir, walk, topStyle), topPal, 0, Top + 12 + bob + drop);
        if (a.Female && dir <= 1) Waist(c, topPal, Top + 12 + bob + drop);
        if (longTop && !sit) c.Ascii(TopSkirt(dir, topStyle).Take(rides ? 1 : 3).ToArray(), topPal, 0, Top + 19 + drop);
        if (sit && dir != 1)
        {
            c.Ascii(BentLegs(SitLegs, dir, legStyle), legPal, 0, Top + 20);
            if (longTop) c.Ascii(TopSkirt(dir, topStyle).Take(2).ToArray(), topPal, 0, Top + 20);
            c.Ascii(dir >= 2 ? SitShoesSide : SitShoesFront, shoePal, 0, Top + 23);
        }

        // The cloak covers the back when walking away, and a pack sits over it.
        if (cloak != null && dir == 1) PaintCape(c, cloak, dir, walk, air, shoulders, over: false);
        if (neck != null && !(sit && dir == 1)) PaintNeck(c, neck, dir, shoulders);

        // Head, hair, hat.
        var face = dir switch { 0 => FaceDown, 1 => FaceUp, _ => FaceSide };
        if (frame is PoseBlink or PoseBow) face = face.Select(r => r.Replace('e', 'S')).ToArray();
        c.Ascii(face, body, 0, head);
        PaintFace(c, a, dir, head, skin);
        if (frame is PoseCheerA or PoseCheerB or PoseDanceA or PoseDanceB && dir != 1)
        {
            // A big open smile.
            var mouth = Hex(0x7A2E2E);
            if (dir == 0) { c.Set(7, head + 10, mouth); c.Set(8, head + 10, mouth); }
            else c.Set(11, head + 10, mouth);
        }
        var hair = Hair(dir, a.HairStyle);
        string[]? hatRows = null;
        int hatY = 0;
        if (hat != null)
        {
            (hatRows, hatY) = HatRows(dir, hat.Style);
            // A hat that covers the head pushes the hair down under it: nothing above its brim may
            // poke out over the crown or past the sides (spikes, a bun, a mohawk). Bands like a
            // circlet or a wreath sit on the hair, so it shows round them.
            if (hat.Style is not (ClothingDb.Circlet or ClothingDb.Wreath or ClothingDb.Crown))
            {
                int brim = hatY + hatRows.Length - 1;
                hair = hair.Select((r, i) => i <= brim ? new string('.', r.Length) : r).ToArray();
            }
        }
        c.Ascii(hair, body, 0, head);
        if (glasses != null) PaintGlasses(c, glasses, dir, head);
        // Over the hair: a pack on the back (or its straps), a hood lying at the nape, a fur collar, a clasp.
        if (pack != null) PaintBack(c, pack, dir, shoulders, behind: false);
        if (cloak != null) PaintCape(c, cloak, dir, walk, air, shoulders, over: true);
        if (hatRows != null) c.Ascii(hatRows, ClothPal(hat!, skin), 0, head + hatY);

        if (wave) RaiseArm(c, dir, frame == PoseWaveB, topPal, skin);
        if (rides) EmoteArms(c, dir, frame, topPal, skin, Top + 12);
        else if (emote) EmoteArms(c, dir, HandAtMouth(frame) ? PoseMouth : frame >= PoseHoldA ? PoseHold : frame, topPal, skin, Top + 12 + bob + drop);
        if (torch && dir >= 2) HoldOut(c, topPal, skin, bob);
        if (crouch && dir >= 2)
        {
            // Reaching forward and down to the ground.
            c.Set(10, Top + 17, topPal['m']);
            c.Set(11, Top + 18, topPal['m']);
            c.Set(12, Top + 19, skin);
            c.Set(12, Top + 20, skin);
        }
        if (wrist != null && !emote)
        {
            int pose = dir < 2 ? (sit || crouch ? 3 : 0) : torch ? 1 : wave ? 2 : crouch || sit ? 3 : 0;
            PaintWrist(c, wrist, dir, shoulders, pose);
        }

        c.Outline(Outline);
        if (rides) for (int y = RiderHips + 1; y < FarmerH; y++) for (int x = 0; x < FarmerW; x++) c.Set(x, y, Color.Transparent);   // (the legs join on here)
        return c;
    }

    // Astride, from the hips down: from the front and behind one leg on either side of the horse, from the side the near one,
    // the knee forward and the heel back under it.
    static readonly string[] RideLegsFront =
    {
        "....mmmmmmmm....", "..mmmmmmmmmmmm..", ".mmmm......mmmm.", ".mmM........Mmm.", ".mmM........Mmm.", ".mmM........Mmm.", ".mmM........Mmm.",
    };
    static readonly string[] RideLegsSide =
    {
        ".....mmmmmm.....", ".....mmmmmmm....", ".....mmmmmmmm...", "......MMMmmmm...", ".........mmmm...", ".........mmm....", "........mmmm....", "........mmm.....", ".......mmm......",
    };
    static readonly string[] RideSkirtFront =
    {
        "....mmmmmmmm....", "..mmmmmmmmmmmm..", ".mmmmmmmmmmmmmm.", ".mmmM......Mmmm.", ".mmmM......Mmmm.", ".nnnn......nnnn.",
    };
    static readonly string[] RideSkirtSide =
    {
        ".....mmmmmm.....", "....mmmmmmmm....", "....mmmmmmmmm...", "....mmMmmMmmm...", "....mmMmmMmmm...", "....mmMmmMmm....", "....nnnnnnnn....",
    };

    static Canvas PaintRidersLegs(Canvas c, Appearance a, int dir)
    {
        var skin = BodyPal(a)['s'];
        var (top, bottom, shoes) = (ClothingDb.Get(a.Top), ClothingDb.Get(a.Bottom), ClothingDb.Get(a.Shoes));
        bool side = dir >= 2, robe = top?.Style is ClothingDb.Robe or ClothingDb.Dress;
        int style = bottom?.Style ?? 0;
        var legs = (side ? RideLegsSide : RideLegsFront).Select(r => r.ToCharArray()).ToArray();
        // Shorts and skirts show the knees.
        if (style is ClothingDb.Shorts or ClothingDb.Skirt)
            for (int i = side ? 4 : 3; i < legs.Length; i++) { Recolor(legs[i], 'm', 's'); Recolor(legs[i], 'M', 'S'); }
        c.Ascii(legs.Select(r => new string(r)).ToArray(), ClothPal(bottom, skin), 0, 0);
        // A long skirt, a dress or a robe falls over the saddle on both sides.
        if (robe) c.Ascii(side ? RideSkirtSide : RideSkirtFront, ClothPal(top, skin), 0, 0);
        else if (style == ClothingDb.LongSkirt) c.Ascii(side ? RideSkirtSide : RideSkirtFront, ClothPal(bottom, skin), 0, 0);
        else if (style == ClothingDb.Skirt) c.Ascii((side ? RideSkirtSide : RideSkirtFront).Take(3).ToArray(), ClothPal(bottom, skin), 0, 0);
        char cuff = shoes?.Style is ClothingDb.FurBoots ? 'n' : shoes?.Style == ClothingDb.Clogs ? 'l' : 'm';
        c.Ascii(side ? new[] { $".......{cuff}{cuff}{cuff}......", ".......mmmmm....", ".......MMMMM...." }
            : new[] { $".{cuff}{cuff}{cuff}........{cuff}{cuff}{cuff}.", ".mmm........mmm.", ".MMM........MMM." }, ClothPal(shoes, skin), 0, side ? 9 : 7);
        c.Outline(Outline);
        // (The hips are the body's: no line between the two.)
        for (int x = side ? 5 : 4; x < (side ? 11 : 12); x++) if (c.Get(x, 0) == Outline) c.Set(x, 0, Color.Transparent);
        return c;
    }

    /// <summary>A female farmer's top draws in at the waist: the two body columns above the hips take the shade.</summary>
    static void Waist(Canvas c, Dictionary<char, Color> top, int shoulders)
    {
        Color main = top['m'], shade = top['M'], light = top['l'];
        for (int y = shoulders + 4; y <= shoulders + 5; y++)
            foreach (int x in new[] { 4, 11 })
            {
                var p = c.Get(x, y);
                if (p == main || p == light) c.Set(x, y, shade);
            }
    }

    /// <summary>
    /// Lashes on a female farmer, then make-up, freckles and a beauty mark, painted on the face before
    /// the hair goes over it. From the front the eyes sit at (6, 8) and (9, 8) of the head; from the
    /// side (facing right) at (12, 8).
    /// </summary>
    static void PaintFace(Canvas c, Appearance a, int dir, int head, Color skin)
    {
        if (dir == 1) return;
        var lash = Hex(0x2B1D2E);
        var freckle = Color.Lerp(skin.Mul(0.7f), Hex(0x8A4A2A), 0.35f);
        var mole = Color.Lerp(skin.Mul(0.45f), Hex(0x3A2018), 0.5f);
        void Dot(int x, int y, Color col) { if (c.Get(x, head + y).A > 0) c.Set(x, head + y, col); }
        int blush = Math.Clamp(a.BlushShown, 0, BlushColors.Length - 1);
        int shadow = Math.Clamp(a.ShadowShown, 0, ShadowColors.Length - 1);
        int lips = Math.Clamp(a.LipsShown, 0, LipColors.Length - 1);
        bool freckles = a.Marks is 1 or 3, beauty = a.Marks is 2 or 3;
        if (dir == 0)
        {
            if (blush > 0) foreach (int x in new[] { 4, 5, 10, 11 }) Dot(x, 9, BlushColors[blush]);
            if (freckles) foreach (var (x, y) in new[] { (4, 9), (6, 9), (9, 9), (11, 9), (5, 10) }) Dot(x, y, freckle);
            if (shadow > 0) { Dot(6, 7, ShadowColors[shadow]); Dot(9, 7, ShadowColors[shadow]); }
            if (a.Female) { Dot(5, 7, lash); Dot(10, 7, lash); }
            if (lips > 0) { Dot(7, 10, LipColors[lips]); Dot(8, 10, LipColors[lips].Mul(0.85f)); }
            if (beauty) Dot(10, 10, mole);
        }
        else
        {
            if (blush > 0) { Dot(9, 9, BlushColors[blush]); Dot(10, 9, BlushColors[blush]); }
            if (freckles) foreach (var (x, y) in new[] { (9, 9), (11, 9), (10, 8) }) Dot(x, y, freckle);
            if (shadow > 0) Dot(12, 7, ShadowColors[shadow]);
            if (a.Female) Dot(11, 7, lash);
            if (lips > 0) Dot(11, 10, LipColors[lips]);
            if (beauty) Dot(10, 10, mole);
        }
    }

    /// <summary>Lifts the farmer's arm into a wave: up beside the head from the front or back, forward from the side.</summary>
    static void RaiseArm(Canvas c, int dir, bool b, Dictionary<char, Color> top, Color skin)
    {
        Color sleeve = top['m'], shade = top['M'];
        int y = Top + 12; // the shoulders
        if (dir >= 2)
        {
            // The arm usually hangs down the middle of the side view; tuck it away and hold it out in front.
            for (int yy = y + 2; yy <= y + 5; yy++)
                for (int x = 6; x <= 9; x++)
                    if (c.Get(x, yy) == shade) c.Set(x, yy, sleeve);
            for (int x = 6; x <= 9; x++)
                if (c.Get(x, y + 6) == skin) c.Set(x, y + 6, shade);
            c.Set(10, y + 1, sleeve);
            c.Set(11, y, sleeve);
            c.Set(12, y - 1, sleeve);
            c.Set(13, y - 2 - (b ? 1 : 0), skin);
            c.Set(13, y - 3 - (b ? 1 : 0), skin);
            return;
        }
        // Front and back: the arm on the right of the picture goes up.
        for (int yy = y + 1; yy <= y + 6; yy++) c.Set(13, yy, Color.Transparent);
        c.Set(12, y + 6, Color.Transparent);
        c.Set(13, y, sleeve);
        c.Set(14, y - 1, sleeve);
        c.Set(14, y - 2, sleeve);
        int hx = b ? 13 : 14;
        c.Set(hx, y - 3, skin);
        c.Set(hx, y - 4, skin);
        c.Set(hx == 14 ? 13 : 14, y - 3, skin);
    }

    // Where the arms go in each emote pose: points from the shoulder to the hand (the top left of a
    // 2x2 brush), as (x, rows below the shoulders). Front (the left and right arm of the picture,
    // null if it stays down), back, and side (facing right; the near arm only).
    static Point[] A(params int[] xy) => Enumerable.Range(0, xy.Length / 2).Select(i => new Point(xy[i * 2], xy[i * 2 + 1])).ToArray();

    static readonly Dictionary<int, (Point[]? L, Point[]? R, Point[]? BackR, Point[] Side)> EmotePoses = new()
    {
        [PoseCheerA] = (A(2, 1, 1, -2, 0, -6), A(12, 1, 13, -2, 14, -6), null, A(7, 1, 8, -2, 9, -7)),
        [PoseCheerB] = (A(2, 1, 1, -3, 1, -7), A(12, 1, 13, -3, 13, -7), null, A(7, 1, 9, -3, 10, -6)),
        [PoseClap] = (A(2, 1, 3, 4, 6, 3), A(12, 1, 11, 4, 8, 3), null, A(7, 1, 8, 4, 11, 3)),
        [PoseClapOpen] = (A(2, 1, 3, 4, 5, 3), A(12, 1, 11, 4, 9, 3), null, A(7, 1, 8, 4, 12, 2)),
        [PoseHips] = (A(2, 1, 0, 3, 3, 5), A(12, 1, 14, 3, 11, 5), null, A(7, 1, 5, 3, 6, 5)),
        [PoseMouth] = (null, A(12, 1, 12, 4, 10, 1, 8, -3), A(12, 1, 13, 0, 12, -2), A(7, 1, 9, 4, 11, -3)),
        [PoseBrow] = (null, A(12, 1, 14, -1, 10, -6), A(12, 1, 14, -2, 12, -5), A(7, 1, 10, 0, 12, -6)),
        [PoseDanceA] = (A(2, 1, 1, -2, 0, -6), A(12, 1, 14, 2), null, A(7, 1, 8, -2, 9, -7)),
        [PoseDanceB] = (A(2, 1, 0, 2), A(12, 1, 13, -2, 14, -6), null, A(7, 1, 10, 3, 12, 3)),
        [PoseShrug] = (A(2, 1, 2, 4, 0, 3), A(12, 1, 12, 4, 14, 3), null, A(7, 1, 8, 4, 11, 3)),
        [PoseBow] = (A(2, 1, 4, 4, 6, 5), A(12, 1, 10, 4, 8, 5), null, A(7, 1, 9, 4, 10, 5)),
        [PoseFlex] = (A(2, 1, 0, 1, 0, -2), A(12, 1, 14, 1, 14, -2), null, A(7, 1, 10, 1, 10, -2)),
        [PoseHold] = (A(2, 1, 1, 2, 1, 0), A(12, 1, 12, 3, 9, 4), null, A(7, 1, 8, 4, 10, 4)),
        [PoseRide] = (A(2, 1, 2, 4, 5, 5), A(12, 1, 12, 4, 9, 5), A(12, 1, 13, 4, 11, 5), A(7, 1, 9, 4, 12, 4)),
    };

    /// <summary>Paints the arms of an emote pose over the finished farmer, the hands bare.</summary>
    static void EmoteArms(Canvas c, int dir, int frame, Dictionary<char, Color> top, Color skin, int y)
    {
        if (!EmotePoses.TryGetValue(frame, out var p)) return;
        Color sleeve = top['m'], shade = top['M'];
        if (dir >= 2)
        {
            // The near arm hangs down the middle of the side view: tuck it away, then lift it.
            for (int yy = y + 2; yy <= y + 5; yy++)
                for (int x = 6; x <= 9; x++)
                    if (c.Get(x, yy) == shade) c.Set(x, yy, sleeve);
            for (int x = 6; x <= 9; x++)
                if (c.Get(x, y + 6) == skin) c.Set(x, y + 6, shade);
            Limb(c, p.Side, y, sleeve, skin);
            return;
        }
        var right = dir == 1 && p.BackR != null ? p.BackR : p.R;
        if (p.L != null) { ClearArm(c, 2, y); Limb(c, p.L, y, sleeve, skin); }
        if (right != null) { ClearArm(c, 12, y); Limb(c, right, y, sleeve, skin); }
    }

    static void ClearArm(Canvas c, int x, int y)
    {
        for (int yy = y + 1; yy <= y + 6; yy++)
        {
            c.Set(x, yy, Color.Transparent);
            c.Set(x + 1, yy, Color.Transparent);
        }
    }

    static void Limb(Canvas c, Point[] pts, int y, Color sleeve, Color skin)
    {
        for (int i = 0; i + 1 < pts.Length; i++) c.Line(pts[i].X, y + pts[i].Y, pts[i + 1].X, y + pts[i + 1].Y, sleeve, 2);
        var h = pts[^1];
        c.Rect(h.X, y + h.Y, 2, 2, skin);
    }

    /// <summary>
    /// From the side, tucks away the arm that hangs down the middle and holds it out in front at
    /// waist height, the hand closed round a torch at (13, shoulders + 3).
    /// </summary>
    static void HoldOut(Canvas c, Dictionary<char, Color> top, Color skin, int bob)
    {
        Color sleeve = top['m'], shade = top['M'];
        int y = Top + 12 + bob; // the shoulders
        for (int yy = y + 2; yy <= y + 5; yy++)
            for (int x = 6; x <= 9; x++)
                if (c.Get(x, yy) == shade) c.Set(x, yy, sleeve);
        for (int x = 6; x <= 9; x++)
            if (c.Get(x, y + 6) == skin) c.Set(x, y + 6, shade);
        c.Set(11, y + 2, sleeve);
        c.Set(12, y + 3, sleeve);
        c.Set(13, y + 3, skin);
        c.Set(13, y + 4, skin);
    }

    // ───────────────────────── Sitting and crouching ─────────────────────────

    // Rows from Top + 20 down: front view (down and up), then the side view.
    static readonly string[][] SitLegs =
    {
        new[] { "....mmmmmmmm....", "....MmmMMmmM....", ".....mm..mm....." },
        new[] { ".....mmmmmmm....", ".....MMMMMMmm...", "...........mm..." },
    };

    static readonly string[][] CrouchLegs =
    {
        new[] { "....mmmmmmmm....", "...mmm....mmm...", "...mm......mm..." },
        new[] { ".....mmmmmmm....", "....mm....mmm...", "....mm.....mm..." },
    };

    static readonly string[] SitShoesFront = { "....mmm..mmm...." };
    static readonly string[] SitShoesSide = { "...........mmmm." };
    static readonly string[] CrouchShoesFront = { "...mmm....mmm..." };
    static readonly string[] CrouchShoesSide = { "....mmm....mmm.." };

    static string[] BentLegs(string[][] set, int dir, int style)
    {
        var rows = set[dir >= 2 ? 1 : 0].Select(r => r.ToCharArray()).ToArray();
        if (style is ClothingDb.Shorts or ClothingDb.Skirt) Recolor(rows[^1], 'm', 's');
        return rows.Select(r => new string(r)).ToArray();
    }

    // ───────────────────────── Faces ─────────────────────────

    static readonly string[] FaceDown =
    {
        "................",
        "................",
        "................",
        "................",
        "......ssss......",
        "....ssssssss....",
        "...ssssssssss...",
        "...ssssssssss...",
        "...sssessesss...",
        "...sskssssksS...",
        "....sSssssSs....",
        "......SSSS......",
    };

    static readonly string[] FaceUp =
    {
        "................",
        "................",
        "................",
        "................",
        "......ssss......",
        "....ssssssss....",
        "...ssssssssss...",
        "...ssssssssss...",
        "...ssssssssss...",
        "...ssssssssss...",
        "....ssssssss....",
        "......SSSS......",
    };

    static readonly string[] FaceSide =
    {
        "................",
        "................",
        "................",
        "................",
        ".....sssssss....",
        "....sssssssss...",
        "....sssssssss...",
        "....sssssssss...",
        "....sssssssess..",
        "....sssssskss...",
        ".....ssSsssS....",
        "......SSSS......",
    };

    // ───────────────────────── Hair ─────────────────────────

    /// <summary>Each hair style as seen from the front, the back and the side, in the order of <see cref="HairStyleNames"/>.
    /// Built on first use: static fields fill in the order they are written, and the styles come later in the file.</summary>
    static string[][][]? _hairSets;
    static string[][][] HairSets => _hairSets ??= new[]
    {
        new[] { HairDownShort, HairUpShort, HairSideShort },
        new[] { HairDownLong, HairUpLong, HairSideLong },
        new[] { HairDownPony, HairUpPony, HairSidePony },
        new[] { HairDownBun, HairUpBun, HairSideBun },
        new[] { HairDownSpiky, HairUpSpiky, HairSideSpiky },
        new[] { HairDownBraids, HairUpBraids, HairSideBraids },
        new[] { HairDownCurly, HairUpCurly, HairSideCurly },
        new[] { HairDownBob, HairUpBob, HairSideBob },
        new[] { HairDownMohawk, HairUpMohawk, HairSideMohawk },
        new[] { HairDownPixie, HairUpPixie, HairSidePixie },
        new[] { HairDownPigtails, HairUpPigtails, HairSidePigtails },
        new[] { HairDownWavy, HairUpWavy, HairSideWavy },
        new[] { HairDownVerylong, HairUpVerylong, HairSideVerylong },
        new[] { HairDownAfro, HairUpAfro, HairSideAfro },
        new[] { HairDownBuzz, HairUpBuzz, HairSideBuzz },
        new[] { HairDownTopknot, HairUpTopknot, HairSideTopknot },
        new[] { HairDownSidebraid, HairUpSidebraid, HairSideSidebraid },
        new[] { HairDownSwept, HairUpSwept, HairSideSwept },
        new[] { HairDownSpacebuns, HairUpSpacebuns, HairSideSpacebuns },
        new[] { HairDownBald, HairUpBald, HairSideBald },
    };

    static string[] Hair(int dir, int style) =>
        HairSets[Math.Clamp(style, 0, HairSets.Length - 1)][dir switch { 0 => 0, 1 => 1, _ => 2 }];

    static readonly string[] HairDownPixie =
    {
        "................",
        "................",
        "................",
        "................",
        ".....hhhhhh.....",
        "....hghhhhhh....",
        "...hhhhhhhhhh...",
        "...hhhhhh..hh...",
        "...h........h...",
    };

    static readonly string[] HairUpPixie =
    {
        "................",
        "................",
        "................",
        "................",
        ".....hhhhhh.....",
        "....hhhhhhhh....",
        "...hhhhhhhhhh...",
        "...hhhhhhhhhh...",
        "...hHhhhhhhHh...",
        "....hhhhhhhh....",
    };

    static readonly string[] HairSidePixie =
    {
        "................",
        "................",
        "................",
        "................",
        ".....hhhhhh.....",
        "....hhhhhhhhhh..",
        "....hhhhhhhhhh..",
        "....hhhh...hh...",
        "....hhh.........",
        ".....hh.........",
    };

    static readonly string[] HairDownPigtails =
    {
        "................",
        "................",
        "................",
        "................",
        ".....hhhhhh.....",
        "....hghhhhhh....",
        "...hhhhhhhhhh...",
        "..hhh......hhh..",
        ".hhh........hhh.",
        ".hH..........Hh.",
        ".hh..........hh.",
        ".Hh..........hH.",
        "..H..........H..",
    };

    static readonly string[] HairUpPigtails =
    {
        "................",
        "................",
        "................",
        "................",
        ".....hhhhhh.....",
        "....hhhhhhhh....",
        "...hhhhhhhhhh...",
        "..hhhhhhhhhhhh..",
        ".hhhhhhhhhhhhhh.",
        ".hHhhhhhhhhhhHh.",
        ".hh.hhhhhhhh.hh.",
        ".Hh..........hH.",
        "..H..........H..",
    };

    static readonly string[] HairSidePigtails =
    {
        "................",
        "................",
        "................",
        "................",
        ".....hhhhhh.....",
        "....hhhhhhhhh...",
        "....hhhhhhhhh...",
        "...hhhhh........",
        "..hhhhh.........",
        "..hH.hh.........",
        "..hh............",
        "..Hh............",
        "...H............",
    };

    static readonly string[] HairDownWavy =
    {
        "................",
        "................",
        "................",
        "................",
        ".....hhhhhh.....",
        "....hghhhhhh....",
        "...hhhhhhhhhh...",
        "..hhhh....hhhh..",
        "..hh........hh..",
        "...hh......hh...",
        "..hh........hh..",
        "...hh......hh...",
        "..hH........Hh..",
        "...H........H...",
    };

    static readonly string[] HairUpWavy =
    {
        "................",
        "................",
        "................",
        "................",
        ".....hhhhhh.....",
        "....hhhhhhhh....",
        "...hhhhhhhhhh...",
        "..hhhhhhhhhhhh..",
        "..hhhhHhhhhhhh..",
        "...hhhhhhhhhh...",
        "..hhhhhhhhhhhh..",
        "...hhhhhhhhhh...",
        "..hHhhhhhhhhHh..",
        "...HhhHhhHhhH...",
    };

    static readonly string[] HairSideWavy =
    {
        "................",
        "................",
        "................",
        "................",
        ".....hhhhhh.....",
        "....hhhhhhhhh...",
        "...hhhhhhhhhh...",
        "..hhhhhh........",
        "...hhhh.........",
        "..hhhh..........",
        "...hhhh.........",
        "..hhhh..........",
        "...hH...........",
        "..H.............",
    };

    static readonly string[] HairDownVerylong =
    {
        "................",
        "................",
        "................",
        "................",
        ".....hhhhhh.....",
        "....hghhhhhh....",
        "...hhhhhhhhhh...",
        "..hhh......hhh..",
        "..hh........hh..",
        "..hh........hh..",
        "..hhh......hhh..",
        "..hhh......hhh..",
        "..hhh......hhh..",
        "..hhH......Hhh..",
        "..hhH......Hhh..",
        "..hH........Hh..",
        "..hH........Hh..",
        "..H..........H..",
    };

    static readonly string[] HairUpVerylong =
    {
        "................",
        "................",
        "................",
        "................",
        ".....hhhhhh.....",
        "....hhhhhhhh....",
        "...hhhhhhhhhh...",
        "..hhhhhhhhhhhh..",
        "..hhhHhhhhHhhh..",
        "..hhhhhhhhhhhh..",
        "..hhhhhhhhhhhh..",
        "..hhhhhhhhhhhh..",
        "..hhhhhHhhhhhh..",
        "..hhhhhhhhhhhh..",
        "..hhhhhhhhhhhh..",
        "..hHhhhhhhhhHh..",
        "..hhhhhHhhhhhh..",
        "...HhhhhhhhhH...",
        ".....HHHHHH.....",
    };

    static readonly string[] HairSideVerylong =
    {
        "................",
        "................",
        "................",
        "................",
        ".....hhhhhh.....",
        "....hhhhhhhhh...",
        "...hhhhhhhhhh...",
        "...hhhhh........",
        "...hhhh.........",
        "...hhhh.........",
        "...hhhh.........",
        "...hhhh.........",
        "...hhhh.........",
        "...hhhH.........",
        "...hhH..........",
        "...hhH..........",
        "...hH...........",
        "....H...........",
    };

    static readonly string[] HairDownAfro =
    {
        "................",
        ".....hhhhhh.....",
        "...hhhhhhhhhh...",
        "..hhhhghhhhhhh..",
        ".hhhhhhhhhhhhhh.",
        ".hhhhhhhhhhhhhh.",
        ".hhhhhhhhhhhhhh.",
        ".hhhh......hhhh.",
        ".hhh........hhh.",
        ".hhh........hhh.",
        "..hh........hh..",
        "...h........h...",
    };

    static readonly string[] HairUpAfro =
    {
        "................",
        ".....hhhhhh.....",
        "...hhhhhhhhhh...",
        "..hhhhhhhhhhhh..",
        ".hhhhhhhhhhhhhh.",
        ".hhhhhhhhhhhhhh.",
        ".hhhhHhhhhhhhhh.",
        ".hhhhhhhhhhHhhh.",
        ".hhhhhhhhhhhhhh.",
        ".hhhhhhhhhhhhhh.",
        "..hhhhhhhhhhhh..",
        "...hhhhhhhhhh...",
    };

    static readonly string[] HairSideAfro =
    {
        "................",
        "....hhhhhh......",
        "..hhhhhhhhhh....",
        ".hhhhhhhhhhhh...",
        ".hhhhhhhhhhhhh..",
        ".hhhhhhhhhhhhh..",
        ".hhhhhhhhhhhhh..",
        ".hhhhhhh...hh...",
        ".hhhhhh.........",
        ".hhhhhh.........",
        "..hhhh..........",
        "...hh...........",
    };

    static readonly string[] HairDownBuzz =
    {
        "................",
        "................",
        "................",
        "................",
        ".....hhhhhh.....",
        "....hHhhhhHh....",
        "...h........h...",
    };

    static readonly string[] HairUpBuzz =
    {
        "................",
        "................",
        "................",
        "................",
        ".....hhhhhh.....",
        "....hhhhhhhh....",
        "...hhhhhhhhhh...",
        "...hHhhhhhhHh...",
        "...hhhhhhhhhh...",
        "....HhhhhhhH....",
    };

    static readonly string[] HairSideBuzz =
    {
        "................",
        "................",
        "................",
        "................",
        ".....hhhhhh.....",
        "....hhhhhhhh....",
        "....hhhhh.......",
        "....hhh.........",
        "....hh..........",
    };

    static readonly string[] HairDownTopknot =
    {
        "................",
        "......hhhh......",
        "......hghh......",
        ".......HH.......",
        ".....hhhhhh.....",
        "....hghhhhhh....",
        "...hhhhhhhhhh...",
        "...hh......hh...",
        "...h........h...",
    };

    static readonly string[] HairUpTopknot =
    {
        "................",
        "......hhhh......",
        "......hhhh......",
        ".......HH.......",
        ".....hhhhhh.....",
        "....hhhhhhhh....",
        "...hhhhhhhhhh...",
        "...hhhhhhhhhh...",
        "...hHhhhhhhHh...",
        "...hhhhhhhhhh...",
        "....hhhhhhhh....",
    };

    static readonly string[] HairSideTopknot =
    {
        "................",
        ".....hhhh.......",
        ".....hghh.......",
        "......HH........",
        ".....hhhhhh.....",
        "....hhhhhhhhh...",
        "....hhhhhhhhh...",
        "....hhhh........",
        "....hhh.........",
        "....hhh.........",
        ".....hh.........",
    };

    static readonly string[] HairDownSidebraid =
    {
        "................",
        "................",
        "................",
        "................",
        ".....hhhhhh.....",
        "....hghhhhhh....",
        "...hhhhhhhhhh...",
        "..hhh......hh...",
        "..hh........h...",
        "..hhh...........",
        "..hH............",
        "...Hh...........",
        "...hH...........",
        "...Hh...........",
        "...hH...........",
        "....H...........",
    };

    static readonly string[] HairUpSidebraid =
    {
        "................",
        "................",
        "................",
        "................",
        ".....hhhhhh.....",
        "....hhhhhhhh....",
        "...hhhhhhhhhh...",
        "...hhhhhhhhhh...",
        "...hHhhhhhhHh...",
        "...hhhhhhhhhh...",
        "....hhhhhhhhhh..",
        "...........hh...",
    };

    static readonly string[] HairSideSidebraid =
    {
        "................",
        "................",
        "................",
        "................",
        ".....hhhhhh.....",
        "....hhhhhhhhh...",
        "....hhhhhhhhh...",
        "....hhhh........",
        "....hhh.........",
        "....hhhh........",
        ".....hhhh.......",
        "........hH......",
        "........Hh......",
        "........hH......",
        ".........H......",
    };

    static readonly string[] HairDownSwept =
    {
        "................",
        "................",
        "................",
        "................",
        ".....hhhhhh.....",
        "....hhhhhhgh....",
        "...hhhhhhhhhh...",
        "...hhhhhhh.hh...",
        "...hhh......hh..",
        "...hh.......hh..",
        "...hh.......hh..",
        "...hH.......Hh..",
    };

    static readonly string[] HairUpSwept =
    {
        "................",
        "................",
        "................",
        "................",
        ".....hhhhhh.....",
        "....hhhhhhhh....",
        "...hhhhhhhhhh...",
        "...hhhhhhhhhh...",
        "...hhhHhhhhhhh..",
        "...hhhhhhhhhhh..",
        "...hhhhhhhhhhh..",
        "...hHhhhhhhhHh..",
    };

    static readonly string[] HairSideSwept =
    {
        "................",
        "................",
        "................",
        "................",
        ".....hhhhhh.....",
        "....hhhhhhhhhh..",
        "...hhhhhhhhhhh..",
        "...hhhhh...hh...",
        "...hhhh.........",
        "...hhhh.........",
        "...hhhh.........",
        "....hH..........",
    };

    static readonly string[] HairDownSpacebuns =
    {
        "................",
        "...hhh....hhh...",
        "..hhghh..hhghh..",
        "..hhhhh..hhhhh..",
        "...hhhhhhhhhh...",
        "....hghhhhhh....",
        "...hhhhhhhhhh...",
        "...hh......hh...",
        "...h........h...",
    };

    static readonly string[] HairUpSpacebuns =
    {
        "................",
        "...hhh....hhh...",
        "..hhhhh..hhhhh..",
        "..hhhhh..hhhhh..",
        "...hhhhhhhhhh...",
        "....hhhhhhhh....",
        "...hhhhhhhhhh...",
        "...hhhhhhhhhh...",
        "...hHhhhhhhHh...",
        "...hhhhhhhhhh...",
        "....hhhhhhhh....",
    };

    static readonly string[] HairSideSpacebuns =
    {
        "................",
        "...hhh..hhh.....",
        "..hhghhhhghh....",
        "..hhhhhhhhhh....",
        "...hhhhhhhh.....",
        "....hhhhhhhhh...",
        "....hhhhhhhhh...",
        "....hhhh........",
        "....hhh.........",
        "....hhh.........",
        ".....hh.........",
    };

    static readonly string[] HairDownBald = Array.Empty<string>();

    static readonly string[] HairUpBald = Array.Empty<string>();

    static readonly string[] HairSideBald = Array.Empty<string>();

    static readonly string[] HairDownCurly =
    {
        "................",
        "................",
        "....h.hh.hh.....",
        "...hhhhhhhhhh...",
        "..hhhghhhhhhhh..",
        "..hhhhhhhhhhhh..",
        "..hhhhhhhhhhhh..",
        "..hhh......hhh..",
        "..hh........hh..",
        "..hh........hh..",
        "..hhh......hhh..",
        "...h........h...",
    };

    static readonly string[] HairUpCurly =
    {
        "................",
        "................",
        "....h.hh.hh.....",
        "...hhhhhhhhhh...",
        "..hhhhhhhhhhhh..",
        "..hhhhhhhhhhhh..",
        "..hhhHhhhhHhhh..",
        "..hhhhhhhhhhhh..",
        "..hhhhhhhhhhhh..",
        "..hHhhhhhhhhHh..",
        "..hhhhhhhhhhhh..",
        "...hhhhhhhhhh...",
    };

    static readonly string[] HairSideCurly =
    {
        "................",
        "................",
        "....h.hh.h......",
        "...hhhhhhhhh....",
        "..hhhhhhhhhhh...",
        "..hhhhhhhhhhh...",
        "..hhhhhhh.......",
        "..hhhhhh........",
        "..hhhhh.........",
        "..hhhhh.........",
        "..hhhh..........",
        "...hh...........",
    };

    static readonly string[] HairDownBob =
    {
        "................",
        "................",
        "................",
        "................",
        ".....hhhhhh.....",
        "....hghhhhhh....",
        "...hhhhhhhhhh...",
        "...hhhhhhhhhh...",
        "...hh......hh...",
        "...hh......hh...",
        "...hh......hh...",
        "...hhh....hhh...",
    };

    static readonly string[] HairUpBob =
    {
        "................",
        "................",
        "................",
        "................",
        ".....hhhhhh.....",
        "....hhhhhhhh....",
        "...hhhhhhhhhh...",
        "...hhhhhhhhhh...",
        "...hhhhhhhhhh...",
        "...hHhhhhhhHh...",
        "...hhhhhhhhhh...",
        "...hhhhhhhhhh...",
    };

    static readonly string[] HairSideBob =
    {
        "................",
        "................",
        "................",
        "................",
        ".....hhhhhh.....",
        "....hhhhhhhhh...",
        "....hhhhhhhhh...",
        "....hhhhhh......",
        "....hhhh........",
        "....hhhh........",
        "....hhhh........",
        "....hhhh........",
    };

    static readonly string[] HairDownMohawk =
    {
        "................",
        ".......hh.......",
        ".......hh.......",
        ".......hh.......",
        "......hhhh......",
        "......hghh......",
        "......hhhh......",
    };

    static readonly string[] HairUpMohawk =
    {
        "................",
        ".......hh.......",
        ".......hh.......",
        ".......hh.......",
        "......hhhh......",
        "......hHhh......",
        "......hhhh......",
        ".......hh.......",
    };

    static readonly string[] HairSideMohawk =
    {
        "................",
        "................",
        ".....h.h.h......",
        "....hhhhhhh.....",
        "....hhhhhhhh....",
    };

    static readonly string[] HairDownShort =
    {
        "................",
        "................",
        "................",
        "................",
        ".....hhhhhh.....",
        "....hghhhhhh....",
        "...hhhhhhhhhh...",
        "...hh......hh...",
        "...h........h...",
        "...h........h...",
    };

    static readonly string[] HairDownLong =
    {
        "................",
        "................",
        "................",
        "................",
        ".....hhhhhh.....",
        "....hghhhhhh....",
        "...hhhhhhhhhh...",
        "..hhh......hhh..",
        "..hh........hh..",
        "..hh........hh..",
        "..hhh......hhh..",
        "..hhh......hhh..",
        "..hH........Hh..",
        "..hH........Hh..",
        "...H........H...",
    };

    static readonly string[] HairDownPony =
    {
        "................",
        "................",
        "................",
        "................",
        ".....hhhhhh.....",
        "....hhhhhhgh....",
        "...hhhhhhhhhh...",
        "...hh......hh...",
        "...h........hh..",
        "............hh..",
        "............Hh..",
        ".............H..",
    };

    static readonly string[] HairDownBun =
    {
        "................",
        "......hhhh......",
        ".....hHhhhh.....",
        "......hhhh......",
        ".....hhhhhh.....",
        "....hhhhhhhh....",
        "...hhhhhhhhhh...",
        "...hh......hh...",
        "...h........h...",
    };

    static readonly string[] HairDownSpiky =
    {
        "................",
        "................",
        ".....h..h.h.....",
        "....hh.hhhhh....",
        "...hhhhhhhhhh...",
        "..hhghhhhhhhhh..",
        "...hhhhhhhhhh...",
        "...h.h....h.h...",
        "...h........h...",
    };

    static readonly string[] HairDownBraids =
    {
        "................",
        "................",
        "................",
        "................",
        ".....hhhhhh.....",
        "....hghhhhhh....",
        "...hhhhhhhhhh...",
        "...hh......hh...",
        "..hh........hh..",
        "..hh........hh..",
        "..Hh........hH..",
        "..hH........Hh..",
        "..Hh........hH..",
        "..hH........Hh..",
        "..HH........HH..",
    };

    static readonly string[] HairUpShort =
    {
        "................",
        "................",
        "................",
        "................",
        ".....hhhhhh.....",
        "....hhhhhhhh....",
        "...hhhhhhhhhh...",
        "...hhhhhhhhhh...",
        "...hHhhhhhhHh...",
        "...hhhhhhhhhh...",
        "....hhhhhhhh....",
    };

    static readonly string[] HairUpLong =
    {
        "................",
        "................",
        "................",
        "................",
        ".....hhhhhh.....",
        "....hhhhhhhh....",
        "...hhhhhhhhhh...",
        "..hhhhhhhhhhhh..",
        "..hhhHhhhhHhhh..",
        "..hhhhhhhhhhhh..",
        "..hhhhhhhhhhhh..",
        "..hhhhhhhhhhhh..",
        "..hhhhhHhhhhhh..",
        "..hHhhhhhhhhHh..",
        "...HhhhhhhhhH...",
        ".....HHHHHH.....",
    };

    static readonly string[] HairUpPony =
    {
        "................",
        "................",
        "................",
        "................",
        ".....hhhhhh.....",
        "....hhhhhhhh....",
        "...hhhhhhhhhh...",
        "...hhhhhhhhhh...",
        "...hHhhhhhhHh...",
        "...hhhhhhhhhh...",
        "....hhhhhhhh....",
        ".......hh.......",
        "......hhhh......",
        "......hHhh......",
        ".......hH.......",
        ".......H........",
    };

    static readonly string[] HairUpBun =
    {
        "................",
        "......hhhh......",
        ".....hhhhhh.....",
        "......hHhh......",
        ".....hhhhhh.....",
        "....hhhhhhhh....",
        "...hhhhhhhhhh...",
        "...hhhhhhhhhh...",
        "...hHhhhhhhHh...",
        "...hhhhhhhhhh...",
        "....hhhhhhhh....",
    };

    static readonly string[] HairUpSpiky =
    {
        "................",
        "................",
        ".....h..h.h.....",
        "....hh.hhhhh....",
        "...hhhhhhhhhh...",
        "..hhhhhhhhhhhh..",
        "...hhhhhhhhhh...",
        "...hhhhhhhhhh...",
        "...hHhhhhhhHh...",
        "...hhhhhhhhhh...",
        "....hhhhhhhh....",
    };

    static readonly string[] HairUpBraids =
    {
        "................",
        "................",
        "................",
        "................",
        ".....hhhhhh.....",
        "....hhhhhhhh....",
        "...hhhhhhhhhh...",
        "...hhhhhhhhhh...",
        "...hHhhhhhhHh...",
        "...hhhhhhhhhh...",
        "....hhhhhhhh....",
        "....hh....hh....",
        "....Hh....hH....",
        "....hH....Hh....",
        "....Hh....hH....",
        "....HH....HH....",
    };

    static readonly string[] HairSideShort =
    {
        "................",
        "................",
        "................",
        "................",
        ".....hhhhhh.....",
        "....hhhhhhhhh...",
        "....hhhhhhhhh...",
        "....hhhh........",
        "....hhh.........",
        "....hhh.........",
        ".....hh.........",
    };

    static readonly string[] HairSideLong =
    {
        "................",
        "................",
        "................",
        "................",
        ".....hhhhhh.....",
        "....hhhhhhhhh...",
        "...hhhhhhhhhh...",
        "...hhhhh........",
        "...hhhh.........",
        "...hhhh.........",
        "...hhhh.........",
        "...hhhh.........",
        "...hhH..........",
        "...hhH..........",
        "....H...........",
    };

    static readonly string[] HairSidePony =
    {
        "................",
        "................",
        "................",
        "................",
        ".....hhhhhh.....",
        "....hhhhhhhhh...",
        "..hhhhhhhhhhh...",
        ".hhhhhhh........",
        ".hh.hhh.........",
        ".hH.hhh.........",
        ".H...hh.........",
        ".H..............",
    };

    static readonly string[] HairSideBun =
    {
        "................",
        "................",
        "...hhh..........",
        "..hhHhh.........",
        "...hhhhhhh......",
        "....hhhhhhhhh...",
        "....hhhhhhhhh...",
        "....hhhh........",
        "....hhh.........",
        "....hhh.........",
        ".....hh.........",
    };

    static readonly string[] HairSideSpiky =
    {
        "................",
        "................",
        "......h.h.h.....",
        ".....hhhhhhh....",
        "...hhhhhhhhhh...",
        "..hhhhhhhhhhh...",
        "....hhhhhhhhh...",
        "...hhhh.........",
        "....hhh.........",
        "....hhh.........",
        ".....hh.........",
    };

    static readonly string[] HairSideBraids =
    {
        "................",
        "................",
        "................",
        "................",
        ".....hhhhhh.....",
        "....hhhhhhhhh...",
        "....hhhhhhhhh...",
        "....hhhh........",
        "....hhh.........",
        "....hhh.........",
        "....hhh.........",
        "....hH..........",
        "....Hh..........",
        "....hH..........",
        "....HH..........",
    };

    // ───────────────────────── Hats ─────────────────────────

    /// <summary>The rows of a hat, and which head row the first one sits on (negative for tall hats).</summary>
    static (string[] Rows, int Y) HatRows(int dir, int style)
    {
        bool side = dir >= 2;
        return style switch
        {
            ClothingDb.Beanie => (side ? BeanieSide : dir == 1 ? BeanieUp : BeanieDown, 1),
            ClothingDb.StrawHat => (side ? StrawSide : StrawDown, 2),
            ClothingDb.WizardHat => (side ? WizardSide : WizardDown, -4),
            ClothingDb.FeatherCap => (side ? FeatherSide : FeatherDown, -2),
            ClothingDb.HornedHelm => (side ? HornsSide : HornsDown, -1),
            ClothingDb.Circlet => (side ? CircletSide : dir == 1 ? CircletUp : CircletDown, 5),
            ClothingDb.Hood => (side ? HoodSide : dir == 1 ? HoodUp : HoodDown, 1),
            ClothingDb.Wreath => (side ? WreathSide : WreathDown, 3),
            ClothingDb.Headscarf => (side ? ScarfSide : dir == 1 ? ScarfUp : ScarfDown, 2),
            ClothingDb.AlpineHat => (side ? AlpineSide : AlpineDown, -1),
            ClothingDb.NightCap => (side ? NightCapSide : dir == 1 ? NightCapUp : NightCapDown, 0),
            ClothingDb.Beret => (side ? BeretSide : dir == 1 ? BeretUp : BeretDown, 1),
            ClothingDb.Crown => (side ? CrownSide : dir == 1 ? CrownUp : CrownDown, 1),
            _ => (side ? CapSide : dir == 1 ? CapUp : CapDown, 1),
        };
    }

    /// <summary>The crown of Highmeadow: four points, and two each of red, blue and green between them.</summary>
    static readonly string[] CrownDown =
    {
        "...l..l..l..l...",
        "...m..m..m..m...",
        "...mmmmmmmmmm...",
        "...mrmbmmgmrm...",
        "...MMMMMMMMMM...",
    };

    static readonly string[] CrownUp =
    {
        "...l..l..l..l...",
        "...m..m..m..m...",
        "...mmmmmmmmmm...",
        "...mgmmbmmrmm...",
        "...MMMMMMMMMM...",
    };

    static readonly string[] CrownSide =
    {
        "....l..l..l.l...",
        "....m..m..m.m...",
        "....mmmmmmmmm...",
        "....mbmmrmmgm...",
        "....MMMMMMMMM...",
    };

    static readonly string[] CapDown =
    {
        ".......nn.......",
        ".....mmmmmm.....",
        "....mllmmmmm....",
        "....mlmmmmmm....",
        "...MMMMMMMMMM...",
    };

    static readonly string[] CapUp =
    {
        ".......nn.......",
        ".....mmmmmm.....",
        "....mmmmmmmm....",
        "....mmmmmmmm....",
        "...MMMMMMMMMM...",
    };

    static readonly string[] CapSide =
    {
        "......nn........",
        ".....mmmmmm.....",
        "....mmmmmllm....",
        "....mmmmmmmm....",
        "....MMMMMMMMMM..",
    };

    static readonly string[] BeanieDown =
    {
        "......nnnn......",
        ".....mmmmmm.....",
        "....mmmmmmmm....",
        "....mlmmmmmm....",
        "...nnnnnnnnnn...",
        "...nNnNnNnNnn...",
    };

    static readonly string[] BeanieUp =
    {
        "......nnnn......",
        ".....mmmmmm.....",
        "....mmmmmmmm....",
        "....mmmmmmmm....",
        "...nnnnnnnnnn...",
        "...nNnNnNnNnn...",
    };

    static readonly string[] BeanieSide =
    {
        ".......nn.......",
        ".....mmmmmm.....",
        "....mmmmmmmm....",
        "....mmmmmmlm....",
        "....nnnnnnnnn...",
        "....nNnNnNnNn...",
    };

    static readonly string[] StrawDown =
    {
        "......mmmm......",
        ".....mmmmmm.....",
        ".....nnnnnn.....",
        ".mmmmmmmmmmmmmm.",
        "..MMMMMMMMMMMM..",
    };

    static readonly string[] StrawSide =
    {
        "......mmmm......",
        ".....mmmmmm.....",
        ".....nnnnnn.....",
        "..mmmmmmmmmmmm..",
        "...MMMMMMMMMMM..",
    };

    static readonly string[] WizardDown =
    {
        "........n.......",
        ".......mm.......",
        "......mmmm......",
        "......mmnm......",
        ".....mmmmmm.....",
        ".....mmmmnm.....",
        "....mnmmmmmm....",
        "....mmmmmmmm....",
        "..MMMMMMMMMMMM..",
        ".MMMMMMMMMMMMMM.",
    };

    static readonly string[] WizardSide =
    {
        "...n............",
        "...mm...........",
        "....mm..........",
        "....mmm.........",
        ".....mmmm.......",
        ".....mmnmm......",
        "....mmmmmmm.....",
        "....mmmmmmmm....",
        "..MMMMMMMMMMMM..",
        "...MMMMMMMMMMM..",
    };

    static readonly string[] FeatherDown =
    {
        "..........n.....",
        ".........nn.....",
        "........nn......",
        ".....mmmnm......",
        "....mmmmmmm.....",
        "....mlmmmmmm....",
        "...MMMMMMMMMM...",
    };

    static readonly string[] FeatherSide =
    {
        "..n.............",
        "..nn............",
        "...nn...........",
        "....nnmmmm......",
        ".....mmmmmmm....",
        "....mmmmmmmll...",
        "....MMMMMMMMMMM.",
    };

    static readonly string[] HornsDown =
    {
        ".n............n.",
        ".nn..........nn.",
        "..nn.mmmmmm.nn..",
        "...nmmmmmmmmn...",
        "....mlmmmmmm....",
        "...MMMMMMMMMM...",
        "...M.M.MM.M.M...",
    };

    static readonly string[] HornsSide =
    {
        "............n...",
        "...........nn...",
        ".....mmmmmnn....",
        "....mmmmmmmn....",
        "....mmmmmmllm...",
        "....MMMMMMMMMM..",
    };

    static readonly string[] CircletDown = { "...mmmmnnmmmm..." };
    static readonly string[] CircletUp = { "...mmmmmmmmmm..." };
    static readonly string[] CircletSide = { "....mmmmmmmmn..." };

    static readonly string[] HoodDown =
    {
        "......mmmm......",
        ".....mmmmmm.....",
        "....mmmmmmmm....",
        "...mmmmmmmmmm...",
        "...mmMMMMMMmm...",
        "...mM......Mm...",
        "...m........m...",
        "...m........m...",
        "...m........m...",
        "....m......m....",
        "....mm....mm....",
    };

    static readonly string[] HoodUp =
    {
        "......mmmm......",
        ".....mmmmmm.....",
        "....mmmmmmmm....",
        "...mmmmmmmmmm...",
        "...mmmmmmmmmm...",
        "...mmmmmmmmmm...",
        "...mmmmmmmmmm...",
        "...mMmmmmmmMm...",
        "...mmmmmmmmmm...",
        "....mmmmmmmm....",
        "....mmmmmmmm....",
    };

    static readonly string[] HoodSide =
    {
        ".....mmmm.......",
        "....mmmmmmm.....",
        "...mmmmmmmmm....",
        "...mmmmmmmmmm...",
        "...mmmmMMMMMm...",
        "...mmmM.........",
        "...mmmm.........",
        "...mmm..........",
        "...mmm..........",
        "...mmm..........",
        "....mmm.........",
    };

    static readonly string[] WreathDown =
    {
        "....r..y..b.....",
        "...rmymbmwmrm...",
        "...MmMmMmMmMm...",
    };

    static readonly string[] WreathSide =
    {
        ".....y..r.......",
        "....rmymbmwm....",
        "....MmMmMmMm....",
    };

    static readonly string[] ScarfDown =
    {
        "......mmmm......",
        "....mmmmmmmm....",
        "...mmmnmmmmmm...",
        "...mmmmmmmnmm...",
        "...mnnnnnnnnm...",
        "...mM......Mm...",
        "...m........m...",
        "....m......m....",
    };

    static readonly string[] ScarfUp =
    {
        "......mmmm......",
        "....mmmmmmmm....",
        "...mmmnmmmmmm...",
        "...mmmmmmmnmm...",
        "...mmmmmmmmmm...",
        "...mnmmmmmmnm...",
        "....mmmmmmmm....",
        ".....mmMMmm.....",
        "......mnnm......",
        ".....mm..mm.....",
    };

    static readonly string[] ScarfSide =
    {
        ".....mmmm.......",
        "....mmmmmmm.....",
        "...mmmmmnmmm....",
        "...mmnmmmmmmm...",
        "...mmmnnnnnnn...",
        "...mmmM.........",
        "...mmm..........",
        "...mmm..........",
        "..mm............",
    };

    static readonly string[] AlpineDown =
    {
        "............n...",
        "...........nn...",
        ".....mmmmmmnn...",
        "....mmmmmmmmn...",
        "....mlmmmmmmm...",
        "....MMMMMMMMM...",
        "..mmmmmmmmmmmmm.",
    };

    static readonly string[] AlpineSide =
    {
        "..n.............",
        "..nn............",
        "...nnmmmmm......",
        "....nmmmmmmm....",
        "....mmmmmmlmm...",
        "....MMMMMMMMM...",
        "..mmmmmmmmmmmmm.",
    };

    // Ilse's hat sits well back, and the seven stars of the Plough are on it.
    static readonly string[] NightCapDown =
    {
        "....mmmmmmm.....", "..mmmnmmmmmmm...", ".mmmmmmnmmmmmm..", ".mmlmmmmmnmmnm..", ".mmmmmmmmmmmmm..", "..NMMMMMMMMMN...",
    };

    static readonly string[] NightCapUp =
    {
        "....mmmmmmm.....", "..mmmmmmmmmmm...", ".mmnmmmmmmnmmm..", ".mmmmnmmmnmmmm..", ".mmmmmmnmmmmmm..", "..NMMMMMMMMMN...",
    };

    static readonly string[] NightCapSide =
    {
        "...mmmmmmm......", ".mmnmmmmmmmm....", "mmmmmnmmmmmmm...", "mmnmmmmnmmlmm...", ".mmmmmmmmmmmm...", "...NMMMMMMMMN...",
    };

    static readonly string[] BeretDown =
    {
        "......n.........",
        "...mmmmmmmm.....",
        "..mmlmmmmmmmm...",
        "..mmmmmmmmmmmm..",
        "...MMMMMMMMMM...",
    };

    static readonly string[] BeretUp =
    {
        "......n.........",
        "...mmmmmmmm.....",
        "..mmmmmmmmmmm...",
        "..mmmmmmmmmmmm..",
        "...MMMMMMMMMM...",
    };

    static readonly string[] BeretSide =
    {
        ".......n........",
        "....mmmmmmm.....",
        "..mmmmmmmmmlm...",
        "..mmmmmmmmmmm...",
        "....MMMMMMMMM...",
    };

    // ───────────────────────── Tops ─────────────────────────

    static string[] TopRows(int dir, int frame, int style)
    {
        if (dir >= 2) return SideTop(frame, style);
        var rows = style switch
        {
            ClothingDb.Sweater => TopSweater,
            ClothingDb.Vest => dir == 1 ? TopVestBack : TopVest,
            ClothingDb.Robe => dir == 1 ? TopRobeBack : TopRobe,
            ClothingDb.Dress => TopDress,
            ClothingDb.Jerkin => TopJerkin,
            ClothingDb.Embroidered => dir == 1 ? TopEmbroideredBack : TopEmbroidered,
            ClothingDb.Overalls => dir == 1 ? TopOverallsBack : TopOveralls,
            ClothingDb.Bodice => dir == 1 ? TopBodiceBack : TopBodice,
            ClothingDb.Apron => dir == 1 ? TopApronBack : TopApron,
            ClothingDb.StarMail => dir == 1 ? TopStarMailBack : TopStarMail,
            _ => TopTunic,
        };
        if (dir == 1 && style is not (ClothingDb.Embroidered or ClothingDb.Overalls or ClothingDb.Bodice or ClothingDb.Apron or ClothingDb.StarMail))
        {
            rows = (string[])rows.Clone();
            rows[0] = "....mMMMMMMm....";
        }
        return rows;
    }

    /// <summary>Hanne's apron over a shirt, with the bigger pocket on the left.</summary>
    static readonly string[] TopApron =
    {
        "....NmnnnnmN....",
        "..nNmmmmmmmmNn..",
        "..nNmmmmmmmmNn..",
        "..nNmmmmmmmmNn..",
        "..nNmMMmMMMMNn..",
        "..nNmmmmMmmMNn..",
        "..ssmmmmmmmmss..",
    };

    static readonly string[] TopApronBack =
    {
        "....NmnnnnmN....",
        "..nNnmnnnnmnNn..",
        "..nNnnmnnmnnNn..",
        "..nNnnnmmnnnNn..",
        "..nNmmmmmmmmNn..",
        "..nNnnmnnmnnNn..",
        "..ssnnmnnmnnss..",
    };

    /// <summary>The star armour: pale plates, and the star on its chest.</summary>
    static readonly string[] TopStarMail =
    {
        "....lMMMMMMl....",
        "..lMmmmnnmmmMl..",
        "..lMnnnnnnnnMl..",
        "..mMmnnwwnnmMm..",
        "..mMmmnnnnmmMm..",
        "..mMmnnmmnnmMm..",
        "..ssNNNNNNNNss..",
    };

    static readonly string[] TopStarMailBack =
    {
        "....lMMMMMMl....",
        "..lMlmmMMmmlMl..",
        "..lMlmmMMmmlMl..",
        "..mMMMMMMMMMMm..",
        "..mMlmmMMmmlMm..",
        "..mMlmmMMmmlMm..",
        "..ssNNNNNNNNss..",
    };

    static readonly string[] TopEmbroidered =
    {
        "....mnnnnnnm....",
        "..nMmmmnnmmmMn..",
        "..mMmmnNNnmmMm..",
        "..mMmmmnnmmmMm..",
        "..mMmmnNNnmmMm..",
        "..nMmmmmmmmmMn..",
        "..ssmnmnmnmnss..",
    };

    static readonly string[] TopEmbroideredBack =
    {
        "....mnnnnnnm....",
        "..nMnmnmmnmnMn..",
        "..mMmmmmmmmmMm..",
        "..mMmmmmmmmmMm..",
        "..mMmmmmmmmmMm..",
        "..nMmmmmmmmmMn..",
        "..ssmnmnmnmnss..",
    };

    static readonly string[] TopOveralls =
    {
        "....nnnnnnnn....",
        "..nNnmnnnnmnNn..",
        "..nNnmnnnnmnNn..",
        "..nNnmmmmmmnNn..",
        "..nNnmmMMmmnNn..",
        "..nNnmmmmmmnNn..",
        "..ssmmmmmmmmss..",
    };

    static readonly string[] TopOverallsBack =
    {
        "....nnnnnnnn....",
        "..nNnnmnnmnnNn..",
        "..nNnnnmmnnnNn..",
        "..nNnnmnnmnnNn..",
        "..nNnmnnnnmnNn..",
        "..nNnmmmmmmnNn..",
        "..ssmmmmmmmmss..",
    };

    static readonly string[] TopBodice =
    {
        "....nnnnnnnn....",
        "..nNnnnnnnnnNn..",
        "..nNmnnnnnnmNn..",
        "..sSmmmwwmmmSs..",
        "..sSmmwmmwmmSs..",
        "..sSmmmwwmmmSs..",
        "..ssMMMMMMMMss..",
    };

    static readonly string[] TopBodiceBack =
    {
        "....nnnnnnnn....",
        "..nNnnnnnnnnNn..",
        "..nNmmmmmmmmNn..",
        "..sSmmmmmmmmSs..",
        "..sSmmmmmmmmSs..",
        "..sSmmmmmmmmSs..",
        "..ssMMMMMMMMss..",
    };

    static readonly string[] TopTunic =
    {
        "....mllllllm....",
        "..mMmmmmmmmmMm..",
        "..mMmmmmmmmmMm..",
        "..mMnnnnnnnnMm..",
        "..mMmmmmmmmmMm..",
        "..mMmmmmmmmmMm..",
        "..ssMMMMMMMMss..",
    };

    static readonly string[] TopSweater =
    {
        "....nnnnnnnn....",
        "..mMmmmmmmmmMm..",
        "..mMnnnnnnnnMm..",
        "..mMmmmmmmmmMm..",
        "..mMnnnnnnnnMm..",
        "..mMmmmmmmmmMm..",
        "..ssnnnnnnnnss..",
    };

    static readonly string[] TopVest =
    {
        "....nnnnnnnn....",
        "..nNmmnnnnmmNn..",
        "..nNmmnnnnmmNn..",
        "..nNmmnnnnmmNn..",
        "..nNmmMnnMmmNn..",
        "..nNmmmmmmmmNn..",
        "..ssMMMMMMMMss..",
    };

    static readonly string[] TopVestBack =
    {
        "....nnnnnnnn....",
        "..nNmmmmmmmmNn..",
        "..nNmmmmmmmmNn..",
        "..nNmmmmmmmmNn..",
        "..nNmmmmmmmmNn..",
        "..nNmmmmmmmmNn..",
        "..ssMMMMMMMMss..",
    };

    static readonly string[] TopRobe =
    {
        "....nmmmmmmn....",
        "..mMmmmnnmmmMm..",
        "..mMmmmnnmmmMm..",
        "..mMmmmnnmmmMm..",
        "..mMmmmnnmmmMm..",
        "..mMmmmnnmmmMm..",
        "..ssmmmnnmmmss..",
    };

    static readonly string[] TopRobeBack =
    {
        "....nmmmmmmn....",
        "..mMmmmmmmmmMm..",
        "..mMmmmmmmmmMm..",
        "..mMmmmmmmmmMm..",
        "..mMmmmmmmmmMm..",
        "..mMmmmmmmmmMm..",
        "..ssmmmmmmmmss..",
    };

    static readonly string[] TopDress =
    {
        "....nmmmmmmn....",
        "..mMmmmmmmmmMm..",
        "..mMmmmmmmmmMm..",
        "..mMnnnnnnnnMm..",
        "..mMmmmmmmmmMm..",
        "..mMmmmmmmmmMm..",
        "..ssmmmmmmmmss..",
    };

    static readonly string[] TopJerkin =
    {
        "....mllllllm....",
        "..mMmnmmmnmmMm..",
        "..mMmmmmmmmmMm..",
        "..mMNNNNNNNNMm..",
        "..mMmnmmmnmmMm..",
        "..mMmmmmmmmmMm..",
        "..ssMMMMMMMMss..",
    };

    /// <summary>The lower half of robes and dresses, over the legs.</summary>
    static string[] TopSkirt(int dir, int style)
    {
        if (dir >= 2)
            return style == ClothingDb.Dress
                ? new[] { "....mmmmmmm.....", "....mmmmmmmm....", "....nnnnnnnn...." }
                : new[] { ".....mmmmmm.....", ".....mmmmmm.....", ".....nnnnnn....." };
        if (style == ClothingDb.Dress)
            return new[] { "...mmmmmmmmmm...", "...mmmmmmmmmm...", "...nnnnnnnnnn..." };
        return dir == 1
            ? new[] { "....mmmmmmmm....", "....mmmmmmmm....", "....nnnnnnnn...." }
            : new[] { "....mmmnnmmm....", "....mmmnnmmm....", "....nnnnnnnn...." };
    }

    static readonly string[][] SideTunic =
    {
        new[]
        {
            ".....mllllm.....",
            ".....mmmmmm.....",
            ".....mmMMmm.....",
            ".....nnMMnn.....",
            ".....mmMMmm.....",
            ".....mmMMmm.....",
            ".....MMssMM.....",
        },
        new[]
        {
            ".....mllllm.....",
            ".....mmmmmm.....",
            ".....mmmMMm.....",
            ".....nnnMMn.....",
            ".....mmmMMm.....",
            ".....mmmMMm.....",
            ".....MMMMss.....",
        },
        new[]
        {
            ".....mllllm.....",
            ".....mmmmmm.....",
            ".....mMMmmm.....",
            ".....nMMnnn.....",
            ".....mMMmmm.....",
            ".....mMMmmm.....",
            ".....ssMMMM.....",
        },
    };

    static string[] SideTop(int frame, int style)
    {
        var rows = SideTunic[frame].Select(r => r.ToCharArray()).ToArray();
        switch (style)
        {
            case ClothingDb.Sweater:
                Recolor(rows[0], 'l', 'n');
                Recolor(rows[2], 'm', 'n');
                Recolor(rows[3], 'n', 'm');
                Recolor(rows[4], 'm', 'n');
                break;
            case ClothingDb.Vest:
                Recolor(rows[0], 'l', 'n');
                foreach (var r in rows.Take(6))
                    for (int x = 9; x <= 10; x++)
                        if (r[x] == 'm' || r[x] == 'n') r[x] = 'n';
                Recolor(rows[3], 'n', 'm');
                for (int x = 9; x <= 10; x++) if (rows[3][x] == 'm') rows[3][x] = 'n';
                break;
            case ClothingDb.Robe:
                Recolor(rows[0], 'l', 'm');
                Recolor(rows[3], 'n', 'm');
                foreach (var r in rows.Take(6)) if (r[10] == 'm') r[10] = 'n';
                break;
            case ClothingDb.Jerkin:
                Recolor(rows[3], 'n', 'N');
                if (rows[1][9] == 'm') rows[1][9] = 'n';
                break;
            case ClothingDb.Dress:
                Recolor(rows[0], 'l', 'm');
                break;
            case ClothingDb.Embroidered:
                Recolor(rows[0], 'l', 'n');
                Recolor(rows[3], 'n', 'm');
                foreach (var r in rows.Skip(1).Take(5)) if (r[10] == 'm') r[10] = 'n';
                for (int x = 0; x < 16; x++) if (rows[6][x] == 'M') rows[6][x] = x % 2 == 0 ? 'n' : 'm';
                break;
            case ClothingDb.Overalls:
                Recolor(rows[0], 'l', 'n');
                Recolor(rows[0], 'm', 'n');
                for (int y = 1; y <= 5; y++)
                    for (int x = 0; x < 16; x++)
                    {
                        char ch = rows[y][x];
                        bool bib = y >= 3 && x is (9 or 10) && ch is ('m' or 'n');
                        rows[y][x] = bib ? 'm' : ch switch { 'm' or 'n' => 'n', 'M' => 'N', _ => ch };
                    }
                if (rows[1][9] == 'n') rows[1][9] = 'm';
                if (rows[2][9] == 'n') rows[2][9] = 'm';
                Recolor(rows[6], 'M', 'm');
                break;
            case ClothingDb.Apron:
                Recolor(rows[0], 'l', 'n');
                Recolor(rows[0], 'm', 'n');
                for (int y = 1; y <= 6; y++)
                    for (int x = 0; x < 16; x++)
                    {
                        char ch = rows[y][x];
                        bool bib = x is (9 or 10) && ch is ('m' or 'n');
                        rows[y][x] = bib ? y == 4 ? 'M' : 'm' : ch switch { 'm' or 'n' => y == 4 ? 'm' : 'n', 'M' => y == 6 ? 'n' : 'N', _ => ch };
                    }
                break;
            case ClothingDb.StarMail:
                for (int x = 5; x <= 7; x++) if (rows[1][x] == 'm') rows[1][x] = 'l';
                Recolor(rows[3], 'n', 'm');
                foreach (var (sx, sy) in new[] { (10, 1), (9, 2), (10, 2), (10, 3), (9, 4), (10, 4) }) if (rows[sy][sx] == 'm') rows[sy][sx] = 'n';
                if (rows[3][10] == 'm') rows[3][10] = 'w';
                Recolor(rows[6], 'M', 'N');
                break;
            case ClothingDb.Bodice:
                Recolor(rows[0], 'l', 'n');
                Recolor(rows[0], 'm', 'n');
                Recolor(rows[1], 'm', 'n');
                Recolor(rows[1], 'M', 'N');
                Recolor(rows[2], 'M', 'N');
                Recolor(rows[3], 'n', 'm');
                for (int y = 3; y <= 5; y++) Recolor(rows[y], 'M', 'S');
                if (rows[3][10] == 'm') rows[3][10] = 'w';
                if (rows[4][10] == 'm') rows[4][10] = 'w';
                break;
        }
        return rows.Select(r => new string(r)).ToArray();
    }

    static void Recolor(char[] row, char from, char to)
    {
        for (int i = 0; i < row.Length; i++) if (row[i] == from) row[i] = to;
    }

    // ───────────────────────── Legs and shoes ─────────────────────────

    static readonly string[][] FrontLegs =
    {
        new[] { ".....mmmmmm.....", ".....mm..mm.....", ".....mm..mm.....", "................", "................" },
        new[] { ".....mmmmmm.....", ".....mm..mm.....", ".....mm.........", "................", "................" },
        new[] { ".....mmmmmm.....", ".....mm..mm.....", "..........mm....", "................", "................" },
    };

    static readonly string[][] SideLegs =
    {
        new[] { ".....mmmmmm.....", "......mmmm......", "......mmmm......", "................", "................" },
        new[] { ".....mmmmmm.....", ".....mm..mm.....", "....mm....mm....", "................", "................" },
        new[] { ".....mmmmmm.....", ".....mm..mm.....", "....mm....mm....", "................", "................" },
    };

    static string[] Legs(int dir, int frame, int style)
    {
        var rows = (dir >= 2 ? SideLegs[frame] : FrontLegs[frame]).Select(r => r.ToCharArray()).ToArray();
        // Shorts and skirts show the knees.
        if (style is ClothingDb.Shorts or ClothingDb.Skirt) Recolor(rows[2], 'm', 's');
        if (style == ClothingDb.Skirt)
        {
            rows[0] = (dir >= 2 ? "....mmmmmmm....." : "....mmmmmmmm....").ToCharArray();
            rows[1] = (dir >= 2 ? "....MmmmmmmM...." : "....MmmmmmmM....").ToCharArray();
        }
        if (style == ClothingDb.LongSkirt)
        {
            rows[0] = (dir >= 2 ? "....mmmmmmm....." : "....mmmmmmmm....").ToCharArray();
            rows[1] = (dir >= 2 ? "...MmmmmmmmmM..." : "...MmmmmmmmmM...").ToCharArray();
            rows[2] = (dir >= 2 ? "...nnnnnnnnnn..." : "...nnnnnnnnnn...").ToCharArray();
        }
        return rows.Select(r => new string(r)).ToArray();
    }

    static readonly string[][] FrontShoes =
    {
        new[] { "", "", "", "....mmm..mmm....", "....MMM..MMM...." },
        new[] { "", "", "..........mmm...", "....mmm..MMM....", "....MMM........." },
        new[] { "", "", "....mmm.........", "....MMM..mmm....", ".........MMM...." },
    };

    static readonly string[][] SideShoes =
    {
        new[] { "", "", "", "......mmmmm.....", "......MMMMM....." },
        new[] { "", "", "", "....mmm...mmm...", "....MMM...MMM..." },
        new[] { "", "", "", "....mmm...mmm...", "....MMM...MMM..." },
    };

    static string[] Shoes(int dir, int frame, int style)
    {
        var rows = (dir >= 2 ? SideShoes[frame] : FrontShoes[frame]).Select(r => r.ToCharArray()).ToArray();
        if (style is ClothingDb.FurBoots or ClothingDb.Clogs) // fur boots: a pale cuff on top; clogs: a shiny toe
        {
            int first = Array.FindIndex(rows, r => r.Length > 0);
            if (first >= 0) Recolor(rows[first], 'm', style == ClothingDb.Clogs ? 'l' : 'n');
        }
        // Dancing boots come up higher, with a gold buckle.
        if (style == ClothingDb.DanceBoots)
        {
            int first = Array.FindIndex(rows, r => r.Length > 0);
            if (first >= 0 && Array.IndexOf(rows[first], 'm') is >= 0 and var buckle) rows[first][buckle + (dir == 0 ? 2 : 1)] = 'n';
            if (first >= 0 && Array.LastIndexOf(rows[first], 'm') is >= 0 and var other && dir == 0) rows[first][other - 2 < 0 ? other : other - 2] = 'n';
        }
        return rows.Select(r => new string(r)).ToArray();
    }

    // ───────────────────────── Cloaks ─────────────────────────

    static readonly string[] CloakFront =
    {
        "...mmmmmmmmmm...",
        ".mmmmmmmmmmmmmm.",
        ".mmmmmmmmmmmmmm.",
        ".mmmmmmmmmmmmmm.",
        ".mmmmmmmmmmmmmm.",
        ".mmmmmmmmmmmmmm.",
        ".mmmmmmmmmmmmmm.",
        ".MmmmmmmmmmmmmM.",
        "..MmmmmmmmmmmM..",
        "...MMMMMMMMMM...",
    };

    static readonly string[] CloakBack =
    {
        "...nmmmmmmmmn...",
        "..mmmmmmmmmmmm..",
        "..mmmmmmmmmmmm..",
        "..mmmmmMmmmmmm..",
        "..mmmmmMmmmmmm..",
        "..mmmmmMmmmmmm..",
        "..mmmmmMmmmmmm..",
        "..mmmmmMmmmmmm..",
        "..MmmmmMmmmmmM..",
        "...MMMMMMMMMM...",
    };

    static readonly string[] CloakSide =
    {
        ".....nmm........",
        "....mmmm........",
        "...mmmmm........",
        "...mmmmm........",
        "..mmmmmm........",
        "..mmmmmm........",
        "..mmmmmm........",
        "..Mmmmmm........",
        "..MMmmmm........",
        "...MMMM.........",
    };

    // ───────────────────────── Clothing icons ─────────────────────────

    static readonly Dictionary<string, Sprite> ClothingIcons = new();

    /// <summary>The moth shawl lies as a moth sits: four wings, with an eye on each of the upper two.</summary>
    static void PaintMothShawl(Canvas c, Dictionary<char, Color> pal)
    {
        pal['e'] = Hex(0x4A3A5E);
        c.Ascii(new[]
        {
            ".n............n.",
            "nmmm........mmmn",
            "nmmmmm....mmmmmn",
            ".mmnnmmm.mmnnmm.",
            ".mnenmmmmmmnenm.",
            "..mnnmmMMmmnnm..",
            "..mmmmmMMmmmmm..",
            "...MMmmMMmmMM...",
            "...mmmMMMMmmm...",
            "..mmnmmMMmmnmm..",
            "..mnnmmMMmmnnm..",
            "..mmmmm..mmmmm..",
            "...nmn....nmn...",
        }, pal, 0, 1);
    }

    /// <summary>A 16x16 picture of a piece of clothing, for the backpack and the merchant's shop.</summary>
    public static Sprite ClothingIcon(string id)
    {
        if (ClothingIcons.TryGetValue(id, out var tex)) return tex;
        var def = ClothingDb.Get(id);
        var c = new Canvas(16, 16);
        if (id == "moth_shawl") PaintMothShawl(c, ClothPal(def!, Hex(0xF2C29B)));
        else if (id == Heirlooms.Boots)
            // A pair of red boots with gold laces, up on their toes.
            c.Ascii(new[]
            {
                "...nnnn...nnnn..", "...mmlm...mmlm..", "...mnnM...mnnM..", "...mmlm...mmlm..", "...mnnM...mnnM..", "...mmlM...mmlM..", "...mmmmm..mmmmm.",
                "..mmmmmml.mmmmml", "..mmmmmmM.mmmmmM", "..MM.MMMM.MM.MMM", "..NN......NN....",
            }, ClothPal(def!, Hex(0xF2C29B)), 0, 2);
        else if (def != null)
        {
            var pal = ClothPal(def, Hex(0xF2C29B));
            switch (def.Slot)
            {
                case ClothingSlot.Hat:
                {
                    var (rows, y0) = HatRows(0, def.Style);
                    int h = rows.Length;
                    c.Ascii(rows, pal, 0, Math.Max(0, (16 - h) / 2) + (y0 < 0 ? 0 : 1));
                    break;
                }
                case ClothingSlot.Top:
                    c.Ascii(TopRows(0, 0, def.Style), pal, 0, 3);
                    if (def.Style is ClothingDb.Robe or ClothingDb.Dress) c.Ascii(TopSkirt(0, def.Style), pal, 0, 10);
                    break;
                case ClothingSlot.Bottom:
                    pal['s'] = Hex(0xF2C29B);
                    c.Ascii(Legs(0, 0, def.Style), pal, 0, 4);
                    c.Ascii(new[] { ".....mmmmmm.....", ".....mm..mm.....", ".....mm..mm....." }, def.Style == ClothingDb.Trousers ? pal : new Dictionary<char, Color>(), 0, 7);
                    break;
                case ClothingSlot.Shoes:
                    c.Ascii(new[] { "....mmm..mmm....", "....mmm..mmm....", "...mmmm.mmmm....", "...MMMM.MMMM...." }, pal, 0, 6);
                    if (def.Style == ClothingDb.FurBoots) c.Ascii(new[] { "....nnn..nnn...." }, pal, 0, 6);
                    if (def.Style == ClothingDb.Clogs) c.Ascii(new[] { "...llll.llll...." }, pal, 0, 8);
                    break;
                case ClothingSlot.Cloak when def.Style == ClothingDb.Cloak:
                    c.Ascii(CloakBack, pal, 0, 3);
                    break;
                default:
                    AccessoryIcon(c, def, pal);
                    break;
            }
        }
        c.Outline(Outline);
        tex = c.ToTexture(_gd);
        ClothingIcons[id] = tex;
        return tex;
    }
}
