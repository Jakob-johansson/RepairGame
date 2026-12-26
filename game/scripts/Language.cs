using System;
using Godot;
using RepairGame.Core.Texts;

/// <summary>
/// The language on the screen. Godot asks a Translation for the text of every label and button right before it is drawn, and ours answers with
/// the help of <see cref="Translator"/>. So the rest of the game can go on writing English, and a new language shows up everywhere at once.
/// </summary>
public sealed partial class Language : Translation
{
    /// <summary>What the settings show. The place in the list is what is saved.</summary>
    public static readonly string[] Names = ["English", "Svenska"];

    private const string English = "en";
    private const string Swedish = "sv";
    private const string Folder = "res://assets/texts/";

    private static Language? _swedish;

    private readonly Translator _translator;

    private Language(string locale, params string[] files)
    {
        Locale = locale;
        _translator = Translator.FromJson(Array.ConvertAll(files, FileAccess.GetFileAsString));
    }

    public static void Choose(int number)
    {
        if (number == 1 && _swedish is null)
        {
            _swedish = new Language(Swedish, Folder + "sv_dialogue.json", Folder + "sv_ui.json");
            TranslationServer.AddTranslation(_swedish);
        }

        TranslationServer.SetLocale(number == 1 ? Swedish : English);
    }

    /// <summary>For code that has to know how long a text is, or splits it. Labels and buttons do this by themselves.</summary>
    public static string Of(string text) => TranslationServer.GetLocale() == Swedish ? _swedish!.Find(text) ?? text : text;

    /// <summary>What the player has written is shown as it is.</summary>
    public static T KeepAsWritten<T>(T control) where T : Control
    {
        control.AutoTranslateMode = Node.AutoTranslateModeEnum.Disabled;
        return control;
    }

    public override StringName _GetMessage(StringName srcMessage, StringName context) => Find(srcMessage.ToString()) ?? "";

    private string? Find(string text) => _translator.Find(text);
}
