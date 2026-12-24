using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Highmeadow.Play;

/// <summary>The farmer on horseback: walking, running and jumping go on as they do on foot, only faster, and somebody else does the work.</summary>
public sealed partial class Player
{
    /// <summary>The horse under the farmer: its colour and what it wears; null on foot.</summary>
    public (string Coat, string? Barding)? Horse { get; private set; }
    public bool OnHorse => Horse != null;

    Vector2 _hoofAt;
    float _hoof, _idle;

    /// <summary>A hoof came down on this frame (for the sound).</summary>
    public bool Hoofbeat { get; private set; }

    public void GetOnHorse(string coat, string? barding)
    {
        if (Sitting) StandUp();
        if (!OnHorse) Bounce.Kick(2);
        Posing = Pose.None;
        SwingTimer = 0;
        _roll = -1;
        Horse = (coat, barding);
        _hoofAt = Pos;
    }

    public void GetOffHorse()
    {
        if (!OnHorse) return;
        Horse = null;
        _vel *= 0.2f;
        Bounce.Kick(1.4f);
    }

    /// <summary>For other farmers: on it or off it, as their game says.</summary>
    public void HorseAs((string Coat, string? Barding)? horse)
    {
        if (horse is { } h) { if (Horse != h) GetOnHorse(h.Coat, h.Barding); }
        else GetOffHorse();
    }

    /// <summary>The legs go as far as the ground does. Called once a frame, after the farmer has moved.</summary>
    public void StepHorse(float dt)
    {
        Hoofbeat = false;
        if (!OnHorse) return;
        float far = Vector2.Distance(_hoofAt, Pos);
        _hoofAt = Pos;
        if (far > 40) return;   // (that was a waystone)
        int beat = (int)(_hoof * (Running ? 3 : 4));
        _hoof += far / (Running ? 62 : 34);
        Hoofbeat = !InAir && far > 0.05f && (int)(_hoof * (Running ? 3 : 4)) != beat;
        _idle = far > 0.05f ? 0 : _idle + dt;
    }

    int HorseFrame
    {
        get
        {
            float k = _hoof - MathF.Floor(_hoof);
            if (InAir) return Sprites.SteedRun + (Falling ? 4 : 1);
            if (_idle < 0.06f && Moving) return Running ? Sprites.SteedRun + (int)(k * Sprites.SteedRuns) : Sprites.SteedWalk + (int)(k * Sprites.SteedWalks);
            return _clock % 5 < 0.35f ? Sprites.SteedSwish : 0;
        }
    }

    /// <summary>How high the saddle is just now, above the feet.</summary>
    float SeatLift(int frame) => frame < Sprites.SteedRun ? 0 : MathF.Sin((frame - Sprites.SteedRun) * MathF.Tau / Sprites.SteedRuns + 0.6f) * 1.8f;

    void DrawOnHorse(SpriteBatch sb, Vector2 feet, Appearance look)
    {
        var (coat, barding) = Horse!.Value;
        var sheet = Sprites.SteedSheet(coat, barding);
        int f = HorseFrame;
        var tint = HurtFlash > 0 && (int)(HurtFlash * 16) % 2 == 0 ? new Color(255, 150, 150) : Color.White;
        var fx = Dir == 2 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
        float up = MathF.Round(Z);
        sb.Draw(Gfx.Glow, new Rectangle((int)feet.X - (Dir >= 2 ? 19 : 9), (int)feet.Y - 4, Dir >= 2 ? 38 : 18, 8), Color.Black * 0.34f);
        Sun.Smudge(sb, feet, Dir >= 2 ? 32 : 14, 34, 1);
        var hoofs = new Vector2(feet.X, feet.Y + 1 - up);
        // (The horse's middle isn't the middle of its picture: there's more of it in front.)
        float ox = Dir == 2 ? Sprites.SteedW - Sprites.SteedMid : Dir == 3 ? Sprites.SteedMid : Sprites.SteedW / 2f;
        void Horse_(int row) => sb.Draw(sheet, hoofs, Sprites.SteedFrame(row, f), tint, 0, new Vector2(ox, Sprites.SteedGround), 1, fx, 0);
        var seat = new Vector2(feet.X, hoofs.Y - Sprites.SteedSeat - MathF.Round(SeatLift(f)));
        // Upright in the saddle, the hips on the seat and a leg down either side. At a gallop the body leans into it, the legs stay where the stirrups are.
        // (Seen from the front and behind the horse is short, so what's further back stands higher in the picture.)
        void Rider(float up)
        {
            var hips = seat + new Vector2(Dir == 2 ? 1 : Dir == 3 ? -1 : 0, -up);
            float lean = Running && Dir >= 2 ? Dir == 3 ? 0.12f : -0.12f : 0;
            sb.Draw(Sprites.FarmerSheet(look), hips, Sprites.FarmerFrame(Dir, Sprites.PoseRideLegs), tint, 0, new Vector2(8, 0), 1, fx, 0);
            sb.Draw(Sprites.FarmerSheet(look), hips, Sprites.FarmerFrame(Dir, Sprites.PoseRide), tint, lean, new Vector2(8, Sprites.RiderHips), 1, fx, 0);
        }
        switch (Dir)
        {
            case 0:
                Horse_(Sprites.SteedFront);
                Rider(4);
                Horse_(Sprites.SteedHead);
                break;
            case 1:
                Horse_(Sprites.SteedBack);
                Rider(1);
                break;
            default:
                Horse_(Sprites.SteedSide);
                Rider(0);
                break;
        }
        if (_shieldT > 0) DrawShield(sb, feet);
    }
}
