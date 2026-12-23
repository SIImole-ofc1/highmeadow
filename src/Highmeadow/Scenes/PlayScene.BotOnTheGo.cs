using Highmeadow.Core;
using Highmeadow.Play;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Highmeadow.Scenes;

/// <summary>
/// The bot runs up and down a stretch of open grass and eats, drinks and smokes as it goes: the feet never
/// stop for any of it, a jump goes on too, and only the guitar still keeps it in its place.
/// </summary>
public sealed partial class PlayScene
{
    IEnumerable<float> BotOnTheGo()
    {
        if (_s.World.IsInterior) yield break;
        var w = _s.World;
        const int Long = 16;
        bool Open(int x, int y) => w.InBounds(x, y) && !w.IsSolid(x, y) && w.BuildingAt(x, y) == null && w.CropAt(x, y) == null
            && w.GroundAt(x, y) is Ground.Grass or Ground.Path && w.ObjectAt(x, y).Type != ObjType.Placed;
        Point? found = null;
        var from = _player.Tile;
        for (int r = 0; r < 120 && found == null; r++)
            foreach (int x0 in new[] { from.X + r, from.X - r - Long })
                for (int y = from.Y - 6; y <= from.Y + 6 && found == null; y++)
                    if (Enumerable.Range(x0, Long).All(x => Open(x, y) && w.LevelAt(x, y) == w.LevelAt(x0, y))) found = new Point(x0, y);
        BotCheck(found != null, "found a stretch to run along");
        if (found is not { } start) yield break;
        var saved = Enumerable.Range(start.X, Long).Select(x => (X: x, Was: w.ObjectAt(x, start.Y))).ToList();
        foreach (var (x, _) in saved) w.ObjectAt(x, start.Y) = default;
        var clock = _s.Clock.Minutes;
        _s.Clock.Minutes = 11 * 60;

        void Off()
        {
            _player.PlaceAt(start.X + 1, start.Y, 3);
            SnapCamera();
            _s.Energy = _s.MaxEnergy * 0.4f;
            _botMove = new Vector2(1, 0);
        }

        // A loaf on the run: the hand's at the mouth, the legs step on, and it doesn't cost a stride.
        _s.Inventory.Add("bread", 2);
        BotSelect("bread");
        int loaves = _s.Inventory.Count("bread");
        Off();
        yield return 0.4f;
        float x1 = _player.Pos.X, energy = _s.Energy;
        yield return 0.4f;
        float plain = _player.Pos.X - x1;
        x1 = _player.Pos.X;
        foreach (var x in BotPress(Keys.C)) yield return x;
        BotPicture("eating_on_the_run");
        yield return 0.32f;
        float eating = _player.Pos.X - x1;
        BotCheck(_player.Mouth == Emote.Eat && _player.Moving && _player.Dir == 3 && _s.Inventory.Count("bread") == loaves - 1 && _s.Energy > energy,
            $"ate a loaf on the run ({_player.Mouth}, {energy:0} -> {_s.Energy:0} energy)");
        BotCheck(plain > 20 && eating > plain * 0.85f, $"without a stop: {eating:0} pixels with the mouth full, {plain:0} without");
        yield return 0.7f;
        BotCheck(_player.Mouth == Emote.None, "and it was gone in a moment");

        // A beer, and a jump with the mug at the lips.
        _s.Inventory.Add("beer", 1);
        BotSelect("beer");
        Off();
        yield return 0.2f;
        foreach (var x in BotPress(Keys.C)) yield return x;
        yield return 0.4f;
        x1 = _player.Pos.X;
        _botJump = true;
        yield return 0.12f;
        BotPicture("drinking_in_the_air");
        BotCheck(_player.Mouth == Emote.Drink && _player.InAir, "jumped with the mug at the lips");
        yield return 0.4f;
        BotCheck(_player.Mouth == Emote.Drink && _player.Pos.X - x1 > 25, $"and drank up on the way ({_player.Pos.X - x1:0} pixels on)");
        _player.Tipsy = 0;

        // A cigarette: a drag, and the smoke let out behind.
        _s.Inventory.Add("cigarette", 1);
        BotSelect("cigarette");
        Off();
        yield return 0.2f;
        foreach (var x in BotPress(Keys.C)) yield return x;
        BotCheck(_player.Smoking > 0 && _player.Mouth == Emote.Puff && _player.Moving, "lit a cigarette without slowing down");
        x1 = _player.Pos.X;
        yield return 1.1f;
        BotPicture("smoking_on_the_run");
        BotCheck(_player.SinceDrag < 0.5f && _player.Pos.X - x1 > 60, $"and blew out the smoke {_player.Pos.X - x1:0} pixels further on");
        // The next drag comes by itself, with the feet still going and an axe in the hand.
        if (BotSelect("axe"))
        {
            _player.SinceDrag = 7.5f;
            Off();
            yield return 0.4f;
            BotCheck(_player.Mouth == Emote.Puff && _player.Moving && _player.Carrying == "axe", "the next drag came by itself, with an axe in the hand");
        }
        _player.Smoking = 0;

        // A blow with the mouth full: the hand's wanted for the sword, and the food's down already.
        if (BotSelect("bread") && _s.Inventory.Slots.FirstOrDefault(st => st != null && ItemDb.Get(st.Id).Kind == ItemKind.Weapon) is { } blade)
        {
            foreach (var x in BotPress(Keys.C)) yield return x;
            bool full = _player.Mouth == Emote.Eat;
            BotSelect(blade.Id);
            yield return 0.4f;   // (the breather between one use and the next)
            foreach (var x in BotPress(Keys.C)) yield return x;
            BotCheck(full && _player.Mouth == Emote.None, "a blow of the sword comes before the last bite");
        }

        // The guitar still keeps the farmer where they are.
        _botMove = null;
        yield return 0.4f;
        _s.Inventory.Add("guitar", 1);
        BotSelect("guitar");
        foreach (var x in BotPress(Keys.C)) yield return x;
        x1 = _player.Pos.X;
        _botMove = new Vector2(-1, 0);
        yield return 0.4f;
        BotCheck(_player.Rooted && Math.Abs(_player.Pos.X - x1) < 1, "a song on the guitar still wants both feet on the ground");
        _botMove = null;
        foreach (var x in BotPress(Keys.E)) yield return x;
        yield return 0.4f;

        _s.Inventory.Remove("guitar", 1);
        foreach (var (x, was) in saved) w.ObjectAt(x, start.Y) = was;
        _s.Clock.Minutes = clock;
        _s.Energy = _s.MaxEnergy;
        _player.PlaceAt(from.X, from.Y, 0);
        SnapCamera();
        yield return 0.2f;
    }
}
