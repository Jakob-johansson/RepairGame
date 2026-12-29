using System.Collections.Generic;
using System.Linq;
using Godot;

/// <summary>
/// Plays sound effects from assets/sounds by name: Play("bell") plays bell.wav.
/// A missing file is silent, so sounds can be added and replaced freely.
/// Files with numbers (brush_1.wav, brush_2.wav...) are the same sound in several versions, and a new one is picked every time.
/// </summary>
public partial class SoundPlayer : Node
{
    private const string Folder = "res://assets/sounds/";
    private const int Voices = 8;
    private const string HasSound = "has_sound";
    private const float VoiceDb = -6;

    // Footsteps are heard all the time, so they stay in the background.
    private const float StepDb = -9;
    private const float ShyDb = -4;

    // The recording is low, and the music is always there at the same time.
    private const float PurrDb = 8;

    /// <summary>How long a shy sound waits to hear if there is something better to play.</summary>
    private const float ShyWait = 0.06f;

    private readonly Dictionary<string, AudioStream?> _streams = new();
    private readonly Dictionary<string, int> _versions = new();
    private readonly List<AudioStreamPlayer> _voices = new();
    private int _lastVersion;
    private string? _shySound;
    private float _shyLeft;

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
        _rain.Bus = GameSettings.BusOf(SoundChannel.Weather);
        _hum.Bus = GameSettings.BusOf(SoundChannel.Effects);
        AddChild(_rain);
        AddChild(_hum);

        for (var i = 0; i < Voices; i++)
        {
            var voice = new AudioStreamPlayer();
            AddChild(voice);
            _voices.Add(voice);
        }

        // Every button in the game, also the ones that are made later.
        GetTree().NodeAdded += OnNodeAdded;
    }

    public override void _ExitTree() => GetTree().NodeAdded -= OnNodeAdded;

    private void OnNodeAdded(Node node)
    {
        // A button that is moved to another place is added again, but should still only be heard once.
        if (node is BaseButton button && !button.HasMeta(HasSound))
        {
            button.SetMeta(HasSound, true);
            button.Pressed += () => PlayShyly("tap");
        }
    }

    private AudioStream? Find(string name)
    {
        if (!_streams.TryGetValue(name, out var stream))
        {
            var path = $"{Folder}{name}.wav";
            stream = _streams[name] = Files.Find<AudioStream>(path);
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
        if (_shySound is { } shy && (_shyLeft -= (float)delta) <= 0)
            Play(shy, ShyDb);

        if (!_hum.Playing)
            return;

        _humLeft -= (float)delta;
        var target = _humLeft > 0 ? 1f : 0f;
        var volume = Mathf.MoveToward(Mathf.DbToLinear(_hum.VolumeDb - HumDb), target, (float)delta * 5);
        _hum.VolumeDb = Mathf.LinearToDb(Mathf.Max(volume, 0.003f)) + HumDb;

        if (target == 0 && volume <= 0.01f)
            _hum.Stop();
    }

    /// <summary>
    /// Only plays if nothing else is heard at the same time. A button that opens a door should sound like a door,
    /// and one that does something quiet should sound like a button.
    /// </summary>
    public void PlayShyly(string name)
    {
        _shySound = name;
        _shyLeft = ShyWait;
    }

    /// <summary>One foot on the ground.</summary>
    /// <param name="ground">wood, stone, grass or snow.</param>
    public void PlayStep(string ground)
    {
        var shy = _shySound; // a step is not a reason for a button to be silent
        Play($"step_{ground}", StepDb + (float)GD.RandRange(-2.0, 0), (float)GD.RandRange(0.94, 1.06), SoundChannel.Steps);
        _shySound = shy;
    }

    /// <summary>A happy cat.</summary>
    public void PlayPurr() => Play("purr", PurrDb);

    /// <param name="volumeDb">Louder or quieter than usual. -6 is half as loud.</param>
    /// <param name="pitch">1 is the way it was made. Higher is lighter and faster.</param>
    public void Play(string name, float volumeDb = 0, float pitch = 1, SoundChannel channel = SoundChannel.Effects)
    {
        _shySound = null;
        var stream = Find(PickVersion(name));

        // When all voices are busy the sound is skipped. Nobody hears a seventh sound anyway.
        if (stream is null || _voices.Find(v => !v.Playing) is not { } voice)
            return;

        voice.Stream = stream;
        voice.VolumeDb = VoiceDb + volumeDb;
        voice.PitchScale = pitch;
        voice.Bus = GameSettings.BusOf(channel);
        voice.Play();
    }

    /// <summary>What a volume in the settings sounds like.</summary>
    public void Preview(SoundChannel channel)
    {
        var name = channel switch
        {
            SoundChannel.Steps => "step_wood",
            SoundChannel.Weather => "rain",
            SoundChannel.Music => "", // it's heard anyway
            _ => "coin"
        };

        // Rain is long, so only one at a time.
        foreach (var voice in _voices.Where(v => v.Bus == GameSettings.BusOf(SoundChannel.Weather)))
            voice.Stop();
        if (name != "")
            Play(name, channel == SoundChannel.Weather ? -8 : 0, channel: channel);
    }

    /// <summary>One of brush_1, brush_2... but never the same twice in a row. A sound with one file keeps its name.</summary>
    private string PickVersion(string name)
    {
        if (!_versions.TryGetValue(name, out var count))
        {
            while (ResourceLoader.Exists($"{Folder}{name}_{count + 1}.wav"))
                count++;
            _versions[name] = count;
        }

        if (count == 0)
            return name;

        var version = GD.RandRange(1, count);
        if (version == _lastVersion)
            version = version % count + 1;
        _lastVersion = version;
        return $"{name}_{version}";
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
            _rain.Stream ??= Files.Load<AudioStream>(path);
            _rain.Play();
        }
    }
}
