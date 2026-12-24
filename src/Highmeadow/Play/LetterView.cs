using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Play;

/// <summary>
/// A letter from one of the four. In the morning it comes in its envelope: the seal breaks, the flap goes up, and the
/// sheet comes out and unfolds. Read again later, it's only unfolded.
/// </summary>
public sealed class LetterView
{
    const float Come = 0.6f, BreakAt = 1.25f, OpenAt = 1.5f, RiseAt = 1.75f, UnfoldAt = 2.35f, UnfoldFor = 0.5f, PerLine = 0.13f, GoFor = 0.35f;
    const int Side = 20;

    readonly record struct Row(string Text, int Y, bool Pen, bool Sign);
    sealed record Arts(Print Back, Print Pocket, Print Flap, Print Inside, Print Seal);
    static readonly Dictionary<string, Arts> Made = new();
    static readonly Dictionary<string, Ink> Inks = new()
    {
        ["marigold"] = new("marigold", 0x5A6A28, 0x36421A), ["hanne"] = new("hanne", 0x8A4A26, 0x552C18),
        ["ilse"] = new("ilse", 0x3A4A8E, 0x222C5C), ["vesna"] = new("vesna", 0xB02C3C, 0x721C2C),
    };

    string _who = "", _from = "";
    readonly List<Row> _rows = new();
    int _w, _h;
    Print? _sheet;
    float _t, _going;
    bool _sealed;
    int _heard;

    public bool Open => _who.Length > 0;
    /// <summary>All of it is there to be read (for the test bot).</summary>
    public bool Written => Open && _t >= AllAt;
    float From => _sealed ? UnfoldAt : 0;
    float AllAt => From + UnfoldFor + _rows.Count * PerLine;

    static Arts Of(string who)
    {
        if (!Made.TryGetValue(who, out var a))
            Made[who] = a = new Arts(new Print(() => LetterArt.Back(who)), new Print(() => LetterArt.Pocket(who)), new Print(() => LetterArt.Flap(who, false)), new Print(() => LetterArt.Flap(who, true)), new Print(() => LetterArt.Seal(who)));
        return a;
    }

    /// <param name="inEnvelope">It has only just come, and is still sealed.</param>
    public void Show(Villager v, string id, bool inEnvelope)
    {
        _who = v.Folk!;
        _from = v.Name;
        _sealed = inEnvelope;
        _t = _going = 0;
        _heard = 0;
        Of(_who);
        int which = Math.Max(0, Courting.Of(v)!.Letters.ToList().FindIndex(l => l.Id == id));
        string text = Courting.LetterText(v, id) ?? "";
        // As narrow as it can be, and still go on the screen.
        int most = HighmeadowGame.ViewH - 26, doodle = 0;
        for (_w = 236; ; _w += 24)
        {
            (_h, doodle) = Lay(text, id == "vesna_1");
            if (_h <= most || _w + 40 > HighmeadowGame.ViewW) break;
        }
        _h = Math.Max(_h, 150);
        _sheet?.Dispose();
        int w = _w, h = _h, d = doodle;
        string who = _who;
        _sheet = new Print(() => LetterArt.Sheet(who, which, w, h, d));
    }

    (int High, int Doodle) Lay(string text, bool drawn)
    {
        _rows.Clear();
        var f = Gfx.Font;
        var parts = text.Split('\n');
        int last = Array.FindLastIndex(parts, p => string.Equals(p.Trim(), _from, StringComparison.OrdinalIgnoreCase) || p.EndsWith(" " + _from, StringComparison.OrdinalIgnoreCase) && p.Length < 22);
        int y = 19, doodle = 0, corner = 62;
        for (int i = 0; i < parts.Length; i++)
        {
            string p = parts[i];
            if (p.Length == 0) { y += 5; continue; }
            bool hello = i == 0 && p.Length < 20 && Lettering.Knows(p), sign = i == last && Lettering.Knows(p);
            if (hello || sign)
            {
                y += sign ? 17 : 5;
                _rows.Add(new(p, y, true, sign));
                y += sign ? 7 : 6;
                continue;
            }
            // (Beside what's in the corner the lines are shorter.)
            while (p.Length > 0)
            {
                int room = _w - 2 * Side - (y < 50 ? corner - Side : 0);
                string line = f.Wrap(p, room)[0];
                _rows.Add(new(line, y, false, false));
                p = p[Math.Min(p.Length, line.Length)..].TrimStart();
                y += 10;
            }
            if (drawn && doodle == 0 && p.Length == 0 && i >= 2)
            {
                doodle = y + 5;
                y += 45;
            }
        }
        return (y + (_who == "vesna" ? 32 : 16), doodle);
    }

    /// <summary>False once it has been put away.</summary>
    public bool Update(float dt, Input input, Action<string, float> sound)
    {
        if (!Open) return false;
        float was = _t;
        _t += dt;
        bool At(float when) => was < when && _t >= when;
        if (_going > 0)
        {
            _going += dt;
            if (_going < GoFor) return true;
            _who = "";
            return false;
        }
        if (_sealed)
        {
            if (was == 0) sound("page", 0.5f);
            if (At(BreakAt)) sound("seal", 0.6f);
            if (At(OpenAt)) sound("page", 0.4f);
            if (At(UnfoldAt)) sound("page", 0.6f);
        }
        else if (was == 0) sound("page", 0.6f);
        // The pen can be heard, very softly.
        int lines = (int)((_t - From - UnfoldFor) / PerLine);
        if (lines > _heard && lines <= _rows.Count && lines % 3 == 1) sound("select", 0.06f);
        _heard = Math.Max(_heard, lines);
        if (_t < 0.25f || !(input.Confirm || input.InteractPressed || input.LeftPressed || input.RightPressed || input.Cancel)) return true;
        if (_sealed && _t < BreakAt) _t = BreakAt - 0.01f;
        else if (_t < AllAt) _t = AllAt;
        else
        {
            _going = 0.001f;
            sound("page", 0.45f);
        }
        return true;
    }

    static float Ease(float k) => 1 - MathF.Pow(1 - Math.Clamp(k, 0, 1), 3);

    public void Draw(SpriteBatch sb, float time)
    {
        if (!Open) return;
        int vw = HighmeadowGame.ViewW, vh = HighmeadowGame.ViewH;
        float gone = Ease(_going / GoFor);
        sb.Fill(new Rectangle(0, 0, vw, vh), Hex(0x1A1210) * (0.5f * Math.Clamp(_t / 0.4f, 0, 1) * (1 - gone)));
        if (_sealed && _t < UnfoldAt + 0.35f) DrawEnvelope(sb, vw, vh, time);
        if (_t < From || _sheet?.Now is not { } sheet) return;

        // The middle of the sheet first, and then the two ends of it turn over.
        float k = Math.Clamp((_t - From) / UnfoldFor, 0, 1), into = Ease(k * 2.2f), first = Ease((k - 0.12f) / 0.5f), second = Ease((k - 0.45f) / 0.55f);
        int x = vw / 2 - _w / 2, y = vh / 2 - _h / 2 - 5 + (int)(gone * (vh / 2f + _h));
        if (!_sealed) y += (int)((1 - into) * 30);
        float a = _sealed ? 1 : into;
        int third = _h / 3;
        void Part(int from, int high, float open, bool up)
        {
            if (open <= 0.02f) return;
            int show = Math.Max(1, (int)MathF.Round(high * open));
            int top = up ? y + from + high - show : y + from;
            float lit = 0.62f + 0.38f * open;
            sb.Draw(sheet, new Rectangle(x, top, _w, show), new Rectangle(0, from, _w, high), new Color(lit, lit, lit) * a);
        }
        int above = (int)(third * first), below = (int)((_h - 2 * third) * second);
        sb.Fill(new Rectangle(x + 3, y + third - above + 4, _w, above + third + below), Color.Black * (0.28f * a));
        Part(0, third, first, true);
        Part(2 * third, _h - 2 * third, second, false);
        Part(third, third, 1, false);
        if (k < 1) return;

        var f = Gfx.Font;
        var ink = LetterArt.Of(_who).Ink;
        for (int i = 0; i < _rows.Count; i++)
        {
            float there = Math.Clamp((_t - From - UnfoldFor) / PerLine - i, 0, 1);
            if (there <= 0) break;
            var r = _rows[i];
            if (r.Pen)
            {
                int px = r.Sign ? 17 : 14;
                Lettering.Draw(sb, r.Text, new Vector2(r.Sign ? x + _w - Side - 34 - Lettering.Measure(r.Text, px) : x + Side, y + r.Y), px, Inks[_who], 1, there);
            }
            else f.Draw(sb, r.Text[..(int)MathF.Ceiling(r.Text.Length * there)], new Vector2(x + Side, y + r.Y), ink);
        }
        if (_t > AllAt + 0.4f && _going <= 0)
            Ui.Hints(sb, vw / 2 + 60, vh - 17, ("E", _sealed ? "keep it" : "put it back"));
    }

    void DrawEnvelope(SpriteBatch sb, int vw, int vh, float time)
    {
        var art = Of(_who);
        float come = Math.Clamp(_t / Come, 0, 1), leave = Math.Clamp((_t - UnfoldAt) / 0.35f, 0, 1);
        // It comes up with a little too much of a swing, and settles.
        float up = 1 - MathF.Pow(1 - come, 3) * MathF.Cos(come * 5);
        int x = vw / 2 - LetterArt.EnvW / 2, y = (int)(vh + 10 - up * (vh / 2f + 10 + LetterArt.EnvH / 2f - 14)) + (int)(leave * leave * vh * 0.75f);
        if (_t is > Come and < BreakAt) y += (int)MathF.Round(MathF.Sin(time * 3));
        float broke = _t - BreakAt, open = Math.Clamp((_t - OpenAt) / 0.28f, 0, 1), rise = Ease((_t - RiseAt) / (UnfoldAt - RiseAt));

        sb.Fill(new Rectangle(x + 3, y + 5, LetterArt.EnvW, LetterArt.EnvH), Color.Black * 0.3f);
        sb.Draw(art.Back.Now, new Vector2(x, y), Color.White);
        void Flap(Texture2D tex, float how, bool upwards)
        {
            int high = Math.Max(1, (int)(LetterArt.FlapH * how));
            float lit = 0.72f + 0.28f * how;
            sb.Draw(tex, new Rectangle(x, upwards ? y - high + 1 : y, LetterArt.EnvW, high), null, new Color(lit, lit, lit), 0, Vector2.Zero, upwards ? SpriteEffects.FlipVertically : SpriteEffects.None, 0);
        }
        if (open > 0.5f) Flap(art.Inside.Now, open * 2 - 1, true);
        // The sheet, folded, comes up out of it.
        if (_sheet?.Now is { } sheet && open >= 1)
        {
            int w = LetterArt.EnvW - 14, h = 70, py = y + 10 - (int)(rise * 62);
            sb.Fill(new Rectangle(x + 6, py - 1, w + 2, h), Color.Black * 0.25f);
            sb.Draw(sheet, new Rectangle(x + 7, py, w, h), new Rectangle(4, _h / 3 + 3, Math.Min(w, _w - 8), Math.Min(h, _h / 3 - 4)), Color.White);
        }
        sb.Draw(art.Pocket.Now, new Vector2(x, y), Color.White);
        if (open < 0.5f)
        {
            sb.Fill(new Rectangle(x + LetterArt.EnvW / 2 - 24, y + 36, 48, 3), Color.Black * 0.06f);
            Flap(art.Flap.Now, 1 - open * 2, false);
        }
        var seal = art.Seal.Now;
        int half = LetterArt.SealW / 2;
        var mid = new Vector2(vw / 2, y + LetterArt.FlapH - 9);
        if (broke < 0)
        {
            // (It gives a little before it breaks.)
            float shake = broke > -0.22f ? MathF.Sin(_t * 90) * 0.8f : 0;
            sb.Draw(seal, mid + new Vector2(shake, 0), null, Color.White, 0, new Vector2(half, half), 1, SpriteEffects.None, 0);
        }
        else if (broke < 0.9f)
            for (int side = -1; side <= 1; side += 2)
            {
                var at = mid + new Vector2(side * (half / 2f + 26 * broke), -46 * broke + 260 * broke * broke);
                sb.Draw(seal, at, new Rectangle(side < 0 ? 0 : half, 0, side < 0 ? half : LetterArt.SealW - half, LetterArt.SealW), Color.White * Math.Clamp((0.9f - broke) * 4, 0, 1), side * broke * 5, new Vector2(half / 2f, half), 1, SpriteEffects.None, 0);
            }
        if (_t < BreakAt)
        {
            string name = "From " + _from;
            float a = Math.Clamp((_t - 0.35f) / 0.3f, 0, 1);
            if (Lettering.Knows(name)) Lettering.Middle(sb, name, vw / 2, y - 12, 18, Lettering.Cream, a);
        }
    }
}
