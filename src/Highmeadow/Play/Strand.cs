using Microsoft.Xna.Framework;

namespace Highmeadow.Play;

/// <summary>Something that hangs by one end and swings: a silk ribbon, a chain. Points joined by lengths that don't stretch.</summary>
sealed class Strand
{
    const float Step = 1 / 120f;
    readonly Vector2[] _was;
    readonly float _long, _heavy, _drag;
    float _left;

    public readonly Vector2[] At;

    /// <summary>So many points, this far apart; heavy pulls it down (pixels a second, every second), drag is the air's.</summary>
    public Strand(int points, float apart, float heavy = 1500, float drag = 2.2f)
    {
        At = new Vector2[points];
        _was = new Vector2[points];
        (_long, _heavy, _drag) = (apart, heavy, drag);
    }

    /// <summary>Straight down from here, at rest.</summary>
    public void Hang(Vector2 from)
    {
        for (int i = 0; i < At.Length; i++) At[i] = _was[i] = from + new Vector2(0, i * _long);
    }

    /// <summary>A gust or a knock, felt most at its end.</summary>
    public void Push(Vector2 speed)
    {
        for (int i = 1; i < At.Length; i++) _was[i] -= speed * (i / (At.Length - 1f)) * Step;
    }

    public void Move(Vector2 from, float dt)
    {
        _left = Math.Min(_left + dt, 0.1f);
        for (; _left >= Step; _left -= Step)
        {
            float keep = 1 - _drag * Step;
            for (int i = 1; i < At.Length; i++)
            {
                var go = (At[i] - _was[i]) * keep;
                _was[i] = At[i];
                At[i] += go + new Vector2(0, _heavy * Step * Step);
            }
            for (int n = 0; n < 8; n++)
            {
                At[0] = from;
                for (int i = 1; i < At.Length; i++)
                {
                    var way = At[i] - At[i - 1];
                    float far = way.Length();
                    if (far < 0.001f) continue;
                    var fix = way * ((far - _long) / far);
                    if (i == 1) At[i] -= fix;
                    else { At[i - 1] += fix * 0.5f; At[i] -= fix * 0.5f; }
                }
            }
            At[0] = _was[0] = from;
        }
    }
}
