namespace RepairGame.Core.Stock;

/// <summary>The player's own notes: parts to order, and anything else worth remembering.</summary>
public class ShopNotes
{
    public const int MaxTexts = 6;
    public const int MaxTextLength = 40;
    public const int MaxOfEachPart = 20;

    private readonly Dictionary<PartKey, int> _parts = new();
    private readonly List<string> _texts = new();

    public IReadOnlyDictionary<PartKey, int> Parts => _parts;
    public IReadOnlyList<string> Texts => _texts;

    public int GetCount(PartKey part) => _parts.GetValueOrDefault(part);

    public void AddPart(PartKey part, int quantity = 1)
    {
        if (quantity <= 0)
            throw new ArgumentOutOfRangeException(nameof(quantity), "Quantity must be positive.");

        _parts[part] = Math.Min(GetCount(part) + quantity, MaxOfEachPart);
    }

    /// <summary>Crosses parts off the list. It's fine if they were never on it.</summary>
    public void RemovePart(PartKey part, int quantity = 1)
    {
        var left = GetCount(part) - quantity;
        if (left > 0)
            _parts[part] = left;
        else
            _parts.Remove(part);
    }

    public bool CanAddText(string text) => _texts.Count < MaxTexts && !string.IsNullOrWhiteSpace(text);

    public void AddText(string text)
    {
        if (!CanAddText(text))
            throw new InvalidOperationException("The note is empty, or there is no room for it.");

        text = text.Trim();
        _texts.Add(text.Length > MaxTextLength ? text[..MaxTextLength] : text);
    }

    public void RemoveText(int index) => _texts.RemoveAt(index);
}
