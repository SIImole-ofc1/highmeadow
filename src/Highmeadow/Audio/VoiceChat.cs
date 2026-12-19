using Concentus;
using Concentus.Enums;
using Microsoft.Xna.Framework.Audio;

namespace Highmeadow.Audio;

/// <summary>
/// Talking while playing together: the microphone, squeezed small with Opus, sent through the relay, and
/// each other farmer's voice played back on a stream of its own. Talks by voice activation (when the
/// mic hears more than the quiet of the room) or while the push-to-talk key is held. Everything runs on
/// the game's thread, from <see cref="Update"/> and <see cref="Receive"/>.
/// </summary>
public sealed class VoiceChat : IDisposable
{
    public const int Rate = 16000;
    /// <summary>60 ms a packet: 17 a second while talking.</summary>
    const int Frame = Rate * 60 / 1000;
    const float Hangover = 0.45f;

    sealed class Speaker
    {
        public required IOpusDecoder Decoder;
        public required DynamicSoundEffectInstance Out;
        public float HeardT = 99;
        public float Level;
        public readonly short[] Pcm = new short[Frame * 2];
        public readonly byte[] Bytes = new byte[Frame * 4];
    }

    Microphone? _mic;
    byte[] _micBuf = Array.Empty<byte>();
    int _micRate;
    double _resamplePos;
    short _lastIn;
    readonly List<short> _gathered = new();
    readonly IOpusEncoder _enc;
    readonly byte[] _packet = new byte[400];
    readonly Dictionary<byte, Speaker> _speakers = new();
    float _openT, _quietT = 99;

    /// <summary>The microphone's loudness just now, 0 to 1 (for the mic icon).</summary>
    public float Level { get; private set; }

    /// <summary>Packets sent and heard, for test runs.</summary>
    public int Sent, Heard;

    /// <summary>Sending this farmer's voice right now.</summary>
    public bool Talking { get; private set; }

    /// <summary>The mic is open and listening.</summary>
    public bool Listening => _mic?.State == MicrophoneState.Started;

    /// <summary>Why there's no mic, when there isn't one.</summary>
    public string? Problem { get; private set; }

    /// <summary>A packet of this farmer's voice, ready to go.</summary>
    public Action<byte[]>? Send;

    /// <summary>Test runs: a hummed tone, on and off, instead of the microphone.</summary>
    public bool Tone;
    double _toneT;

    /// <summary>The microphone to listen to, by name; empty for the computer's default. Changing it reopens the mic.</summary>
    public string Device = "";
    string _opened = "";

    /// <summary>The names of the microphones this computer has (none if it can't tell).</summary>
    public static List<string> Microphones()
    {
        try
        {
            return Microphone.All.Select(m => m.Name).Where(n => !string.IsNullOrWhiteSpace(n)).Distinct().ToList();
        }
        catch (Exception ex) when (ex is InvalidOperationException or NoMicrophoneConnectedException or NullReferenceException
            or TypeInitializationException or DllNotFoundException or NoAudioHardwareException)
        {
            return new List<string>();
        }
    }

    /// <summary>A microphone's name without what the sound library puts in front of it.</summary>
    public static string ShortName(string name) =>
        name.StartsWith("OpenAL Soft on ", StringComparison.Ordinal) ? name["OpenAL Soft on ".Length..] : name;

    public VoiceChat()
    {
        _enc = OpusCodecFactory.CreateEncoder(Rate, 1, OpusApplication.OPUS_APPLICATION_VOIP);
        _enc.Bitrate = 16000;
        _enc.Complexity = 5;
        _enc.UseInbandFEC = false;
        _enc.SignalType = OpusSignal.OPUS_SIGNAL_VOICE;
    }

    /// <summary>Opens the default microphone. On a Mac the first time asks for permission.</summary>
    bool OpenMic()
    {
        if (_mic != null) return true;
        _openT = 3; // not again for a while, if it fails
        try
        {
            var mic = Device.Length > 0 ? Microphone.All.FirstOrDefault(m => m.Name == Device) ?? Microphone.Default : Microphone.Default;
            _opened = Device;
            if (mic == null)
            {
                Problem = "No microphone found.";
                return false;
            }
            mic.BufferDuration = TimeSpan.FromMilliseconds(100);
            _micBuf = new byte[mic.GetSampleSizeInBytes(mic.BufferDuration) * 2];
            _micRate = mic.SampleRate;
            mic.Start();
            _mic = mic;
            Problem = null;
            return true;
        }
        catch (Exception ex) when (ex is NoMicrophoneConnectedException or InvalidOperationException or ArgumentException or NullReferenceException)
        {
            Problem = "The microphone couldn't be opened.";
            _mic = null;
            return false;
        }
    }

    void CloseMic()
    {
        try { _mic?.Stop(); }
        catch (Exception ex) when (ex is InvalidOperationException or NoMicrophoneConnectedException) { }
        _mic = null;
        _gathered.Clear();
        Level = 0;
        Talking = false;
    }

    /// <summary>
    /// Every frame. <paramref name="on"/>: voice chat is wanted (playing together, switched on). <paramref name="open"/>:
    /// the mic may send (not muted; with push to talk, the key is held). <paramref name="threshold"/>: how loud
    /// counts as talking, for voice activation (0 with push to talk).
    /// </summary>
    public void Update(float dt, bool on, bool open, float threshold)
    {
        foreach (var s in _speakers.Values)
        {
            s.HeardT += dt;
            s.Level = Math.Max(0, s.Level - dt * 3);
        }
        if (!on)
        {
            if (_mic != null) CloseMic();
            return;
        }
        if (_mic != null && _opened != Device)
        {
            // Another microphone was picked: listen to that one from now on.
            CloseMic();
            _openT = 0;
        }
        _openT = Math.Max(0, _openT - dt);
        int got;
        if (Tone)
        {
            // 220 Hz, a second and a half on and one off, as 16-bit samples at the mic's own rate.
            _micRate = Rate;
            int n = (int)(dt * Rate);
            if (_micBuf.Length < n * 2) _micBuf = new byte[n * 2];
            for (int i = 0; i < n; i++)
            {
                _toneT += 1.0 / Rate;
                double loud = _toneT % 2.5 < 1.5 ? 0.25 : 0;
                short v = (short)(Math.Sin(_toneT * 2 * Math.PI * 220) * loud * 32767);
                _micBuf[i * 2] = (byte)v;
                _micBuf[i * 2 + 1] = (byte)(v >> 8);
            }
            got = n * 2;
        }
        else
        {
            if (_mic == null && (_openT > 0 || !OpenMic())) return;
            try { got = _mic!.GetData(_micBuf); }
            catch (Exception ex) when (ex is InvalidOperationException or NoMicrophoneConnectedException)
            {
                CloseMic();
                Problem = "The microphone stopped.";
                return;
            }
        }
        // To 16 kHz, a straight line between samples: plenty for a voice.
        double step = _micRate / (double)Rate;
        for (int i = 0; i + 1 < got; i += 2)
        {
            short sample = (short)(_micBuf[i] | (_micBuf[i + 1] << 8));
            while (_resamplePos <= 1)
            {
                _gathered.Add((short)(_lastIn + (sample - _lastIn) * _resamplePos));
                _resamplePos += step;
            }
            _resamplePos -= 1;
            _lastIn = sample;
        }
        Level = Math.Max(0, Level - dt * 2.5f);
        _quietT += dt;
        while (_gathered.Count >= Frame)
        {
            var frame = _gathered.GetRange(0, Frame).ToArray();
            _gathered.RemoveRange(0, Frame);
            double sum = 0;
            foreach (var s in frame) sum += s * (double)s;
            float rms = (float)Math.Sqrt(sum / Frame) / 32768f;
            Level = Math.Max(Level, Math.Min(1, rms * 6));
            if (rms >= threshold) _quietT = 0;
            bool talk = open && (threshold <= 0 || _quietT < Hangover);
            Talking = talk;
            if (!talk || Send == null) continue;
            int n = _enc.Encode(frame, Frame, _packet, _packet.Length);
            if (n <= 0) continue;
            Send(_packet.AsSpan(0, n).ToArray());
            Sent++;
        }
        if (!open) Talking = false;
    }

    /// <summary>A packet of someone's voice: decoded and queued on their stream, at this loudness.</summary>
    public void Receive(byte from, ReadOnlySpan<byte> packet, float volume)
    {
        if (!_speakers.TryGetValue(from, out var s))
        {
            s = new Speaker
            {
                Decoder = OpusCodecFactory.CreateDecoder(Rate, 1),
                Out = new DynamicSoundEffectInstance(Rate, AudioChannels.Mono),
            };
            _speakers[from] = s;
        }
        int n;
        try { n = s.Decoder.Decode(packet, s.Pcm, Frame, false); }
        catch (Exception ex) when (ex is OpusException or ArgumentException or IndexOutOfRangeException)
        {
            return;
        }
        if (n <= 0) return;
        Heard++;
        double sum = 0;
        for (int i = 0; i < n; i++)
        {
            short v = s.Pcm[i];
            sum += v * (double)v;
            s.Bytes[i * 2] = (byte)v;
            s.Bytes[i * 2 + 1] = (byte)(v >> 8);
        }
        s.Level = Math.Max(s.Level, Math.Min(1, (float)Math.Sqrt(sum / n) / 32768f * 6));
        s.HeardT = 0;
        // Too far behind (a hiccup on the line): drop what's waiting and catch up.
        if (s.Out.PendingBufferCount > 6) { s.Out.Stop(); }
        s.Out.SubmitBuffer(s.Bytes, 0, n * 2);
        s.Out.Volume = Math.Clamp(volume, 0, 1);
        // A little held back at the start, so the line doesn't stutter.
        if (s.Out.State != SoundState.Playing && s.Out.PendingBufferCount >= 2) s.Out.Play();
    }

    /// <summary>Someone is talking just now, and how loudly (for the waves by their name).</summary>
    public float SpeakerLevel(byte id) => _speakers.TryGetValue(id, out var s) && s.HeardT < 0.25f ? Math.Max(0.15f, s.Level) : 0;

    /// <summary>A farmer went home: their stream goes.</summary>
    public void Forget(byte id)
    {
        if (!_speakers.Remove(id, out var s)) return;
        s.Out.Stop();
        s.Out.Dispose();
    }

    public void Dispose()
    {
        CloseMic();
        foreach (var id in _speakers.Keys.ToList()) Forget(id);
    }
}
