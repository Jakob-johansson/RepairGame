using System;
using Godot;

/// <summary>A volume as ten small blocks. Click on one, or drag along them.</summary>
public partial class VolumeBar : Control
{
    private const float Step = 22;
    private static readonly Vector2 Block = new(18, 24);

    private int _value;

    public event Action<int>? Chosen;

    public VolumeBar()
    {
        CustomMinimumSize = new Vector2(Step * GameSettings.MaxVolume - (Step - Block.X), Block.Y);
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
    }

    public void Show(int value)
    {
        _value = value;
        QueueRedraw();
    }

    public override void _GuiInput(InputEvent @event)
    {
        if (@event is not InputEventMouse { ButtonMask: MouseButtonMask.Left } mouse)
            return;

        var value = Mathf.Clamp(Mathf.CeilToInt(mouse.Position.X / Step), 0, GameSettings.MaxVolume);
        if (value != _value)
            Chosen?.Invoke(value);
        AcceptEvent();
    }

    public override void _Draw()
    {
        for (var i = 0; i < GameSettings.MaxVolume; i++)
        {
            var place = new Rect2(new Vector2(i * Step, 0), Block);
            var isLit = i < _value;
            DrawRect(place, new Color("#120f1c"));
            DrawRect(place.Grow(-2), new Color(isLit ? "#d9a566" : "#1a1e33"));

            // Light from above, like on the buttons.
            DrawRect(new Rect2(place.Position + new Vector2(2, 2), new Vector2(Block.X - 4, 2)), new Color(isLit ? "#ffd890" : "#46527a"));
        }
    }
}
