using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Play;

/// <summary>
/// Fishing: cast the line, wait for a bite, strike in time, then keep the fish inside the green
/// bar (hold the use button to lift it) until the catch meter fills.
/// </summary>
public sealed class FishingGame
{
    public enum Stage { Off, Casting, Waiting, Bite, Reeling }

    const float BarHeight = 120, ZoneBase = 34;

    public Stage State { get; private set; }
    public Vector2 Bobber { get; private set; }
    Vector2 _from;
    float _t, _wait;
    FishDef? _fish;
    readonly Random _rng = new();

    // The reeling game: positions are 0 (bottom) .. 1 (top).
    float _fishPos = 0.5f, _fishTarget = 0.5f, _fishVel;
    float _zonePos = 0.3f, _zoneVel;
    float _progress;
    float _zoneSize;

    public bool Active => State != Stage.Off;

    public void Cast(Vector2 rodTip, Vector2 water)
    {
        State = Stage.Casting;
        _from = rodTip;
        Bobber = water;
        _t = 0;
    }

    public void Cancel() => State = Stage.Off;

    /// <summary>Runs the fishing. Returns a fish when one is landed, and reports what happened through say.</summary>
    public FishDef? Update(float dt, bool useHeld, bool usePressed, GameState s, Action<string, float> sound, Action<string> say)
    {
        _t += dt;
        switch (State)
        {
            case Stage.Casting:
                if (_t >= 0.45f)
                {
                    State = Stage.Waiting;
                    _wait = 1.8f + (float)_rng.NextDouble() * (s.Weather == Weather.Rain ? 3.5f : 6f);
                    if (s.Has("quick_bite")) _wait *= 0.5f;   // the Quick Bite perk: bites come twice as soon
                    _wait *= 1 - Math.Min(0.6f, s.Bonus(Boost.FishBite));
                    _t = 0;
                    sound("plop", 0.6f);
                }
                break;
            case Stage.Waiting:
                if (usePressed && _t > 0.3f)
                {
                    say("Reeled in too early.");
                    State = Stage.Off;
                    break;
                }
                if (_t >= _wait)
                {
                    State = Stage.Bite;
                    _t = 0;
                    _fish = FishDb.Pick(_rng, s.Clock.Season, s.Clock.Minutes / 60f, s.Weather);
                    sound("bite", 0.9f);
                }
                break;
            case Stage.Bite:
                if (usePressed)
                {
                    State = Stage.Reeling;
                    _progress = 0.3f;
                    _fishPos = 0.5f;
                    _zonePos = 0.35f;
                    _zoneVel = 0;
                    _zoneSize = Math.Min(0.6f, Math.Max(0.16f, 0.34f - _fish!.Difficulty * 0.18f) * (1 + s.Bonus(Boost.FishZone)));
                    _t = 0;
                    sound("reel", 0.7f);
                }
                else if (_t > 1.1f)
                {
                    say("It got away...");
                    State = Stage.Off;
                }
                break;
            case Stage.Reeling:
                return UpdateReel(dt, useHeld, s, sound, say);
        }
        return null;
    }

    FishDef? UpdateReel(float dt, bool lift, GameState s, Action<string, float> sound, Action<string> say)
    {
        var fish = _fish!;
        // The fish darts about; harder fish dart more often and further.
        if (_rng.NextDouble() < dt * (0.8f + fish.Difficulty * 2.5f))
            _fishTarget = Math.Clamp(_fishPos + ((float)_rng.NextDouble() - 0.5f) * (0.4f + fish.Difficulty), 0.05f, 0.95f);
        _fishVel += (_fishTarget - _fishPos) * dt * (6 + fish.Difficulty * 14);
        _fishVel *= MathF.Pow(0.08f, dt);
        _fishPos = Math.Clamp(_fishPos + _fishVel * dt, 0, 1);

        // The green zone floats up while the button is held and sinks when it's let go.
        _zoneVel += (lift ? 2.6f : -2.2f) * dt;
        _zoneVel = Math.Clamp(_zoneVel, -1.2f, 1.2f);
        _zonePos += _zoneVel * dt;
        if (_zonePos < 0) { _zonePos = 0; _zoneVel = Math.Max(0, _zoneVel) * -0.3f; }
        if (_zonePos > 1 - _zoneSize) { _zonePos = 1 - _zoneSize; _zoneVel = Math.Min(0, _zoneVel) * -0.3f; }

        bool inside = _fishPos >= _zonePos && _fishPos <= _zonePos + _zoneSize;
        _progress += (inside ? 0.32f : -0.22f - fish.Difficulty * 0.1f) * dt;
        if (_progress >= 1)
        {
            State = Stage.Off;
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

    /// <summary>The line and bobber, in the world.</summary>
    public void DrawWorld(SpriteBatch sb, Vector2 cam, Vector2 rodTip, float time)
    {
        if (State == Stage.Off) return;
        var tip = rodTip - cam;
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
                Stage.Bite => 2 + MathF.Sin(time * 30) * 1.5f,
                Stage.Reeling => 1 + MathF.Sin(time * 18),
                _ => MathF.Sin(time * 3) * 0.6f,
            };
            bob = Bobber - cam + new Vector2(0, dip);
        }
        // The line sags a little between the rod and the bobber.
        for (int i = 0; i <= 12; i++)
        {
            float t = i / 12f;
            var p = Vector2.Lerp(tip, bob, t) + new Vector2(0, MathF.Sin(t * MathF.PI) * (State == Stage.Reeling ? 2 : 6));
            sb.Fill(MathF.Round(p.X), MathF.Round(p.Y), 1, 1, new Color(240, 240, 250) * 0.8f);
        }
        if (State != Stage.Casting)
        {
            float ring = (time * 0.8f) % 1;
            sb.Draw(Gfx.Glow, new Rectangle((int)(bob.X - 4 - ring * 4), (int)(bob.Y - 1), (int)(8 + ring * 8), 3), Color.White * (0.35f * (1 - ring)));
        }
        sb.Fill(MathF.Round(bob.X) - 1, MathF.Round(bob.Y) - 2, 3, 2, Hex(0xD9432F));
        sb.Fill(MathF.Round(bob.X) - 1, MathF.Round(bob.Y), 3, 1, Hex(0xF4F8FC));
        if (State == Stage.Bite)
        {
            float pop = MathF.Round(MathF.Sin(time * 20));
            Ui.Font.DrawOutlined(sb, "!", new Vector2(MathF.Round(bob.X) - 1, MathF.Round(bob.Y) - 16 + pop), Hex(0xFFE070), Hex(0x2A1E22));
        }
    }

    /// <summary>The reeling meter, beside the farmer on screen.</summary>
    public void DrawMeter(SpriteBatch sb, Vector2 farmerScreen, float time)
    {
        if (State != Stage.Reeling || _fish == null) return;
        int x = (int)farmerScreen.X + 22, y = (int)(farmerScreen.Y - BarHeight / 2 - 20);
        x = Math.Clamp(x, 4, HighmeadowGame.ViewW - 40);
        y = Math.Clamp(y, 4, HighmeadowGame.ViewH - (int)BarHeight - 40);
        var frame = new Rectangle(x, y, 34, (int)BarHeight + 12);
        sb.Panel(frame, parchment: false);
        var water = new Rectangle(x + 6, y + 6, 14, (int)BarHeight);
        sb.Fill(water, Hex(0x2E5E86));
        sb.Fill(new Rectangle(water.X, water.Y, 2, water.Height), Hex(0x4B90C2));
        int zoneH = (int)(_zoneSize * BarHeight);
        int zoneY = water.Bottom - (int)(_zonePos * BarHeight) - zoneH;
        sb.Fill(new Rectangle(water.X, zoneY, water.Width, zoneH), Hex(0x6DBE4A) * 0.85f);
        sb.Fill(new Rectangle(water.X, zoneY, water.Width, 1), Hex(0xB8F090));
        int fishY = water.Bottom - (int)(_fishPos * BarHeight) - 8;
        sb.Draw(Sprites.Icon(_fish.Id), new Vector2(water.X - 1, fishY), Color.White);
        // Catch meter.
        var meter = new Rectangle(x + 24, y + 6, 4, (int)BarHeight);
        sb.Fill(meter, Hex(0x2B1D14));
        int fill = (int)(meter.Height * Math.Clamp(_progress, 0, 1));
        var col = _progress > 0.66f ? Hex(0x6DBE4A) : _progress > 0.33f ? Hex(0xF2C14E) : Hex(0xD9502F);
        sb.Fill(new Rectangle(meter.X, meter.Bottom - fill, meter.Width, fill), col);
        Ui.Font.DrawOutlined(sb, "Hold C", new Vector2(x - 2, frame.Bottom + 3), Hex(0xFFF3D6), Hex(0x2A1E22));
    }
}
