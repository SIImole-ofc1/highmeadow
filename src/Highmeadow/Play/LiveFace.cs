using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Play;

/// <summary>
/// Somebody's portrait, alive. It breathes, blinks when it likes and glances about; the mouth shapes the words as
/// they come out; the face takes the mood of what's being said, and the head goes with it: a nod at the end of a
/// sentence, a tilt at a question, a start when surprised, shaking with laughter, hanging when sad, a shake of the
/// head when cross. Little things float by it too: a tear, a drifting z, a spark of a wink.
/// </summary>
public sealed class LiveFace
{
    /// <summary>The row of the portrait where the head ends and the shoulders begin.</summary>
    const int Neck = 37;

    readonly Random _rng;
    BustLook _b;
    Mood _mood;
    Lips _lips;
    float _t, _moodT = 99, _blinkIn = 2, _blink, _glanceIn = 3, _glance, _nod = 9, _tilt = 9, _tiltWay = 1, _shut;
    float _reactFor;
    Mood _under;
    bool _twice;

    public LiveFace(BustLook b)
    {
        _b = b;
        _rng = new Random(b.Key.Aggregate(7, (h, c) => unchecked(h * 31 + c)));
        _t = (float)_rng.NextDouble() * 5;
    }

    public BustLook Look => _b;
    public Mood Mood => _mood;
    public Lips Lips => _lips;

    /// <summary>Has the moods they're about to go through painted on other cores.</summary>
    public void GetReady(Speech words)
    {
        foreach (var (_, m) in words.Moods) Prepaint.Bust(_b, m);
    }

    /// <summary>What they feel from now on.</summary>
    public void Feel(Mood mood)
    {
        _under = mood;
        _settle = 0;
        if (_reactFor > 0) return;
        // A smile doesn't vanish the moment the words turn plain: it fades out of the face a little later.
        if (mood == Mood.Calm && _mood != Mood.Calm && _moodT < Lingers) _settle = Lingers - _moodT;
        else Take(mood);
    }

    /// <summary>How long a mood stays on the face at least, before it settles down to calm.</summary>
    const float Lingers = 1.7f;
    float _settle;

    /// <summary>A mood that shows for a moment (at a good sale, say) and then goes back to how they were.</summary>
    public void React(Mood mood, float seconds = 1.6f)
    {
        _reactFor = seconds;
        Take(mood, again: true);
    }

    void Take(Mood mood, bool again = false)
    {
        if (mood == _mood && !again) return;
        _mood = mood;
        _moodT = 0;
        Prepaint.Bust(_b, mood);
        // A change of face often comes with a blink.
        if (mood is not (Mood.Laugh or Mood.Surprised) && _rng.NextDouble() < 0.6) _blink = 0.1f;
        _glance = 0;
    }

    /// <summary>The mouth's shape just now, from the letter being said.</summary>
    public void Say(Lips lips)
    {
        // (A mouth holds each shape for a moment, or it would only flicker.)
        if (lips == _lips || _shut > 0 && lips != Lips.Rest) return;
        _lips = lips;
        _shut = 0.055f;
    }

    /// <summary>A nod, as at the end of a sentence.</summary>
    public void Nod() => _nod = 0;

    /// <summary>The head goes over to one side, as with a question.</summary>
    public void Tilt()
    {
        _tilt = 0;
        _tiltWay = _rng.Next(2) * 2 - 1;
    }

    public void Update(float dt, bool talking = false)
    {
        _t += dt;
        _moodT += dt;
        _nod += dt;
        _tilt += dt;
        _shut -= dt;
        if (_reactFor > 0 && (_reactFor -= dt) <= 0) Take(_under);
        if (_settle > 0 && (_settle -= dt) <= 0 && _reactFor <= 0) Take(_under);
        if (!talking && _shut <= 0) _lips = Lips.Rest;

        // Blinking: every few seconds, now and then twice; slowly when sleepy, hardly at all when surprised.
        if (_blink > 0) _blink -= dt;
        else if ((_blinkIn -= dt) <= 0)
        {
            _blink = _mood == Mood.Sleepy ? 0.45f : 0.12f;
            _blinkIn = _twice || _rng.NextDouble() > 0.2 ? (_mood == Mood.Sleepy ? 1.4f : _mood == Mood.Surprised ? 4 : 2) + (float)_rng.NextDouble() * 3.4f : 0.24f;
            _twice = _blinkIn < 0.3f;
        }
        // Looking aside, when there's nothing to say.
        if (_glance > 0) _glance -= dt;
        else if (!talking && (_glanceIn -= dt) <= 0)
        {
            _glance = 0.5f + (float)_rng.NextDouble() * 0.8f;
            _glanceIn = 4 + (float)_rng.NextDouble() * 6;
        }
    }

    int Frame => _blink > 0 && _lips == Lips.Rest ? Sprites.BustBlink
        : _lips switch
        {
            Lips.Small => Sprites.BustSmall,
            Lips.Wide => Sprites.BustWide,
            Lips.Round => Sprites.BustRound,
            _ => _glance > 0 ? Sprites.BustGlance : Sprites.BustRest,
        };

    /// <summary>How far the head is moved, in portrait pixels.</summary>
    Vector2 Head
    {
        get
        {
            var at = Vector2.Zero;
            // A nod: down and back.
            if (_nod < 0.34f) at.Y += MathF.Sin(_nod / 0.34f * MathF.PI) * 1.2f;
            if (_tilt < 1.1f) at.X += _tiltWay * MathF.Sin(MathF.Min(1, _tilt / 0.25f) * MathF.PI / 2) * MathF.Min(1, (1.1f - _tilt) / 0.3f) * 1.2f;
            switch (_mood)
            {
                case Mood.Laugh:
                    at.Y += MathF.Abs(MathF.Sin(_moodT * 13)) * -1.4f * (_moodT < 1.6f ? 1 : 0.4f);
                    break;
                case Mood.Surprised when _moodT < 0.4f:
                    at.Y -= MathF.Sin(_moodT / 0.4f * MathF.PI) * 2.4f;
                    break;
                case Mood.Sad:
                    at.Y += 1;
                    break;
                case Mood.Shy:
                    at += new Vector2(-0.6f, 0.8f);
                    break;
                case Mood.Sleepy:
                    // Nodding off, and catching themselves.
                    at.Y += MathF.Max(0, MathF.Sin(_t * 1.1f)) * 1.6f;
                    break;
                case Mood.Cross when _moodT < 0.7f:
                    at.X += MathF.Sin(_moodT * 24) * 1.2f * (1 - _moodT / 0.7f);
                    break;
                case Mood.Thinking:
                    at.X += MathF.Sin(_t * 1.4f) * 0.7f;
                    break;
                case Mood.Happy when _moodT < 0.5f:
                    at.Y -= MathF.Sin(_moodT / 0.5f * MathF.PI) * 1.4f;
                    break;
            }
            return at;
        }
    }

    /// <summary>
    /// Draws them with where they work behind them, <paramref name="scale"/> view pixels to one of the portrait's,
    /// from the corner at (x, y). They may lean a few pixels out over the edge, so the frame goes on afterwards.
    /// </summary>
    public void Draw(SpriteBatch sb, int x, int y, int scale, float alpha = 1)
    {
        int w = Sprites.BustW, h = Sprites.BustH;
        sb.Draw(Sprites.BustBackdrop(_b.Scene), new Rectangle(x, y, w * scale, h * scale), Color.White * alpha);
        var sheet = Sprites.BustNow(_b, _mood);
        int f = Frame * w;
        // Breathing: the shoulders rise and fall, the head a little after them. Laughing shakes them both.
        int Breath(float t) => (int)MathF.Round((MathF.Sin(t * 1.9f) * 0.5f + 0.5f) * -scale * 0.6f);
        int body = Breath(_t) + (_mood == Mood.Laugh && _moodT < 1.6f ? -(int)(_moodT * 13) % 2 : 0);
        var head = Head;
        int hx = (int)MathF.Round(head.X * scale), hy = (int)MathF.Round(head.Y * scale) + Breath(_t - 0.35f);
        // The shoulders, from a row above the neck so that no gap opens under a raised chin; then the head over them.
        int from = Neck - 2;
        sb.Draw(sheet, new Rectangle(x, y + from * scale + body, w * scale, (h - from) * scale - body), new Rectangle(f, from, w, h - from), Color.White * alpha);
        sb.Draw(sheet, new Rectangle(x + hx, y + hy, w * scale, Neck * scale), new Rectangle(f, 0, w, Neck), Color.White * alpha);
        Trimmings(sb, x + hx, y + hy, scale, alpha);
    }

    /// <summary>What goes with a mood: a tear, a z, a wink's spark, a puff of temper, the dots of a thought.</summary>
    void Trimmings(SpriteBatch sb, int x, int y, int k, float alpha)
    {
        void Dot(float px, float py, Color c, float a = 1, int w = 1, int h = 1) =>
            sb.Fill(new Rectangle(x + (int)(px * k), y + (int)(py * k), w * k, h * k), c * (a * alpha));
        switch (_mood)
        {
            case Mood.Sad:
            {
                // A tear wells up and runs down the cheek.
                float t = _moodT % 3.2f;
                if (t < 0.5f) Dot(15, 26, Hex(0xBFE6FF), t * 2);
                else if (t < 1.7f)
                {
                    float at = 26 + (t - 0.5f) * 8;
                    Dot(14, at, Hex(0x8CC8F0), 0.95f, 1, 2);
                    Dot(14, at, Hex(0xE8F8FF), 0.9f);
                }
                break;
            }
            case Mood.Sleepy:
                for (int i = 0; i < 2; i++)
                {
                    float t = (_t * 0.5f + i * 0.5f) % 1;
                    float a = MathF.Min(1, MathF.Min(t * 5, (1 - t) * 3));
                    Gfx.Font.DrawShadowed(sb, i == 0 ? "z" : "Z", new Vector2(x + (30 + t * 5 + MathF.Sin(t * 7)) * k, y + (17 - t * 13) * k), Hex(0xEAF4FF) * (a * alpha), Hex(0x2A2438) * (a * alpha));
                }
                break;
            case Mood.Wink when _moodT is > 0.05f and < 0.6f:
            {
                float t = (_moodT - 0.05f) / 0.55f;
                Spark(29 + t * 3, 20 - t * 3, 1 - t, Hex(0xFFF0A8));
                break;
            }
            case Mood.Surprised when _moodT < 0.7f:
                // Little lines jumping off the head.
                for (int i = 0; i < 3; i++)
                {
                    float a = 1 - _moodT / 0.7f, out_ = 1 + _moodT * 6;
                    Dot(30 + i * 1.5f + out_ * (i * 0.5f), 12 - out_ - (2 - i) * 1.5f + i * 3, Hex(0xFFF3D6), a, i == 2 ? 2 : 1, i == 2 ? 1 : 2);
                }
                break;
            case Mood.Cross when _moodT < 1.6f:
            {
                // A puff of temper from the side of the head.
                float t = _moodT % 0.8f / 0.8f;
                Dot(31 + t * 5, 15 - t * 4, Hex(0xF0E8E0), (1 - t) * 0.9f, 2, 2);
                Dot(33 + t * 4, 13 - t * 5, Hex(0xF0E8E0), (1 - t) * 0.7f);
                break;
            }
            case Mood.Thinking:
            {
                int n = (int)(_moodT * 2.2f) % 4;
                for (int i = 0; i < n; i++) Dot(30 + i * 2.4f, 13 - i * 2.4f, Hex(0xFFF3D6), 0.95f, i == 2 ? 2 : 1, i == 2 ? 2 : 1);
                break;
            }
            case Mood.Happy when _moodT < 0.9f:
                Spark(31, 14, 1 - _moodT / 0.9f, Hex(0xFFE9A0));
                break;
        }

        void Spark(float px, float py, float a, Color c)
        {
            Dot(px, py, Color.White, a);
            Dot(px - 1, py, c, a);
            Dot(px + 1, py, c, a);
            Dot(px, py - 1, c, a);
            Dot(px, py + 1, c, a);
        }
    }
}
