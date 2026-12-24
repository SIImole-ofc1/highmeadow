using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Play;

/// <summary>
/// The level-up tree: an old tree with four boughs, painted on the page of its board. What there is to learn sits on it
/// on discs of wood: four paths, one to a bough, with five steps up each, every one needing the one below it. What's
/// learned is in leaf and in flower, in the colour of its branch; the rest is bare still. The eleven branches hang above
/// it on a cord, and a paper beside it tells about the chosen step. Every level gives a point to spend here (two every
/// fifth level).
/// </summary>
public sealed class SkillTree
{
    const int W = 400, H = 252;
    /// <summary>Where things are on the page: the tree, the tags on their cord, and the paper.</summary>
    const int TreeX = 5, TreeY = 54, TagsX = 44, TagsY = 34, Pitch = 31, PaperX = 242, PaperY = 60, PaperW = 149, PaperH = 177, SliceR = 14;
    static readonly Color Green = Hex(0x3E7A2A), Red = Hex(0xB5452F), Ink = Hex(0x3A2A1E);

    int _branch, _path, _tier;
    /// <summary>The branch it was turned from: its discs turn over to show the new one's.</summary>
    int _was = -1;
    float _t, _turned = 9, _grew = 9, _noteTime, _nextPetal;
    (int Branch, int Path, int Tier) _newest = (-1, 0, 0);
    string? _note;
    bool _onButton;

    struct Petal { public Vector2 P, V; public float Life, Phase; public int Size; public Color C; }
    readonly List<Petal> _petals = new();
    readonly Random _rng = new();

    static Rectangle Box => Ui.Center(W, H);

    /// <summary>How many lines the paper holds; and the steps with more to tell than would go on it.</summary>
    const int Lines = 5;
    internal static IEnumerable<string> TooLong() =>
        Skills.All.Where(p => Gfx.Font.Wrap(p.Description, PaperW - 16).Count > Lines).Select(p => $"level-up tree, {p.Id}: {p.Description}");
    static int Branches => Skills.Branches.Length;

    static Rectangle TagRect(int b) => new(Box.X + TagsX + b * Pitch, Box.Y + TagsY, GrowthArt.TagW, GrowthArt.TagH);
    static Vector2 Perch(int path, int tier) => new Vector2(Box.X + TreeX, Box.Y + TreeY) + GrowthArt.Perch(path, tier);
    static Rectangle PaperRect => new(Box.X + PaperX, Box.Y + PaperY, PaperW, PaperH);
    static Rectangle ButtonRect => new(PaperRect.Center.X - 46, PaperRect.Bottom - 27, 92, 21);

    Perk? Selected => Skills.At(_branch, _path, _tier);

    // ───────────────────────── Its pictures ─────────────────────────

    sealed class Kit
    {
        public readonly int Season;
        public readonly Print Tree, Sign;
        public Kit(int season)
        {
            Season = season;
            Tree = new Print(() => GrowthArt.Tree(season), ahead: true);
            Sign = new Print(() => GrowthArt.Sign(season), ahead: true);
        }
    }

    static readonly Kit?[] Kits = new Kit?[4];
    /// <summary>The pictures of this season; while they're still being painted, those of another one that are there.</summary>
    static Kit? Dressed => Kits[Math.Max(0, NoticeBoard.Season) & 3] is { Tree.Tex: not null } now ? now : Kits.FirstOrDefault(k => k?.Tree.Tex != null);
    static Print? _discs, _blossoms, _tags, _acorn, _steps, _button;
    /// <summary>The slice with the farmer's level.</summary>
    (int Level, int Season, Print Face, Print Brand)? _slice;

    /// <summary>Has the page painted ahead, on another thread.</summary>
    public static void GetReady()
    {
        NoticeBoard.GetReady("Level-up tree", Box);
        LevelUpShow.GetReady();
        int season = Math.Max(0, NoticeBoard.Season);
        Kits[season & 3] ??= new Kit(season & 3);
        LevelUpShow.LeavesOf(0);
        _discs ??= new Print(GrowthArt.Discs, ahead: true);
        _blossoms ??= new Print(GrowthArt.Blossoms, ahead: true);
        _tags ??= new Print(GrowthArt.Tags, ahead: true);
        _acorn ??= new Print(GrowthArt.Acorn, ahead: true);
        _steps ??= new Print(GrowthArt.StepLeaves, ahead: true);
        _button ??= new Print(() => VictoryArt.Ribbon("Learn it", 10, 2, silk: VictoryArt.Meadow), ahead: true);
    }

    /// <summary>Where the leaves and the blossoms of one step of a path are, in the tree's picture; When: 0 for the first to come, 1 for the last.</summary>
    readonly record struct Spray(Vector2 At, float Way, int Kind, float When, float Full);
    static readonly (Spray[] Leaves, (Vector2 At, float When)[] Blossoms)[,] Crown = Plan();

    static (Spray[], (Vector2, float)[])[,] Plan()
    {
        var all = new (Spray[], (Vector2, float)[])[Skills.Paths, Skills.Tiers];
        for (int path = 0; path < Skills.Paths; path++)
            for (int tier = 0; tier < Skills.Tiers; tier++)
            {
                var leaves = new List<Spray>();
                var blossoms = new List<(Vector2, float)>();
                // Along the bough itself.
                for (int i = 0; i < 4; i++)
                {
                    float t = tier - 0.72f + i * 0.20f;
                    var d = GrowthArt.Bough(path, t + 0.05f) - GrowthArt.Bough(path, t - 0.05f);
                    leaves.Add(new Spray(GrowthArt.Bough(path, t), MathF.Atan2(d.Y, d.X) + (i % 2 == 0 ? 0.9f : -0.9f), (i + path) % GrowthArt.LeafKinds, i * 0.14f, 0.49f));
                }
                // Along its twigs, and at their ends.
                foreach (var (at, angle, len) in GrowthArt.Twigs(path, tier))
                {
                    for (int i = 0; i < 4; i++)
                        leaves.Add(new Spray(GrowthArt.Twig(at, angle, len, 0.30f + 0.20f * i), angle + (i % 2 == 0 ? 0.85f : -0.85f), (i + tier) % GrowthArt.LeafKinds, 0.25f + 0.14f * i, 0.74f));
                    leaves.Add(new Spray(GrowthArt.Twig(at, angle, len, 0.98f), angle, (tier + 1) % GrowthArt.LeafKinds, 0.85f, 0.99f));
                    blossoms.Add((GrowthArt.Twig(at, angle, len, 0.86f), 0.90f));
                }
                // And round its disc.
                var mid = GrowthArt.Perch(path, tier);
                bool last = tier == Skills.Tiers - 1;
                int n = last ? 13 : 9;
                float r = last ? 11.5f : 8.5f;
                for (int i = 0; i < n; i++)
                {
                    float a = (i + 0.3f * (path % 2)) * MathF.Tau / n + tier;
                    leaves.Add(new Spray(mid + new Vector2(MathF.Cos(a), MathF.Sin(a)) * r, a + (path < 2 ? 0.45f : -0.45f), (i + path) % GrowthArt.LeafKinds, 0.35f + 0.45f * i / n, i % 2 == 0 ? 0.99f : 0.74f));
                }
                for (int i = 0; i < (last ? 6 : 2); i++)
                {
                    float a = last ? i * MathF.Tau / 6 + 0.5f : 2.3f + i * 2.5f + tier * 1.3f;
                    blossoms.Add((mid + new Vector2(MathF.Cos(a), MathF.Sin(a)) * (last ? 16.5f : 13.5f), 0.95f));
                }
                all[path, tier] = (leaves.ToArray(), blossoms.ToArray());
            }
        return all;
    }

    // ───────────────────────── Moving about on it ─────────────────────────

    /// <summary>Opens on the first perk that can be learned now, or where it was left.</summary>
    public void Open(GameState s)
    {
        _t = 0;
        _was = -1;
        // (The board has to come down first.)
        _turned = -0.22f;
        _grew = 9;
        _newest = (-1, 0, 0);
        _note = null;
        _petals.Clear();
        GetReady();
        if (Skills.All.FirstOrDefault(s.CanLearn) is { } first) (_branch, _path, _tier) = (first.Branch, first.Path, first.Tier);
    }

    /// <summary>Turns to a page and picks a perk on it (for the dev views).</summary>
    public void Show(int branch, int path, int tier) => (_branch, _path, _tier) = (branch, path, tier);

    /// <summary>For looks at it: once the page hangs still, "learn" learns the chosen step, and "turn" goes on to the next branch.</summary>
    public string? Dev;

    /// <summary>What the page shows just now (for the self-play).</summary>
    public (int Branch, int Path, int Tier) Chosen => (_branch, _path, _tier);

    /// <summary>Moves about and learns perks. Returns false when the tree is closed.</summary>
    public bool Update(float dt, Input input, GameState s, Action<string> sound)
    {
        _t += dt;
        _turned += dt;
        _grew += dt;
        _noteTime = Math.Max(0, _noteTime - dt);
        Drift(dt, s);
        if (Dev != null && _t > 1.2f)
        {
            if (Dev == "turn") Turn(_branch + 1, sound);
            else Learn(s, sound);
            Dev = null;
        }
        if (_t > 0.1f && (input.Cancel || input.RightPressed || input.Pressed(Keys.K) || input.BackpackPressed)) return false;

        // To another branch: Q and R, the shoulder buttons, the number keys or the mouse wheel.
        int page = 0;
        if (input.PrevSlot) page = -1;
        if (input.Pressed(Keys.R) || input.NextSlot) page = 1;
        if (input.Wheel != 0 && input.MouseInView) page = -input.Wheel;
        if (page != 0) Turn(_branch + page, sound);
        if (input.SlotKey() is var key and >= 0 && key < Branches && key != _branch) Turn(key, sound);

        int dc = 0, dr = 0;
        if (input.MenuLeft) dc = -1;
        if (input.MenuRight) dc = 1;
        // (It grows upwards: the first step is at the bottom.)
        if (input.MenuUp) dr = 1;
        if (input.MenuDown) dr = -1;
        if (dc != 0)
        {
            // Off either side of the tree goes on to the next branch.
            int p = _path + dc;
            if (p < 0) { Turn(_branch - 1, sound); _path = Skills.Paths - 1; }
            else if (p >= Skills.Paths) { Turn(_branch + 1, sound); _path = 0; }
            else { _path = p; sound("menu"); }
        }
        if (dr != 0)
        {
            int t = Math.Clamp(_tier + dr, 0, Skills.Tiers - 1);
            if (t != _tier)
            {
                _tier = t;
                sound("menu");
            }
        }

        bool learn = _t > 0.15f && (input.Confirm || input.InteractPressed);
        _onButton = input.MouseInView && ButtonRect.Contains(input.Mouse) && Selected is { } on && s.CanLearn(on);
        if ((input.MouseIdle == 0 && input.MouseInView) || input.LeftPressed)
        {
            for (int b = 0; b < Branches; b++)
                if (TagRect(b).Contains(input.Mouse) && input.LeftPressed && b != _branch) Turn(b, sound);
            for (int p = 0; p < Skills.Paths; p++)
                for (int t = 0; t < Skills.Tiers; t++)
                {
                    if (Vector2.Distance(Perch(p, t), input.Mouse.ToVector2()) > (t == Skills.Tiers - 1 ? 16 : 14)) continue;
                    if ((p, t) != (_path, _tier) && !input.LeftPressed) sound("menu");
                    (_path, _tier) = (p, t);
                    if (input.LeftPressed) learn = true;
                }
            if (input.LeftPressed && _onButton) learn = true;
            if (input.LeftPressed && !Box.Contains(input.Mouse)) return false;
        }

        if (learn) Learn(s, sound);
        return true;
    }

    void Learn(GameState s, Action<string> sound)
    {
        if (Selected is not { } perk) return;
        if (s.Learn(perk.Id))
        {
            sound("perkgrow");
            _newest = (_branch, _path, _tier);
            _grew = 0;
            _noteTime = 0;
            Burst(Perch(_path, _tier));
        }
        else if (!s.Has(perk.Id))
        {
            sound("fail");
            _note = WhyNot(s, perk);
            _noteTime = 2.5f;
        }
    }

    void Turn(int branch, Action<string> sound)
    {
        branch = ((branch % Branches) + Branches) % Branches;
        if (branch == _branch) return;
        _was = _branch;
        _branch = branch;
        _turned = 0;
        _noteTime = 0;
        sound("leafturn");
        // The leaves of the one before are blown off.
        for (int i = 0; i < 14; i++)
            _petals.Add(new Petal { P = Perch(_rng.Next(Skills.Paths), _rng.Next(Skills.Tiers)) + new Vector2(R(-14, 14), R(-14, 14)), V = new Vector2(R(30, 90), R(-26, 20)), Life = R(0.5f, 1.1f), Phase = R(0, 6), Size = 2, C = i % 3 == 0 ? GrowthArt.BranchColour(_was) : LeafTint() });
    }

    static string WhyNot(GameState s, Perk p)
    {
        if (Skills.Before(p) is { } before && !s.Has(before.Id)) return $"Learn {before.Name} first";
        if (s.SkillPoints <= 0) return "Your next level brings a point";
        return "";
    }

    // ───────────────────────── Petals ─────────────────────────

    float R(float lo, float hi) => lo + (float)_rng.NextDouble() * (hi - lo);

    static readonly uint[] LeafTints = { 0x78C048, 0x4E9A3A, 0xE08430, 0xE2EEF8 };
    static Color LeafTint() => Hex(LeafTints[Math.Max(0, NoticeBoard.Season) & 3]);

    void Burst(Vector2 from)
    {
        for (int i = 0; i < 26; i++)
        {
            float a = R(0, MathF.Tau), v = R(18, 66);
            _petals.Add(new Petal { P = from + new Vector2(MathF.Cos(a), MathF.Sin(a)) * 11, V = new Vector2(MathF.Cos(a) * v, MathF.Sin(a) * v - 26), Life = R(0.9f, 1.8f), Phase = R(0, 6), Size = 2 + _rng.Next(2), C = i % 3 == 0 ? LeafTint() : i % 3 == 1 ? GrowthArt.BranchColour(_branch) : GrowthArt.BranchShade(_branch) });
        }
    }

    /// <summary>Now and then one falls by itself.</summary>
    void Drift(float dt, GameState s)
    {
        if (_turned > 1 && (_nextPetal -= dt) <= 0)
        {
            _nextPetal = R(0.7f, 2.2f);
            int p = _rng.Next(Skills.Paths), t = _rng.Next(Skills.Tiers);
            if (Skills.At(_branch, p, t) is { } perk && s.Has(perk.Id))
                _petals.Add(new Petal { P = Perch(p, t) + new Vector2(R(-14, 14), R(-6, 14)), V = new Vector2(R(-6, 4), 9), Life = 9, Phase = R(0, 6), Size = 2, C = _rng.Next(3) == 0 ? LeafTint() : GrowthArt.BranchColour(_branch) });
        }
        float ground = Box.Y + TreeY + 183;
        for (int i = _petals.Count - 1; i >= 0; i--)
        {
            var p = _petals[i];
            p.Phase += dt;
            // The air holds them: they slow down, and sail.
            p.V = Vector2.Lerp(p.V, new Vector2(MathF.Sin(p.Phase * 2.4f) * 13 - 3, 15), 1 - MathF.Exp(-2.6f * dt));
            if (p.P.Y < ground) p.P += p.V * dt;
            else p.Life = Math.Min(p.Life, 1.2f);
            if ((p.Life -= dt) <= 0) _petals.RemoveAt(i);
            else _petals[i] = p;
        }
    }

    // ───────────────────────── Drawing it ─────────────────────────

    readonly NoticeBoard _board = new("Level-up tree");

    public void Draw(SpriteBatch sb, GameState s, float time) => _board.Hang(sb, Box, () => DrawPage(sb, s, time));

    void DrawPage(SpriteBatch sb, GameState s, float time)
    {
        var box = Box;
        DrawTop(sb, s, box, time);
        DrawTags(sb, s, box, time);
        DrawTree(sb, s, box, time);
        DrawPaper(sb, s, time);
        foreach (var p in _petals)
        {
            float w = MathF.Sin(p.Phase * 5);
            int across = Math.Max(1, (int)MathF.Round(MathF.Abs(w) * p.Size)), x = (int)p.P.X, y = (int)p.P.Y;
            var c = (w > 0 ? p.C : p.C.Mul(0.8f)) * Math.Min(1, p.Life * 2);
            sb.Fill(new Rectangle(x, y, across, p.Size), c);
            sb.Fill(new Rectangle(x + across, y - 1, 1, 1), c);
        }
        Ui.Hints(sb, box.Right - 10, box.Bottom - 6, ("Q R", "branch"), ("E", "learn"), ("P", "superpowers"), ("Esc", "back"));
    }

    /// <summary>The slice with the level, the vine that grows towards the next one, and what there is to spend.</summary>
    void DrawTop(SpriteBatch sb, GameState s, Rectangle box, float time)
    {
        var f = Ui.Font;
        int season = Math.Max(0, NoticeBoard.Season), need = Skills.XpToNext(s.Level);
        string xp = $"{s.Xp:N0} of {need:N0} XP";
        if (f.Measure(xp) > 70) xp = $"{s.Xp:N0}/{need:N0}";
        f.Draw(sb, xp, new Vector2(box.X + 45, box.Y + 14), Gfx.TextMid);

        string pts = s.SkillPoints switch { 0 => "No points to spend", 1 => "1 point to spend", var n => $"{n} points to spend" };
        int px = box.Right - 12 - f.Measure(pts);
        f.Draw(sb, pts, new Vector2(px, box.Y + 14), s.SkillPoints > 0 ? Green : Gfx.TextMid);
        if (s.SkillPoints > 0 && _acorn?.Tex is { } acorn)
            sb.Draw(acorn, new Vector2(px - 14, box.Y + 12 - (MathF.Sin(time * 3.1f) > 0.86f ? 1 : 0)), Color.White);

        // The vine: a bare string as far as it hasn't come yet, green behind that, and a flower at its tip.
        int x0 = box.X + 42, x1 = box.Right - 12, y = box.Y + 27;
        float k = Math.Clamp(s.Xp / (float)need, 0, 1);
        int tip = x0 + (int)((x1 - x0) * k * Math.Clamp((_t - 0.25f) / 0.6f, 0, 1));
        int Wave(int x) => y + (int)MathF.Round(MathF.Sin((x - x0) * 0.09f) * 1.4f);
        for (int x = x0; x <= x1; x++)
        {
            if (x <= tip)
            {
                sb.Fill(new Rectangle(x, Wave(x), 1, 1), Hex(0x6CB03E));
                sb.Fill(new Rectangle(x, Wave(x) + 1, 1, 1), Hex(0x2E6A26));
            }
            else sb.Fill(new Rectangle(x, Wave(x), 1, 1), x % 4 == 0 ? Hex(0xA08250) : Hex(0xC8AE7C));
        }
        if (LevelUpShow.LeavesOf(season).Tex is { } leaves)
            for (int i = 0; x0 + 5 + i * 9 < tip; i++)
                LevelUpShow.Leaf(sb, leaves, new Vector2(x0 + 5 + i * 9, Wave(x0 + 5 + i * 9)), (i % 2 == 0 ? -0.95f : 0.80f) + 0.12f * MathF.Sin(time * 2 + i), i % 3, Math.Min(0.24f, (tip - x0 - 5 - i * 9) / 40f), Color.White);
        if (tip > x0 + 4 && LevelUpShow.BloomsOf(season).Tex is { } blooms) LevelUpShow.Bloom(sb, blooms, new Vector2(tip, Wave(tip)), 0, 0.30f, Color.White);

        if (_slice?.Level != s.Level || _slice?.Season != season)
        {
            int level = s.Level;
            _slice?.Face.Dispose();
            _slice?.Brand.Dispose();
            _slice = (level, season, new Print(() => GrowthArt.Slice(SliceR, level, season), ahead: true), new Print(() => GrowthArt.Brand(SliceR, level, hot: false), ahead: true));
        }
        if (_slice is { } slice && slice.Face.Tex is { } face && slice.Brand.Tex is { } brand)
        {
            var at = new Vector2(box.X + 24 - face.Width / 2, box.Y + 31 - face.Height / 2);
            sb.Draw(face, at + new Vector2(2, 3), Color.Black * 0.28f);
            sb.Draw(face, at, Color.White);
            sb.Draw(brand, at, Color.White);
        }
    }

    /// <summary>The branches on their tags: a picture, how much of it is learned, and a sprout if something can be learned there.</summary>
    void DrawTags(SpriteBatch sb, GameState s, Rectangle box, float time)
    {
        int y = box.Y + TagsY - 2, from = box.X + TagsX - 3, to = box.X + TagsX + Branches * Pitch;
        int Sag(int x) => y + (int)MathF.Round(1.4f * MathF.Sin(MathF.PI * ((x - from + Pitch / 2) % Pitch) / Pitch));
        for (int x = from; x < to; x++)
        {
            sb.Fill(new Rectangle(x, Sag(x), 1, 2), Hex(0x5A3A1C));
            if (x % 3 != 0) sb.Fill(new Rectangle(x, Sag(x), 1, 1), Hex(0xCBA468));
        }
        if (_tags?.Tex is not { } tags) return;
        for (int b = 0; b < Branches; b++)
        {
            var r = TagRect(b);
            bool on = b == _branch;
            // The chosen one is let down a little.
            if (on) r.Y += (int)MathF.Round(3 * Math.Clamp(_turned / 0.10f, 0, 1));
            else if (b == _was) r.Y += (int)MathF.Round(3 * (1 - Math.Clamp(_turned / 0.10f, 0, 1)));
            sb.Fill(new Rectangle(r.Center.X, y, 1, r.Y + 3 - y), Hex(0x8A6430));
            var src = new Rectangle(on ? GrowthArt.TagW : 0, b * 2 % GrowthArt.TagKinds * GrowthArt.TagH, GrowthArt.TagW, GrowthArt.TagH);
            sb.Draw(tags, new Vector2(r.X + 1, r.Y + 2), src, Color.Black * 0.28f);
            sb.Draw(tags, new Vector2(r.X, r.Y), src, Color.White);
            AchievementsPanel.DrawIcon(sb, Skills.BranchIcons[b], new Vector2(r.Center.X, r.Y + 10), on ? Color.White : new Color(225, 215, 205));
            int done = Skills.All.Count(p => p.Branch == b && s.Has(p.Id));
            var track = new Rectangle(r.X + 4, r.Bottom - 4, r.Width - 8, 2);
            sb.Fill(track, Hex(0x2A170D) * 0.75f);
            int fill = track.Width * done / (Skills.Paths * Skills.Tiers);
            if (done > 0) fill = Math.Max(1, fill);
            sb.Fill(new Rectangle(track.X, track.Y, fill, 1), GrowthArt.BranchColour(b));
            sb.Fill(new Rectangle(track.X, track.Y + 1, fill, 1), GrowthArt.BranchShade(b));
        }
        if (s.SkillPoints <= 0 || LevelUpShow.LeavesOf(0).Tex is not { } spring) return;
        for (int b = 0; b < Branches; b++)
            if (Skills.All.Any(p => p.Branch == b && s.CanLearn(p)))
            {
                var r = TagRect(b);
                if (b == _branch) r.Y += 3;
                Sprout(sb, spring, new Vector2(r.Right - 4, r.Y + 3), 0.10f, time + b * 0.7f);
            }
    }

    /// <summary>Two young leaves: here something can grow.</summary>
    static void Sprout(SpriteBatch sb, Texture2D spring, Vector2 foot, float grown, float time)
    {
        float sway = 0.22f * MathF.Sin(time * 2.6f);
        LevelUpShow.Leaf(sb, spring, foot, -2.35f + sway, 1, grown, Color.White);
        LevelUpShow.Leaf(sb, spring, foot, -0.80f + sway, 1, grown, Color.White);
    }

    /// <summary>How far a step has come into leaf: 0 not at all, 1 and more altogether.</summary>
    float Grown(GameState s, int path, int tier)
    {
        if (Skills.At(_branch, path, tier) is not { } p || !s.Has(p.Id)) return 0;
        float g = (_turned - 0.06f - tier * 0.085f - path * 0.03f) / 0.42f;
        if (_newest == (_branch, path, tier)) g = Math.Min(g, _grew / 0.75f);
        return Math.Clamp(g, 0, 1);
    }

    void DrawTree(SpriteBatch sb, GameState s, Rectangle box, float time)
    {
        var o = new Vector2(box.X + TreeX, box.Y + TreeY);
        if (Dressed is not { } kit || kit.Tree.Tex is not { } tree || _discs?.Tex is not { } discs) return;
        sb.Draw(tree, o, Color.White);
        // Somebody lives in there, and blinks.
        float eyes = (time + 1.3f) % 5.7f;
        if (eyes < 0.14f || eyes is > 0.30f and < 0.40f) sb.Fill(new Rectangle((int)o.X + 117, (int)o.Y + 173, 3, 1), Hex(0x120A07));

        // ── What's learned is in leaf ──
        if (LevelUpShow.LeavesOf(kit.Season).Tex is { } leaves)
            for (int tier = 0; tier < Skills.Tiers; tier++)
                for (int path = 0; path < Skills.Paths; path++)
                {
                    float g = Grown(s, path, tier) * 1.7f;
                    if (g <= 0) continue;
                    var spray = Crown[path, tier].Leaves;
                    for (int i = 0; i < spray.Length; i++)
                        if (g > spray[i].When)
                            LevelUpShow.Leaf(sb, leaves, o + spray[i].At, spray[i].Way + 0.12f * MathF.Sin(time * 1.9f + i * 0.9f + path), spray[i].Kind, Math.Min(spray[i].Full, (g - spray[i].When) / 0.6f), Color.White);
                }
        if (_blossoms?.Tex is { } blossoms)
            for (int tier = 0; tier < Skills.Tiers; tier++)
                for (int path = 0; path < Skills.Paths; path++)
                {
                    float g = Grown(s, path, tier) * 1.7f;
                    foreach (var (at, when) in Crown[path, tier].Blossoms)
                        if (g > when) LevelUpShow.Bloom(sb, blossoms, o + at, _branch, Math.Min(0.99f, (g - when) / 0.6f), Color.White);
                }

        // ── The discs, with what they teach ──
        for (int path = 0; path < Skills.Paths; path++)
            for (int tier = 0; tier < Skills.Tiers; tier++)
            {
                // They turn over when it's another branch's turn.
                float turn = _was < 0 ? 1 : Math.Clamp((_turned - tier * 0.022f - path * 0.03f) / 0.20f, 0, 1), wide = MathF.Abs(MathF.Cos(turn * MathF.PI));
                if (Skills.At(turn < 0.5f ? _was : _branch, path, tier) is not { } perk) continue;
                Disc(sb, discs, s, perk, Perch(path, tier), wide, time);
            }
        if (_grew < 0.7f && _newest.Branch == _branch)
        {
            // A ring of light off the one just learned.
            var c = Perch(_newest.Path, _newest.Tier);
            float k = _grew / 0.7f, far = 12 + 26 * (1 - (1 - k) * (1 - k));
            for (int i = 0; i < 60; i++)
            {
                float a = i * MathF.Tau / 60;
                sb.Fill(MathF.Round(c.X + MathF.Cos(a) * far), MathF.Round(c.Y + MathF.Sin(a) * far), i % 3 == 0 ? 2 : 1, 1, (i % 3 == 0 ? Hex(0xFFFBE0) : Hex(0xF2C14E)) * (1 - k));
            }
        }
        // The chosen one has a cord of gold round it.
        {
            var c = Perch(_path, _tier);
            int row = _tier == Skills.Tiers - 1 ? 1 : 0;
            sb.Draw(discs, new Vector2(c.X - GrowthArt.DiscCell / 2, c.Y - GrowthArt.DiscCell / 2), new Rectangle(GrowthArt.Chosen * GrowthArt.DiscCell, row * GrowthArt.DiscCell, GrowthArt.DiscCell, GrowthArt.DiscCell), Color.White);
        }
        if (s.SkillPoints > 0 && LevelUpShow.LeavesOf(0).Tex is { } spring)
            for (int path = 0; path < Skills.Paths; path++)
                for (int tier = 0; tier < Skills.Tiers; tier++)
                    if (Skills.At(_branch, path, tier) is { } p && s.CanLearn(p))
                        Sprout(sb, spring, Perch(path, tier) - new Vector2(0, tier == Skills.Tiers - 1 ? 13 : 10), Math.Clamp((_turned - 0.25f) * 1.2f, 0, 0.49f), time + path);

        // ── What the boughs are called, and the sign in the grass ──
        var f = Ui.Font;
        for (int path = 0; path < Skills.Paths; path++)
        {
            string name = Skills.PathNames[_branch][path];
            f.DrawOutlined(sb, name, new Vector2((int)(o.X + GrowthArt.Perch(path, Skills.Tiers - 1).X - f.Measure(name) / 2f), o.Y + 4), path == _path ? Ink : Hex(0x7A6248), Hex(0xF6EBD0));
        }
        if (kit.Sign.Tex is { } sign)
        {
            var at = new Vector2(o.X + 4, o.Y + 150);
            sb.Draw(sign, at, Color.White);
            string name = Skills.Branches[_branch];
            int px = Lettering.Fit(name, GrowthArt.SignW - 12, 11), mid = (int)at.X + GrowthArt.SignW / 2;
            Lettering.Draw(sb, name, new Vector2(mid - Lettering.Measure(name, px) / 2, at.Y + GrowthArt.SignName + px / 2), px, Lettering.Cream);
            int learned = Skills.All.Count(p => p.Branch == _branch && s.Has(p.Id));
            string count = $"{learned} of {Skills.Paths * Skills.Tiers}";
            f.Draw(sb, count, new Vector2(mid - f.Measure(count) / 2, at.Y + GrowthArt.SignCount - 4), Hex(0xF6E2B4));
        }
    }

    static void Disc(SpriteBatch sb, Texture2D discs, GameState s, Perk p, Vector2 c, float wide, float time)
    {
        bool has = s.Has(p.Id), can = s.CanLearn(p);
        const int cell = GrowthArt.DiscCell;
        if (can)
        {
            float pulse = 0.5f + 0.5f * MathF.Sin(time * 3.4f + p.Path);
            sb.Draw(Gfx.Glow, new Rectangle((int)c.X - 21, (int)c.Y - 21, 43, 43), Hex(0xB4EC5A) * ((0.42f + 0.34f * pulse) * Math.Max(0, wide * 2 - 1)));
        }
        var src = new Rectangle((has ? GrowthArt.Learned : can ? GrowthArt.Ready : GrowthArt.Asleep) * cell, p.Capstone ? cell : 0, cell, cell);
        var origin = new Vector2(cell / 2, cell / 2);
        var size = new Vector2(Math.Max(0.06f, wide), 1);
        sb.Draw(discs, c + new Vector2(1, 2), src, Color.Black * 0.26f, 0, origin, size, SpriteEffects.None, 0);
        sb.Draw(discs, c, src, Color.White, 0, origin, size, SpriteEffects.None, 0);
        if (wide > 0.8f) AchievementsPanel.DrawIcon(sb, p.Icon, c, has ? Color.White : can ? Color.White * 0.92f : Color.White * 0.40f);
    }

    /// <summary>The paper: what the chosen step is, what it does, and whether it can be learned.</summary>
    void DrawPaper(SpriteBatch sb, GameState s, float time)
    {
        var r = PaperRect;
        QuestPaper.Sheet(sb, r);
        // The pin it's held by.
        sb.Fill(new Rectangle(r.Center.X - 1, r.Y + 4, 4, 4), Color.Black * 0.22f);
        sb.Fill(new Rectangle(r.Center.X - 2, r.Y + 2, 4, 4), Hex(0x6A4210));
        sb.Fill(new Rectangle(r.Center.X - 2, r.Y + 2, 3, 3), Hex(0xE0AE48));
        sb.Fill(new Rectangle(r.Center.X - 2, r.Y + 2, 1, 1), Hex(0xFFF6CC));
        if (Selected is not { } sel || _discs?.Tex is not { } discs) return;
        var f = Ui.Font;
        int cx = r.Center.X, w = r.Width - 16;
        bool has = s.Has(sel.Id), can = s.CanLearn(sel);

        // ── Its disc, in leaf if it's learned ──
        var mid = new Vector2(cx, r.Y + 32);
        if (has && Dressed is { } kit && LevelUpShow.LeavesOf(kit.Season).Tex is { } leaves && _blossoms?.Tex is { } blossoms)
        {
            float g = _newest == (_branch, _path, _tier) ? Math.Clamp(_grew / 0.7f, 0, 1) * 1.6f : 1.6f, rad = sel.Capstone ? 11.5f : 9;
            for (int side = -1; side <= 1; side += 2)
                for (int i = 0; i < 11; i++)
                {
                    float a = MathF.PI / 2 - side * (0.22f + i * 0.262f), when = i * 0.09f;
                    if (g > when) LevelUpShow.Leaf(sb, leaves, mid + new Vector2(MathF.Cos(a), MathF.Sin(a)) * rad, a - side * 0.62f + 0.10f * MathF.Sin(time * 2 + i), (i + (side > 0 ? 1 : 0)) % GrowthArt.LeafKinds, Math.Min(0.99f, (g - when) / 0.5f), Color.White);
                }
            for (int i = 0; i < 5; i++)
            {
                float a = MathF.PI / 2 + (i - 2) * 0.62f, when = 0.5f + MathF.Abs(i - 2) * 0.2f;
                if (g > when) LevelUpShow.Bloom(sb, blossoms, mid + new Vector2(MathF.Cos(a), MathF.Sin(a)) * (rad + 5.5f), _branch, Math.Min(0.99f, (g - when) / 0.5f), Color.White);
            }
        }
        Disc(sb, discs, s, sel, mid, 1, time);

        // ── Its name, its path, and which step of it it is ──
        int y = r.Y + 60;
        if (Lettering.Knows(sel.Name))
        {
            int px = Lettering.Fit(sel.Name, w, 14);
            Lettering.Draw(sb, sel.Name, new Vector2(cx - Lettering.Measure(sel.Name, px) / 2, y + 12), px, Lettering.Brown);
        }
        else f.DrawCentered(sb, sel.Name, new Vector2(cx, y + 7), Ink);
        y += 19;
        string path = Skills.PathNames[sel.Branch][sel.Path];
        int row = f.Measure(path) + 6 + Skills.Tiers * GrowthArt.StepW, x = cx - row / 2;
        f.Draw(sb, path, new Vector2(x, y + 1), Ui.Muted);
        x += f.Measure(path) + 6;
        if (_steps?.Tex is { } steps)
            for (int t = 0; t < Skills.Tiers; t++)
            {
                int kind = Skills.At(sel.Branch, sel.Path, t) is { } step && s.Has(step.Id) ? 0 : t == sel.Tier ? 1 : 2;
                sb.Draw(steps, new Vector2(x + t * GrowthArt.StepW, y - 1), new Rectangle(kind * GrowthArt.StepW, 0, GrowthArt.StepW, GrowthArt.StepH), Color.White);
                if (t == sel.Tier) sb.Fill(new Rectangle(x + t * GrowthArt.StepW + 1, y + 10, GrowthArt.StepW - 3, 1), Hex(0xB07A2A));
            }
        y += 15;
        // A twig across the paper.
        sb.Fill(new Rectangle(r.X + 12, y, r.Width - 24, 1), Hex(0xD6BE8C));
        sb.Fill(new Rectangle(cx - 9, y - 1, 19, 1), Hex(0xB99A62));
        y += 6;
        var about = f.Wrap(PadMap.Words(sel.Description), w);
        foreach (var line in about)
        {
            f.Draw(sb, line, new Vector2(cx - f.Measure(line) / 2, y), Ink);
            y += about.Count > Lines ? 9 : 10;
        }
        y += 2;
        if (sel.Capstone)
        {
            foreach (var line in f.Wrap("The last step of its path, and the biggest.", w))
            {
                if (y > ButtonRect.Y - 11) break;
                f.Draw(sb, line, new Vector2(cx - f.Measure(line) / 2, y), Hex(0x9A6A16));
                y += 10;
            }
        }
        else if (sel.Boost != Boost.None && s.PerkBonus(sel.Boost) > 0)
        {
            // What all the perks of this kind add up to so far.
            string sum = Total(sel.Boost, s.PerkBonus(sel.Boost));
            f.Draw(sb, sum, new Vector2(cx - f.Measure(sum) / 2, y), Green);
            y += 12;
        }
        if (Skills.At(sel.Branch, sel.Path, sel.Tier + 1) is { } next && y < ButtonRect.Y - 12)
        {
            string then = $"After it: {next.Name}";
            f.Draw(sb, then, new Vector2(cx - f.Measure(then) / 2, Math.Max(y, ButtonRect.Y - 14)), Ui.Muted);
        }

        // ── At its foot: learn it, or what's in the way ──
        var b = ButtonRect;
        if (can && _button?.Tex is { } button)
        {
            int lift = _onButton ? 1 : 0, bx = b.Center.X - button.Width / 2, by = b.Center.Y - button.Height / 2 - lift;
            sb.Draw(button, new Vector2(bx + 1, by + 3 + lift), Color.Black * 0.28f);
            sb.Draw(button, new Vector2(bx, by), Color.White);
            if (_onButton) sb.Draw(button, new Vector2(bx, by), new Color(60, 60, 40, 0));
            return;
        }
        string word = has ? "Learned" : _noteTime > 0 && _note is { Length: > 0 } ? _note : Skills.Before(sel) is { } before && !s.Has(before.Id) ? $"{before.Name} comes first" : "Needs a skill point";
        int ww = f.Measure(word) + (has ? 11 : 0), wx = cx - ww / 2, wy = b.Center.Y - 3;
        if (!has && _noteTime > 2.2f) wx += (int)(MathF.Sin(_noteTime * 70) * 2);
        if (has) QuestPaper.Tick(sb, wx, wy + 1, Hex(0x3F8236));
        f.Draw(sb, word, new Vector2(wx + (has ? 11 : 0), wy), has ? Green : Red);
    }

    static string Total(Boost b, float a) => b switch
    {
        // (Health is told in hearts, as it's shown.)
        Boost.MaxHealth or Boost.MendPower or Boost.Lifesteal => $"So far: +{a / GameState.HeartHp:0.#} heart{(a == GameState.HeartHp ? "" : "s")} in all",
        Boost.HealthRegen => $"So far: a heart every {GameState.HeartHp / a:0.#} minutes",
        Boost.WaterCan or Boost.MaxEnergy or Boost.MaxMana or Boost.SpellPower
            or Boost.MeleeDamage or Boost.Friendship => $"So far: +{a:0} in all",
        _ => $"So far: {MathF.Round(a * 100):0}% in all",
    };
}
