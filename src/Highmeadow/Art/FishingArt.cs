using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

/// <summary>
/// The drying rack and its fish, dried fish, and the mimic: the chest that bites. The mimic's frames face
/// right with its bottom on the last row; its face, big and close, is what fills the screen when it bites.
/// </summary>
public static partial class Sprites
{
    public static Sprite Mimic = null!;
    /// <summary>The mimic up close, mouth wide (0) and snapping shut (1), for the bite that comes out of nowhere.</summary>
    public static Sprite MimicFace = null!;
    public const int MimicW = 24, MimicH = 26, MimicFeetX = 11, MimicFrames = 6;
    public const int MimicShut = 0, MimicHop = 1, MimicGape = 2, MimicBite = 3, MimicHurt = 4, MimicLoll = 5;
    public const int MimicFaceW = 84, MimicFaceH = 66;

    static readonly Color MWood = Hex(0x6E3F22), MWoodL = Hex(0x8E5A32), MWoodD = Hex(0x4A2814), MWoodHi = Hex(0xB07A48);
    static readonly Color MIron = Hex(0x5A5A64), MIronL = Hex(0x8A8A94), MTooth = Hex(0xF4EEDC), MToothD = Hex(0xC8BCA0);
    static readonly Color MMaw = Hex(0x3A0A12), MMawL = Hex(0x6E1620), MTongue = Hex(0xD8507A), MTongueL = Hex(0xF08AA8), MTongueD = Hex(0x9A2E52);
    static readonly Color MEye = Hex(0xFFE04A), MEyeD = Hex(0xE0802A);

    static void BuildMimic()
    {
        Mimic = Strip(MimicW, MimicH, MimicFrames, MakeMimic, "mimic");
        var face = new Canvas(MimicFaceW * 2, MimicFaceH);
        face.Blit(MakeMimicFace(false), 0, 0);
        face.Blit(MakeMimicFace(true), MimicFaceW, 0);
        MimicFace = Bake(face, "mimic face");
    }

    /// <summary>Turns a point of the lid (x along it from the hinge, y up from it) open by <paramref name="angle"/> about the hinge.</summary>
    static Vector2 Lid(Vector2 hinge, float x, float y, float angle) =>
        hinge + new Vector2(x * MathF.Cos(angle) + y * MathF.Sin(angle), -x * MathF.Sin(angle) + y * MathF.Cos(angle));

    /// <summary>
    /// The mimic side on: shut and still (just a chest); lid up a crack on the hop; gaping wide with the
    /// tongue out before it bites; snapped shut in the bite; knocked askew when hit; tongue lolling after.
    /// </summary>
    static Canvas MakeMimic(int f)
    {
        var c = new Canvas(MimicW, MimicH);
        const int top = 17, left = 3, right = 19, bottom = MimicH - 1;
        float open = f switch { MimicHop => 0.3f, MimicGape => 0.95f, MimicHurt => 0.45f, MimicLoll => 0.6f, _ => 0 };
        int dy = f == MimicHurt ? 1 : 0;
        var hinge = new Vector2(left, top + dy);

        // The mouth inside, when the lid is up: dark red, and the tongue.
        if (open > 0)
        {
            var tip = Lid(hinge, right - left, 0, open);
            c.Poly(MMaw, hinge, new Vector2(right, top + dy), tip);
            c.Poly(MMawL, hinge + new Vector2(2, 0), new Vector2(right - 2, top + dy), Vector2.Lerp(hinge, tip, 0.8f));
            // Eyes, glowing deep in the throat.
            var e1 = Vector2.Lerp(hinge, tip, 0.35f) + new Vector2(2, 3);
            var e2 = Vector2.Lerp(hinge, tip, 0.6f) + new Vector2(2, 3);
            foreach (var e in new[] { e1, e2 })
            {
                c.Rect((int)e.X, (int)e.Y, 2, 2, MEye);
                c.Set((int)e.X + 1, (int)e.Y + 1, MEyeD);
            }
            // Teeth along the box's edge, pointing up, and along the lid's edge, pointing down at them.
            for (int x = left + 2; x <= right - 1; x += 3)
                c.Poly(MTooth, new Vector2(x - 1, top + dy), new Vector2(x + 1.5f, top + dy), new Vector2(x + 0.3f, top + dy - 3));
            for (int i = 1; i <= 5; i++)
            {
                float k = i / 5.6f;
                var p = Lid(hinge, (right - left) * k, 0, open);
                var down = new Vector2(MathF.Sin(open), MathF.Cos(open));
                c.Poly(MTooth, p + new Vector2(-1, 0), p + new Vector2(1.5f, 0), p + down * 3);
            }
            // The tongue: out over the front and down, longer when it gapes.
            if (f is MimicGape or MimicLoll or MimicHurt)
            {
                float reach = f == MimicGape ? 5 : f == MimicLoll ? 3.5f : 2;
                var a = new Vector2(left + 7, top + dy - 1);
                var b = new Vector2(right + reach * 0.6f, top + dy - 1.5f);
                var e = new Vector2(right + reach, top + dy + 3 + reach * 0.4f);
                c.Line((int)a.X, (int)a.Y, (int)b.X, (int)b.Y, MTongue, 2);
                c.Line((int)b.X, (int)b.Y, (int)e.X, (int)e.Y, MTongue, 2);
                c.Line((int)a.X, (int)a.Y, (int)b.X, (int)b.Y, MTongueL);
                c.Set((int)e.X, (int)e.Y + 1, MTongueD);
            }
        }

        // The box.
        c.Rect(left, top + dy, right - left + 1, bottom - top - dy, MWood);
        c.HLine(left, right, top + dy, MWoodL);
        c.HLine(left, right, bottom - 1, MWoodD);
        c.VLine(right, top + dy, bottom - 1, MWoodD);
        foreach (int bx in new[] { left + 2, right - 3 })
        {
            c.VLine(bx, top + dy, bottom - 1, MIron);
            c.Set(bx, top + dy, MIronL);
        }
        // Teeth showing over the edge as it bites.
        if (f == MimicBite)
            for (int x = left + 2; x <= right; x += 3)
            {
                c.Set(x, top - 1, MTooth);
                c.Set(x + 1, top, MToothD);
            }

        // The lid: a rounded slab, turned open about the hinge at the back.
        Vector2 L(float x, float y) => Lid(hinge, x, y, open);
        float len = right - left;
        c.Poly(MWoodL, L(0, 0), L(len, 0), L(len, -4), L(len - 1.5f, -5.5f), L(1.5f, -5.5f), L(0, -4));
        c.Poly(MWoodHi, L(1.5f, -4.5f), L(len - 1.5f, -4.5f), L(len - 1.5f, -5.5f), L(1.5f, -5.5f));
        c.Poly(MWoodD, L(0, 0), L(len, 0), L(len, -1), L(0, -1));
        foreach (float bx in new[] { 2f, len - 3 })
        {
            var p0 = L(bx, 0);
            var p1 = L(bx, -5.5f);
            c.Line((int)MathF.Round(p0.X), (int)MathF.Round(p0.Y), (int)MathF.Round(p1.X), (int)MathF.Round(p1.Y), MIron);
        }
        // The lock on the front, swinging loose once it's woken.
        var lk = L(len - 0.5f, -1);
        c.Rect((int)lk.X - 1, (int)lk.Y, 2, 3, MIron);
        c.Set((int)lk.X - 1, (int)lk.Y, MIronL);
        if (f == MimicBite)
        {
            // A little spray of spit as the jaws slam.
            c.Set(right + 2, top - 3, Hex(0xC8E0F0));
            c.Set(right + 3, top - 1, Hex(0xC8E0F0));
        }
        return c;
    }

    /// <summary>
    /// The mimic face to face: the lid flung up, two rows of yellowed fangs, a long wet tongue, and eyes
    /// burning in the dark of its throat. Shut, the fangs meet in the middle.
    /// </summary>
    static Canvas MakeMimicFace(bool bite)
    {
        const int W = MimicFaceW, H = MimicFaceH;
        var c = new Canvas(W, H);
        int lipTop = bite ? 27 : 12, lipBottom = bite ? 33 : 44;
        // The lid, seen from in front: a dark band above, with the iron banding.
        c.Rect(4, 0, W - 8, lipTop + 2, MWoodD);
        c.Rect(6, 0, W - 12, lipTop - 2, MWood);
        for (int x = 8; x < W - 8; x += 6) c.VLine(x, 0, lipTop - 3, MWoodL);
        foreach (int bx in new[] { 10, W - 12 }) c.Rect(bx, 0, 3, lipTop + 1, MIron);
        // The throat.
        if (!bite)
        {
            c.Ellipse(W / 2, (lipTop + lipBottom) / 2 + 1, W / 2 - 8, (lipBottom - lipTop) / 2 + 2, MMaw);
            c.Ellipse(W / 2, (lipTop + lipBottom) / 2 + 3, W / 2 - 16, (lipBottom - lipTop) / 2 - 3, MMawL);
            c.Ellipse(W / 2, (lipTop + lipBottom) / 2 + 4, W / 4, 5, Hex(0x1A0408));
            // Eyes in the dark, slit like a cat's.
            foreach (int ex in new[] { W / 2 - 14, W / 2 + 10 })
            {
                c.Ellipse(ex + 2, lipTop + 9, 4.5f, 3.2f, MEye);
                c.Ellipse(ex + 2, lipTop + 10, 3.5f, 2, MEyeD);
                c.VLine(ex + 2, lipTop + 6, lipTop + 12, Hex(0x1A0408));
                c.Set(ex, lipTop + 7, Color.White);
            }
        }
        // Shut, a black seam of a mouth behind the fangs.
        if (bite) c.Rect(7, lipTop - 1, W - 14, lipBottom - lipTop + 2, Hex(0x1A0408));
        // The fangs: big ones at the corners, smaller ones between, top row down and bottom row up.
        int n = 9;
        for (int i = 0; i < n; i++)
        {
            float x = 9 + i * (W - 18) / (float)(n - 1);
            float big = i is 1 or 7 ? 1.6f : i % 2 == 0 ? 1 : 0.8f;
            float len = (bite ? 6 : 9) * big;
            c.Poly(MTooth, new Vector2(x - 3 * big, lipTop), new Vector2(x + 3 * big, lipTop), new Vector2(x + (bite ? 1.5f : 0), lipTop + len));
            c.Line((int)(x + 2 * big), lipTop, (int)(x + 0.5f), (int)(lipTop + len - 1), MToothD);
            float bx = x + (W - 18) / (float)(n - 1) / 2;
            if (i < n - 1)
            {
                c.Poly(MTooth, new Vector2(bx - 2.6f * big, lipBottom), new Vector2(bx + 2.6f * big, lipBottom), new Vector2(bx - (bite ? 1.5f : 0), lipBottom - len * 0.85f));
                c.Line((int)(bx + 2 * big), lipBottom, (int)bx, (int)(lipBottom - len * 0.85f + 1), MToothD);
            }
        }
        // Drool hanging off the top fangs.
        if (!bite)
            foreach (var (x, l) in new[] { (22, 7), (55, 10), (63, 5) })
            {
                c.VLine(x, lipTop + 8, lipTop + 8 + l, Hex(0xB8D8EC));
                c.Rect(x - 1, lipTop + 8 + l, 2, 2, Hex(0xDCEEF8));
            }
        // The tongue, lolling out over the bottom lip and down the front.
        int tx = W / 2 - 4;
        if (!bite)
        {
            c.Ellipse(tx + 4, lipBottom - 4, 9, 5, MTongue);
            c.Rect(tx - 4, lipBottom - 3, 16, 18, MTongue);
            c.Ellipse(tx + 4, lipBottom + 15, 8, 4, MTongue);
            c.VLine(tx + 4, lipBottom - 6, lipBottom + 14, MTongueD);
            c.Rect(tx - 2, lipBottom - 5, 3, 12, MTongueL);
        }
        else
        {
            c.Rect(tx + 2, lipBottom - 1, 9, 12, MTongue);
            c.Ellipse(tx + 6, lipBottom + 11, 5, 3, MTongue);
            c.VLine(tx + 6, lipBottom, lipBottom + 11, MTongueD);
        }
        // The box front below, with its bands and the broken lock.
        int boxTop = lipBottom + 1;
        c.Rect(4, boxTop, W - 8, H - boxTop, MWood);
        c.HLine(4, W - 5, boxTop, MWoodL);
        for (int y = boxTop + 5; y < H; y += 6) c.HLine(6, W - 7, y, MWoodD);
        foreach (int bx in new[] { 10, W - 12 }) c.Rect(bx, boxTop, 3, H - boxTop, MIron);
        if (!bite) c.Ellipse(tx + 4, lipBottom + 6, 8, 9, MTongue);
        c.Rect(W / 2 + 12, boxTop + 3, 6, 7, MIron);
        c.Rect(W / 2 + 13, boxTop + 4, 4, 2, MIronL);
        c.Rect(W / 2 + 14, boxTop + 7, 2, 2, Hex(0x1A1418));
        c.Outline(Night);
        return c;
    }

    /// <summary>A shut mimic gives itself away now and then: the lid lifts a crack, and teeth and a tongue tip show.</summary>
    static Canvas MakeMimicTell()
    {
        var c = MakeTreasureChest(false, false);
        int seam = c.H - 6 - 2;
        for (int x = 2; x <= 13; x++) c.Set(x, seam, Hex(0x2A0A10));
        foreach (int x in new[] { 4, 7, 10 }) c.Set(x, seam, MTooth);
        foreach (int x in new[] { 5, 9, 12 }) c.Set(x, seam + 1, MTooth);
        c.Set(14, seam + 1, MTongue);
        c.Set(14, seam + 2, MTongueD);
        return c;
    }

    // ───────────────────────── The drying rack ─────────────────────────

    /// <summary>
    /// Two A-frame legs and a pole across, with three hooks; a frame for every mix of the hooks being empty,
    /// holding a fresh fish (silver and wet), or a dried one (amber and curled), as <see cref="Bait.Look"/> counts them.
    /// </summary>
    static Canvas[] MakeDryingRacks() => Enumerable.Range(0, 27).Select(i => MakeDryingRack(i % 3, i / 3 % 3, i / 9)).ToArray();

    static Canvas MakeDryingRack(params int[] hooks)
    {
        var c = new Canvas(20, 27);
        Color post = Hex(0x9A6A3C), postD = Hex(0x5E3A1E), postL = Hex(0xC08A52), rope = Hex(0xE0D2A8);
        // Two forked posts, splayed feet, and a pole laid across the forks.
        foreach (int x in new[] { 2, 16 })
        {
            c.Rect(x, 6, 2, 21, post);
            c.VLine(x + 1, 6, 26, postD);
            c.Set(x, 6, postL);
            c.Line(x - 1, 3, x, 6, post);           // the fork
            c.Line(x + 2, 3, x + 1, 6, postD);
            c.Line(x, 20, x - 2, 26, postD);        // a strut to the ground
            c.Line(x + 1, 20, x + 3, 26, postD);
        }
        c.Rect(0, 5, 20, 2, post);
        c.HLine(0, 19, 5, postL);
        c.HLine(0, 19, 7, postD);
        // Rope lashings where the pole rests in the forks.
        foreach (int x in new[] { 2, 16 }) { c.Set(x, 6, rope); c.Set(x + 1, 5, rope); }
        int[] xs = { 6, 10, 14 };
        for (int k = 0; k < 3; k++)
        {
            int x = xs[k];
            if (hooks[k] == 0) { c.Set(x, 8, rope); c.Set(x, 9, rope); continue; }
            bool dry = hooks[k] == 2;
            c.VLine(x, 8, 9, rope);
            // The fish hangs by its tail, head down: silver and plump when fresh, amber, thin and striped dried.
            Color l = dry ? Hex(0xEDBD72) : Hex(0xE4F0F6), m = dry ? Hex(0xB97C38) : Hex(0x94B4C8), d = dry ? Hex(0x70421C) : Hex(0x4C6C84);
            c.Poly(d, new Vector2(x - 2, 9.5f), new Vector2(x + 3, 9.5f), new Vector2(x + 0.5f, 12.5f));
            float wide = dry ? 1.7f : 2.3f;
            c.Ball(x + 0.5f, 17, wide, dry ? 4.6f : 5.2f, l, m, d);
            c.VLine(x + (dry ? 1 : 1), 13, 20, d);          // the back
            if (dry)
            {
                c.Set(x, 15, d);
                c.Set(x, 18, d);
            }
            else c.Set(x - 1, 15, Color.White);             // a wet gleam
            c.Set(x, 20, Hex(0x1A1418));                    // the eye, near the bottom
            c.Set(x + 1, 22, d);                            // the mouth
        }
        return c;
    }

    static void BuildFishingThings(Action<string, Canvas[]> add)
    {
        add(Bait.Rack, MakeDryingRacks());
        add(Dungeons.Mimic, new[] { MakeTreasureChest(false, false), MakeMimicTell() });

        var dried = new Canvas(16, 16);
        // A flattened, amber fish, split and cured, with a string through the tail.
        Color l = Hex(0xE6B470), m = Hex(0xB07A3A), d = Hex(0x6E4420);
        dried.Ball(7, 9, 5.5f, 2.6f, l, m, d);
        dried.Poly(d, new Vector2(11, 9), new Vector2(14.5f, 6), new Vector2(14.5f, 12));
        for (int x = 4; x <= 10; x += 2) dried.VLine(x, 8, 10, d);
        dried.Set(3, 8, Hex(0x1A1418));
        dried.Line(13, 9, 14, 3, Hex(0xD8C8A0));
        dried.Outline(Outline);
        Icons[Bait.DriedFish] = Bake(dried, "icon_dried_fish");
    }
}
