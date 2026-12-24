using System.Collections.Generic;
using Godot;

/// <summary>
/// Plays sound effects from assets/sounds by name: Play("bell") plays bell.wav.
/// A missing file is silent, so sounds can be added and replaced freely.
/// </summary>
public partial class SoundPlayer : Node
{
    private const string Folder = "res://assets/sounds/";
    private const int Voices = 6;

    private readonly Dictionary<string, AudioStream?> _streams = new();
    private readonly List<AudioStreamPlayer> _voices = new();

    private readonly AudioStreamPlayer _rain = new();

    // The sound of a tool that is held down.
    private const float HumDb = -13;
    private const float SilentDb = -50;
    private readonly AudioStreamPlayer _hum = new() { VolumeDb = SilentDb };
    private float _humLeft;

    public override void _Ready()
    {
        // The menu pauses the game, but its buttons still make sounds.
        ProcessMode = ProcessModeEnum.Always;
        AddChild(_rain);
        AddChild(_hum);

        for (var i = 0; i < Voices; i++)
        {
            var voice = new AudioStreamPlayer { VolumeDb = -6 };
            AddChild(voice);
            _voices.Add(voice);
        }
    }

    private AudioStream? Find(string name)
    {
        if (!_streams.TryGetValue(name, out var stream))
        {
            var path = $"{Folder}{name}.wav";
            stream = _streams[name] = ResourceLoader.Exists(path) ? GD.Load<AudioStream>(path) : null;
        }

        return stream;
    }

    /// <summary>An even sound for as long as this is called every frame. It fades in, and out again by itself.</summary>
    public void Hum(string name)
    {
        _humLeft = 0.1f;
        if (_hum.Playing || Find(name) is not { } stream)
            return;

        if (stream is AudioStreamWav wav)
        {
            wav.LoopMode = AudioStreamWav.LoopModeEnum.Forward;
            wav.LoopEnd = (int)(wav.GetLength() * wav.MixRate);
        }

        _hum.Stream = stream;
        _hum.VolumeDb = SilentDb;
        _hum.Play();
    }

    public override void _Process(double delta)
    {
        if (!_hum.Playing)
            return;

        _humLeft -= (float)delta;
        var target = _humLeft > 0 ? 1f : 0f;
        var volume = Mathf.MoveToward(Mathf.DbToLinear(_hum.VolumeDb - HumDb), target, (float)delta * 5);
        _hum.VolumeDb = Mathf.LinearToDb(Mathf.Max(volume, 0.003f)) + HumDb;

        if (target == 0 && volume <= 0.01f)
            _hum.Stop();
    }

    public void Play(string name)
    {
        var stream = Find(name);

        // When all voices are busy the sound is skipped. Nobody hears a seventh sound anyway.
        if (stream is null || _voices.Find(v => !v.Playing) is not { } voice)
            return;

        voice.Stream = stream;
        voice.Play();
    }

    /// <summary>Rain in the background, quieter when it's heard through a window. Safe to call every frame.</summary>
    public void SetRain(bool isRaining, bool isOutdoors)
    {
        const string path = Folder + "rain.wav";
        if (!isRaining || !ResourceLoader.Exists(path))
        {
            _rain.Stop();
            return;
        }

        _rain.VolumeDb = isOutdoors ? -14 : -26;
        if (!_rain.Playing)
        {
            // Starts over when it ends, because the file is only a few seconds long.
            _rain.Stream ??= GD.Load<AudioStream>(path);
            _rain.Play();
        }
    }
}
