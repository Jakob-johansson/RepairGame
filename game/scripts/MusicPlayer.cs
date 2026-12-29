using System.Collections.Generic;
using Godot;

/// <summary>
/// The music, one song for every kind of place. assets/music/cafe.mp3 is played at the cafe, and a missing file is silent.
/// The songs are made by tools/make_music.py. A song that is left goes on from the same place when the player comes back,
/// and after every time it has been played there is a pause, so nobody gets tired of it.
/// </summary>
public partial class MusicPlayer : Node
{
    private const string Folder = "res://assets/music/";
    private const float NormalDb = -8;
    private const float SilentDb = -60;
    private const float FadeInSeconds = 2.5f;
    private const float FadeOutSeconds = 1.2f;

    // At the bench the music comes from the next room, so the tools can be heard.
    private const float OpenHz = 18000;
    private const float NextRoomHz = 700;
    private const float NextRoomDb = -7;

    private readonly Dictionary<string, float> _places = new();
    private readonly AudioStreamPlayer _player = new() { VolumeDb = SilentDb };
    private readonly AudioEffectLowPassFilter _wall = new() { CutoffHz = OpenHz };

    private string _song = "";
    private float _volume; // 0 to 1
    private float _behindWall; // 0 to 1
    private float _pause;

    public override void _Ready()
    {
        // The music goes on while the menu is open.
        ProcessMode = ProcessModeEnum.Always;
        _player.Bus = GameSettings.BusOf(SoundChannel.Music);
        AudioServer.AddBusEffect(AudioServer.GetBusIndex(_player.Bus), _wall);
        AddChild(_player);
        _player.Finished += OnFinished;
    }

    public static string SongFor(Node? scene, bool isEvening) => scene switch
    {
        TitleView or LongTableView => "title",
        CafeView => "cafe",
        BarView => "bar",
        ParkView => "park",
        SuneView => "sune",
        StreetView => isEvening ? "town_evening" : "town_day",
        null => "",
        _ => isEvening ? "shop_evening" : "shop_day"
    };

    /// <summary>Safe to call every frame.</summary>
    public void Update(Node? scene, bool isEvening, float delta)
    {
        // Between two rooms there is no scene for a moment.
        var wanted = scene is null ? _song : SongFor(scene, isEvening);
        if (wanted == _song)
        {
            _volume = Mathf.MoveToward(_volume, 1, delta / FadeInSeconds);
        }
        else
        {
            _volume = _player.Playing ? Mathf.MoveToward(_volume, 0, delta / FadeOutSeconds) : 0;
            if (_volume == 0)
                Change(wanted);
        }

        if (_pause > 0 && (_pause -= delta) <= 0)
            _player.Play();

        _behindWall = Mathf.MoveToward(_behindWall, scene is BenchView ? 1 : 0, delta / 0.8f);
        _wall.CutoffHz = OpenHz * Mathf.Pow(NextRoomHz / OpenHz, _behindWall);
        _player.VolumeDb = Mathf.Max(SilentDb, Mathf.LinearToDb(Mathf.Max(_volume, 0.001f)) + NormalDb + NextRoomDb * _behindWall);
    }

    private void Change(string song)
    {
        if (_player.Playing)
            _places[_song] = _player.GetPlaybackPosition();

        _player.Stop();
        _pause = 0;
        _song = song;
        var path = $"{Folder}{song}.mp3";
        if (!ResourceLoader.Exists(path))
            return;

        _player.Stream = Files.Load<AudioStream>(path);
        _player.Play(_places.GetValueOrDefault(song));
    }

    private void OnFinished()
    {
        _places.Remove(_song);
        _pause = (float)GD.RandRange(12.0, 25.0);
    }
}
