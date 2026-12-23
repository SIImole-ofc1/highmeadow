using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

/// <summary>The bat, the wolf, the crypt ghost and the dark mage: each frame faces right, feet (or hover point) on the bottom row.</summary>
public static partial class Sprites
{
    public static Sprite Bat = null!, Wolf = null!, Ghost = null!, Mage = null!;
    public const int BatW = 16, BatH = 10, BatFeetX = 8, BatFrames = 5, BatSwoop = 3, BatHurt = 4;
    public const int WolfW = 26, WolfH = 16, WolfFeetX = 13, WolfFrames = 7, WolfCrouch = 4, WolfLunge = 5, WolfHurt = 6;
    public const int GhostW = 16, GhostH = 20, GhostFeetX = 8, GhostFrames = 5, GhostWail = 2, GhostRush = 3, GhostHurt = 4;
    public const int MageW = 18, MageH = 28, MageFeetX = 8, MageFrames = 5, MageCast = 3, MageHurt = 4;

    static void BuildMoreMonsters()
    {
        Bat = Strip(BatW, BatH, BatFrames, MakeBat, "bat");
        Wolf = Strip(WolfW, WolfH, WolfFrames, MakeWolf, "wolf");
        Ghost = Strip(GhostW, GhostH, GhostFrames, MakeGhost, "ghost", outline: false);
        Mage = Strip(MageW, MageH, MageFrames, MakeMage, "mage");
        BuildMimic();
        BuildSpiders();
    }

    static Sprite Strip(int w, int h, int frames, Func<int, Canvas> make, string name, bool outline = true)
    {
        var sheet = new Canvas(w * frames, h);
        for (int f = 0; f < frames; f++)
        {
            var c = make(f);
            if (outline) c.Outline(Night);
            sheet.Blit(c, f * w, 0);
        }
        return Bake(sheet, name);
    }

    /// <summary>
    /// The room a big one's frames get on their sheet, over its head and on either side, so that a crown in mid-hop, a pair of
    /// horns or a club swung wide isn't cut off at the edge of the frame.
    /// </summary>
    public const int HeadRoom = 10, SideRoom = 8;

    /// <summary>A strip of frames with <see cref="HeadRoom"/> and <see cref="SideRoom"/>: each is w + 2 * SideRoom by h + HeadRoom.</summary>
    static Sprite RoomyStrip(int w, int h, int frames, Func<int, Canvas> make, string name, bool outline = true)
    {
        int fw = w + 2 * SideRoom;
        var sheet = new Canvas(fw * frames, h + HeadRoom);
        for (int f = 0; f < frames; f++)
        {
            var c = Canvas.WithRoom(HeadRoom, () => make(f));
            if (outline) c.Outline(Night);
            for (int y = -HeadRoom; y < h; y++)
                for (int x = -SideRoom; x < w + SideRoom; x++)
                    if (c.Has(x, y)) sheet.Set(f * fw + SideRoom + x, HeadRoom + y, c.Get(x, y));
        }
        return Bake(sheet, name);
    }

    static TitanSheet BigSheet(int w, int h, int feet, int frames, Func<int, Canvas> make, string name, bool outline = true) =>
        new(RoomyStrip(w, h, frames, make, name, outline), w + 2 * SideRoom, h + HeadRoom, feet + SideRoom);

    /// <summary>A small brown bat: wings up, level, down as it flaps; folded back for the swoop; askew when hit.</summary>
    static Canvas MakeBat(int f)
    {
        var c = new Canvas(BatW, BatH);
        Color furL = Hex(0x8A6A6A), furM = Hex(0x5E4448), furD = Hex(0x3A282E), wing = Hex(0x4A3440), wingL = Hex(0x6E4E5E), eye = Hex(0xFF5040);
        int by = f == BatHurt ? 5 : 5;
        // Wings: each a fan from the shoulder to two finger tips.
        (float tipY, float spread) = f switch { 0 => (0.5f, 7.5f), 1 => (4.5f, 7.5f), 2 => (8.5f, 6.5f), 3 => (6, 4), _ => (2, 6.5f) };
        foreach (int side in new[] { -1, 1 })
        {
            float sx = 8 + side * 1.5f;
            var tip = new Vector2(8 + side * spread, tipY + (f == BatHurt && side > 0 ? 3 : 0));
            var mid = new Vector2(8 + side * spread * 0.6f, (tipY + by) / 2 + 2);
            c.Poly(wing, new Vector2(sx, by - 1), tip, mid, new Vector2(sx, by + 2));
            c.Line((int)sx, by - 1, (int)tip.X, (int)tip.Y, wingL);
        }
        c.Ball(8, by + 0.5f, 2.6f, 2.4f, furL, furM, furD);
        c.Set(6, by - 2, furM); c.Set(10, by - 2, furM);       // ears
        c.Set(7, by, eye); c.Set(9, by, eye);
        c.Set(8, by + 2, Hex(0xF2E6D2));                        // a fang
        return c;
    }

    /// <summary>A grey wolf, side on: a loping run, crouched to spring, stretched out in the lunge, head up when hit.</summary>
    static Canvas MakeWolf(int f)
    {
        var c = new Canvas(WolfW, WolfH);
        Color furL = Hex(0xB4B0AC), furM = Hex(0x8A8682), furD = Hex(0x5A5652), belly = Hex(0xD8D2C8), nose = Hex(0x2A2424), eye = Hex(0xFFD23A);
        const int ground = WolfH - 1;
        int dy = f == WolfCrouch ? 2 : f is 1 or 3 ? -1 : 0;
        float stretch = f == WolfLunge ? 2.5f : 0;
        // Legs: back pair and front pair, swinging through the run.
        (int bx, int fx, int bl, int fl) legs = f switch
        {
            1 => (6, 19, -2, 2), 2 => (8, 17, 0, 0), 3 => (10, 15, 2, -2),
            WolfCrouch => (7, 17, 0, 0), WolfLunge => (3, 22, -3, 3), _ => (7, 17, 0, 0),
        };
        Color legBack = furD, legFront = furM;
        c.Line(legs.bx, 10 + dy, legs.bx + legs.bl, ground, legBack, 2);
        c.Line(legs.bx + 3, 10 + dy, legs.bx + 3 - legs.bl, ground, legFront, 2);
        c.Line(legs.fx, 10 + dy, legs.fx + legs.fl, ground, legBack, 2);
        c.Line(legs.fx + 2, 10 + dy, legs.fx + 2 - legs.fl, ground, legFront, 2);
        // Tail, bushy, held out behind (tucked when hit).
        if (f == WolfHurt) c.Poly(furD, new Vector2(5, 9 + dy), new Vector2(1, 12 + dy), new Vector2(4, 11 + dy));
        else c.Poly(furM, new Vector2(6, 7 + dy), new Vector2(0.5f, 4 + dy - stretch * 0.4f), new Vector2(1.5f, 7 + dy), new Vector2(6, 9 + dy));
        // Body and chest.
        c.Ball(12.5f + stretch * 0.3f, 8.5f + dy, 7 + stretch, 3.6f, furL, furM, furD);
        c.Ellipse(14 + stretch * 0.4f, 10.5f + dy, 4, 1.4f, belly);
        // Head: up when hit, low and forward when crouched or lunging.
        float hx = 20.5f + stretch, hy = (f == WolfHurt ? 4 : f is WolfCrouch or WolfLunge ? 7 : 5.5f) + dy * 0.5f;
        c.Ball(hx, hy, 3, 2.7f, furL, furM, furD);
        c.Poly(furM, new Vector2(hx + 1, hy - 0.5f), new Vector2(hx + 5, hy + 1), new Vector2(hx + 4.5f, hy + 2.5f), new Vector2(hx + 1, hy + 2.5f));
        c.Set((int)(hx + 4.5f), (int)(hy + 1), nose);
        c.Poly(furD, new Vector2(hx - 1.5f, hy - 2), new Vector2(hx - 0.5f, hy - 5), new Vector2(hx + 0.5f, hy - 2));
        c.Set((int)(hx + 1), (int)(hy - 0.5f), eye);
        if (f == WolfLunge) { c.Set((int)(hx + 3), (int)(hy + 3), Hex(0xF2E6D2)); c.Set((int)(hx + 4), (int)(hy + 3), Hex(0xC04040)); }
        return c;
    }

    /// <summary>A pale crypt ghost, a sheet with a wavering tail: floating, wailing (mouth open), rushing (arms out), flinching.</summary>
    static Canvas MakeGhost(int f)
    {
        var c = new Canvas(GhostW, GhostH);
        Color l = Hex(0xEEF4FF), m = Hex(0xBCCCEA), d = Hex(0x8494BC), hole = Hex(0x1E2438), rim = Hex(0x5E6E98);
        int wave = f % 2;
        // The tail: ragged points that sway from side to side.
        for (int i = 0; i < 4; i++)
        {
            float x = 3 + i * 3.2f + (wave == 0 ? 0 : 1) - (f == GhostRush ? 1.5f : 0);
            c.Poly(i % 2 == 0 ? m : d, new Vector2(x - 1.8f, 13), new Vector2(x + 1.8f, 13), new Vector2(x + (wave == 0 ? 0.8f : -0.8f), 19 - (i % 2)));
        }
        c.Poly(m, new Vector2(2.5f, 8), new Vector2(13.5f, 8), new Vector2(14, 14), new Vector2(2, 14));
        c.Ball(8, 7, 5.6f, 5.6f, l, m, d);
        // Arms: drooping as it floats, reaching forward in the rush, flung up when hit.
        if (f == GhostRush) { c.Line(11, 10, 15, 9, m, 2); c.Line(4, 10, 1, 11, d, 2); }
        else if (f == GhostHurt) { c.Line(4, 9, 1, 5, m, 2); c.Line(12, 9, 15, 5, m, 2); }
        else { c.Line(3, 10, 1, 13, d, 2); c.Line(13, 10, 15, 13, m, 2); }
        // Hollow eyes and mouth.
        int ey = f == GhostHurt ? 5 : 6;
        c.Rect(5, ey, 2, 3, hole); c.Rect(10, ey, 2, 3, hole);
        c.Set(5, ey, rim); c.Set(10, ey, rim);
        if (f is GhostWail or GhostRush) { c.Rect(7, ey + 4, 3, 3, hole); c.Set(8, ey + 4, rim); }
        else c.Rect(7, ey + 4, 2, 1, hole);
        return c;
    }

    /// <summary>A dark mage in a tall violet hat and robe, eyes glowing under the brim, a staff with a glowing orb.</summary>
    static Canvas MakeMage(int f)
    {
        var c = new Canvas(MageW, MageH);
        Color robeL = Hex(0x6A48A8), robeM = Hex(0x4A2E80), robeD = Hex(0x2E1A54), trim = Hex(0xE8C45A);
        Color shadow = Hex(0x1A1024), eye = Hex(0xC8F0FF), staff = Hex(0x6A4A30), orb = Hex(0xC890FF), orbL = Hex(0xF4E4FF);
        const int ground = MageH - 1;
        int lean = f == MageHurt ? -1 : 0, step = f is 1 ? 1 : f is 2 ? -1 : 0;
        // Robe: a long cone to the ground, the hem swaying as it walks.
        c.Poly(robeM, new Vector2(8 + lean, 11), new Vector2(3 + step, ground + 1), new Vector2(14 + step, ground + 1));
        c.Poly(robeD, new Vector2(8 + lean, 11), new Vector2(3 + step, ground + 1), new Vector2(6 + step, ground + 1));
        c.Poly(robeL, new Vector2(9 + lean, 12), new Vector2(11 + step, ground + 1), new Vector2(13 + step, ground + 1));
        c.Rect(3 + step, ground - 1, 11, 1, trim);
        c.Rect(6 + lean, 17, 6, 1, trim); // a belt
        // The staff in the front hand: held upright walking, thrust up and forward when casting.
        bool cast = f == MageCast;
        int sx = cast ? 15 : 14, top = cast ? 3 : 8;
        c.Line(sx, top + 3, cast ? 13 : 14, ground, staff);
        c.Ball(sx, top + 1.5f, 1.8f, 1.8f, orbL, orb, robeM);
        c.Line(10 + lean, 14, sx - 1, cast ? top + 6 : 16, robeL, 2); // sleeve to the staff
        c.Set(sx - 1, cast ? top + 6 : 16, Hex(0xD8B8A0));
        // Head in the shadow of the brim, two glowing eyes.
        c.Ball(8 + lean, 10, 3, 2.8f, shadow, shadow, shadow);
        c.Set(7 + lean, 10, eye); c.Set(9 + lean, 10, eye);
        // The tall crooked hat with a gold star.
        c.Rect(3 + lean, 7, 11, 2, robeD);
        c.Poly(robeM, new Vector2(5 + lean, 7.5f), new Vector2(11.5f + lean, 7.5f), new Vector2(6 + lean, 0));
        c.Poly(robeL, new Vector2(8 + lean, 7), new Vector2(10.5f + lean, 7), new Vector2(6.5f + lean, 1.5f));
        c.Set(8 + lean, 4, trim);
        return c;
    }
}
