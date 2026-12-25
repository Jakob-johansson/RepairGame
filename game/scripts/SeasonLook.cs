using Godot;
using RepairGame.Core.Town;

/// <summary>
/// What the season does to the town. The pictures in sprites/town have a version for each season, with _summer, _autumn or _winter
/// at the end of the name. The ones without are used in the spring, and when a season is missing.
/// </summary>
public static class SeasonLook
{
    private static int Today => GameSession.Instance.DayNumber;

    public static Season Now => Seasons.Of(Today);

    /// <summary>The name of the picture for this season, or the same name if there is no other.</summary>
    public static string PictureName(string name)
    {
        var seasonal = $"{name}_{Now.ToString().ToLowerInvariant()}";
        return ArtStyle.Find(seasonal) is null ? name : seasonal;
    }

    /// <summary>What it sounds like to walk outside. In the winter there is snow on everything.</summary>
    public static string Ground(string usual) => Now == Season.Winter ? "snow" : usual;

    /// <summary>Rain, snow or leaves, or null when the sky is empty today.</summary>
    /// <param name="area">Where it falls, or null for the whole street.</param>
    /// <param name="amount">1 is the whole street.</param>
    public static Node2D? CreateWeather(Rect2? area = null, float amount = 1)
    {
        var where = area ?? new Rect2(0, 80, 1152, 568);
        return Weather.IsRainy(Today) ? new Rain(where, (int)(240 * amount))
            : Weather.IsSnowy(Today) ? new Snow(where, (int)(180 * amount))
            : Now == Season.Autumn ? new Snow(where, Mathf.Max(3, (int)(26 * amount)), isLeaves: true)
            : null;
    }
}
