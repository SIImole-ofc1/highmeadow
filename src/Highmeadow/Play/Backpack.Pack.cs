using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Play;

/// <summary>
/// The pack itself, painted in Art/Rucksack and moved by PackPhysics. It's swung up closed, its buckles click, and the flap
/// is lifted by its lower edge, up and over the top, so that what you have shows from the bottom of the pack upwards;
/// putting it away is the same the other way round. With a chest open the chest stands above the bag, and its lid is
/// thrown back.
/// </summary>
public sealed partial class Backpack
{
    /// <summary>A painted piece, and where its corner is from the corner of the opening.</summary>
    sealed class Part
    {
        readonly Print _print;
        Point _at;

        public Part(Func<Rucksack.Piece> paint) => _print = new Print(() =>
        {
            var p = paint();
            _at = p.At;
            return p.Picture;
        }, ahead: true);

        public Texture2D Now => _print.Now;
        public Point At { get { _ = _print.Now; return _at; } }
    }

    sealed class Look
    {
        public readonly Part Body = new(Rucksack.Body), Maps = new(Rucksack.Maps), Flask = new(Rucksack.Flask), Coil = new(Rucksack.Coil), Chest = new(Rucksack.ChestOpen);
        public readonly Part LeftPocket = new(Rucksack.LeftPocket), RightPocket = new(Rucksack.RightPocket);
        public readonly Print Roll = Of(Rucksack.Roll), Flap = Of(Rucksack.FlapBothSides), Flank = Of(Rucksack.Flank), Lid = Of(Rucksack.Lid), LidBack = Of(Rucksack.LidBack);
        public readonly Print Pocket = Of(() => Rucksack.Slot(false)), Hole = Of(() => Rucksack.Slot(true)), Chosen = Of(Rucksack.Chosen);
        public readonly Print[] Photo = Enumerable.Range(0, 4).Select(i => Of(() => Rucksack.Photo(i))).ToArray();
        public readonly Print[] BigPhoto = Enumerable.Range(0, 4).Select(i => Of(() => Rucksack.Photo(i, 68, 96))).ToArray();
        public readonly Print[] Lantern = { Of(() => Rucksack.Lantern(0.5f)), Of(() => Rucksack.Lantern(1)), Of(() => Rucksack.Lantern(1.5f)) };
        /// <summary>The pages' names, in the order of the tabs, and the chest's.</summary>
        public readonly Part[] Titles = PageNames.Append("Chest").Select(Title).ToArray();
        public readonly Print White = Of(() => { var c = new Canvas(4, 4); c.Rect(0, 0, 4, 4, Color.White); return c; });

        static Print Of(Func<Canvas> paint) => new(paint, ahead: true);
        static Part Title(string text) => new(() =>
        {
            var (pic, line) = Lettering.Paint(text, 13, Lettering.Cream);
            return new Rucksack.Piece(pic, new Point(-5, -line));
        });
    }

    static readonly string[] PageNames = { "Backpack", "Crafting", "Decorations", "Building", "Clothes", "Journey", "People", "Quests", "Album", "Guide" };

    static Look? _painted;

    /// <summary>Has the pack painted, on other threads: done as a world is loaded, so that it's there when it's wanted.</summary>
    public static void GetReady()
    {
        if (_painted != null) return;
        _painted = new Look();
        // The cloth is tried out once where nobody has to wait for it, so that its code is ready and fast when it's wanted.
        Task.Run(() =>
        {
            var pack = new PackPhysics(false, 300);
            pack.Settle();
            pack.Leave(300);
            pack.Settle();
        });
    }

    static Look Art
    {
        get
        {
            GetReady();
            return _painted!;
        }
    }

    PackPhysics _pack = new(false, 300);
    readonly Solid _solid = new();

    /// <summary>
    /// The room inside the pack. On a screen that's high enough it stands a little below the middle, so that the flap
    /// and the blanket over it are to be seen as well.
    /// </summary>
    static Rectangle Box
    {
        get
        {
            const int over = Rucksack.BackH + 8, under = 28;
            int vh = HighmeadowGame.ViewH, y = Math.Max((vh - H) / 2, Math.Min((vh - over - H - under) / 2 + over, vh - H - under));
            return new Rectangle(HighmeadowGame.ViewW / 2 - W / 2, y, W, H);
        }
    }

    /// <summary>How far it has to come up (or go down) to be out of sight.</summary>
    static float OutOfSight => HighmeadowGame.ViewH - Box.Y + 60;

    /// <summary>How dark the world behind it is, 0 to 1.</summary>
    float Dimmed => _pack.Leaving ? 1 - Math.Clamp((_pack.T - PackPhysics.Covering) / (PackPhysics.Gone - PackPhysics.Covering), 0, 1) : Math.Min(1, _pack.T / 0.2f);

    /// <summary>
    /// Something flat that belongs to the pack, at its place (from the corner of the opening) and this deep in it; leant
    /// by an angle about a pivot, and lifted. With the pack at rest it's drawn just as it was painted.
    /// </summary>
    void Card(SpriteBatch sb, Texture2D tex, Point at, float deep, float lean = 0, Vector2 pivot = default, float lift = 0, float light = 1, int cells = 2)
    {
        var b = Box;
        if (_pack.Flat)
        {
            var place = new Vector2(b.X + at.X, b.Y + at.Y + MathF.Round(_pack.Below) - MathF.Round(lift));
            if (lean == 0) sb.Draw(tex, place, Color.White);
            else sb.Draw(tex, new Vector2(b.X + pivot.X, b.Y + pivot.Y + MathF.Round(_pack.Below) - MathF.Round(lift)), null, Color.White, lean, new Vector2(pivot.X - at.X, pivot.Y - at.Y), 1, SpriteEffects.None, 0);
            return;
        }
        float sin = MathF.Sin(lean), cos = MathF.Cos(lean), mid = b.Width / 2f;
        Vector3 Corner(float x, float y)
        {
            float dx = at.X + x - pivot.X, dy = at.Y + y - pivot.Y;
            var p = _pack.Stand(new Vector3(pivot.X + dx * cos - dy * sin - mid, pivot.Y + dx * sin + dy * cos - lift, deep));
            return new Vector3(p.X + b.X + mid, p.Y + b.Y, p.Z);
        }
        sb.End();
        _solid.Face(Corner(0, 0), Corner(tex.Width, 0), Corner(tex.Width, tex.Height), Corner(0, tex.Height), light, cells, cells);
        _solid.Draw(sb.GraphicsDevice, tex);
        sb.Begin(samplerState: SamplerState.PointClamp);
    }

    /// <summary>One side of the pack, seen while it's turned.</summary>
    void DrawFlank(SpriteBatch sb, int side)
    {
        var b = Box;
        float mid = b.Width / 2f, x = side * (mid + 3);
        Vector3 At(float y, float z)
        {
            var p = _pack.Stand(new Vector3(x, y, z));
            return new Vector3(p.X + b.X + mid, p.Y + b.Y, p.Z);
        }
        sb.End();
        Vector3 fu = At(-4, -4), bu = At(-4, -Rucksack.Deep), bd = At(Rucksack.H + 6, -Rucksack.Deep), fd = At(Rucksack.H + 6, -4);
        float light = side < 0 ? 0.92f : 0.66f;
        _solid.Face(fu, bu, bd, fd, light, 4, 8);
        _solid.Draw(sb.GraphicsDevice, Art.Flank.Now);
        sb.Begin(samplerState: SamplerState.PointClamp);
    }

    /// <summary>
    /// What's behind the pages: the pack lying open with whatever is in its pockets, the flap where it hangs over the
    /// back, and the blanket; or the chest and its lid. (In a batch of the screen's own, and leaves one.)
    /// </summary>
    void DrawPack(SpriteBatch sb)
    {
        var b = Box;
        float mid = b.Width / 2f;
        int down = _chest != null ? 24 : 0;
        // The pack's own soft shadow on the world behind it.
        sb.Draw(Gfx.Glow, new Rectangle(b.X - 110, b.Y - 70 + (int)_pack.Below, b.Width + 220, b.Height + 190), Color.Black * (0.5f * Dimmed));
        _solid.Eye = 900;
        _solid.Middle = new Vector2(b.X + mid, b.Y + b.Height / 2f);
        if (_chest == null)
        {
            Card(sb, Art.Roll.Now, new Point((int)mid - Art.Roll.Now.Width / 2, -34), -44, cells: 4);
            DrawFlap(sb, behind: true);
        }
        else if (_pack.Lid > 0.5f) Hinged(sb, Art.LidBack.Now, b.X + (int)mid, b.Y + (int)MathF.Round(_pack.Below), up: true, MathF.PI * (1 - _pack.Lid), foot: true);

        int near = _pack.Yaw > 0 ? -1 : 1;
        void Side(int side)
        {
            float lean = side < 0 ? _pack.LeftLean : _pack.RightLean;
            var pocket = side < 0 ? Art.LeftPocket : Art.RightPocket;
            var inIt = side < 0 ? Art.Maps : Art.Flask;
            var sewn = new Vector2(side < 0 ? 0 : b.Width, 112 + down);
            Card(sb, inIt.Now, inIt.At + new Point(0, down), -50, lean * 1.6f, sewn, side < 0 ? _pack.MapsUp : _pack.FlaskUp);
            Card(sb, pocket.Now, pocket.At + new Point(0, down), -35, lean, sewn);
        }
        Side(-near);
        if (!_pack.Flat && _chest == null) DrawFlank(sb, near);
        Side(near);
        var body = _chest != null ? Art.Chest : Art.Body;
        Card(sb, body.Now, body.At, 0, cells: 8);
        // What hangs from the pockets.
        Hang(sb, Art.Coil.Now, _pack.Rope, new Vector2(20, 1));
        float flicker = MathF.Sin(_time * 11) + MathF.Sin(_time * 17.3f) * 0.8f;
        Hang(sb, Art.Lantern[flicker > 0.7f ? 2 : flicker < -0.8f ? 0 : 1].Now, _pack.Lantern, new Vector2(8.5f, 1));
    }

    void Hang(SpriteBatch sb, Texture2D tex, PackPhysics.Bob bob, Vector2 hook)
    {
        var b = Box;
        var at = _pack.Place(bob.Hook + new Vector2(0, _chest != null ? 24 : 0));
        if (_pack.Flat) at.Y = MathF.Round(at.Y);
        // Hanging straight down it's drawn as it was painted.
        float turn = MathF.Abs(bob.Angle) < 0.02f ? 0 : bob.Angle;
        sb.Draw(tex, new Vector2(b.X + b.Width / 2f + at.X, b.Y + at.Y), null, Color.White, turn, hook, 1, SpriteEffects.None, 0);
    }

    // ───────────────────────── The flap ─────────────────────────

    readonly Vector3[] _spot = new Vector3[PackPhysics.Sheet.Cols * PackPhysics.Sheet.Rows], _seen = new Vector3[PackPhysics.Sheet.Cols * PackPhysics.Sheet.Rows];
    readonly float[] _bright = new float[PackPhysics.Sheet.Cols * PackPhysics.Sheet.Rows], _dim = new float[PackPhysics.Sheet.Cols * PackPhysics.Sheet.Rows];
    /// <summary>How low the flap reaches in front of the pages, and how far off them its edge is there, for each of its columns.</summary>
    readonly float[] _edge = new float[PackPhysics.Sheet.Cols], _off = new float[PackPhysics.Sheet.Cols];

    static readonly Vector3 Sun = Vector3.Normalize(new Vector3(-0.30f, -0.62f, 0.72f));

    /// <summary>Works out where every point of the flap is on the screen and how the light falls on both its sides.</summary>
    void SeeFlap()
    {
        const int cols = PackPhysics.Sheet.Cols, rows = PackPhysics.Sheet.Rows;
        var b = Box;
        var p = _pack.Flap!.P;
        float mid = b.X + b.Width / 2f, hinge = b.Y - 8 * (1 - _pack.Thrown);
        for (int n = 0; n < p.Length; n++)
        {
            var q = _pack.Stand(p[n]);
            _spot[n] = new Vector3(q.X + mid, q.Y + hinge, q.Z + p[n].Z - 1);
            _seen[n] = _solid.See(_spot[n]);
        }
        for (int i = 0; i < rows; i++)
            for (int j = 0; j < cols; j++)
            {
                Vector3 across = _spot[i * cols + Math.Min(cols - 1, j + 1)] - _spot[i * cols + Math.Max(0, j - 1)];
                Vector3 along = _spot[Math.Min(rows - 1, i + 1) * cols + j] - _spot[Math.Max(0, i - 1) * cols + j];
                var face = Vector3.Cross(across, along);
                float len = face.Length(), lit = len < 0.001f ? Sun.Z : Vector3.Dot(face / len, Sun);
                _bright[i * cols + j] = 0.424f + 0.80f * Math.Max(0, lit);
                // Inside it's darker towards the hinge, where little light gets in.
                _dim[i * cols + j] = (0.40f + 0.74f * Math.Max(0, -lit)) * (0.72f + 0.28f * Math.Min(1, i * PackPhysics.Sheet.Dy / 46f));
            }
        for (int j = 0; j < cols; j++)
        {
            (_edge[j], _off[j]) = (-9999, 0);
            for (int i = 1; i < rows; i++)
            {
                int n = i * cols + j;
                if (p[n].Z > 0 && _seen[n].Y > _edge[j]) (_edge[j], _off[j]) = (_seen[n].Y, Math.Max(0, p[n].Z));
            }
        }
    }

    /// <summary>The flap: the part of it that has gone over the back, or the part in front of the pages.</summary>
    void DrawFlap(SpriteBatch sb, bool behind)
    {
        const int cols = PackPhysics.Sheet.Cols, rows = PackPhysics.Sheet.Rows;
        const float wide = 2 * Rucksack.FlapW, tall = Rucksack.FlapTall;
        if (behind) SeeFlap();
        var own = _pack.Flap!.P;
        // Over the top or behind the pack, whichever way that is turned.
        bool Over(int a, int b) => own[a].Z + own[b].Z is var z && z < 0 && (own[a].Y + own[b].Y < 8 || z < -80);
        void Cell(int a, int b, int c, int ra, int ca, int rb, int cb, int rc, int cc)
        {
            Vector3 p = _seen[a], q = _seen[b], r = _seen[c];
            bool outside = (q.X - p.X) * (r.Y - p.Y) - (q.Y - p.Y) * (r.X - p.X) > 0;
            Vector2 At(int row, int col)
            {
                float u = Math.Clamp(col * PackPhysics.Sheet.Dx, 0, Rucksack.FlapW), v = row * PackPhysics.Sheet.Dy / tall;
                return outside ? new Vector2(u / wide, v) : new Vector2((u + Rucksack.FlapW) / wide, 1 - v);
            }
            var l = outside ? _bright : _dim;
            _solid.Triangle(p, q, r, At(ra, ca), At(rb, cb), At(rc, cc), l[a], l[b], l[c]);
        }
        for (int i = 0; i + 1 < rows; i++)
            for (int j = 0; j + 1 < cols; j++)
            {
                int n = i * cols + j;
                if (Over(n, n + cols + 1) != behind) continue;
                // What hangs down behind the pack isn't seen.
                if (behind && Math.Min(_seen[n].Y, _seen[n + cols].Y) > Box.Y + 30 + _pack.Below) continue;
                Cell(n, n + 1, n + cols + 1, i, j, i, j + 1, i + 1, j + 1);
                Cell(n, n + cols + 1, n + cols, i, j, i + 1, j + 1, i + 1, j);
            }
        sb.End();
        _solid.Draw(sb.GraphicsDevice, Art.Flap.Now);
        sb.Begin(samplerState: SamplerState.PointClamp);
    }

    /// <summary>How low the flap (or a chest's lid) reaches at this place across the screen; far up if it's out of the way.</summary>
    float EdgeAt(float x)
    {
        var b = Box;
        if (_chest != null) return _pack.Lid >= 0.5f ? -9999 : b.Y - 8 + Reach(Art.Lid.Now.Height, _pack.Lid * MathF.PI);
        float at = Math.Clamp((x - b.X - b.Width / 2f + Rucksack.FlapW / 2f) / PackPhysics.Sheet.Dx, 0, PackPhysics.Sheet.Cols - 1.001f);
        int j = (int)at;
        return MathHelper.Lerp(_edge[j], _edge[j + 1], at - j);
    }

    /// <summary>What closes over the pages: the flap, or the chest's lid, and its shadow on what lies under it.</summary>
    void DrawShut(SpriteBatch sb)
    {
        var b = Box;
        if (_chest != null)
        {
            if (_pack.Lid >= 0.5f) return;
            var lid = Art.Lid.Now;
            float turn = _pack.Lid * MathF.PI;
            int below = (int)MathF.Round(_pack.Below), hinge = b.Y - 8 + (int)(8 * _pack.Lid) + below, edge = hinge + Reach(lid.Height, turn);
            if (_pack.Lid > 0.01f)
                for (int i = 0; i < 34; i++)
                    if (edge + i < b.Y + Rucksack.BoardTop + below) sb.Fill(new Rectangle(b.X + 6, edge + i, b.Width - 12, 1), Color.Black * (0.42f * (1 - i / 34f) * (1 - i / 34f)));
            Hinged(sb, lid, b.X + b.Width / 2, hinge, up: false, turn, foot: false);
            // The thickness of its boards, seen from under as it comes up.
            int thick = (int)(13 * MathF.Sin(turn));
            float wide = lid.Width * Eye / (Eye - lid.Height * MathF.Sin(turn));
            for (int i = 0; i < thick; i++)
                sb.Fill(new Rectangle((int)(b.X + b.Width / 2 - wide / 2) + 1, edge + i, (int)wide - 2, 1), i == thick - 1 ? Hex(0x140A06) : i == 0 ? Hex(0x2A170C) : Hex(0x5A3519).Mul(1.1f - i * 0.05f));
            return;
        }
        if (_pack.Showing && !_pack.Shut)
        {
            // Its shadow, softer and farther off the higher it is.
            float foot = Inside.Bottom;
            sb.End();
            for (int j = 0; j + 1 < PackPhysics.Sheet.Cols; j++)
            {
                if (_edge[j] < b.Y || _edge[j + 1] < b.Y) continue;
                float x0 = Math.Max(Inside.X - 3, _seen[j].X), x1 = Math.Min(Inside.Right + 3, _seen[j + 1].X);
                if (x1 <= x0) continue;
                float soft0 = 18 + _off[j] * 0.30f, soft1 = 18 + _off[j + 1] * 0.30f, dark0 = 0.55f / (1 + _off[j] / 110f), dark1 = 0.55f / (1 + _off[j + 1] / 110f);
                float y0 = Math.Min(foot, _edge[j] - 8), y1 = Math.Min(foot, _edge[j + 1] - 8);
                _solid.Shade(new Vector2(x0, y0), new Vector2(x1, y1), new Vector2(x1, Math.Min(foot, y1 + soft1 + 8)), new Vector2(x0, Math.Min(foot, y0 + soft0 + 8)), dark0, dark1, 0, 0);
            }
            _solid.Draw(sb.GraphicsDevice, Art.White.Now);
            sb.Begin(samplerState: SamplerState.PointClamp);
        }
        DrawFlap(sb, behind: false);
    }

    void DrawDust(SpriteBatch sb)
    {
        var b = Box;
        foreach (var p in _pack.Dust)
        {
            float k = p.Age / p.Life, a = Math.Min(1, k * 8) * (1 - k) * (1 - k);
            int s = (int)p.Size, x = b.X + b.Width / 2 + (int)p.At.X, y = b.Y + (int)p.At.Y;
            sb.Draw(Gfx.Glow, new Rectangle(x - s, y - s / 2, s * 2, s), Hex(0xE6D6B4) * (0.42f * a));
            sb.Fill(new Rectangle(x, y - s / 4, 1, 1), Hex(0xFFF3D6) * (0.8f * a));
        }
    }

    // ───────────────────────── The chest's lid ─────────────────────────

    /// <summary>
    /// A piece that turns on a hinge along its edge at hingeY, drawn row by row so that what comes towards us grows
    /// wider. It lies down from the hinge (or up from it), lifted by the angle off that; foot: its last row is at the hinge.
    /// </summary>
    static void Hinged(SpriteBatch sb, Texture2D tex, int midX, int hingeY, bool up, float angle, bool foot)
    {
        if (angle <= 0.001f)
        {
            sb.Draw(tex, new Vector2(midX - tex.Width / 2, up ? hingeY - tex.Height : hingeY), Color.White);
            return;
        }
        float cos = MathF.Cos(angle), sin = MathF.Sin(angle);
        if (cos <= 0.01f) return;
        float light = 0.72f + 0.28f * cos;
        var tint = new Color(light, light, light);
        for (int i = 0; i < 600; i++)
        {
            float d = (i + 0.5f) * Eye / (Eye * cos + (i + 0.5f) * sin);
            if (d >= tex.Height) break;
            int row = foot ? tex.Height - 1 - (int)d : (int)d, w = (int)(tex.Width * Eye / (Eye - d * sin));
            sb.Draw(tex, new Rectangle(midX - w / 2, up ? hingeY - 1 - i : hingeY + i, w, 1), new Rectangle(0, row, tex.Width, 1), tint);
        }
    }

    /// <summary>How far off we stand from what turns on its hinge, in pixels.</summary>
    const float Eye = 980;

    /// <summary>How far down (or up) from its hinge a piece this high reaches on the screen, lifted by this angle.</summary>
    static int Reach(int high, float angle) => (int)(high * MathF.Cos(angle) * Eye / (Eye - high * MathF.Sin(angle)));

    // ───────────────────────── What lies in it ─────────────────────────

    /// <summary>When the flap (or lid) had lifted off each slot, in seconds after opening; less than 0 while it hasn't.</summary>
    readonly float[] _bared = new float[TrashIndex + 1];

    bool Bared(Rectangle r) => _pack.Leaving || _pack.Showing && (_chest != null && r.Y > Box.Y + Rucksack.BoardTop ? _pack.T > PackPhysics.Landing : EdgeAt(r.Center.X) < r.Y + 5);

    /// <summary>What's in a slot drops the last bit into its pocket as the flap lifts off it: how far up it still is, and how much of it shows.</summary>
    (float Up, float Seen) Fall(int i)
    {
        if (_bared[i] < 0) return (0, 0);
        const float g = 900, from = 9;
        float t = _sinceOpen - _bared[i] - 0.005f * (SlotRect(i).X - Inside.X) / Pitch, down = MathF.Sqrt(2 * from / g);
        if (t <= 0) return (from, 0);
        if (t < down) return (from - g / 2 * t * t, Math.Min(1, t / 0.05f));
        // It bounces once.
        t -= down;
        float v = g * down * 0.36f;
        return t < 2 * v / g ? (v * t - g / 2 * t * t, 1) : (0, 1);
    }

    /// <summary>The page's name in the leather along the top, written by hand, and the gold in its purse.</summary>
    void DrawBand(SpriteBatch sb, GameState s)
    {
        var b = Box;
        string gold = s.IsCreative ? "Endless gold" : $"{s.Gold}g";
        int w = Ui.Font.Measure(gold), y = _chest != null ? b.Y + 22 : b.Y + 11, right = b.Right - (_chest != null ? 22 : 20);
        Ui.Font.DrawOutlined(sb, gold, new Vector2(right - w, y), Hex(0xFFE9A8), Hex(0x24110A));
        sb.Draw(Sprites.Coin, new Vector2(right - w - 11, y), Color.White);
        var title = Art.Titles[_chest != null ? ^1 : (int)_tab];
        sb.Draw(title.Now, new Vector2(b.X + 20 + title.At.X, (_chest != null ? b.Y + 32 : b.Y + 21) + title.At.Y), Color.White);
    }

    /// <summary>The tabs, leather tags standing in the pack's mouth; the open page's is cut from the same linen as the page.</summary>
    void DrawTabs(SpriteBatch sb)
    {
        var f = Ui.Font;
        for (int t = 0; t < TabCount; t++)
        {
            var r = TabRect(t);
            bool on = (int)_tab == t, over = !on && r.Contains(In.Mouse) && In.MouseInView;
            if (over) r = new Rectangle(r.X, r.Y - 1, r.Width, r.Height + 1);
            int foot = r.Bottom + (on ? 1 : 0);
            var line = Hex(0x170B06);
            sb.Fill(new Rectangle(r.X + 2, r.Y, r.Width - 4, 1), line);
            sb.Fill(new Rectangle(r.X + 1, r.Y + 1, r.Width - 2, 1), line);
            sb.Fill(new Rectangle(r.X, r.Y + 2, r.Width, foot - r.Y - 2), line);
            var face = on ? Hex(0xEAD9B2) : over ? LeatherLight : Leather;
            sb.Fill(new Rectangle(r.X + 2, r.Y + 1, r.Width - 4, 1), on ? Hex(0xFBF0D2) : Hex(0xC08A50));
            sb.Fill(new Rectangle(r.X + 1, r.Y + 2, r.Width - 2, foot - r.Y - 2), face);
            sb.Fill(new Rectangle(r.X + 1, r.Y + 2, 1, foot - r.Y - 2), on ? Hex(0xF6E9C8) : Hex(0xA46C3C));
            sb.Fill(new Rectangle(r.Right - 2, r.Y + 2, 1, foot - r.Y - 2), on ? Hex(0xCDB78A) : Hex(0x4A2A16));
            if (!on)
            {
                for (int x = r.X + 3; x < r.Right - 4; x += 4) sb.Fill(new Rectangle(x, r.Y + 2, 2, 1), Stitch * 0.7f);
                sb.Fill(new Rectangle(r.X + 1, r.Bottom - 4, r.Width - 2, 4), Color.Black * 0.22f);
            }
            var tint = on || over ? Color.White : new Color(0.86f, 0.82f, 0.78f);
            if (TabIcons[t] != "") sb.Draw(Sprites.Icon(TabIcons[t]), new Vector2(r.X + 2, r.Y + 2), tint);
            else HeartToast.DrawMark(sb, love: false, r.X + 10, r.Y + 10);
            if (on) f.Draw(sb, TabNames[t], new Vector2(r.X + 20, r.Y + 7), Gfx.TextDark);
        }
        // The name of the one under the mouse, on a little tag above it.
        for (int t = 0; t < TabCount; t++)
        {
            var r = TabRect(t);
            if ((int)_tab == t || !r.Contains(In.Mouse) || !In.MouseInView) continue;
            int tw = f.Measure(TabNames[t]) + 8;
            var tag = new Rectangle(r.X + r.Width / 2 - tw / 2, r.Y - 13, tw, 12);
            sb.Fill(new Rectangle(tag.X + 1, tag.Y, tag.Width - 2, tag.Height), Hex(0x170B06));
            sb.Fill(new Rectangle(tag.X, tag.Y + 1, tag.Width, tag.Height - 2), Hex(0x170B06));
            sb.Fill(new Rectangle(tag.X + 1, tag.Y + 1, tag.Width - 2, tag.Height - 2), Hex(0xF4E6C6));
            f.Draw(sb, TabNames[t], new Vector2(tag.X + 4, tag.Y + 2), Gfx.TextDark);
        }
    }
}
