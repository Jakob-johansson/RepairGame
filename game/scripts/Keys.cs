using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Godot;

/// <summary>Something the player can do with a key of their own choice.</summary>
/// <param name="Action">Its name in Godot's InputMap, for Input.IsActionPressed("...").</param>
/// <param name="Name">What the settings call it.</param>
/// <param name="Usual">The key it has from the start.</param>
/// <param name="Extra">A second key that also works, as long as nothing else has it.</param>
public sealed record KeyAction(string Action, string Name, Key Usual, Key Extra = Key.None);

/// <summary>
/// Which key does what. The keys are put into Godot's InputMap here and not in the project settings, because the player can change them.
/// A text that names a key writes the action in braces, like "Journal ({journal})", and is shown with <see cref="Write"/>.
/// </summary>
public static partial class Keys
{
    public static readonly IReadOnlyList<KeyAction> All =
    [
        new("move_left", "Walk left", Key.A, Key.Left),
        new("move_right", "Walk right", Key.D, Key.Right),
        new("move_up", "Walk up", Key.W, Key.Up),
        new("move_down", "Walk down", Key.S, Key.Down),
        new("interact", "Use, talk", Key.E),
        new("phone", "Phone", Key.Tab),
        new("notes", "Notes", Key.N),
        new("journal", "Dad's journal", Key.J),
        new("tool_1", "Heat gun", Key.Key1),
        new("tool_2", "Pry tool", Key.Key2),
        new("tool_3", "Screwdriver", Key.Key3),
        new("tool_4", "Multimeter", Key.Key4),
        new("tool_5", "Glue", Key.Key5),
        new("tool_6", "Brush", Key.Key6),
        new("mute", "Sound on/off", Key.M),
        new("fullscreen", "Full screen", Key.F11)
    ];

    private const string Prefix = "key_";
    private const string Group = "names_keys";

    private static readonly Dictionary<string, Key> Chosen = new();

    public static void Load(ConfigFile file)
    {
        foreach (var action in All)
            Chosen[action.Action] = (Key)file.GetValue("game", Prefix + action.Action, (long)action.Usual).AsInt64();

        // Somebody has edited the file by hand.
        if (Chosen.Values.Distinct().Count() < All.Count)
            foreach (var action in All)
                Chosen[action.Action] = action.Usual;

        // Godot uses Tab, the arrows, Enter and Space to move between buttons. In this game that's done with the mouse.
        foreach (var name in new[] { "ui_focus_next", "ui_focus_prev", "ui_accept", "ui_left", "ui_right", "ui_up", "ui_down" })
            InputMap.ActionEraseEvents(name);
        Apply();
    }

    /// <summary>Gives an action a new key. If something else had that key, the two of them swap.</summary>
    /// <returns>What it swapped with, or null.</returns>
    public static KeyAction? Set(KeyAction action, Key key)
    {
        var other = All.FirstOrDefault(a => a != action && Chosen[a.Action] == key);
        if (other is not null)
            Choose(other, Chosen[action.Action]);

        Choose(action, key);
        Apply();
        return other;
    }

    public static void Reset()
    {
        foreach (var action in All)
            Choose(action, action.Usual);
        Apply();
    }

    /// <summary>Esc is for closing things, and the others are for Windows.</summary>
    public static bool CanUse(Key key) => key is not (Key.None or Key.Escape or Key.Meta or Key.Print or Key.Alt);

    /// <summary>The key, or the button when the player uses a gamepad.</summary>
    public static string NameOf(string action) => Gamepad.IsUsed ? Gamepad.NameOf(action) : KeyOf(action);

    public static string KeyOf(string action) => action is "cancel" or "menu" ? "Esc" : NameOf(Chosen[action]);

    /// <summary>"Journal ({journal})" becomes "Journal (J)".</summary>
    public static string Fill(string text)
    {
        if (!text.Contains('{'))
            return text;

        // On a gamepad there is one button for closing things, and a stick for walking.
        if (Gamepad.IsUsed)
            text = Closing().Replace(text, "{cancel}").Replace("{move_up}/{move_left}/{move_down}/{move_right}", "Stick").Replace("{move_left}/{move_right}", "Stick");

        foreach (var action in All.Select(a => a.Action).Append("cancel").Append("menu"))
            text = text.Replace($"{{{action}}}", NameOf(action));
        return text;
    }

    [GeneratedRegex(@"\{\w+\} / \{cancel\}")]
    private static partial Regex Closing();

    /// <summary>Puts a text with keys in it on a label or a button, and changes it when the player changes a key.</summary>
    /// <param name="property">"text", or "tooltip_text".</param>
    public static void Write(Control control, string text, string property = "text")
    {
        control.SetMeta(property, text);
        control.AddToGroup(Group);
        control.Set(property, Fill(text));
    }

    /// <summary>Which tool the player pressed the key of, or null.</summary>
    public static int? FindTool(InputEvent @event)
    {
        for (var i = 1; i <= 6; i++)
            if (@event.IsActionPressed($"tool_{i}"))
                return i - 1;
        return null;
    }

    private static void Choose(KeyAction action, Key key)
    {
        Chosen[action.Action] = key;
        GameSettings.Save(Prefix + action.Action, (long)key);
    }

    private static void Apply()
    {
        foreach (var action in All)
        {
            if (!InputMap.HasAction(action.Action))
                InputMap.AddAction(action.Action);
            InputMap.ActionEraseEvents(action.Action);

            Add(action.Action, Chosen[action.Action]);
            if (action.Extra != Key.None && !Chosen.ContainsValue(action.Extra))
                Add(action.Action, action.Extra);
        }

        Refresh();
    }

    /// <summary>Writes the names of the keys again, everywhere they are shown.</summary>
    public static void Refresh()
    {
        var tree = (SceneTree)Engine.GetMainLoop();
        foreach (var control in tree.GetNodesInGroup(Group))
            foreach (var property in new[] { "text", "tooltip_text" })
                if (control.HasMeta(property))
                    control.Set(property, Fill(control.GetMeta(property).AsString()));
    }

    // The physical key is the place on the keyboard, so the same fingers work on keyboards with other letters on them.
    private static void Add(string action, Key key) => InputMap.ActionAddEvent(action, new InputEventKey { PhysicalKeycode = key });

    private static string NameOf(Key key)
    {
        // What is printed on the key in that place.
        var printed = DisplayServer.GetName() == "headless" ? key : DisplayServer.KeyboardGetKeycodeFromPhysical(key);
        if (printed == Key.None)
            printed = key;

        // Letters, numbers and signs, also the Swedish ones.
        if (printed is > Key.Space and <= (Key)255)
            return ((char)printed).ToString().ToUpperInvariant();

        return printed switch
        {
            Key.Backspace => "Back",
            Key.Capslock => "Caps",
            Key.Pageup => "PgUp",
            Key.Pagedown => "PgDn",
            Key.Insert => "Ins",
            Key.Delete => "Del",
            >= Key.Kp0 and <= Key.Kp9 => $"Num {(int)(printed - Key.Kp0)}",
            _ => OS.GetKeycodeString(printed)
        };
    }
}
