using Highmeadow.Audio;
using Highmeadow.Core.Net;
using Highmeadow.Engine;
using Highmeadow.Play;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace Highmeadow.Scenes;

/// <summary>
/// Voice chat while playing together: the mic opens when friends are here (and voice chat is on in
/// Settings), sends when it hears a voice or while V is held, and N mutes it. Voices come through the
/// host like everything else, a little quieter the further away the farmer is. The mic sits in the
/// bottom-left corner; whoever is talking has waves by their name.
/// </summary>
public sealed partial class PlayScene
{
    VoiceChat? _voice;
    bool _voiceWarned;
    float _talkT, _voiceLogT;
    // V held down: the mic button is pressed in and live, whatever the mic is hearing.
    bool _micHeld;
    float _micPressT = 9;

    bool VoiceWanted => _net is { Open: true } && _g.Settings.VoiceChat && (!_g.IsDevRun || _g.Dev.Voice);

    void ToggleMic()
    {
        var s = _g.Settings;
        s.MicMuted = !s.MicMuted;
        _g.SaveSettings();
        _hud.Notice(s.MicMuted ? Pads.InUse ? "Your mic is muted." : "Your mic is muted (N to unmute)." : "Your mic is on.", 2);
        Sfx("select", 0.5f);
    }

    void VoiceTick(float dt)
    {
        var s = _g.Settings;
        if (!VoiceWanted)
        {
            if (_voice != null)
            {
                _voice.Dispose();
                _voice = null;
            }
            return;
        }
        if (_voice == null)
        {
            try
            {
                _voice = new VoiceChat { Send = SendVoice, Tone = _g.Dev.VoiceTone };
            }
            catch (Exception ex) when (ex is TypeInitializationException or DllNotFoundException or InvalidOperationException)
            {
                Console.WriteLine("Voice chat couldn't start: " + ex.Message);
                return;
            }
        }
        // N mutes, V talks (unless a text field has the keys).
        if (!_g.Typing && In.Pressed(Keys.N)) ToggleMic();
        // Holding V always talks: with push to talk it's the only way, with voice activation it sends
        // even a quiet voice for as long as the key is down.
        bool held = !_g.Typing && In.Down(Keys.V);
        if (held && In.Pressed(Keys.V))
        {
            _micPressT = 0;
            if (s.MicMuted) _hud.Notice("Your mic is muted: press N to unmute it.", 2);
        }
        _micPressT += dt;
        _micHeld = held;
        _voice.Device = s.MicDevice;
        bool open = !s.MicMuted && (!s.PushToTalk || held);
        bool wasTalking = _voice.Talking;
        _voice.Update(dt, on: true, open, held ? 0 : s.MicThreshold);
        _talkT = _voice.Talking == wasTalking ? _talkT + dt : 0;
        if (_g.Dev.VoiceTone && (_voiceLogT += dt) > 3)
        {
            _voiceLogT = 0;
            Console.WriteLine($"voice: sent {_voice.Sent}, heard {_voice.Heard}, talking {_voice.Talking}, level {_voice.Level:0.00}");
        }
        if (_voice.Problem != null && !_voiceWarned)
        {
            _voiceWarned = true;
            _hud.Notice("Voice chat: " + _voice.Problem + " You can still hear the others.", 5);
        }
    }

    void SendVoice(byte[] packet)
    {
        if (_net == null) return;
        var msg = Wire.Message(Op.Voice, w =>
        {
            w.Write(_net.MyId);
            w.Write((ushort)packet.Length);
            w.Write(packet);
        });
        if (IsHosting) _net.Broadcast(msg);
        else _net.Send(msg);
    }

    /// <summary>A voice packet: played here, and on the host passed to everyone else.</summary>
    void HandleVoice(byte from, BinaryReader r)
    {
        byte who = r.ReadByte();
        int n = r.ReadUInt16();
        var packet = r.ReadBytes(n);
        if (IsHosting)
        {
            who = from;
            if (!_farmers.TryGetValue(from, out var f) || !f.Ready) return;
            var msg = Wire.Message(Op.Voice, w =>
            {
                w.Write(who);
                w.Write((ushort)packet.Length);
                w.Write(packet);
            });
            foreach (var other in ReadyFarmers)
                if (other.Id != from) _net!.SendTo(other.Id, msg);
        }
        else if (who == _net!.MyId) return;
        if (_voice == null || _g.Settings.VoiceLevel == 0) return;
        _voice.Receive(who, packet, VoiceVolume(who));
    }

    /// <summary>How loud a farmer's voice is here: the Voices setting, a little quieter the further they are.</summary>
    float VoiceVolume(byte id)
    {
        float v = _g.Dev.Silent ? 0 : _g.Settings.VoiceLevel / (float)Settings.MaxLevel * _g.Settings.MasterVolume;
        if (!_farmers.TryGetValue(id, out var f)) return v;
        if (f.State.Location != _s.World.BuildingId) return v * 0.4f;
        float d = Vector2.Distance(new Vector2(f.State.X, f.State.Y), _player.Pos);
        return v * Math.Clamp(1 - (d - 160) / 480f, 0.4f, 1);
    }

    /// <summary>The mic in the corner, while playing together with voice chat on.</summary>
    void DrawMic(SpriteBatch sb, int vh, float t)
    {
        if (_voice == null || _mode is Mode.Summary or Mode.Dead) return;
        var s = _g.Settings;
        MicIcon.Draw(sb, vh, s.MicColor, _voice.Level, _voice.Talking, s.MicMuted, s.PushToTalk, t, _talkT,
            s.MicMuted ? "N" : s.PushToTalk || _micHeld ? "V" : null, _micHeld, _micPressT);
    }

    /// <summary>Little waves by the names of the farmers talking.</summary>
    void DrawTalkers(SpriteBatch sb, Farmhand f, Vector2 at, int nameWidth, float t)
    {
        if (_voice == null) return;
        float level = _voice.SpeakerLevel(f.Id);
        if (level <= 0) return;
        MicIcon.Talking(sb, (int)at.X + nameWidth + 1, (int)at.Y, level, t, MicIcon.ColorOf(_g.Settings.MicColor));
    }

    void ForgetVoice(byte id) => _voice?.Forget(id);
}
