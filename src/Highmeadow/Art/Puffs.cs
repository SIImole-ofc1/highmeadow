using Highmeadow.Engine;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

/// <summary>Cartoon dust puffs: round, shaded and outlined, in five sizes, for clouds of dust and smoke that read clearly.</summary>
public static partial class Sprites
{
    /// <summary>Puffs from smallest to largest; each is <see cref="PuffSize"/> across for its index.</summary>
    public static Sprite[] Puffs = null!;
    public static int PuffSize(int i) => 6 + i * 4;

    static void BuildPuffs()
    {
        Puffs = new Sprite[5];
        for (int i = 0; i < Puffs.Length; i++)
        {
            int n = PuffSize(i);
            var c = new Canvas(n, n);
            float r = n / 2f - 1;
            c.Ball(n / 2f, n / 2f, r, r, Hex(0xFFFFFF), Hex(0xEEE8DE), Hex(0xC8BEAE), 0.25f, -0.4f);
            c.Outline(Hex(0x6A5A50));
            Puffs[i] = Bake(c, $"puff{i}");
        }
    }
}
