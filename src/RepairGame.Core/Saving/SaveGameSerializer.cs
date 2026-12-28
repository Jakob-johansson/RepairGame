using System.Text.Json;
using System.Text.Json.Serialization;

namespace RepairGame.Core.Saving;

public static class SaveGameSerializer
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,

        // Names instead of numbers, so reordering an enum doesn't corrupt old saves.
        Converters = { new JsonStringEnumConverter() },

        // Fail on missing or null values instead of quietly loading zeros.
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true
    };

    public static string ToJson(SaveGame save) => JsonSerializer.Serialize(save, Options);

    /// <exception cref="JsonException">The text is not a complete save.</exception>
    /// <exception cref="NotSupportedException">The save has another format version.</exception>
    public static SaveGame FromJson(string json)
    {
        var save = JsonSerializer.Deserialize<SaveGame>(json, Options)
            ?? throw new JsonException("The save is empty.");

        if (save.Version != SaveGame.CurrentVersion)
            throw new NotSupportedException($"Save version {save.Version} is not supported.");

        return SavedNames.Renew(save);
    }
}
