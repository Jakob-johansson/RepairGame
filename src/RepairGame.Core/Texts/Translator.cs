using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace RepairGame.Core.Texts;

/// <summary>
/// Turns the finished English texts of the game into another language, right before they are shown. Everything else in the game,
/// the saves too, only knows English.
/// A key can have holes, like "The {0} shows {1}V.", and what is in the holes is translated by itself.
/// In the translation "{0:the}" is the word with an article ("the battery" is looked up, and "{0:The}" starts with a capital), "{0:chip}" and
/// "{0:achip}" are "the power chip" and "power chip", "{0:low}" has no capital, and "{0:s}" is somebody's ("Lisas").
/// "{0?Den|Det}" is the first one for words like "porten" and the second one for words like "batteriet".
/// </summary>
public sealed partial class Translator
{
    private const int MaxRemembered = 20000;

    /// <summary>Holes inside holes. No real text is deeper than this.</summary>
    private const int MaxDepth = 4;

    /// <summary>A pattern with this much text of its own is right, even if what is in its holes is unknown.</summary>
    private const int LettersToTrust = 10;

    private readonly Dictionary<string, string> _texts;
    private readonly Dictionary<string, string> _capitals;
    private readonly List<Pattern> _patterns;
    private readonly Dictionary<(string Text, bool IsStrict), string?> _remembered = new();

    private sealed record Pattern(Regex Regex, string LongestPart, string Translation, int Letters);

    public Translator(IReadOnlyDictionary<string, string> texts)
    {
        _texts = new(texts);
        _capitals = texts.GroupBy(t => t.Key.ToUpperInvariant()).ToDictionary(g => g.Key, g => g.First().Value.ToUpperInvariant());

        // The one with the most text of its own is the one that fits best.
        _patterns = texts.Where(t => Hole().IsMatch(t.Key)).Select(t => CreatePattern(t.Key, t.Value)).OrderByDescending(p => p.Letters).ToList();
    }

    public static Translator FromJson(params string[] files)
    {
        var texts = new Dictionary<string, string>();
        foreach (var file in files)
            foreach (var (english, translation) in JsonSerializer.Deserialize<Dictionary<string, string>>(file)!)
                texts[english] = translation;
        return new(texts);
    }

    public IReadOnlyDictionary<string, string> Texts => _texts;

    /// <summary>The translation, or the same text again if there is none.</summary>
    public string Translate(string text) => Find(text) ?? text;

    /// <summary>The translation, or null.</summary>
    public string? Find(string text) => Find(text, 0, isStrict: false);

    /// <summary>True if no word of it is left in English, except for names.</summary>
    internal bool Knows(string text) => IsKnown(text, 0);

    /// <summary>True for numbers, signs and the like, that are the same in every language.</summary>
    private static bool IsWordless(string text) => !Word().IsMatch(Colouring().Replace(text, ""));

    // Strict = every word has to be known. Otherwise half a translation is better than none.
    private string? Find(string text, int depth, bool isStrict = true)
    {
        if (_texts.TryGetValue(text, out var translation))
            return translation;
        if (depth > MaxDepth || IsWordless(text))
            return null;

        // The same pieces are tried in many patterns, and the same labels are drawn again and again.
        if (_remembered.TryGetValue((text, isStrict), out var known))
            return known;
        if (_remembered.Count >= MaxRemembered)
            _remembered.Clear();
        return _remembered[(text, isStrict)] = FindNew(text, depth, isStrict);
    }

    private string? FindNew(string text, int depth, bool isStrict)
    {
        // Around it, like a space before the next label.
        var trimmed = text.Trim();
        if (trimmed != text)
            return Find(trimmed, depth, isStrict) is { } inside ? text.Replace(trimmed, inside) : null;

        if (text.Contains('\n'))
            return FindPattern(text, depth, isStrict: true) ?? FindParts(text.Split('\n'), "\n", depth, isStrict);
        if (Colouring().IsMatch(text))
            return FindParts(Colouring().Split(text), "", depth, isStrict);

        if (text == text.ToUpperInvariant() && _capitals.TryGetValue(text, out var capitals))
            return capitals;

        // A name in the middle of a sentence, like "booking page".
        if (char.IsLower(text[0]) && _texts.TryGetValue(Capital(text), out var capital))
            return Small(capital);

        var found = FindPattern(text, depth, isStrict: true) ?? FindSentences(text, depth, isStrict: true) ?? FindInside(text, depth);
        return found is null && !isStrict
            ? FindPattern(text, depth, isStrict: false) ?? FindSentences(text, depth, isStrict: false)
            : found;
    }

    // Short patterns like "{0} and {1}" fit nearly everything, so first of all what is in the holes has to make sense too.
    private string? FindPattern(string text, int depth, bool isStrict)
    {
        foreach (var pattern in _patterns)
        {
            if (!isStrict && pattern.Letters < LettersToTrust)
                return null;
            if (!text.Contains(pattern.LongestPart) || pattern.Regex.Match(text) is not { Success: true } match)
                continue;
            if (isStrict && match.Groups.Values.Skip(1).Any(g => !IsKnown(g.Value, depth + 1)))
                continue;

            return Hole().Replace(pattern.Translation, hole => Fill(match.Groups["h" + hole.Groups[1].Value].Value, hole, depth));
        }

        return null;
    }

    private bool IsKnown(string text, int depth) => IsWordless(text) || Name().IsMatch(text) || Find(text, depth) is not null;

    // Numbers and signs around something: "+ Battery", "Today (16:30)", "Cheap 510 kr".
    private string? FindInside(string text, int depth)
    {
        var parts = Around().Match(text);
        return parts.Groups[2].Value is var inside && inside.Length < text.Length && Find(inside, depth) is { } found
            ? parts.Groups[1].Value + found + parts.Groups[3].Value
            : null;
    }

    private string Fill(string word, Match hole, int depth)
    {
        if (hole.Groups[3].Success)
            return hole.Groups[Look("the " + word) is { } known && known.EndsWith('t') ? 4 : 3].Value;

        var form = hole.Groups[2].Value;
        var plain = Find(word, depth + 1) ?? Find(word, depth + 1, isStrict: false) ?? word;
        if (form is "The" or "Chip" or "Achip")
            return Capital(Form(form.ToLowerInvariant()));
        return Form(form);

        string Form(string name) => name switch
        {
            "the" => Look("the " + word) ?? plain,
            "chip" => Look($"the {word} chip") ?? plain,
            "achip" => Look(word + " chip") ?? plain,
            "s" => plain.EndsWith('s') || plain.EndsWith('x') || plain.EndsWith('z') ? plain : plain + "s",

            // Only words that were translated. A name keeps its capital.
            "low" when plain != word => Small(plain),
            _ => plain
        };
    }

    private string? Look(string text) => _texts.GetValueOrDefault(text) ?? _texts.GetValueOrDefault(text.ToLowerInvariant());

    private static string Small(string text) => char.ToLower(text[0]) + text[1..];

    private static string Capital(string text) => text == "" ? text : char.ToUpper(text[0]) + text[1..];

    // Texts that are put together from whole sentences. The longest beginning that is known goes first.
    private string? FindSentences(string text, int depth, bool isStrict)
    {
        var ends = SentenceEnd().Matches(text).Select(m => m.Index).ToList();
        for (var i = ends.Count - 1; i >= 0; i--)
        {
            var (first, rest) = (text[..ends[i]], text[(ends[i] + 1)..]);
            var name = first.EndsWith('.') && _texts.TryGetValue(first[..^1], out var known) ? known + "." : null;
            if ((_texts.GetValueOrDefault(first) ?? name ?? FindPattern(first, depth, isStrict: true)) is { } start
                && (Find(rest, depth, isStrict) ?? (isStrict && !IsKnown(rest, depth) ? null : rest)) is { } end)
                return $"{start} {end}";
        }

        return !isStrict && ends.Count > 0 && Find(text[(ends[0] + 1)..], depth, false) is { } last ? $"{text[..ends[0]]} {last}" : null;
    }

    private string? FindParts(string[] parts, string sign, int depth, bool isStrict)
    {
        var found = parts.Select(p => Find(p, depth, isStrict)).ToList();
        return found.All(f => f is null) || (isStrict && parts.Any(p => !IsKnown(p, depth))) ? null : string.Join(sign, found.Zip(parts, (f, p) => f ?? p));
    }

    private static Pattern CreatePattern(string key, string translation)
    {
        var regex = new StringBuilder("^");
        var (longest, letters, at) = ("", 0, 0);
        var seen = new HashSet<string>();
        foreach (Match hole in Hole().Matches(key))
        {
            AddText(key[at..hole.Index]);
            var name = "h" + hole.Groups[1].Value;
            regex.Append(seen.Add(name) ? $"(?<{name}>.+?)" : $@"\k<{name}>");
            at = hole.Index + hole.Length;
        }

        AddText(key[at..]);
        return new(new Regex(regex.Append('$').ToString(), RegexOptions.CultureInvariant), longest, translation, letters);

        void AddText(string part)
        {
            regex.Append(Regex.Escape(part));
            letters += part.Length;
            if (part.Length > longest.Length)
                longest = part;
        }
    }

    [GeneratedRegex(@"\{(\w+)(?::(\w+)|\?([^|}]*)\|([^}]*))?\}")]
    public static partial Regex Hole();

    [GeneratedRegex(@"[\p{L}]{2,}")]
    private static partial Regex Word();

    /// <summary>Like "Nils", "Qelvo 4 Pro" or "Pomelo X, 829 kr".</summary>
    [GeneratedRegex(@"^[^\p{L}]*(?:(?:\p{Lu}\p{L}*|kr)[^\p{L}'.!?]*){1,6}$")]
    private static partial Regex Name();

    [GeneratedRegex(@"^((?:[^\p{L}]|\b\p{L}\b)*)(.*?)((?:[^\p{L}]|\b\p{L}\b|\bkr\b)*)$")]
    private static partial Regex Around();

    /// <summary>What a RichTextLabel has around its words. Kept by Split, because of the group.</summary>
    [GeneratedRegex(@"(\[/?(?:color|url)[^\]]*\])")]
    private static partial Regex Colouring();

    [GeneratedRegex(@"(?<=[.!?""]) (?=[A-Z""0-9])")]
    private static partial Regex SentenceEnd();
}
