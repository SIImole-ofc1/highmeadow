namespace Highmeadow.Core;

/// <summary>
/// Stable seed mixing. Unlike HashCode.Combine, which changes every time the program starts,
/// this gives the same number in every run, so a farm's weather and overnight events follow from its seed.
/// </summary>
public static class Seeds
{
    public static int Mix(int a, int b, int c)
    {
        uint h = 0x811C9DC5;
        h = Step(h, a);
        h = Step(h, b);
        h = Step(h, c);
        return (int)(h & 0x7FFFFFFF);
    }

    static uint Step(uint h, int v)
    {
        h ^= (uint)v;
        h *= 0x9E3779B1;
        h ^= h >> 16;
        h *= 0x85EBCA6B;
        h ^= h >> 13;
        return h;
    }
}
