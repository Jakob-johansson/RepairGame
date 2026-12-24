using System.Text.Json;
using System.Text.Json.Serialization;
using RepairGame.Core.Devices;

namespace RepairGame.Core.Story;

/// <summary>A page of repair tips in Dad's journal.</summary>
/// <param name="Component">The part the page is about, or null for general advice.</param>
/// <param name="HandsText">Replaces the text when the player repairs by hand, or null when it's the same.</param>
public record JournalPage(string Title, string Text, ComponentType? Component = null, string? HandsText = null)
{
    public string TextFor(bool isHandsOn) => isHandsOn ? HandsText ?? Text : Text;

    private static readonly JsonSerializerOptions Options = new()
    {
        Converters = { new JsonStringEnumConverter() },
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true
    };

    public static IReadOnlyList<JournalPage> ListFromJson(string json) =>
        JsonSerializer.Deserialize<List<JournalPage>>(json, Options)
            ?? throw new JsonException("The journal file is empty.");
}
