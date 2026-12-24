using System.IO.Compression;
using Highmeadow.Core;
using Microsoft.Xna.Framework;

namespace Highmeadow.Art.Scenery;

/// <summary>
/// Paints the big pictures to files without opening the game, to look at them while working on them:
///   Highmeadow --scenery OUT.png [NAME or number, several with commas, all, or travels] [WxH] [seconds in] [FRIEND]
/// With a friend's name from the home village (tobiah, hanne ...) they stand in the picture beside the farmer.
/// </summary>
public static class Proof
{
    public static int Run(string[] args)
    {
        string path = args.Length > 1 ? args[1] : "scenery.png", which = args.Length > 2 ? args[2] : "all";
        var size = (args.Length > 3 ? args[3] : "640x400").Split('x').Select(int.Parse).ToArray();
        float at = args.Length > 4 ? float.Parse(args[4], System.Globalization.CultureInfo.InvariantCulture) : 4;
        var friend = args.Length > 5 ? VillagerDb.FolkByKey(args[5])?.Look : null;
        var list = which == "all" ? Enumerable.Range(0, Scenery.All.Count).ToArray() : which == "travels" ? Enumerable.Range(Scenery.All.Count, Scenery.Travels.Count).ToArray() : which.Split(',').Select(n => int.TryParse(n, out int i) ? i : Scenery.Find(n)).ToArray();
        foreach (int i in list)
        {
            var clock = System.Diagnostics.Stopwatch.StartNew();
            var pic = Scenery.Paint(i, size[0], size[1], new Appearance(), 7, friend);
            long ms = clock.ElapsedMilliseconds;
            string to = list.Length == 1 ? path : Path.Combine(Path.GetDirectoryName(path) ?? "", $"{Path.GetFileNameWithoutExtension(path)}_{i:00}.png");
            Save(to, size[0], size[1], Show(pic, size[0], size[1], at));
            Console.WriteLine($"{i} {pic.Name}: painted in {ms} ms, {pic.Sheets.Count} sheets, {pic.Life.Count} things moving, {to}");
        }
        return 0;
    }

    /// <summary>
    /// The view behind the title, painted to a file:
    ///   Highmeadow --overlook OUT.png [SEASON] [dawn|day|evening|night] [WxH] [seconds in] [rain] [bough|beam]
    /// </summary>
    public static int Look(string[] args)
    {
        string path = args.Length > 1 ? args[1] : "overlook.png";
        var season = args.Length > 2 ? Enum.Parse<Season>(args[2], true) : Season.Spring;
        var light = args.Length > 3 ? Enum.Parse<Daylight>(args[3], true) : Daylight.Day;
        var size = (args.Length > 4 ? args[4] : "640x400").Split('x').Select(int.Parse).ToArray();
        float at = args.Length > 5 ? float.Parse(args[5], System.Globalization.CultureInfo.InvariantCulture) : 6;
        var clock = System.Diagnostics.Stopwatch.StartNew();
        var alone = args.Contains("bough") ? Around.Bough : args.Contains("beam") ? Around.Beam : Around.Valley;
        var o = alone == Around.Valley ? Overlook.Paint(size[0], size[1], season, light, args.Contains("rain"), new Appearance()) : Overlook.Alone(size[0], size[1], alone, season, light, args.Contains("rain"), Color.White);
        long ms = clock.ElapsedMilliseconds;
        var f = new Film(size[0], size[1], 0);
        for (float t = 0; t < at; t += 1 / 30f) foreach (var l in o.Layers) foreach (var s in l.Life) s.Update(1 / 30f);
        foreach (var l in o.Layers)
        {
            f.Put(l.Px, l.W, l.H, (int)MathF.Round(l.X), (int)MathF.Round(l.Y));
            f.Ox = Overlook.Side;
            foreach (var s in l.Life) s.Draw(f);
            f.Ox = 0;
        }
        Save(path, size[0], size[1], f.Px);
        Console.WriteLine($"{season} {light}: painted in {ms} ms, {o.Layers.Count} layers, {o.Layers.Sum(l => (long)l.W * l.H) / 1000}k pixels, {path}");
        return 0;
    }

    /// <summary>The picture as it looks after some seconds, moving things and all.</summary>
    public static Color[] Show(Picture p, int w, int h, float seconds)
    {
        var f = new Film(w, h, Easel.Margin);
        for (float t = 0; t < seconds; t += 1 / 30f) foreach (var l in p.Life) l.Update(1 / 30f);
        for (int k = 0; k < p.Sheets.Count; k++)
        {
            f.Sheet(p, p.Sheets[k], -Easel.Margin);
            foreach (var l in p.Life) if (l.After == k) l.Draw(f);
        }
        return f.Px;
    }

    sealed class Film(int w, int h, int ox) : IStroke
    {
        public readonly Color[] Px = new Color[w * h];
        /// <summary>How far left of the film the sheets begin.</summary>
        public int Ox = ox;

        public void Put(Color[] px, int pw, int ph, int px0, int py0)
        {
            for (int y = Math.Max(0, -py0); y < ph && y + py0 < h; y++)
                for (int x = Math.Max(0, -px0); x < pw && x + px0 < w; x++)
                {
                    var c = px[y * pw + x];
                    if (c.A == 0) continue;
                    float k = 1 - c.A / 255f;
                    ref var q = ref Px[(y + py0) * w + x + px0];
                    q = new Color((byte)Math.Min(255, c.R + q.R * k), (byte)Math.Min(255, c.G + q.G * k), (byte)Math.Min(255, c.B + q.B * k), (byte)255);
                }
        }

        void Over(int x, int y, Color c, float a, bool add = false)
        {
            if ((uint)x >= (uint)w || (uint)y >= (uint)h || a <= 0) return;
            ref var p = ref Px[y * w + x];
            a = Math.Min(1, a);
            float k = add ? 1 : 1 - a;
            p = new Color((byte)Math.Min(255, c.R * a + p.R * k), (byte)Math.Min(255, c.G * a + p.G * k), (byte)Math.Min(255, c.B * a + p.B * k), (byte)255);
        }

        public void Sheet(Picture p, Sheet s, int ox)
        {
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    var c = s.Px![y * p.W + x - ox];
                    if (c.A == 0) continue;
                    float k = 1 - c.A / 255f;
                    ref var q = ref Px[y * w + x];
                    q = new Color((byte)Math.Min(255, c.R + q.R * k), (byte)Math.Min(255, c.G + q.G * k), (byte)Math.Min(255, c.B + q.B * k), (byte)255);
                }
        }

        public void Dab(float x, float y, float dw, float dh, Color c, float a)
        {
            x -= Ox;
            for (int yy = 0; yy < Math.Max(1, (int)MathF.Round(dh)); yy++) for (int xx = 0; xx < Math.Max(1, (int)MathF.Round(dw)); xx++) Over((int)MathF.Round(x) + xx, (int)MathF.Round(y) + yy, c, a);
        }

        public void Light(float x, float y, float r, Color c, float a)
        {
            x -= Ox;
            for (int yy = (int)(y - r); yy <= y + r; yy++)
                for (int xx = (int)(x - r); xx <= x + r; xx++)
                {
                    float d = 1 - MathF.Sqrt((xx - x) * (xx - x) + (yy - y) * (yy - y)) / r;
                    if (d > 0) Over(xx, yy, c, d * d * a, add: true);
                }
        }

        public void Puff(float x, float y, float r, Color c, float a)
        {
            x -= Ox;
            for (int yy = (int)(y - r); yy <= y + r; yy++)
                for (int xx = (int)(x - r); xx <= x + r; xx++)
                {
                    float d = 1 - MathF.Sqrt((xx - x) * (xx - x) + (yy - y) * (yy - y)) / r;
                    if (d > 0) Over(xx, yy, c, MathF.Min(1, d * 1.8f) * a);
                }
        }

        public void Frame(Frames of, int which, float x, float y, float a)
        {
            x -= Ox;
            var px = of.Px[which % of.Px.Length];
            for (int yy = 0; yy < of.H; yy++) for (int xx = 0; xx < of.W; xx++) if (px[yy * of.W + xx].A > 0) Over((int)x + xx, (int)y + yy, px[yy * of.W + xx], a);
        }
    }

    /// <summary>Writes a picture as a PNG file.</summary>
    public static void Save(string path, int w, int h, Color[] px)
    {
        using var f = File.Create(path);
        f.Write(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A });
        void Chunk(string name, byte[] data)
        {
            byte[] Four(uint v) => new[] { (byte)(v >> 24), (byte)(v >> 16), (byte)(v >> 8), (byte)v };
            var body = System.Text.Encoding.ASCII.GetBytes(name).Concat(data).ToArray();
            f.Write(Four((uint)data.Length));
            f.Write(body);
            uint crc = 0xFFFFFFFF;
            foreach (byte b in body) { crc ^= b; for (int i = 0; i < 8; i++) crc = (crc & 1) != 0 ? (crc >> 1) ^ 0xEDB88320 : crc >> 1; }
            f.Write(Four(~crc));
        }
        Chunk("IHDR", new byte[] { (byte)(w >> 24), (byte)(w >> 16), (byte)(w >> 8), (byte)w, (byte)(h >> 24), (byte)(h >> 16), (byte)(h >> 8), (byte)h, 8, 2, 0, 0, 0 });
        using var raw = new MemoryStream();
        using (var z = new ZLibStream(raw, CompressionLevel.Fastest, true))
        {
            var row = new byte[1 + w * 3];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++) (row[1 + x * 3], row[2 + x * 3], row[3 + x * 3]) = (px[y * w + x].R, px[y * w + x].G, px[y * w + x].B);
                z.Write(row);
            }
        }
        Chunk("IDAT", raw.ToArray());
        Chunk("IEND", Array.Empty<byte>());
    }
}
