using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

/// <summary>
/// Cats and dogs. All forty are painted by the same hand from a description each: how long and how tall, what sort of ears,
/// muzzle and tail, how shaggy, and which colours go where. Side view, facing right.
/// </summary>
public static partial class Sprites
{
    public const int PetW = 34, PetH = 27, PetGround = 25;
    /// <summary>Frames: standing (0, 1: the tail over), walking (2-5), sitting (6, 7: the tail over), lying asleep (8, 9: breathing in).</summary>
    public const int PetFrames = 10, PetWalk = 2, PetSit = 6, PetSleep = 8;

    enum Marks { Plain, Tabby, Patches, Calico, Spots, Points, Tuxedo, Saddle, Blaze, Stars, Mask }
    enum EarKind { Cat, Fold, Up, Flop, Long, Bat, Tuft }
    enum TailKind { Cat, Plume, Curl, Whip, Stub, Pom }
    enum Bit : byte { None, Far, Body, Belly, Chest, Leg, Paw, Tail, TailTip, Neck, Head, Brow, Muzzle, Ear }

    /// <summary>A description to paint from. Long: half the back; Tall: the legs; Deep: half the body's height; Head: its radius.</summary>
    sealed record PetLook(uint Coat, uint Second, Marks Marks, float Long, int Tall, float Deep, float Head, EarKind Ear, TailKind Tail, int Shag = 0, float Snout = 1.5f, uint Third = 0xFFFFFF, uint Eye = 0x2A1C14, bool Curly = false);

    static readonly Dictionary<string, PetLook> PetLooks = new()
    {
        ["cat_tabby"] = new(0x9A7B56, 0x4E3826, Marks.Tabby, 5.6f, 4, 3.1f, 3.5f, EarKind.Cat, TailKind.Cat, Eye: 0x9CCB3C, Third: 0xE8D8BC),
        ["cat_ginger"] = new(0xE8944A, 0xB85E22, Marks.Tabby, 5.9f, 4, 3.4f, 3.6f, EarKind.Cat, TailKind.Cat, Eye: 0xD8B030, Third: 0xFFF0DC),
        ["cat_black"] = new(0x33303C, 0x33303C, Marks.Plain, 5.6f, 4, 3.0f, 3.4f, EarKind.Cat, TailKind.Cat, Eye: 0xF2D23C),
        ["cat_white"] = new(0xF6F2EC, 0xF6F2EC, Marks.Plain, 5.6f, 4, 3.0f, 3.4f, EarKind.Cat, TailKind.Cat, Eye: 0x4FA8D8),
        ["cat_tuxedo"] = new(0x34323E, 0xF8F5EF, Marks.Tuxedo, 5.6f, 4, 3.1f, 3.5f, EarKind.Cat, TailKind.Cat, Eye: 0x8CC84A),
        ["cat_calico"] = new(0xF8F2E8, 0xE08A3C, Marks.Calico, 5.6f, 4, 3.1f, 3.5f, EarKind.Cat, TailKind.Cat, Eye: 0x9CB83C, Third: 0x3A3238),
        ["cat_tortie"] = new(0x4A3428, 0xC8702E, Marks.Patches, 5.6f, 4, 3.0f, 3.4f, EarKind.Cat, TailKind.Cat, Eye: 0xE0B838),
        ["cat_blue"] = new(0x8492A6, 0x8492A6, Marks.Plain, 5.7f, 5, 2.8f, 3.4f, EarKind.Cat, TailKind.Cat, Eye: 0x74D060),
        ["cat_siamese"] = new(0xEFE2CC, 0x5C4234, Marks.Points, 5.8f, 5, 2.6f, 3.2f, EarKind.Cat, TailKind.Cat, Eye: 0x4AA4F0),
        ["cat_silver"] = new(0xC4CAD2, 0x5C6472, Marks.Tabby, 5.7f, 4, 3.1f, 3.5f, EarKind.Cat, TailKind.Cat, Eye: 0x6CC46A, Third: 0xF2F4F6),
        ["cat_cow"] = new(0xF8F5F0, 0x2E2A32, Marks.Patches, 5.7f, 4, 3.2f, 3.5f, EarKind.Cat, TailKind.Cat, Eye: 0xD8C040),
        ["cat_chocolate"] = new(0x6E4430, 0x6E4430, Marks.Plain, 5.6f, 4, 2.9f, 3.4f, EarKind.Cat, TailKind.Cat, Eye: 0x9ED04A),
        ["cat_fold"] = new(0xA8A4B0, 0x787484, Marks.Tabby, 5.4f, 3, 3.4f, 3.9f, EarKind.Fold, TailKind.Cat, Eye: 0xF0A830, Third: 0xE8E4EC),
        ["cat_forest"] = new(0x8A6A48, 0x4A3424, Marks.Tabby, 6.4f, 4, 3.7f, 3.8f, EarKind.Tuft, TailKind.Plume, 2, Eye: 0xB8C83C, Third: 0xF4E8D4),
        ["cat_persian"] = new(0xF4DFBC, 0xE4C090, Marks.Points, 5.6f, 2, 3.9f, 4.1f, EarKind.Fold, TailKind.Plume, 2, 0.4f, Eye: 0xE08A2C),
        ["cat_ragdoll"] = new(0xF6EEE2, 0x8A7480, Marks.Points, 6.2f, 4, 3.5f, 3.7f, EarKind.Cat, TailKind.Plume, 2, Eye: 0x4C9CF0),
        ["cat_smoke"] = new(0x4C4A5A, 0xC8CCD8, Marks.Tuxedo, 6.0f, 4, 3.4f, 3.6f, EarKind.Tuft, TailKind.Plume, 1, Eye: 0xF0A03C),
        ["cat_bald"] = new(0xE8B8A4, 0xC48C80, Marks.Points, 5.6f, 5, 2.5f, 3.4f, EarKind.Bat, TailKind.Whip, Eye: 0x6CC8D8),
        ["cat_leopard"] = new(0xE0AC5E, 0x4C2E1A, Marks.Spots, 6.3f, 5, 2.9f, 3.4f, EarKind.Cat, TailKind.Cat, Eye: 0x6CD07A, Third: 0xFBECCB),
        ["cat_witch"] = new(0x43305F, 0xFFE9A0, Marks.Stars, 5.8f, 5, 2.8f, 3.4f, EarKind.Tuft, TailKind.Cat, Eye: 0x86FF9C),

        ["dog_mutt"] = new(0xB08250, 0x6A452A, Marks.Patches, 7.2f, 6, 3.5f, 3.7f, EarKind.Flop, TailKind.Curl, 1, 2.6f),
        ["dog_beagle"] = new(0xF6EFE2, 0x9C5C2C, Marks.Saddle, 7.0f, 5, 3.5f, 3.7f, EarKind.Long, TailKind.Whip, 0, 2.6f, 0x3A2A24),
        ["dog_terrier"] = new(0xF8F2E6, 0xA8683A, Marks.Mask, 5.8f, 4, 3.1f, 3.5f, EarKind.Flop, TailKind.Stub, 0, 2.4f),
        ["dog_collie"] = new(0x2E2C36, 0xFAF6EE, Marks.Tuxedo, 7.6f, 6, 3.7f, 3.7f, EarKind.Tuft, TailKind.Plume, 2, 2.8f),
        ["dog_labrador"] = new(0x37333C, 0x37333C, Marks.Plain, 7.8f, 6, 3.9f, 4.0f, EarKind.Flop, TailKind.Whip, 0, 2.7f, Eye: 0xB87A34),
        ["dog_retriever"] = new(0xE8B264, 0xF8DDA8, Marks.Tuxedo, 7.9f, 6, 3.9f, 4.0f, EarKind.Flop, TailKind.Plume, 2, 2.7f),
        ["dog_dachshund"] = new(0x7E4426, 0xC8843E, Marks.Tuxedo, 8.8f, 2, 3.0f, 3.4f, EarKind.Long, TailKind.Whip, 0, 3.2f),
        ["dog_corgi"] = new(0xE09848, 0xFCF6EA, Marks.Tuxedo, 7.4f, 3, 3.7f, 3.9f, EarKind.Bat, TailKind.Stub, 1, 2.4f),
        ["dog_dalmatian"] = new(0xFAF8F4, 0x2A2830, Marks.Spots, 7.7f, 7, 3.4f, 3.7f, EarKind.Flop, TailKind.Whip, 0, 2.8f, 0xFAF8F4),
        ["dog_spaniel"] = new(0xF8F2E8, 0x9A4E2A, Marks.Patches, 7.0f, 5, 3.6f, 3.7f, EarKind.Long, TailKind.Stub, 1, 2.4f, Curly: true),
        ["dog_shepherd"] = new(0xC48A4C, 0x33282A, Marks.Saddle, 8.0f, 6, 3.7f, 3.9f, EarKind.Up, TailKind.Plume, 1, 3.1f, 0x33282A),
        ["dog_pug"] = new(0xE8CBA0, 0x362A2A, Marks.Mask, 5.8f, 4, 3.6f, 4.0f, EarKind.Fold, TailKind.Curl, 0, 0.7f),
        ["dog_bulldog"] = new(0x8A8794, 0xF2EEEA, Marks.Blaze, 6.0f, 4, 3.7f, 4.2f, EarKind.Bat, TailKind.Stub, 0, 1.0f),
        ["dog_poodle"] = new(0xF4EEEE, 0xF4EEEE, Marks.Plain, 6.6f, 7, 3.6f, 3.8f, EarKind.Long, TailKind.Pom, 2, 2.8f, Curly: true),
        ["dog_shiba"] = new(0xE58E42, 0xFFF4E2, Marks.Tuxedo, 6.8f, 5, 3.5f, 3.9f, EarKind.Up, TailKind.Curl, 1, 2.2f),
        ["dog_husky"] = new(0x68707E, 0xF8FAFC, Marks.Tuxedo, 7.7f, 6, 3.8f, 3.9f, EarKind.Up, TailKind.Curl, 1, 2.7f, Eye: 0x3FA6F2),
        ["dog_samoyed"] = new(0xFCFAF6, 0xFCFAF6, Marks.Plain, 7.6f, 5, 4.4f, 4.3f, EarKind.Up, TailKind.Curl, 2, 2.2f),
        ["dog_greyhound"] = new(0x9C98A2, 0xF0ECEC, Marks.Blaze, 8.0f, 8, 2.8f, 3.1f, EarKind.Fold, TailKind.Whip, 0, 3.5f),
        ["dog_bernard"] = new(0xB4622E, 0xFCF6EC, Marks.Tuxedo, 8.6f, 7, 4.7f, 4.6f, EarKind.Flop, TailKind.Plume, 1, 2.6f),
        ["dog_wolf"] = new(0x7C7A84, 0xD8D4CC, Marks.Tuxedo, 8.4f, 7, 3.9f, 4.0f, EarKind.Up, TailKind.Plume, 2, 3.2f, Eye: 0xF4C43C),
    };

    static readonly Dictionary<string, Sprite> PetSheets = new();

    /// <summary>All the frames of a cat or dog side by side; painted when it's first wanted.</summary>
    public static Sprite PetSheet(string breed)
    {
        if (!Pets.Exists(breed)) breed = "cat_tabby";
        return PetSheets.TryGetValue(breed, out var have) ? have : PetSheets[breed] = PaintPetSheet(breed).ToTexture(_gd);
    }

    public static Rectangle PetFrame(int frame) => new(frame * PetW, 0, PetW, PetH);

    /// <summary>Its face, as it sits: twenty pixels square, for a portrait.</summary>
    public static Rectangle PetFace(string breed)
    {
        var p = PetLooks.GetValueOrDefault(breed) ?? PetLooks["cat_tabby"];
        float x = 15 + p.Long * 0.3f + 1.6f, y = PetGround - p.Tall - p.Deep * 1.75f - p.Head * 0.55f;
        return new Rectangle(PetSit * PetW + Math.Clamp((int)x - 10, 0, PetW - 20), Math.Clamp((int)y - 8, 0, PetH - 20), 20, 20);
    }

    /// <summary>How much smaller than its frame it looks from above: for the shadow, and where a hand has to reach.</summary>
    public static int PetLength(string breed) => PetLooks.TryGetValue(breed, out var p) ? (int)(p.Long * 2 + 3) : 16;

    static Canvas PaintPetSheet(string breed)
    {
        var sheet = new Canvas(PetW * PetFrames, PetH);
        for (int f = 0; f < PetFrames; f++)
        {
            var c = PaintPet(breed, f);
            c.Outline(Outline);
            sheet.Blit(c, f * PetW, 0);
        }
        return sheet;
    }

    static Canvas PaintPet(string breed, int frame)
    {
        var p = PetLooks[breed];
        bool cat = Pets.Of(breed).Kind == PetKind.Cat;
        int seed = breed.Aggregate(17, (h, ch) => h * 31 + ch);
        var c = new Canvas(PetW, PetH);
        // Everything is laid down as light, middle and dark first, with a note of which part it is; the colours come after.
        var shade = new byte[PetW * PetH];
        var bit = new Bit[PetW * PetH];
        Color one = Hex(1), two = Hex(2), three = Hex(3);
        void Lay(Bit b, Action<Canvas> paint)
        {
            var t = new Canvas(PetW, PetH);
            paint(t);
            for (int y = 0; y < PetH; y++)
                for (int x = 0; x < PetW; x++)
                    if (t.Has(x, y)) (shade[y * PetW + x], bit[y * PetW + x]) = (t.Get(x, y).B, b);
        }
        void Lump(Bit b, float x, float y, float rx, float ry) => Lay(b, t => t.Ball(x, y, rx, ry, one, two, three, 0.3f, -0.42f));
        void Stroke(Bit b, float x0, float y0, float x1, float y1, int w = 2, bool dark = false) => Lay(b, t => t.Line((int)MathF.Round(x0), (int)MathF.Round(y0), (int)MathF.Round(x1), (int)MathF.Round(y1), dark ? three : two, w));
        void Dab(Bit b, int x, int y, int s) => Lay(b, t => t.Set(x, y, s == 1 ? one : s == 2 ? two : three));

        bool walking = frame is >= PetWalk and < PetSit, sitting = frame is PetSit or PetSit + 1, asleep = frame >= PetSleep;
        bool over = frame is 1 or PetSit + 1;
        float phase = walking ? (frame - PetWalk) * MathF.Tau / 4 : 0;
        int thick = p.Tall > 2 && p.Deep > 3.6f ? 3 : 2;
        float mid = 15, back = PetGround - p.Tall - p.Deep;
        float headX, headY;

        void Tail(float x, float y, int dir)
        {
            switch (p.Tail)
            {
                case TailKind.Cat when sitting || asleep:
                    Stroke(Bit.Tail, x, PetGround - 2, x + 5, PetGround - 1);
                    Stroke(Bit.TailTip, x + 5, PetGround - 1, x + 8, PetGround - (over ? 3 : 1));
                    break;
                case TailKind.Cat or TailKind.Whip:
                    float up = p.Tail == TailKind.Cat ? 7 : 4;
                    Stroke(Bit.Tail, x, y, x - 3, y - up * 0.55f, cat ? 2 : 2);
                    Stroke(Bit.TailTip, x - 3, y - up * 0.55f, x - 3 + (over ? 2 : -1), y - up, 2);
                    break;
                case TailKind.Plume when asleep || sitting:
                    Lump(Bit.Tail, x + 3, PetGround - 2, 4.5f, 2.2f);
                    Lump(Bit.TailTip, x + 7, PetGround - 2 - (over ? 1 : 0), 2.2f, 1.6f);
                    break;
                case TailKind.Plume:
                    Lump(Bit.Tail, x - 1.5f, y - (cat ? 3 : 0.5f) - (over ? 1 : 0), cat ? 2 : 3.4f, cat ? 3.6f : 2.2f);
                    Lump(Bit.TailTip, x - 3.5f, y - (cat ? 6 : -0.5f) - (over ? 2 : 0), 1.8f, 1.7f);
                    break;
                case TailKind.Curl:
                    Lump(Bit.Tail, x + (over ? 1 : 0), y - 2.6f, 2.7f + p.Shag * 0.3f, 2.6f + p.Shag * 0.2f);
                    Lump(Bit.TailTip, x + 1 + (over ? 1 : 0), y - 2.4f, 1.3f, 1.2f);
                    break;
                case TailKind.Pom:
                    Stroke(Bit.Tail, x, y, x - 1, y - 3);
                    Lump(Bit.TailTip, x - 1 + (over ? 1 : 0), y - 5, 2, 2);
                    break;
                default:
                    Lump(Bit.Tail, x - (over ? 0.5f : 0), y - 0.5f, 1.6f, 1.4f);
                    break;
            }
        }

        if (asleep)
        {
            // Curled up: a round loaf, the head on the paws and the tail round the front.
            float grow = frame == PetSleep + 1 ? 0.5f : 0;
            float ry = p.Deep + 1.1f + grow;
            Lump(Bit.Body, mid - 1, PetGround - ry + 0.5f, p.Long + 0.6f, ry);
            Lump(Bit.Leg, mid - p.Long * 0.45f, PetGround - 2, 3.4f, 2.2f);
            headX = mid + p.Long * 0.72f; headY = PetGround - p.Head + 0.6f;
            Tail(mid - p.Long - 0.5f, PetGround - 2, -1);
            Stroke(Bit.Paw, headX - 1, PetGround - 1, headX + 4, PetGround - 1);
        }
        else if (sitting)
        {
            // Sitting up: the haunch on the ground, the chest upright and the front legs straight under it.
            float hip = mid - p.Long * 0.35f, chest = mid + p.Long * 0.3f, top = PetGround - p.Tall - p.Deep * 1.75f;
            Tail(hip - p.Deep - 0.5f, PetGround - 3, -1);
            Lay(Bit.Body, t => t.Poly(two, new Vector2(hip - p.Deep, PetGround - 3), new Vector2(chest - p.Deep * 0.55f, top), new Vector2(chest + p.Deep * 0.75f, top + 1), new Vector2(chest + p.Deep * 0.6f, PetGround - 3)));
            Lump(Bit.Body, hip, PetGround - p.Deep - 0.2f, p.Deep + 0.7f, p.Deep + 0.6f);
            Lump(Bit.Chest, chest + 0.6f, top + p.Deep * 1.2f, p.Deep * 0.75f, p.Deep * 1.25f);
            Stroke(Bit.Far, chest - 0.5f, PetGround - p.Tall - 1, chest - 0.5f, PetGround - 1, 2, dark: true);
            Stroke(Bit.Leg, chest + 1.6f, PetGround - p.Tall - 2, chest + 1.6f, PetGround - 1, thick);
            Stroke(Bit.Paw, chest + 1.6f, PetGround - 1, chest + 3, PetGround - 1);
            Stroke(Bit.Paw, hip + 0.5f, PetGround - 1, hip + 3.5f, PetGround - 1);
            headX = chest + 1.6f; headY = top - p.Head * 0.55f;
        }
        else
        {
            int dip = walking && frame % 2 == 1 ? 1 : 0;
            float by = back + dip;
            float hips = mid - p.Long * 0.72f, breast = mid + p.Long * 0.66f;
            void Leg(float x, float beat, bool near, bool hind)
            {
                float a = phase + beat, step = walking ? -MathF.Cos(a) * Math.Min(3, 1.2f + p.Tall * 0.25f) : 0, lift = walking ? MathF.Max(0, MathF.Sin(a)) * Math.Min(2.2f, p.Tall * 0.4f) : 0;
                float foot = PetGround - 1 - lift, hip = by + p.Deep * 0.5f, knee = (hip + foot) / 2 + 0.5f;
                Stroke(near ? Bit.Leg : Bit.Far, x, hip, x + step * 0.4f + (hind ? -0.8f : 0.3f), knee, near ? thick : 2, !near);
                Stroke(near ? Bit.Leg : Bit.Far, x + step * 0.4f + (hind ? -0.8f : 0.3f), knee, x + step, foot, 2, !near);
                Stroke(near ? Bit.Paw : Bit.Far, x + step, foot, x + step + 1, foot, 1, !near);
            }
            Leg(hips + 2.2f, MathF.PI, false, true);
            Leg(breast - 1.8f, 0, false, false);
            Tail(mid - p.Long - 0.2f, by - p.Deep * 0.2f, -1);
            Lump(Bit.Body, mid, by, p.Long + 0.8f, p.Deep);
            Lump(Bit.Body, hips + 0.6f, by + 0.3f, p.Deep * 0.95f, p.Deep);
            Lump(Bit.Chest, breast, by + 0.2f, p.Deep * 0.95f, p.Deep * 1.04f);
            Lay(Bit.Belly, t => t.Ellipse(mid, by + p.Deep * 0.78f, p.Long * 0.62f, p.Deep * 0.3f, three));
            Leg(hips, 0, true, true);
            Leg(breast, MathF.PI, true, false);
            headX = breast + p.Deep * 0.75f + (cat ? 0.6f : 1.4f); headY = by - p.Deep * 0.55f - p.Head * (cat ? 0.42f : 0.6f) - p.Tall * 0.12f + (walking && frame % 2 == 0 ? 0.4f : 0);
            // The neck, from the shoulders up.
            Lay(Bit.Neck, t => t.Poly(two, new Vector2(breast - p.Deep * 0.9f, by - p.Deep * 0.7f), new Vector2(headX - p.Head * 0.6f, headY - 1), new Vector2(headX + 0.8f, headY + p.Head * 0.6f), new Vector2(breast + p.Deep * 0.8f, by + 1)));
        }

        // The head: far ear, skull, muzzle, near ear.
        // (A cat's is rounder than a dog's, and flat in front.)
        float hx = headX, hy = headY, hr = p.Head + (cat ? 0.35f : 0), snout = cat ? 0.1f : p.Snout;
        void Ear(bool near)
        {
            float ex = hx + (near ? -hr * 0.42f : hr * 0.4f), ey = hy - hr * 0.62f;
            var b = near ? Bit.Ear : Bit.Far;
            void Point(float wide, float high, float lean) => Lay(b, t => t.Poly(near ? two : three, new Vector2(ex - wide, ey + 1.2f), new Vector2(ex + lean, ey - high), new Vector2(ex + wide, ey + 1.2f)));
            switch (p.Ear)
            {
                case EarKind.Cat: Point(1.7f, 3.1f, -0.2f); break;
                case EarKind.Tuft: Point(1.7f, 3.9f, -0.5f); break;
                case EarKind.Up: Point(1.6f, 3.4f, 0.1f); break;
                case EarKind.Bat: Point(2.1f, 4.3f, -0.5f); break;
                case EarKind.Fold: Lump(b, ex - 0.3f, ey + 0.2f, 1.7f, 1.2f); break;
                case EarKind.Flop when near: Lump(b, ex - 0.6f, ey + 1.8f, 1.5f, 2.3f); break;
                case EarKind.Long when near: Lump(b, ex - 0.6f, ey + 2.9f, 1.6f, 3.5f); break;
            }
        }
        Ear(false);
        Lump(Bit.Head, hx, hy, hr, hr * 0.92f);
        if (p.Curly && !cat) Lump(Bit.Head, hx - 0.4f, hy - hr * 0.8f, hr * 0.72f, hr * 0.55f);
        Lump(Bit.Muzzle, hx + hr * (cat ? 0.5f : 0.62f) + snout * 0.45f, hy + hr * 0.4f, (cat ? 1.5f : 1.1f) + snout * 0.62f, cat ? 1.35f : 1.3f + hr * 0.16f);
        Ear(true);

        // Shaggy ones: tufts along the edge below the body and the cheeks.
        if (p.Shag > 0)
        {
            var edge = (Bit[])bit.Clone();
            for (int y = 1; y < PetH - 1; y++)
                for (int x = 1; x < PetW - 1; x++)
                    if (edge[y * PetW + x] == Bit.None && edge[(y - 1) * PetW + x] is Bit.Belly or Bit.Chest or Bit.Tail or Bit.Muzzle or Bit.Neck && y < PetGround - 1 && Noise.Hash(x, y / 2, seed) < 0.2f + p.Shag * 0.2f)
                        Dab(edge[(y - 1) * PetW + x], x, y, 3);
        }

        // The colours: which of the three goes on which part, by the markings.
        Color coat = Hex(p.Coat), second = Hex(p.Second), third = Hex(p.Third);
        Color Of(Bit b, int x, int y)
        {
            float bx = x - mid, up = y - back;
            bool part = b is Bit.Body or Bit.Chest or Bit.Neck or Bit.Tail or Bit.TailTip or Bit.Leg or Bit.Head or Bit.Ear or Bit.Far;
            switch (p.Marks)
            {
                case Marks.Tabby:
                    if (b is Bit.Muzzle or Bit.Paw or Bit.Belly) return third;
                    if (b is Bit.Tail or Bit.TailTip) return b == Bit.TailTip || (x + y) % 3 == 0 ? second : coat;
                    if (b == Bit.Head) return y < hy - 0.5f && Math.Abs((int)(x - hx) % 2) == 1 ? second : coat;
                    if (b is Bit.Body or Bit.Chest) return (int)(x + MathF.Sin(y * 0.9f) * 1.2f + 40) % 4 == 0 && up < p.Deep * 0.6f ? second : coat;
                    return b == Bit.Leg && (y & 1) == 0 && y > PetGround - 5 ? second.Mix(coat, 0.35f) : coat;
                case Marks.Patches:
                    return b == Bit.Ear || b != Bit.Muzzle && Noise.Smooth(x * 0.24f + 3, y * 0.3f + 7, seed) > 0.54f || b == Bit.TailTip ? second : coat;
                case Marks.Calico:
                    float n = Noise.Smooth(x * 0.26f, y * 0.32f, seed);
                    return b is Bit.Muzzle or Bit.Paw or Bit.Belly ? coat : b == Bit.Ear || b is Bit.Tail ? third : n > 0.6f ? second : n < 0.36f ? third : b == Bit.TailTip ? second : coat;
                case Marks.Spots:
                    if (b is Bit.Muzzle or Bit.Belly) return third;
                    if (b is Bit.Ear or Bit.TailTip) return second;
                    int cx = (x + (y / 3) * 2) / 3, cy = y / 3;
                    return part && Noise.Hash(cx, cy, seed) < 0.5f && (x + (y / 3) * 2) % 3 < 2 && y % 3 < 2 ? second : coat;
                case Marks.Points:
                    return b is Bit.Muzzle or Bit.Ear or Bit.Tail or Bit.TailTip or Bit.Paw ? second : b == Bit.Leg ? coat.Mix(second, Math.Clamp((y - (PetGround - p.Tall)) / (float)p.Tall, 0, 1)) : b == Bit.Head && x > hx + 0.5f && y > hy - 1.5f ? coat.Mix(second, 0.6f) : coat;
                case Marks.Tuxedo:
                    return b is Bit.Muzzle or Bit.Paw or Bit.Belly or Bit.TailTip || b == Bit.Chest && (x > mid + p.Long * 0.6f || y > back + p.Deep * 0.3f) || b == Bit.Neck && x > hx - 1.5f || b == Bit.Leg && y > PetGround - 1 - p.Tall * 0.5f
                        || b == Bit.Head && !cat && MathF.Abs(x - hx - 1) < 0.8f && y < hy - 1 ? second : coat;
                case Marks.Saddle:
                    if (p.Third == 0x33282A) return b == Bit.Muzzle || b is Bit.Body && up < p.Deep * 0.35f || b is Bit.TailTip || b == Bit.Neck && x < hx - 1.5f ? second : b is Bit.Tail ? second.Mix(coat, 0.4f) : coat;
                    return b is Bit.Body && up < p.Deep * 0.3f ? third : b is Bit.Head or Bit.Ear || b is Bit.Body && up < p.Deep * 0.6f || b == Bit.Tail ? second : coat;
                case Marks.Mask:
                    return cat || b is Bit.Muzzle or Bit.Ear || b == Bit.Head && (breed == "dog_terrier" ? x < hx + 1 : x > hx + 0.6f) || breed == "dog_terrier" && b == Bit.Body && x < mid - p.Long * 0.45f ? second : coat;
                case Marks.Blaze:
                    return b is Bit.Muzzle or Bit.Paw || b == Bit.Chest && x > mid + p.Long * 0.7f || b == Bit.Head && x > hx + 0.4f && x < hx + 2.2f && y < hy ? second : coat;
                case Marks.Stars:
                    return part && Noise.Hash(x, y, seed) < 0.055f || b == Bit.TailTip && Noise.Hash(x, y, seed) < 0.4f ? second : coat;
                default: return coat;
            }
        }
        for (int y = 0; y < PetH; y++)
            for (int x = 0; x < PetW; x++)
            {
                int i = y * PetW + x;
                if (bit[i] == Bit.None) continue;
                var k = Of(bit[i], x, y);
                bool pale = k.R + k.G + k.B > 640;
                int s = shade[i];
                // Curls: light and dark in little rings instead of a smooth side.
                if (p.Curly && bit[i] is not (Bit.Muzzle or Bit.Paw)) s = Noise.Hash(x / 2, y / 2, seed + frame / 2) is var q && q < 0.3f ? 1 : q > 0.72f ? 3 : 2;
                else if (p.Shag > 1 && s == 2 && Noise.Hash(x, y / 2, seed) < 0.13f) s = 3;
                if (bit[i] == Bit.Far) s = 4;
                k = s switch { 1 => k.Mix(Color.White, pale ? 0.6f : 0.22f), 3 => k.Mix(pale ? Hex(0x8C7E9C) : Hex(0x20122A), pale ? 0.3f : 0.32f), 4 => k.Mix(pale ? Hex(0x7A6C8C) : Hex(0x20122A), pale ? 0.45f : 0.5f), _ => k };
                c.Set(x, y, k);
            }

        // Face: the eye with its light, the nose, and the pink inside of a pricked ear.
        int ex0 = (int)MathF.Round(hx + hr * (cat ? 0.05f : 0.3f)), ey0 = (int)MathF.Round(hy - hr * 0.1f);
        int nx = (int)MathF.Round(hx + hr * 0.62f + snout * 1.05f + (cat ? 0.1f : 0.6f)), ny = (int)MathF.Round(hy + hr * (cat ? 0.28f : 0.18f));
        if (asleep) c.HLine(ex0 - 1, ex0 + 1, ey0 + 1, Hex(0x2A1C1E));
        else if (cat)
        {
            c.Rect(ex0, ey0 - 1, 2, 2, Hex(p.Eye));
            c.VLine(ex0 + 1, ey0 - 1, ey0, Hex(0x14101A));
        }
        else if (p.Eye != 0x2A1C14) { c.Set(ex0, ey0, Hex(p.Eye)); c.Set(ex0 + 1, ey0, Hex(0x14101A)); }
        else { c.Rect(ex0, ey0 - 1, 1, 2, Hex(0x1C1218)); c.Set(ex0 + 1, ey0 - 1, Hex(0xF8F4F0)); }
        c.Set(nx, ny, cat ? Hex(0xE88C94) : Hex(0x1C1418));
        if (!cat) c.Set(nx - 1, ny, Hex(0x1C1418));
        if (p.Ear is EarKind.Cat or EarKind.Bat or EarKind.Up or EarKind.Tuft)
        {
            int ix = (int)MathF.Round(hx - hr * 0.42f), iy = (int)MathF.Round(hy - hr * 0.62f) - 1;
            c.Set(ix, iy, Hex(0xE8A0A0));
            c.Set(ix, iy + 1, Hex(0xD08488));
        }
        return c;
    }
}
