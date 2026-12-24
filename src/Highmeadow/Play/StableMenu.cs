using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Play;

/// <summary>
/// The horse stand's own page: horses, what they can wear, cats and dogs, each to be looked at in the meadow before anything's
/// paid; and the farmer's own animals, to be asked along or left at home. Away from a stand it's only the last of them.
/// </summary>
public sealed class StableMenu
{
    public enum Page { Horses, Armour, Cats, Dogs, Mine }
    static readonly string[] Names = { "Horses", "Armour", "Cats", "Dogs", "Yours" };
    const int W = 432, H = 252, Cell = 41, StageW = 190, StageH = 112;

    GameState _s = null!;
    bool _shop;
    float _t, _said, _walk, _joy;
    string _word = "";
    bool _bad;
    int _sel;
    static Print? _field;
    static int _fieldSeason = -1;

    public Page Now { get; private set; }
    public int Chosen => _sel;
    public static readonly PadPage Pad = new(LB: Keys.Q, RB: Keys.E, X: Keys.C, Y: Keys.R);

    public void Open(GameState s, bool shop, int? pet = null)
    {
        (_s, _shop) = (s, shop);
        Now = shop ? Page.Horses : Page.Mine;
        _sel = pet is { } id ? Math.Max(0, s.Steeds.Count + s.Pets.FindIndex(p => p.Id == id)) : 0;
        _t = _said = _walk = _joy = 0;
        int season = (int)s.Clock.Season;
        if (_fieldSeason != season)
        {
            _field?.Dispose();
            _field = new Print(() => PaintField(season));
            _fieldSeason = season;
        }
    }

    public void DevShow(Page page, int sel) => (Now, _sel, _t) = (page, sel, 1);

    /// <summary>For looking over: every animal of a sort at once, in one frame: cats, dogs, coats, armour (or a horse from all sides).</summary>
    public (string What, int Frame)? DevSheet;

    void DrawSheet(SpriteBatch sb, string what, int frame)
    {
        sb.Fill(new Rectangle(0, 0, 2000, 2000), Hex(0x86A860));
        if (what is "cats" or "dogs")
        {
            var all = what == "cats" ? Cats : Dogs;
            for (int i = 0; i < all.Count; i++)
                for (int k = 0; k < 2; k++)
                    sb.Draw(Sprites.PetSheet(all[i].Id), new Vector2(6 + i % 5 * 92 + k * 42, 4 + i / 5 * 62), Sprites.PetFrame(k == 0 ? frame : Sprites.PetSit), Color.White, 0, Vector2.Zero, k == 0 ? 1.5f : 1.5f, SpriteEffects.None, 0);
            return;
        }
        for (int i = 0; i < 16; i++)
        {
            var sheet = what switch { "coats" => Sprites.SteedSheet(Steeds.Coats[i].Id, null), "armour" => Sprites.SteedSheet(Steeds.Coats[i % 4 * 3].Id, Steeds.Bardings[i].Id), _ => Sprites.SteedSheet("bay", Steeds.BardingOf("barding_" + what)?.Id) };
            int row = what is "coats" or "armour" ? Sprites.SteedSide : i / 4 is var r && r == 0 ? Sprites.SteedSide : r == 1 ? Sprites.SteedFront : r == 2 ? Sprites.SteedBack : Sprites.SteedHead;
            sb.Draw(sheet, new Vector2(4 + i % 4 * 118, 2 + i / 4 * 66), Sprites.SteedFrame(row, what is "coats" or "armour" ? frame : frame + i % 4), Color.White, 0, Vector2.Zero, 1.3f, SpriteEffects.None, 0);
        }
    }

    int Count => Now switch
    {
        Page.Horses => Steeds.Coats.Count, Page.Armour => Steeds.Bardings.Count, Page.Cats or Page.Dogs => Breeds.Count, _ => _s.Steeds.Count + _s.Pets.Count,
    };
    List<PetBreed> Breeds => Now == Page.Dogs ? Dogs : Cats;
    static readonly List<PetBreed> Cats = Pets.Kind(PetKind.Cat).ToList(), Dogs = Pets.Kind(PetKind.Dog).ToList();
    Steed? MySteed => Now == Page.Mine && _sel < _s.Steeds.Count ? _s.Steeds[_sel] : null;
    Pet? MyPet => Now == Page.Mine && _sel >= _s.Steeds.Count && _sel - _s.Steeds.Count < _s.Pets.Count ? _s.Pets[_sel - _s.Steeds.Count] : null;

    static Rectangle Box => Ui.Center(W, H);
    static Rectangle TabAt(int i) => new(Box.X + 12 + i * 58, Box.Y + 14, 56, 15);
    // Sixteen stand four by four, twenty in rows of five.
    int Cols => Now is Page.Horses or Page.Armour ? 4 : 5;
    int Wide => Cols == 4 ? 51 : Cell;
    Rectangle CellAt(int i) => new(Box.X + 12 + i % Cols * Wide, Box.Y + 36 + i / Cols * (Cell + 1), Wide - 1, Cell);
    static Rectangle Stage => new(Box.Right - StageW - 13, Box.Y + 36, StageW, StageH);
    static Rectangle Button => new(Stage.X + 30, Box.Bottom - 36, StageW - 60, 18);

    void Say(string word, bool bad = false) => (_word, _bad, _said) = (word, bad, 2.6f);

    /// <summary>False once it's shut.</summary>
    public bool Update(float dt, Input input, Action<string, float> sound)
    {
        _t = Math.Min(1, _t + dt * 6);
        _walk += dt;
        _said = Math.Max(0, _said - dt);
        _joy = Math.Max(0, _joy - dt);
        if (input.Cancel || input.RightPressed || input.BackpackPressed)
        {
            sound("menu", 0.5f);
            return false;
        }
        int turn = _shop ? (input.Pressed(Keys.E) ? 1 : 0) - (input.Pressed(Keys.Q) ? 1 : 0) : 0;
        if (_shop && input.LeftPressed) for (int i = 0; i < Names.Length; i++) if (TabAt(i).Contains(input.Mouse)) turn = i - (int)Now;
        if (turn != 0)
        {
            Now = (Page)(((int)Now + turn + Names.Length) % Names.Length);
            _sel = 0;
            _walk = _said = 0;
            sound("page", 0.5f);
        }
        int n = Count, was = _sel;
        bool yes = input.Confirm || input.UsePressed && !input.LeftPressed || !_shop && input.InteractPressed;
        if (n > 0)
        {
            int to = _sel + (input.MenuRight ? 1 : 0) - (input.MenuLeft ? 1 : 0) + (input.MenuDown ? Cols : 0) - (input.MenuUp ? Cols : 0);
            if (to != _sel) _sel = Math.Clamp(to, 0, n - 1);
            _sel = Math.Clamp(_sel, 0, n - 1);
            if (input.LeftPressed) for (int i = 0; i < n; i++) if (CellAt(i).Contains(input.Mouse)) { if (i == _sel && Now != Page.Mine) yes = true; _sel = i; }
            if (input.LeftPressed && Button.Contains(input.Mouse)) yes = true;
        }
        if (_sel != was)
        {
            (_walk, _said) = (0, 0);
            sound("select", 0.4f);
            return true;
        }
        if (n == 0) return true;
        if (Now == Page.Mine && input.Pressed(Keys.R))
        {
            // Another name out of the hat.
            if (MySteed is { } h) h.Name = Steeds.NameFor(_s);
            else if (MyPet is { } q) q.Name = Pets.NameFor(_s, q.Def.Kind);
            sound("select", 0.6f);
        }
        else if (MySteed is { Barding: not null } d && input.Pressed(Keys.C))
        {
            if (Steeds.Undress(_s, d)) sound("saddle", 0.6f);
            else { Say("There's no room for it in your bag.", bad: true); sound("fail", 0.4f); }
        }
        else if (yes) Take(sound);
        return true;
    }

    void Take(Action<string, float> sound)
    {
        void No(string why) { Say(why, bad: true); sound("fail", 0.5f); }
        switch (Now)
        {
            case Page.Horses:
                var coat = Steeds.Coats[_sel];
                if (_s.Steeds.Count >= Steeds.Most) No($"You've {Steeds.Most} horses. That's a herd already.");
                else if (Steeds.Buy(_s, coat) is { } horse)
                {
                    Say($"This is {horse.Name}. Press Alt out of doors, and {horse.Name} comes.");
                    _joy = 1.6f;
                    sound("coin", 0.6f);
                    sound("neigh", 0.6f);
                }
                else No("There isn't as much in the purse.");
                break;
            case Page.Armour:
                var b = Steeds.Bardings[_sel];
                if (!_s.IsCreative && _s.Gold < b.Price) { No("There isn't as much in the purse."); break; }
                if (_s.Inventory.Add(b.Id, 1) > 0) { No("There's no room for it in your bag."); break; }
                if (!_s.IsCreative) _s.Gold -= b.Price;
                sound("coin", 0.6f);
                if (Steeds.Now(_s) is { } wears && Steeds.Dress(_s, wears, b.Id)) { Say($"It fits. {wears.Name} is wearing it."); _joy = 1; sound("saddle", 0.6f); }
                else Say("It's in your bag, for when you have a horse.");
                break;
            case Page.Cats or Page.Dogs:
                var breed = Breeds[_sel];
                if (_s.Pets.Count >= Pets.Most) No($"You've {Pets.Most} of them. The house is full.");
                else if (Pets.Buy(_s, breed) is { } pet)
                {
                    Say(pet.Along ? $"This is {pet.Name}, and {pet.Name} is coming along." : $"This is {pet.Name}, and has gone ahead home.");
                    _joy = 1.6f;
                    sound("coin", 0.6f);
                    sound(breed.Kind == PetKind.Cat ? "meow" : "woof", 0.6f);
                }
                else No("There isn't as much in the purse.");
                break;
            default:
                if (MySteed is { } mine) { _s.SteedNow = mine.Id; Say($"{mine.Name} comes when you whistle."); sound("neigh", 0.5f); _joy = 1; }
                else if (MyPet is { } p)
                {
                    if (!Pets.Ask(_s, p, !p.Along)) { No($"There are {Pets.MostAlong} at your heels already."); break; }
                    Say(p.Along ? $"{p.Name} is coming along." : $"{p.Name} is staying at home, round the door.");
                    sound(p.Def.Kind == PetKind.Cat ? "meow" : "woof", 0.5f);
                    _joy = 1;
                }
                break;
        }
    }

    public void Draw(SpriteBatch sb, float time)
    {
        if (DevSheet is { } dev) { DrawSheet(sb, dev.What, dev.Frame); return; }
        var f = Gfx.Font;
        float e = 1 - MathF.Pow(1 - _t, 3);
        Ui.Dim(sb, 0.5f * e);
        var box = Box;
        sb.Panel(box);
        Ui.Banner(sb, box.Center.X, box.Y - 6, _shop ? Stables.Name : "Your animals");
        if (_shop)
            for (int i = 0; i < Names.Length; i++)
            {
                var tab = TabAt(i);
                bool on = i == (int)Now;
                sb.Fill(tab, on ? Hex(0xFBF3DE) : Hex(0x9A6E44));
                sb.Border(tab, on ? Hex(0xD9A441) : Hex(0x5E3A20));
                f.DrawCentered(sb, Names[i], new Vector2(tab.Center.X, tab.Y + 3), on ? Gfx.TextDark : Hex(0xFBE9C8));
            }
        string gold = $"{_s.Gold:N0}g";
        f.Draw(sb, gold, new Vector2(box.Right - 14 - f.Measure(gold), box.Y + 18), Hex(0x7A4E12));
        sb.Draw(Sprites.Coin, new Vector2(box.Right - 18 - f.Measure(gold) - Sprites.Coin.Width, box.Y + 18), Color.White);

        int n = Count;
        for (int i = 0; i < n; i++) DrawCell(sb, i, time);
        if (n == 0) f.DrawCentered(sb, "Nobody yet. The horse stand has horses,", new Vector2(box.X + 12 + 5 * Cell / 2, box.Y + 96), Ui.Muted);
        if (n == 0) f.DrawCentered(sb, "kittens and puppies, in the villages.", new Vector2(box.X + 12 + 5 * Cell / 2, box.Y + 108), Ui.Muted);
        DrawStage(sb, time, n > 0);
        if (n > 0) DrawWords(sb);
        int y = box.Bottom + 4;
        if (Now == Page.Mine)
        {
            if (MySteed is { Barding: not null }) Ui.Hints(sb, box.Right - 4, y, ("Enter", "whistle for this one"), ("C", "armour off"), ("R", "another name"), ("Esc", "close"));
            else Ui.Hints(sb, box.Right - 4, y, ("Enter", MySteed != null ? "whistle for this one" : "come along, or stay"), ("R", "another name"), ("Esc", "close"));
        }
        else Ui.Hints(sb, box.Right - 4, y, ("Arrows", "look"), ("Enter", "buy"), ("Q E", "pages"), ("Esc", "close"));
    }

    void DrawCell(SpriteBatch sb, int i, float time)
    {
        var r = CellAt(i);
        bool on = i == _sel;
        sb.Fill(r, on ? Hex(0xFFF0C4) : Hex(0xE4D2A8));
        void Head(string coat, string? barding) => sb.Draw(Sprites.SteedSheet(coat, barding), new Vector2(r.Center.X - 17, r.Y + 3), new Rectangle(24, 4, 34, 35), Color.White);
        void Small(string breed) => sb.Draw(Sprites.PetSheet(breed), new Rectangle(r.X, r.Y + 1, 40, 40), Sprites.PetFace(breed), Color.White);
        switch (Now)
        {
            case Page.Horses: Head(Steeds.Coats[i].Id, null); break;
            case Page.Armour: sb.Draw(Sprites.Icon(Steeds.Bardings[i].Id), new Rectangle(r.Center.X - 16, r.Y + 4, 32, 32), Color.White); break;
            case Page.Cats or Page.Dogs: Small(Breeds[i].Id); break;
            default:
                if (i < _s.Steeds.Count)
                {
                    var h = _s.Steeds[i];
                    Head(h.Coat, h.Barding);
                    if (Steeds.Now(_s) == h) sb.Draw(Sprites.Icon("lucky_horseshoe"), new Vector2(r.Right - 14, r.Y - 2), null, Color.White, 0, Vector2.Zero, 0.75f, SpriteEffects.None, 0);
                }
                else
                {
                    var p = _s.Pets[i - _s.Steeds.Count];
                    Small(p.Breed);
                    if (p.Along) sb.Fill(new Rectangle(r.Right - 7, r.Y + 3, 4, 4), Hex(0x5AA84A));
                }
                break;
        }
        sb.Border(r, on ? Hex(0xC8372C) : Hex(0xBFA070));
    }

    void DrawStage(SpriteBatch sb, float time, bool any)
    {
        var r = Stage;
        sb.Fill(r, Hex(0xBFD8E8));
        if (_field?.Tex is { } tex) sb.Draw(tex, new Vector2(r.X, r.Y), Color.White);
        if (any)
        {
            var feet = new Vector2(r.X + r.Width / 2, r.Bottom - 12);
            float hop = _joy > 0 ? MathF.Abs(MathF.Sin(_joy * 7)) * 5 : 0;
            bool walks = _walk % 9 > 3.2f && _walk % 9 < 7;
            if (Horse() is { } h)
            {
                int f = _joy > 0 ? Sprites.SteedRun + (int)(time * 9) % Sprites.SteedRuns : walks ? Sprites.SteedWalk + (int)(time * 9) % Sprites.SteedWalks : _walk % 9 > 8 ? Sprites.SteedSwish : 0;
                HorseActor.DrawAt(sb, Sprites.SteedSheet(h.Coat, h.Barding), f, feet - new Vector2(4, hop), left: false, scale: 2);
            }
            else if ((Now == Page.Mine ? MyPet?.Breed : Breeds[_sel].Id) is { } breed)
            {
                bool over = (int)(time * (_joy > 0 ? 9 : 2)) % 2 == 1;
                int f = walks ? Sprites.PetWalk + (int)(time * 7) % 4 : _walk % 9 > 7.4f ? over ? 1 : 0 : Sprites.PetSit + (over ? 1 : 0);
                sb.Draw(Gfx.Glow, new Rectangle((int)feet.X - 36, (int)feet.Y - 8, 72, 16), Color.Black * 0.3f);
                sb.Draw(Sprites.PetSheet(breed), feet - new Vector2(0, hop), Sprites.PetFrame(f), Color.White, 0, new Vector2(16, Sprites.PetGround), 3, SpriteEffects.None, 0);
            }
        }
        sb.Border(r, Hex(0x5E3A20));
        sb.Border(new Rectangle(r.X - 1, r.Y - 1, r.Width + 2, r.Height + 2), Hex(0xC79058));

        // An armour is tried on whichever horse one has, or on a brown one.
        (string Coat, string? Barding)? Horse() => Now switch
        {
            Page.Horses => (Steeds.Coats[_sel].Id, null),
            Page.Armour => (Steeds.Now(_s)?.Coat ?? "bay", Steeds.Bardings[_sel].Id),
            Page.Mine when MySteed is { } own => (own.Coat, own.Barding),
            _ => null,
        };
    }

    void DrawWords(SpriteBatch sb)
    {
        var f = Gfx.Font;
        var r = Stage;
        string name, about, price = "", button;
        bool can = true;
        switch (Now)
        {
            case Page.Horses:
                var c = Steeds.Coats[_sel];
                (name, about, price, button, can) = (c.Name, c.About, $"{c.Price:N0}g", "Buy", _s.IsCreative || _s.Gold >= c.Price);
                break;
            case Page.Armour:
                var b = Steeds.Bardings[_sel];
                (name, about, price, button, can) = (b.Name, $"{b.About} Keeps off {b.Guard}% of a blow, and hits for {b.Ram} at a gallop.", $"{b.Price:N0}g", "Buy", _s.IsCreative || _s.Gold >= b.Price);
                break;
            case Page.Cats or Page.Dogs:
                var p = Breeds[_sel];
                (name, about, price, button, can) = (p.Name, p.About, $"{p.Price:N0}g", "Take home", _s.IsCreative || _s.Gold >= p.Price);
                break;
            default:
                if (MySteed is { } h) (name, about, button) = (h.Name, $"{h.Def.Name}{(h.Wears is { } on ? $", in {on.Name}" : "")}. {(Steeds.Now(_s) == h ? "Comes when you press Alt." : "Out with the herd.")}", "Whistle for this one");
                else if (MyPet is { } m) (name, about, button) = (m.Name, $"{m.Def.Name}, {m.Hearts} {(m.Hearts == 1 ? "heart" : "hearts")}. {(m.Along ? "Comes along with you." : "Stays round the house.")}", m.Along ? "Stay at home" : "Come along");
                else return;
                break;
        }
        int px = Lettering.Fit(name, StageW - 60, 17);
        Lettering.Draw(sb, name, new Vector2(r.X, r.Bottom + 20), px, Lettering.Brown);
        if (price.Length > 0) f.Draw(sb, price, new Vector2(r.Right - f.Measure(price), r.Bottom + 10), can ? Hex(0x4E7A2C) : Hex(0xB03A2E));
        string text = _said > 0 ? _word : about;
        int y = r.Bottom + 27;
        foreach (string line in f.Wrap(text, StageW).Take(4))
        {
            f.Draw(sb, line, new Vector2(r.X, y), _said > 0 ? _bad ? Hex(0xB03A2E) : Hex(0x3E7A2C) : Hex(0x6E4E34));
            y += 10;
        }
        var q = Button;
        sb.Fill(q, can ? Hex(0x6E9A3E) : Hex(0xA89878));
        sb.Border(q, can ? Hex(0x3E5E20) : Hex(0x7A6A50));
        sb.Fill(new Rectangle(q.X + 1, q.Y + 1, q.Width - 2, 1), Color.White * 0.35f);
        f.DrawCentered(sb, button, new Vector2(q.Center.X, q.Y + 5), Hex(0xFFF8E4));
    }

    /// <summary>A corner of the meadow to stand in: hills, a fence, grass, and the season on all of it.</summary>
    static Canvas PaintField(int season)
    {
        var c = new Canvas(StageW, StageH);
        (uint Sky, uint Low, uint Far, uint Near, uint Grass, uint Tip) t = season switch
        {
            0 => (0x7CC0E8, 0xE4F2EC, 0x8FBF9A, 0x74AE62, 0x6CAE4A, 0x9CD064),
            1 => (0x58B0EC, 0xF6EBC8, 0x86B48C, 0x7CA64C, 0x82A83E, 0xBCCB58),
            2 => (0x8CB4D8, 0xFBDDB0, 0xC08A5C, 0xB8793C, 0xA88A40, 0xD6AC54),
            _ => (0x9CC0E0, 0xF2F4FA, 0xB4C8DC, 0xD0DEEC, 0xE4EEF6, 0xFFFFFF),
        };
        for (int y = 0; y < StageH; y++)
            for (int x = 0; x < StageW; x++)
            {
                float down = y / 62f;
                int step = (int)((down + (x + y) % 2 * 0.06f) * 9);
                var k = Hex(t.Sky).Mix(Hex(t.Low), Math.Clamp(step / 9f, 0, 1));
                float cloud = Noise.Smooth(x * 0.035f + 4, y * 0.1f, 5);
                if (y < 46 && cloud > 0.62f) k = k.Mix(Color.White, cloud > 0.7f ? 0.85f : 0.45f);
                float far = 48 - Noise.Smooth(x * 0.03f, 1, 6) * 22, near = 62 - Noise.Smooth(x * 0.022f, 2, 7) * 18;
                if (y > far) k = Hex(t.Far).Mix(Hex(t.Low), 0.25f - (y - far) * 0.01f);
                if (y > near) k = Noise.Hash(x / 2, y / 2, 8) < 0.2f ? Hex(t.Near).Mul(0.88f) : Hex(t.Near);
                if (y > 66)
                {
                    float n = Noise.Smooth(x * 0.16f, y * 0.3f, 9);
                    k = Hex(t.Grass).Mix(Hex(t.Tip), (n > 0.62f ? 0.5f : n > 0.45f ? 0.2f : 0) + (y - 66) * 0.002f);
                    if (Noise.Hash(x, y / 3, 10) < 0.05f) k = Hex(t.Grass).Mul(0.78f);
                    if (season < 2 && Noise.Hash(x, y, 11) < 0.006f) k = Noise.Hash(x, y, 12) < 0.5f ? Hex(0xFFF4F0) : Hex(0xF6C846);
                }
                c.Set(x, y, k);
            }
        // Two rows of trees on the hill, and the fence.
        for (int i = 0; i < 15; i++)
        {
            int x = (int)(Noise.Hash(i, 1, 13) * StageW), y = 60 - (int)(Noise.Hash(i, 2, 13) * 6);
            var leaf = Hex(t.Near).Mul(0.66f + Noise.Hash(i, 3, 13) * 0.16f);
            c.Ball(x, y - 4, 4.5f, 5.5f, leaf.Mix(Hex(t.Tip), 0.35f), leaf, leaf.Mul(0.75f));
            c.VLine(x, y + 1, y + 4, Hex(0x5A3E2A));
        }
        for (int x = 0; x < StageW; x++)
            foreach (int y in new[] { 63, 69 })
            {
                c.Set(x, y, Hex(0xC79A64));
                c.Set(x, y + 1, Hex(0x8A5F38));
            }
        for (int x = 6; x < StageW; x += 23)
        {
            c.Rect(x, 58, 4, 18, Hex(0xA8764A));
            c.VLine(x, 58, 75, Hex(0xD0A06C));
            c.VLine(x + 3, 58, 75, Hex(0x74492C));
        }
        return c;
    }
}
