using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Play;

/// <summary>
/// Fishing: bait the hook and cast, wait while the bobber rides the water, and don't be fooled by a
/// nibble: strike only when it's pulled right under. Strike in time and it's a HIT!, and the fight is on:
/// keep the fish inside the green bar (hold the use button to lift it) until the catch meter fills, and it
/// comes flying out of the water. Strike too soon, or too late, and the bait is gone.
/// </summary>
public sealed class FishingGame
{
    public enum Stage { Off, Casting, Waiting, Bite, Hooked, Reeling, Landing }

    const float BarHeight = 120;
    /// <summary>How long a real bite lasts before the fish lets go.</summary>
    public const float BiteWindow = 0.75f;
    /// <summary>The HIT! moment, before the fight begins; and the fish's flight out of the water.</summary>
    const float HookTime = 0.45f, LandTime = 0.7f;

    public Stage State { get; private set; }
    public Vector2 Bobber { get; private set; }
    Vector2 _from;
    float _t, _wait;
    FishDef? _fish;
    readonly Random _rng = new();

    /// <summary>When the fish nibbles before it bites (seconds into the wait), and how much of a nibble is left.</summary>
    readonly List<float> _nibbles = new();
    float _nibble;
    /// <summary>Seconds since the strike, for the HIT! that pops up over the water (below zero: none).</summary>
    float _hitT = -1;

    // The reeling game: positions are 0 (bottom) .. 1 (top).
    float _fishPos = 0.5f, _fishTarget = 0.5f, _fishVel;
    float _zonePos = 0.3f, _zoneVel;
    float _progress;
    float _zoneSize;

    public bool Active => State != Stage.Off;
    /// <summary>The fish on the line (or last on it).</summary>
    public FishDef? Fish => _fish;
    /// <summary>What's on the hook.</summary>
    public string BaitId { get; private set; } = "";
    /// <summary>How far the rod is bent toward the water, in degrees: a twitch for a nibble, bowed right over in the fight.</summary>
    public float Bend { get; private set; }
    /// <summary>Drops of water to throw up at the bobber this update, for the scene's splashes.</summary>
    public int Splash { get; private set; }
    /// <summary>Is a fish fighting on the line?</summary>
    public bool Fighting => State is Stage.Hooked or Stage.Reeling;

    /// <summary>How good the rod is: with the silver one (1) bites come a quarter sooner and the green bar is a quarter longer, with the gold one (2) it's four tenths.</summary>
    public int Rod { get; private set; }
    public bool Fine => Rod > 0;
    float Better => Rod >= 2 ? 0.4f : Rod == 1 ? 0.25f : 0;

    /// <summary>What lives where the line is (a pond of the farmer's own): asked when the wait begins and when something bites. None: whatever the season sends.</summary>
    Func<FishDef?>? _kept;

    public void Cast(Vector2 rodTip, Vector2 water, string bait, int rod = 0, Func<FishDef?>? kept = null)
    {
        _kept = kept;
        Rod = rod;
        State = Stage.Casting;
        _from = rodTip;
        Bobber = water;
        BaitId = bait;
        _t = 0;
        _hitT = -1;
        _nibble = 0;
        _nibbles.Clear();
    }

    public void Cancel() => State = Stage.Off;

    /// <summary>For self-play: whatever's on the hook comes in without a struggle.</summary>
    public bool DevSure;

    /// <summary>For a screenshot: holds the catch still where it is.</summary>
    public bool DevFrozen;

    /// <summary>For a screenshot: jumps straight to a stage of the catch, with this fish on the line.</summary>
    public void DevStage(Stage stage, FishDef fish, float t)
    {
        State = stage;
        _fish = fish;
        _t = t;
        _progress = 0.6f;
        _fishPos = 0.62f;
        _zonePos = 0.45f;
        _zoneSize = 0.24f;
        _hitT = stage == Stage.Hooked ? t : stage == Stage.Reeling ? 0.5f : -1;
        if (stage == Stage.Waiting) { _wait = 99; _nibble = 0.3f; }
    }

    /// <summary>
    /// Runs the fishing. Returns a fish the moment one is landed (it then flies out of the water for a
    /// moment more), and reports what happened through say.
    /// </summary>
    public FishDef? Update(float dt, bool useHeld, bool usePressed, GameState s, Action<string, float> sound, Action<string> say)
    {
        if (DevFrozen) return null;
        _t += dt;
        Splash = 0;
        if (_hitT >= 0) _hitT = _hitT > 1.4f ? -1 : _hitT + dt;
        _nibble = Math.Max(0, _nibble - dt);
        float bend = 0;
        switch (State)
        {
            case Stage.Casting:
                if (_t >= 0.45f)
                {
                    State = Stage.Waiting;
                    _wait = 2.5f + (float)_rng.NextDouble() * (s.Weather == Weather.Rain ? 4f : 7f);
                    if (s.Has("quick_bite")) _wait *= 0.5f;   // the Quick Bite perk: bites come twice as soon
                    _wait *= 1 - Math.Min(0.6f, s.Bonus(Boost.FishBite));
                    _wait *= 1 - Bait.Lure(BaitId);
                    _wait *= 1 - Better;
                    if (_kept?.Invoke() != null) _wait *= 0.55f;              // (fed every day, and not at all shy)
                    // A nibble or two first, to catch out the hasty.
                    int n = _rng.Next(3);
                    for (int i = 0; i < n && _wait > 1.6f; i++) _nibbles.Add(0.6f + (float)_rng.NextDouble() * (_wait - 1.2f));
                    _nibbles.Sort();
                    _t = 0;
                    sound("plop", 0.6f);
                    Splash = 5;
                }
                break;
            case Stage.Waiting:
                if (_nibbles.Count > 0 && _t >= _nibbles[0])
                {
                    _nibbles.RemoveAt(0);
                    _nibble = 0.3f;
                    sound("nibble", 0.7f);
                    Splash = 1;
                }
                if (usePressed && _t > 0.3f)
                {
                    say(_nibble > 0 ? "Too soon! It was only nibbling, and it's made off with the bait." : "Reeled in too early. The bait's gone.");
                    sound("fail", 0.4f);
                    State = Stage.Off;
                    break;
                }
                bend = _nibble > 0 ? 7 * (_nibble / 0.3f) : MathF.Sin(_t * 3) * 1.2f;
                if (_t >= _wait)
                {
                    State = Stage.Bite;
                    _t = 0;
                    _fish = _kept?.Invoke() ?? FishDb.Pick(_rng, s.Clock.Season, s.Clock.Minutes / 60f, s.Weather, Bait.Luck(BaitId));
                    sound("bite", 0.9f);
                    Splash = 4;
                }
                break;
            case Stage.Bite:
                bend = 14 + MathF.Sin(_t * 40) * 3;
                if (usePressed)
                {
                    State = Stage.Hooked;
                    _hitT = 0;
                    _progress = 0.3f;
                    _fishPos = 0.5f;
                    _fishTarget = 0.5f;
                    _fishVel = 0;
                    _zonePos = 0.35f;
                    _zoneVel = 0;
                    _zoneSize = Math.Min(0.6f, Math.Max(0.13f, 0.3f - _fish!.Difficulty * 0.17f) * (1 + s.Bonus(Boost.FishZone)) * (1 + Better));
                    _t = 0;
                    sound("fishhit", 1f);
                    Splash = 10;
                }
                else if (_t > BiteWindow)
                {
                    say("It got away... and took the bait with it.");
                    State = Stage.Off;
                }
                break;
            case Stage.Hooked:
                bend = 24 + MathF.Sin(_t * 50) * 3;
                if (_rng.NextDouble() < dt * 12) Splash = 2;
                if (_t >= HookTime)
                {
                    State = Stage.Reeling;
                    _t = 0;
                    sound("reel", 0.7f);
                }
                break;
            case Stage.Reeling:
            {
                var caught = UpdateReel(dt, useHeld, sound, say);
                bend = 12 + Math.Min(14, MathF.Abs(_fishVel) * 18) + MathF.Sin(_t * 33) * 2;
                if (_rng.NextDouble() < dt * (3 + _fish!.Difficulty * 6)) Splash = 2 + _rng.Next(3);
                if (caught != null)
                {
                    State = Stage.Landing;
                    _t = 0;
                    Splash = 14;
                    sound("splashbig", 0.9f);
                    return caught;
                }
                break;
            }
            case Stage.Landing:
                // The rod whips up as the fish comes flying out.
                bend = -14 * (1 - _t / LandTime);
                if (_t >= LandTime) State = Stage.Off;
                break;
        }
        Bend = bend;
        return null;
    }

    FishDef? UpdateReel(float dt, bool lift, Action<string, float> sound, Action<string> say)
    {
        var fish = _fish!;
        // The fish darts about; harder fish dart more often and further.
        if (_rng.NextDouble() < dt * (1.0f + fish.Difficulty * 3f))
            _fishTarget = Math.Clamp(_fishPos + ((float)_rng.NextDouble() - 0.5f) * (0.45f + fish.Difficulty * 1.1f), 0.05f, 0.95f);
        _fishVel += (_fishTarget - _fishPos) * dt * (7 + fish.Difficulty * 16);
        _fishVel *= MathF.Pow(0.08f, dt);
        _fishPos = Math.Clamp(_fishPos + _fishVel * dt, 0, 1);

        // The green zone floats up while the button is held and sinks when it's let go.
        _zoneVel += (lift ? 2.6f : -2.3f) * dt;
        _zoneVel = Math.Clamp(_zoneVel, -1.2f, 1.2f);
        _zonePos += _zoneVel * dt;
        if (_zonePos < 0) { _zonePos = 0; _zoneVel = Math.Max(0, _zoneVel) * -0.3f; }
        if (_zonePos > 1 - _zoneSize) { _zonePos = 1 - _zoneSize; _zoneVel = Math.Min(0, _zoneVel) * -0.3f; }

        bool inside = _fishPos >= _zonePos && _fishPos <= _zonePos + _zoneSize;
        _progress += (DevSure ? 0.6f : inside ? 0.27f : -0.26f - fish.Difficulty * 0.14f) * dt;
        if (_progress >= 1)
        {
            sound("catch", 1);
            return fish;
        }
        if (_progress <= 0)
        {
            State = Stage.Off;
            say($"The {fish.Name.ToLowerInvariant()} slipped off the hook.");
            sound("fail", 0.6f);
        }
        return null;
    }

    /// <summary>The line and bobber, the fish fighting under the water, the HIT!, and the catch flying out.</summary>
    public void DrawWorld(SpriteBatch sb, Vector2 cam, Vector2 rodTip, float time)
    {
        if (State == Stage.Off && _hitT < 0) return;
        var tip = rodTip - cam;
        var bobAt = Bobber - cam;
        if (State == Stage.Landing && _fish != null)
        {
            // Out of the water in a high arc, wriggling, up to the farmer's hands.
            float k = Math.Min(1, _t / LandTime);
            var to = tip + new Vector2(0, 6);
            var p = Vector2.Lerp(bobAt, to, k) - new Vector2(0, MathF.Sin(k * MathF.PI) * 34);
            DrawLine(sb, tip, p, 1);
            float spin = MathF.Sin(time * 30) * 0.5f;
            sb.Draw(Sprites.Icon(_fish.Id), new Vector2(MathF.Round(p.X), MathF.Round(p.Y)), null, Color.White, spin, new Vector2(8, 8), 1, SpriteEffects.None, 0);
            if ((int)(time * 20) % 3 == 0) sb.Fill(MathF.Round(p.X) + 3, MathF.Round(p.Y) + 5, 1, 1, new Color(200, 230, 255));
        }
        else if (State != Stage.Off)
        {
            Vector2 bob;
            if (State == Stage.Casting)
            {
                float k = Math.Min(1, _t / 0.45f);
                bob = Vector2.Lerp(_from, Bobber, k) - cam - new Vector2(0, MathF.Sin(k * MathF.PI) * 24);
            }
            else
            {
                float dip = State switch
                {
                    Stage.Bite => 2.5f + MathF.Sin(time * 30) * 1.5f,
                    Stage.Hooked or Stage.Reeling => 3 + MathF.Sin(time * 18),
                    _ when _nibble > 0 => 1.5f,
                    _ => MathF.Sin(time * 3) * 0.6f,
                };
                bob = bobAt + new Vector2(Fighting ? MathF.Sin(time * 11) * 2 : 0, dip);
            }
            if (Fighting && _fish != null)
            {
                // The fish itself, a dark shape thrashing just under the surface.
                float side = (_fishPos - 0.5f) * 18 + MathF.Sin(time * (9 + _fish.Difficulty * 10)) * (2 + _fish.Difficulty * 3);
                var fishAt = bobAt + new Vector2(side, 3);
                sb.Draw(Gfx.Glow, new Rectangle((int)fishAt.X - 7, (int)fishAt.Y - 2, 14, 5), new Color(10, 24, 40) * 0.55f);
                sb.Fill(MathF.Round(fishAt.X) + (side > 0 ? 5 : -7), MathF.Round(fishAt.Y) - 1, 2, 3, new Color(10, 24, 40) * 0.45f);
                bob = Vector2.Lerp(bob, fishAt, 0.5f);
            }
            DrawLine(sb, tip, bob, State is Stage.Hooked or Stage.Reeling ? 0.6f : State == Stage.Bite ? 3 : 6);
            if (State != Stage.Casting)
            {
                float ring = (time * (Fighting ? 2.4f : 0.8f)) % 1;
                sb.Draw(Gfx.Glow, new Rectangle((int)(bob.X - 4 - ring * 4), (int)(bob.Y - 1), (int)(8 + ring * 8), 3), Color.White * (0.35f * (1 - ring)));
                if (_nibble > 0 || State == Stage.Bite)
                    sb.Draw(Gfx.Glow, new Rectangle((int)bob.X - 9, (int)bob.Y - 2, 18, 4), Color.White * 0.35f);
            }
            if (!Fighting)
            {
                sb.Fill(MathF.Round(bob.X) - 1, MathF.Round(bob.Y) - 2, 3, 2, Hex(0xD9432F));
                sb.Fill(MathF.Round(bob.X) - 1, MathF.Round(bob.Y), 3, 1, Hex(0xF4F8FC));
            }
            if (State == Stage.Bite)
            {
                float pop = MathF.Round(MathF.Sin(time * 20));
                Ui.Font.DrawOutlined(sb, "!", new Vector2(MathF.Round(bob.X) - 1, MathF.Round(bob.Y) - 16 + pop), Hex(0xFFE070), Hex(0x2A1E22));
            }
        }
        if (_hitT >= 0) DrawHit(sb, bobAt, _hitT);
    }

    /// <summary>The line from the rod, sagging a little (or drawn tight), and trembling when a fish pulls.</summary>
    void DrawLine(SpriteBatch sb, Vector2 tip, Vector2 end, float sag)
    {
        for (int i = 0; i <= 14; i++)
        {
            float t = i / 14f;
            var p = Vector2.Lerp(tip, end, t) + new Vector2(0, MathF.Sin(t * MathF.PI) * sag);
            sb.Fill(MathF.Round(p.X), MathF.Round(p.Y), 1, 1, new Color(240, 240, 250) * 0.8f);
        }
    }

    /// <summary>HIT!: slammed down big over the water, shaking, with a burst of lines, then floating up and fading.</summary>
    static void DrawHit(SpriteBatch sb, Vector2 at, float t)
    {
        float fade = t < 1 ? 1 : Math.Max(0, 1 - (t - 1) / 0.4f);
        int scale = t < 0.07f ? 3 : 2;
        const string text = "HIT!";
        int w = Ui.Font.Measure(text) * scale;
        float shake = t < 0.3f ? MathF.Round(MathF.Sin(t * 90) * 1.5f) : 0;
        var pos = new Vector2(MathF.Round(at.X - w / 2f + shake), MathF.Round(at.Y - 30 - Math.Min(t, 1) * 8));
        // Rays bursting out from behind it.
        if (t < 0.45f)
        {
            float k = t / 0.45f;
            var mid = pos + new Vector2(w / 2f, 5 * scale / 2f);
            for (int i = 0; i < 10; i++)
            {
                float a = i * MathHelper.TwoPi / 10 + 0.3f;
                var dir = new Vector2(MathF.Cos(a), MathF.Sin(a) * 0.7f);
                for (int s = 0; s < 4; s++)
                {
                    var p = mid + dir * (w * 0.45f + k * 18 + s * 2);
                    sb.Fill(MathF.Round(p.X), MathF.Round(p.Y), 1, 1, Hex(0xFFE070) * (1 - k));
                }
            }
        }
        Ui.Font.DrawOutlined(sb, text, pos + new Vector2(1, 1), Hex(0x8A1E1E) * fade, Hex(0x2A1E22) * fade, scale);
        Ui.Font.DrawOutlined(sb, text, pos, (t < 0.1f ? Color.White : Hex(0xFFD23A)) * fade, Hex(0x2A1E22) * fade, scale);
    }

    /// <summary>The reeling meter, beside the farmer on screen.</summary>
    public void DrawMeter(SpriteBatch sb, Vector2 farmerScreen, float time)
    {
        if (!Fighting || _fish == null) return;
        int x = (int)farmerScreen.X + 22, y = (int)(farmerScreen.Y - BarHeight / 2 - 20);
        x = Math.Clamp(x, 4, HighmeadowGame.ViewW - 40);
        y = Math.Clamp(y, 4, HighmeadowGame.ViewH - (int)BarHeight - 40);
        // It shakes as the fish pulls hard.
        if (State == Stage.Hooked || MathF.Abs(_fishVel) > 0.7f) x += (int)MathF.Round(MathF.Sin(time * 70));
        var frame = new Rectangle(x, y, 34, (int)BarHeight + 12);
        sb.Panel(frame, parchment: false);
        var water = new Rectangle(x + 6, y + 6, 14, (int)BarHeight);
        sb.Fill(water, Hex(0x2E5E86));
        sb.Fill(new Rectangle(water.X, water.Y, 2, water.Height), Hex(0x4B90C2));
        int zoneH = (int)(_zoneSize * BarHeight);
        int zoneY = water.Bottom - (int)(_zonePos * BarHeight) - zoneH;
        bool inside = _fishPos >= _zonePos && _fishPos <= _zonePos + _zoneSize;
        sb.Fill(new Rectangle(water.X, zoneY, water.Width, zoneH), (inside ? Hex(0x7DD05A) : Hex(0x6DBE4A)) * 0.85f);
        sb.Fill(new Rectangle(water.X, zoneY, water.Width, 1), Hex(0xB8F090));
        int fishY = water.Bottom - (int)(_fishPos * BarHeight) - 8;
        sb.Draw(Sprites.Icon(_fish.Id), new Vector2(water.X - 1 + (inside ? 0 : MathF.Round(MathF.Sin(time * 40))), fishY), Color.White);
        // Catch meter.
        var meter = new Rectangle(x + 24, y + 6, 4, (int)BarHeight);
        sb.Fill(meter, Hex(0x2B1D14));
        int fill = (int)(meter.Height * Math.Clamp(_progress, 0, 1));
        var col = _progress > 0.66f ? Hex(0x6DBE4A) : _progress > 0.33f ? Hex(0xF2C14E) : Hex(0xD9502F);
        sb.Fill(new Rectangle(meter.X, meter.Bottom - fill, meter.Width, fill), col);
        Ui.Font.DrawOutlined(sb, PadMap.Words("Hold C"), new Vector2(x - 2, frame.Bottom + 3), Hex(0xFFF3D6), Hex(0x2A1E22));
    }
}
