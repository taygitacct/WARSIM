using Microsoft.Xna.Framework.Audio;

namespace WarSimBettor.Game.Audio;

public sealed class ProceduralWarScore : IDisposable
{
    private const int SampleRate = 22050;
    private const int BeatsPerLoop = 32;
    private const float Tempo = 76;
    private const float BeatSeconds = 60f / Tempo;
    private static readonly int[][] Chords =
    [
        [38, 45, 50, 53],
        [34, 41, 46, 50],
        [36, 43, 48, 53],
        [41, 48, 53, 57],
        [38, 45, 50, 53],
        [33, 40, 45, 48],
        [34, 41, 46, 50],
        [36, 43, 48, 52]
    ];
    private static readonly int[] TrumpetPhrase =
    [
        67, -1, 70, 65, -1, 69, 64, -1,
        65, -1, 72, 70, -1, 67, 62, -1,
        70, -1, 67, 72, 69, -1, 65, -1,
        64, 67, 62, -1, 70, -1, 65, -1
    ];

    private readonly SoundEffect[] _sounds;
    private readonly SoundEffectInstance[] _voices;

    public float Volume { get; set; } = 1;

    public ProceduralWarScore()
    {
        _sounds =
        [
            CreateLoop(0),
            CreateLoop(1),
            CreateLoop(2),
            CreateLoop(3)
        ];
        _voices = _sounds.Select(sound =>
        {
            var voice = sound.CreateInstance();
            voice.IsLooped = true;
            return voice;
        }).ToArray();
    }

    public void Start()
    {
        foreach (var voice in _voices)
        {
            voice.Play();
        }
    }

    public void Update(float elapsedSeconds, float intensity)
    {
        intensity = Math.Clamp(intensity, 0, 1);
        var blend = 1 - MathF.Exp(-Math.Max(0, elapsedSeconds) * 0.8f);
        var masterVolume = Math.Clamp(Volume, 0, 2);
        var targetVolumes = new[]
        {
            0.34f + intensity * 0.03f,
            0.05f + intensity * 0.18f,
            0.08f + intensity * 0.16f,
            0.05f + intensity * 0.20f
        };
        var totalVolume = targetVolumes.Sum();
        var mixHeadroom = totalVolume > 0.98f ? 0.98f / totalVolume : 1;

        for (var index = 0; index < _voices.Length; index++)
        {
            var targetVolume = Math.Clamp(targetVolumes[index] * mixHeadroom * masterVolume, 0, 1);
            _voices[index].Volume += (targetVolume - _voices[index].Volume) * blend;
        }
    }

    public void Dispose()
    {
        foreach (var voice in _voices)
        {
            voice.Stop();
            voice.Dispose();
        }

        foreach (var sound in _sounds)
        {
            sound.Dispose();
        }
    }

    private static SoundEffect CreateLoop(int layer)
    {
        var duration = BeatsPerLoop * BeatSeconds;
        var sampleCount = (int)(SampleRate * duration);
        var samples = new short[sampleCount];
        var barSeconds = BeatSeconds * 4;

        for (var index = 0; index < sampleCount; index++)
        {
            var time = index / (float)SampleRate;
            var beat = time / BeatSeconds;
            var barIndex = (int)(beat / 4) % Chords.Length;
            var barProgress = beat % 4 / 4;
            var sample = layer switch
            {
                0 => SamplePad(time, barIndex, barProgress),
                1 => SamplePercussion(time, beat, barIndex),
                2 => SampleBrass(time, barIndex, time % barSeconds, barSeconds),
                _ => SampleTrumpet(time, beat)
            };
            var seamFade = Math.Clamp(Math.Min(time, duration - time) / 0.2f, 0, 1);
            samples[index] = (short)(Math.Clamp(sample * seamFade, -1, 1) * short.MaxValue * 0.72f);
        }

        var buffer = new byte[samples.Length * sizeof(short)];
        Buffer.BlockCopy(samples, 0, buffer, 0, buffer.Length);
        return new SoundEffect(buffer, SampleRate, AudioChannels.Mono);
    }

    private static float SamplePad(float time, int barIndex, float barProgress)
    {
        var blend = SmoothStep(0, 0.12f, barProgress);
        var previousChord = Chords[(barIndex + Chords.Length - 1) % Chords.Length];
        var currentChord = Chords[barIndex];
        var previous = SampleChord(previousChord, time, 0.5f);
        var current = SampleChord(currentChord, time, 0.5f);
        var lowDrone = MathF.Sin(MathF.Tau * MidiFrequency(26) * time) * 0.16f;
        var slowSurge = 0.84f + 0.16f * MathF.Sin(MathF.Tau * time / (BeatSeconds * 8));
        return ((previous * (1 - blend) + current * blend) * 0.34f + lowDrone) * slowSurge;
    }

    private static float SamplePercussion(float time, float beat, int barIndex)
    {
        var beatIndex = (int)beat;
        var beatInBar = beatIndex % 4;
        var beatPhase = beat % 1;
        var chord = Chords[barIndex];
        var bassFrequency = MidiFrequency(chord[0] - 12);
        var drumEnvelope = MathF.Exp(-beatPhase * (beatInBar == 0 ? 5.5f : 8));
        var kick = MathF.Sin(MathF.Tau * (bassFrequency - beatPhase * 16) * beatPhase) * drumEnvelope;
        var pulseEnvelope = MathF.Exp(-beatPhase * 4.5f);
        var pulseNote = MidiFrequency(chord[beatIndex % chord.Length]);
        var lowOstinato = MathF.Sin(MathF.Tau * pulseNote * beatPhase) * pulseEnvelope;
        var boomAccent = beatInBar == 0 || (beatInBar == 2 && barIndex % 2 == 1);
        var boomEnvelope = boomAccent ? MathF.Exp(-beatPhase * 4.2f) : 0;
        var boomPitch = 62 - beatPhase * 35;
        var boom = MathF.Sin(MathF.Tau * boomPitch * beatPhase) * boomEnvelope;
        var noiseEnvelope = MathF.Exp(-beatPhase * 12);
        var noise = (
            MathF.Sin(MathF.Tau * (177 + beatIndex * 13) * time) +
            MathF.Sin(MathF.Tau * (263 + beatIndex * 7) * time) * 0.5f) * noiseEnvelope;
        var accent = beatInBar is 0 or 2 ? 1f : 0.55f;
        return kick * 0.34f + lowOstinato * 0.18f + boom * 0.72f * accent + noise * 0.08f;
    }

    private static float SampleBrass(float time, int barIndex, float timeInBar, float barSeconds)
    {
        var attack = SmoothStep(0, 0.8f, timeInBar);
        var release = SmoothStep(0, 0.9f, barSeconds - timeInBar);
        var chord = Chords[barIndex];
        var body = SampleChord(chord, time, 2.2f);
        var lowHorn = MathF.Sin(MathF.Tau * MidiFrequency(chord[0] - 12) * time) * 0.18f;
        var upperFifth = MathF.Sin(MathF.Tau * MidiFrequency(chord[2] + 12) * time) * 0.22f;
        var swell = 0.68f + 0.32f * MathF.Sin(MathF.Tau * timeInBar / barSeconds);
        return (body * 0.52f + lowHorn + upperFifth) * attack * release * swell;
    }

    private static float SampleTrumpet(float time, float beat)
    {
        var beatIndex = (int)beat % TrumpetPhrase.Length;
        var note = TrumpetPhrase[beatIndex];
        if (note < 0)
        {
            return 0;
        }

        var beatPhase = beat % 1;
        var attack = SmoothStep(0, 0.08f, beatPhase);
        var release = 1 - SmoothStep(0.72f, 0.96f, beatPhase);
        var vibrato = MathF.Sin(MathF.Tau * 5.2f * time) * 0.025f;
        var phase = MathF.Tau * MidiFrequency(note) * time + vibrato;
        var tone = MathF.Sin(phase) +
                   MathF.Sin(phase * 2) * 0.48f +
                   MathF.Sin(phase * 3) * 0.28f +
                   MathF.Sin(phase * 4) * 0.12f;
        var breath = MathF.Sin(MathF.Tau * (880 + note * 3) * time) * 0.035f;
        return (tone + breath) * attack * release * 0.52f;
    }

    private static float SampleChord(IReadOnlyList<int> notes, float time, float brightness)
    {
        var sample = 0f;
        foreach (var note in notes)
        {
            var frequency = MidiFrequency(note);
            var phase = MathF.Tau * frequency * time;
            sample += MathF.Sin(phase) +
                      MathF.Sin(phase * 2) * brightness * 0.32f +
                      MathF.Sin(phase * 3) * brightness * 0.12f;
        }

        return sample / notes.Count;
    }

    private static float MidiFrequency(int note) =>
        440 * MathF.Pow(2, (note - 69) / 12f);

    private static float SmoothStep(float start, float end, float value)
    {
        var amount = Math.Clamp((value - start) / (end - start), 0, 1);
        return amount * amount * (3 - 2 * amount);
    }
}
