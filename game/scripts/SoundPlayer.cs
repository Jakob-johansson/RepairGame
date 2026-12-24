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

    public bool IsMuted { get; private set; }

    private readonly AudioStreamPlayer _rain = new();

    public override void _Ready()
    {
        AddChild(_rain);

        for (var i = 0; i < Voices; i++)
        {
            var voice = new AudioStreamPlayer { VolumeDb = -6 };
            AddChild(voice);
            _voices.Add(voice);
        }
    }

    public void Play(string name)
    {
        if (IsMuted)
            return;

        if (!_streams.TryGetValue(name, out var stream))
        {
            var path = $"{Folder}{name}.wav";
            stream = _streams[name] = ResourceLoader.Exists(path) ? GD.Load<AudioStream>(path) : null;
        }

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
        if (!isRaining || IsMuted || !ResourceLoader.Exists(path))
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

    public void ToggleMute() => IsMuted = !IsMuted;
}
