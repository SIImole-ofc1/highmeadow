using System.Diagnostics;
using Highmeadow.Art.Scenery;
using Highmeadow.Core;
using Highmeadow.Play;
using Highmeadow.Scenes;
using Microsoft.Xna.Framework.Input;

namespace Highmeadow;

/// <summary>
/// The way a player goes, by itself and with nothing left out, unlike the other test runs, which skip the loading and
/// never save: the start of the game, the title, Continue, the loading screen, a morning on the farm, bed, the morning
/// page, the next day and out again. It presses the keys itself and leaves a picture of every stop in a folder.
///   HIGHMEADOW_DIR=TEST_FOLDER Highmeadow --walk PICTURES_FOLDER[:menu|:days]
/// (menu: only the title and the pictures behind it; days: all the rest; the two can run at the same time.)
/// It wants a game folder of its own (HIGHMEADOW_DIR), so nobody's real worlds and settings are touched.
/// </summary>
public sealed class Walkthrough
{
    readonly HighmeadowGame _g;
    readonly string _to;
    readonly IEnumerator<float> _steps;
    readonly Stopwatch _clock = Stopwatch.StartNew();
    float _wait;
    int _shots, _fails;
    readonly bool _menu = true, _days = true;

    public Walkthrough(HighmeadowGame g, string to)
    {
        if (to.EndsWith(":menu")) (to, _days) = (to[..^5], false);
        else if (to.EndsWith(":days")) (to, _menu) = (to[..^5], false);
        (_g, _to) = (g, to);
        if (Environment.GetEnvironmentVariable("HIGHMEADOW_DIR") is not { Length: > 0 }) throw new InvalidOperationException("--walk needs HIGHMEADOW_DIR set to a test folder.");
        Directory.CreateDirectory(to);
        if (Worlds.List().Count == 0)
        {
            var s = GameState.NewGame(7, "Walk", new Appearance(), new WorldRules());
            Worlds.Save(s, Worlds.NewId("Walk"));
        }
        _steps = Steps().GetEnumerator();
    }

    public void Update(float dt)
    {
        _g.Input.Script = Array.Empty<Keys>();
        if ((_wait -= dt) > 0) return;
        if (_steps.MoveNext()) { _wait = _steps.Current; return; }
        Console.WriteLine($"walk: done after {_clock.Elapsed.TotalSeconds:0.0} s, problems {_fails}");
        _g.Exit();
    }

    /// <summary>Where the pointer is, if it's in the window at all.</summary>
    public System.Numerics.Vector2? PointAt { get; private set; }

    void Check(bool ok, string what)
    {
        Console.WriteLine($"walk: {(ok ? "ok  " : "FAIL")} {_clock.Elapsed.TotalSeconds,5:0.0} s  {what}");
        if (!ok) _fails++;
    }

    void Picture(string name) => _g.SaveNext = Path.Combine(_to, $"{++_shots:00}_{name}.png");

    /// <summary>Waits for something, pressing a key now and then if there's one to press.</summary>
    IEnumerable<float> Until(Func<bool> there, string what, float most = 20, Keys? press = null)
    {
        for (float t = 0; t < most && !there(); t += 0.05f)
        {
            if (press is { } k && (int)(t / 0.05f) % 12 == 11) _g.Input.Script = new[] { k };
            yield return 0.05f;
        }
        Check(there(), what);
    }

    /// <summary>What's behind the menu: along the shelf and back, one kept, and then others that change the season on the title.</summary>
    IEnumerable<float> Behind()
    {
        // Another picture behind the menu: along the shelf, back with Esc, then again and kept.
        _g.Input.Script = new[] { Keys.B };
        yield return 1.5f;
        for (int i = 0; i < 2; i++) { _g.Input.Script = new[] { Keys.PageDown }; yield return 0.3f; }
        bool Up() => _g.Now is TitleScene { Painting: false };
        foreach (var x in Until(Up, "the chosen picture is up behind the shelf", 6)) yield return x;
        yield return 1.2f;
        Picture("shelf");
        yield return 0.3f;
        Check(Settings.Current.TitlePicture == TitlePictures.Key(10), $"the shelf shows its tenth picture ({Settings.Current.TitlePicture})");
        _g.Input.Script = new[] { Keys.Escape };
        yield return 3f;
        Check(Settings.Current.TitlePicture == "", "Esc puts the valley back");
        _g.Input.Script = new[] { Keys.B };
        yield return 1f;
        _g.Input.Script = new[] { Keys.Left };
        yield return 0.1f;
        foreach (var x in Until(Up, "and the next one, too", 6)) yield return x;
        yield return 0.6f;
        _g.Input.Script = new[] { Keys.Enter };
        yield return 4f;
        Check(Settings.Current.TitlePicture == TitlePictures.Key(TitlePictures.Count - 1), $"Enter keeps the one before the first, the last ({Settings.Current.TitlePicture})");
        Picture("title_with_a_picture");
        yield return 0.3f;
        // Pictures of other seasons, kept with the space bar before they're painted, with the pointer over the boards all
        // the while: the menu comes down first, and then what's behind it changes, and what grows on the boards with it.
        for (int round = 0; round < 3; round++)
        {
            _g.Input.Script = new[] { Keys.B };
            yield return 0.6f;
            var season = ((TitleScene)_g.Now!).Season;
            for (int i = 0; i < TitlePictures.Count; i++)
            {
                _g.Input.Script = new[] { round == 1 ? Keys.Left : Keys.Right };
                yield return 0.08f;
                if (TitlePictures.Which(Settings.Current.TitlePicture) is >= 0 and var w && !Scenery.All[w].Seasons.Contains(season)) break;
            }
            string kept = Settings.Current.TitlePicture;
            _g.Input.Script = new[] { Keys.Space };
            for (float t = 0; t < 5; t += 0.02f)
            {
                PointAt = new(HighmeadowGame.ViewW * 0.218f + 60 * MathF.Sin(t * 3), HighmeadowGame.ViewH * (0.45f + 0.35f * MathF.Sin(t * 1.7f)));
                yield return 0.02f;
            }
            PointAt = null;
            Check(_g.Now is TitleScene { Painting: false } now && now.Season != season && Settings.Current.TitlePicture == kept, $"Space keeps {kept}, and the menu hangs in front of it");
        }
        Picture("title_other_season");
        yield return 0.3f;
    }

    IEnumerable<float> Steps()
    {
        PlayScene? Farm() => _g.Now as PlayScene;
        foreach (var x in Until(() => _g.Now is LoadingScene { Waiting: true }, "the game starts and loads")) yield return x;
        yield return 0.8f;
        Picture("start");
        yield return 0.3f;
        foreach (var x in Until(() => _g.Now is TitleScene, "a key goes on to the title", press: Keys.Space)) yield return x;
        yield return 3.5f;
        Picture("title");
        yield return 0.3f;
        if (_menu) foreach (var x in Behind()) yield return x;
        if (!_days) yield break;
        foreach (var x in Until(() => _g.Now is LoadingScene, "Continue opens the world", press: Keys.Enter)) yield return x;
        yield return 0.5f;
        Picture("way_in");
        foreach (var x in Until(() => _g.Now is LoadingScene { Waiting: true }, "its loading screen is ready")) yield return x;
        Picture("way_in_ready");
        yield return 0.5f;
        foreach (var x in Until(() => Farm() != null, "a key goes on to the farm", press: Keys.Space)) yield return x;
        yield return 2.5f;
        Picture("farm");
        yield return 0.3f;
        int day = Farm()!.Today;
        Farm()!.TestSleep();
        foreach (var x in Until(() => Farm()!.OnMorningPage, "the night passes")) yield return x;
        yield return 0.12f;
        Picture("page_comes");
        yield return 2.2f;
        Picture("page");
        yield return 0.3f;
        foreach (var x in Until(() => !Farm()!.OnMorningPage, "a key goes on to the new day", press: Keys.Enter)) yield return x;
        yield return 2.5f;
        Check(Farm()!.Today == day + 1, $"it's the next day ({Farm()!.Today})");
        Picture("next_day");
        yield return 0.5f;
        var saved = Worlds.List();
        Check(saved.Count > 0 && saved[0].Day == day + 1, "the new day is saved");
    }
}
