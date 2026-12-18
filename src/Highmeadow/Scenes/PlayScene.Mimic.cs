using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Engine;
using Highmeadow.Play;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Scenes;

/// <summary>
/// A mimic's ambush. The chest shudders as the farmer lifts the lid, then bursts open, and its face
/// fills the whole screen, lunging closer with its fangs out, until the jaws slam shut on the farmer in a
/// red flash. Then it drops back to the floor as a monster to be fought like any other.
/// </summary>
public partial class PlayScene
{
    /// <summary>Where the mimic sits, and seconds since its lid was lifted (below zero: no ambush on).</summary>
    Vector2 _mimicAt;
    float _mimicT = -1;

    /// <summary>When the lid bursts open, when the face is closest and the jaws shut, and when it's over.</summary>
    const float MimicBurst = 0.42f, MimicBite = 1.05f, MimicFaceGone = 1.4f, MimicDone = 1.75f;

    /// <summary>The farmer is held still while the mimic bites.</summary>
    bool Ambushed => _mimicT >= 0;

    /// <summary>A chest that was a mimic all along has been opened at a tile.</summary>
    void MimicWakes(Point tile)
    {
        StopFishing();
        _mimicAt = new Vector2(tile.X * 16 + 8, tile.Y * 16 + 14);
        _mimicT = 0;
        _player.FaceTile(tile);
        Sfx("creak", 0.9f);
    }

    /// <summary>For a screenshot: the ambush held still at this moment (below zero: it plays).</summary>
    float _mimicHold = -1;

    void UpdateMimicAmbush(float dt)
    {
        if (_mimicT < 0) return;
        if (_mimicHold >= 0)
        {
            _mimicT = _mimicHold;
            return;
        }
        float was = _mimicT;
        _mimicT += dt;
        bool Past(float at) => was < at && _mimicT >= at;
        if (Past(MimicBurst))
        {
            Sfx("mimicroar", 1f);
            Sfx("chestburst", 0.9f);
            _shake = Math.Max(_shake, 0.25f);
            Parts.Splinters(_mimicAt - new Vector2(0, 10), Hex(0x8E5A32), Hex(0x4A2814), 8);
        }
        if (Past(MimicBite))
        {
            Sfx("chomp", 1f);
            _shake = Math.Max(_shake, 0.45f);
            _hitStop = Math.Max(_hitStop, 0.09f);
            HurtFrom(_mimicAt, Monsters.MimicAmbush, 120, 0.3f);
        }
        if (Past(MimicFaceGone))
        {
            // Down it drops, a monster now, wide awake and coming.
            var m = MakeMonster(MonsterKind.Mimic, _mimicAt, forceChampion: false);
            m.ShowNow();
            m.Noticed = true;
            _monsters.Add(m);
            _hud.Notice("A mimic! It was never a chest at all.", 3);
        }
        if (_mimicT >= MimicDone) _mimicT = -1;
    }

    /// <summary>The chest before it turns into a monster, in the world: rattling, then bursting open.</summary>
    void DrawMimicStandIn(SpriteBatch sb, Vector2 cam)
    {
        if (_mimicT < 0 || _mimicT >= MimicFaceGone) return;
        bool open = _mimicT >= MimicBurst;
        int frame = open ? Sprites.MimicGape : (int)(_mimicT * 18) % 3 == 0 ? Sprites.MimicHop : Sprites.MimicShut;
        float shake = open ? 0 : MathF.Round(MathF.Sin(_mimicT * 70) * (0.5f + _mimicT * 3));
        var at = new Vector2(MathF.Round(_mimicAt.X - cam.X + shake), MathF.Round(_mimicAt.Y - cam.Y));
        bool left = _player.Pos.X < _mimicAt.X;
        sb.Draw(Gfx.Glow, new Rectangle((int)at.X - 9, (int)at.Y - 3, 18, 5), Color.Black * 0.35f);
        sb.Draw(Sprites.Mimic, at, new Rectangle(frame * Sprites.MimicW, 0, Sprites.MimicW, Sprites.MimicH), Color.White, 0,
            new Vector2(left ? Sprites.MimicW - 1 - Sprites.MimicFeetX : Sprites.MimicFeetX, Sprites.MimicH - 1), 1,
            left ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0);
    }

    /// <summary>The bite, filling the screen: the face lunging in out of the dark, the jaws slamming shut, the red flash.</summary>
    void DrawMimicAmbush(SpriteBatch sb, float t)
    {
        if (_mimicT < MimicBurst) return;
        int vw = HighmeadowGame.ViewW, vh = HighmeadowGame.ViewH;
        float k = _mimicT;
        // A white flash as the lid bursts.
        if (k < MimicBurst + 0.1f) sb.Fill(new Rectangle(0, 0, vw, vh), Color.White * (1 - (k - MimicBurst) / 0.1f) * 0.8f);
        if (k >= MimicFaceGone + 0.25f) return;
        float fadeIn = Math.Clamp((k - MimicBurst) / 0.12f, 0, 1);
        float fadeOut = k < MimicFaceGone ? 1 : 1 - (k - MimicFaceGone) / 0.25f;
        float a = fadeIn * fadeOut;
        // The dark closes in behind it.
        sb.Fill(new Rectangle(0, 0, vw, vh), new Color(10, 2, 6) * (0.7f * a));
        bool bit = k >= MimicBite;
        // It comes at the screen faster and faster, then the snap.
        float lunge = Math.Clamp((k - MimicBurst) / (MimicBite - MimicBurst), 0, 1);
        float scale = bit ? 4.8f + Math.Max(0, 0.08f - (k - MimicBite)) * 6 : 2f + 2.6f * lunge * lunge;
        float jitter = bit ? MathF.Round(MathF.Sin(k * 120) * 4) : MathF.Round(MathF.Sin(k * 60) * (1 + lunge * 2));
        var src = new Rectangle(bit ? Sprites.MimicFaceW : 0, 0, Sprites.MimicFaceW, Sprites.MimicFaceH);
        var mid = new Vector2(vw / 2f + jitter, vh / 2f + 10 - lunge * 6 + (bit ? 6 : 0));
        sb.Draw(Sprites.MimicFace, mid, src, Color.White * a, 0, new Vector2(Sprites.MimicFaceW / 2f, Sprites.MimicFaceH / 2f), MathF.Round(scale * 2) / 2, SpriteEffects.None, 0);
        // The red flash of the bite, and the scrape of fangs across the screen.
        if (bit)
        {
            float red = Math.Max(0, 1 - (k - MimicBite) / 0.35f);
            sb.Fill(new Rectangle(0, 0, vw, vh), new Color(200, 10, 20) * (0.4f * red));
            for (int i = 0; i < 4; i++)
            {
                int x = vw / 2 - 90 + i * 60;
                for (int s = 0; s < 40; s++)
                    sb.Fill(x + s / 3, vh / 2 - 60 + s * 3, 3, 3, new Color(120, 0, 10) * (0.7f * red));
            }
        }
    }
}
