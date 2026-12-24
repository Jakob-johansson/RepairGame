using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using RepairGame.Core.Town;

/// <summary>
/// What all parts of town have in common: walking around, places to press E at, houses, walls and light.
/// Each district builds its own street on top of this. Time stands still here.
/// </summary>
public abstract partial class StreetView : Node2D
{
    private const float SpotRange = 56f;

    /// <summary>A place where the player can press E.</summary>
    private sealed record Spot(string Name, Vector2 Position, Action Run);

    private readonly List<Spot> _spots = new();
    private readonly List<Control> _panels = new();

    private readonly Node2D _glows = new();

    private StaticBody2D _walls = null!;
    private TownPlayer _player = null!;
    private Label _prompt = null!;

    protected static GameSession Session => GameSession.Instance;
    protected static bool IsEvening => TownHours.IsEvening(Session.Day);

    protected abstract Vector2 WorldSize { get; }
    protected abstract Vector2 StartPosition { get; }
    protected abstract string Hint { get; }

    /// <summary>Things in the street. Whoever stands further down the screen is drawn in front.</summary>
    protected Node2D Sorted { get; private set; } = null!;
    protected GameHud Hud { get; private set; } = null!;
    protected DialogueBox DialogueBox { get; private set; } = null!;

    /// <summary>Ground, houses, walls, light and things in the street.</summary>
    protected abstract void BuildStreet();

    /// <summary>Panels and places to press E at. The HUD exists now.</summary>
    protected abstract void BuildPlaces();

    public override void _Ready()
    {
        // CanvasModulate tints the whole world, but not the HUD, which is on a layer of its own.
        // The pictures in the evening style already have the right light, so there only people and loose things are tinted.
        if (!ArtStyle.IsModern)
            AddChild(new CanvasModulate { Color = new Color(IsEvening ? "#6a6c9e" : "#fff3e2") });

        _walls = new StaticBody2D();
        Sorted = new Node2D { YSortEnabled = true };
        if (ArtStyle.IsModern && IsEvening)
            Sorted.Modulate = new Color("#b9aad2");

        BuildStreet();

        AddChild(_walls);
        AddChild(Sorted);
        AddChild(_glows);

        _player = new TownPlayer { Position = StartPosition };
        Sorted.AddChild(_player);

        BuildCamera();
        BuildHud();
        BuildPlaces();
        Hud.Refresh(Hint);
    }

    public override void _PhysicsProcess(double delta)
    {
        var canWalk = !DialogueBox.Visible && !_panels.Any(p => p.Visible) && !Session.IsTransitioning;
        var direction = canWalk ? Input.GetVector("move_left", "move_right", "move_up", "move_down") : Vector2.Zero;
        _player.Walk(direction, delta);

        var spot = canWalk ? NearestSpot() : null;
        _prompt.Text = spot is null ? "" : $"[E] {spot.Name}";
        _prompt.Position = _player.Position + new Vector2(-150, ArtStyle.Pick(-100, -150));
        Hud.Refresh(Hint);
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (Session.IsTransitioning)
            return;

        var isInteract = @event.IsActionPressed("interact");
        if (!isInteract && !@event.IsActionPressed("cancel"))
            return;

        if (_panels.FirstOrDefault(p => p.Visible) is { } open)
            open.Visible = false;
        else if (isInteract)
            NearestSpot()?.Run();
        else
            return; // Nothing to close, so Esc opens the menu.

        GetViewport().SetInputAsHandled();
    }

    private Spot? NearestSpot() => _spots
        .Where(s => s.Position.DistanceTo(_player.Position) <= SpotRange)
        .MinBy(s => s.Position.DistanceTo(_player.Position));

    // --- For the districts ---

    protected void AddSpot(string name, Vector2 position, Action run) => _spots.Add(new Spot(name, position, run));

    /// <summary>A place that only has something to say.</summary>
    protected void AddClosedPlace(string name, Vector2 position, string message) =>
        AddSpot(name, position, () => Session.Message = message);

    /// <summary>A panel that is closed with E or Esc. The player stands still while it's open.</summary>
    protected T AddPanel<T>(T panel) where T : Control
    {
        Hud.AddChild(panel);
        _panels.Add(panel);
        return panel;
    }

    protected static void GoTo(string scene, string arrivalPoint)
    {
        Session.Message = "";
        Session.ChangeScene(scene, arrivalPoint);
    }

    /// <summary>An invisible wall. Turn on Debug > Visible Collision Shapes in Godot to see them.</summary>
    protected void Block(float left, float top, float right, float bottom) => _walls.AddChild(new CollisionShape2D
    {
        Shape = new RectangleShape2D { Size = new Vector2(right - left, bottom - top) },
        Position = new Vector2((left + right) / 2, (top + bottom) / 2)
    });

    protected static void Grass(PixelCanvas ground, Vector2 size)
    {
        ground.Rect(-200, -200, size.X + 400, size.Y + 400, "#5f8f55");

        // Tufts of grass. A fixed seed puts them in the same places every time.
        var random = new Random(7);
        for (var i = 0; i < 260; i++)
        {
            var (x, y) = (random.Next(0, (int)size.X / 4) * 4, random.Next(0, (int)size.Y / 4) * 4);
            if (i % 9 == 0)
                ground.Rect(x, y - 6, 4, 4, i % 2 == 0 ? "#f0e2c2" : "#e8d27a").Rect(x + 6, y, 4, 4, "#d99aa0");

            ground.Rect(x, y, 2, 6, "#7fae68").Rect(x + 4, y - 2, 2, 8, "#7fae68").Rect(x + 8, y + 2, 2, 4, "#4c7a43");
        }
    }

    protected static void Paving(PixelCanvas canvas, float x, float y, float width, float height, string color)
    {
        var seam = new Color(color).Darkened(0.3f);
        var light = new Color(color).Lightened(0.14f);
        canvas.Rect(x, y, width, height, color);

        var row = 0;
        for (var lineY = y; lineY < y + height; lineY += 24, row++)
        {
            canvas.Rect(x, lineY, width, 2, seam).Rect(x, lineY + 2, width, 2, light);
            for (var lineX = x + row % 2 * 24; lineX < x + width; lineX += 48)
            {
                var stone = Mathf.Min(24, y + height - lineY);
                canvas.Rect(lineX, lineY, 2, stone, seam).Rect(lineX + 2, lineY + 2, 2, stone - 2, light);
            }
        }
    }

    protected void AddSign(string text, Vector2 center)
    {
        var width = text.Length * 14 + 28;
        var board = new PixelCanvas { Position = center };
        board.Wood(-width / 2, -18, width, 36, "#68402b");
        AddChild(board);

        var label = UiFactory.CreateLabel(text);
        label.Size = new Vector2(width, 36);
        label.Position = center - label.Size / 2;
        label.HorizontalAlignment = HorizontalAlignment.Center;
        label.VerticalAlignment = VerticalAlignment.Center;
        label.AddThemeColorOverride("font_color", new Color("#f5dfb0"));
        AddChild(label);
    }

    /// <summary>A street lamp, with light around it in the evening.</summary>
    protected void AddLamp(float x, float y)
    {
        Sorted.AddChild(TownArt.Create("lamp", new Vector2(x, y), TownArt.Lamp));
        Block(x - 8, y - 10, x + 8, y + 2);
        AddGlow(new Vector2(x, y - ArtStyle.Pick(122, 146)), 2.2f);
    }

    /// <summary>Warm light. Only shown in the evening.</summary>
    protected void AddGlow(Vector2 position, float scale)
    {
        if (!IsEvening)
            return;

        var gradient = new Gradient();
        gradient.SetColor(0, Colors.White);
        gradient.SetColor(1, Colors.Black);

        // Light can't make a picture brighter than it is, so the evening style adds a little warmth on top instead.
        if (ArtStyle.IsModern)
        {
            _glows.AddChild(new Sprite2D
            {
                Position = position,
                Scale = Vector2.One * scale * 0.6f,
                Modulate = new Color("#ffb060", 0.2f),
                Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add },
                Texture = CreateGlowTexture(gradient)
            });
            return;
        }

        AddChild(new PointLight2D
        {
            Position = position,
            Color = new Color("#ffc06a"),
            Energy = 0.9f,
            TextureScale = scale,
            Texture = CreateGlowTexture(gradient)
        });
    }

    private static GradientTexture2D CreateGlowTexture(Gradient gradient) => new()
    {
        Gradient = gradient,
        Fill = GradientTexture2D.FillEnum.Radial,
        FillFrom = new Vector2(0.5f, 0.5f),
        FillTo = new Vector2(1f, 0.5f),
        Width = 256,
        Height = 256
    };

    /// <summary>The whole street as one picture. False means the classic one should be drawn.</summary>
    protected bool TryAddStreetPicture(string name) =>
        ArtStyle.TryAddPicture(this, $"town/{name}_{(IsEvening ? "evening" : "day")}", Vector2.Zero);

    protected void AddPerson(string name, Vector2 position) =>
        Sorted.AddChild(new CharacterSprite(CharacterLook.For(name), inTown: true) { Position = position });

    /// <summary>Whoever is here today according to their habits, with somebody to talk to if there is one.</summary>
    protected void AddTownsperson(TownPlace place, Vector2 position)
    {
        if (Townspeople.FindAt(place, Session.DayNumber, IsEvening) is not { } person)
            return;

        AddPerson(person, position);
        AddSpot(person, position + new Vector2(0, 14), () =>
        {
            if (Session.FindTownDialogue(person, place) is { } dialogue)
                DialogueBox.Open(dialogue);
            else
                Session.Message = $"{person} nods. You have already talked today.";
        });
    }

    // --- The same everywhere ---

    private void BuildCamera()
    {
        // The limits leave room for the dark bars of the HUD at the top and the bottom.
        _player.AddChild(new Camera2D
        {
            LimitLeft = 0,
            LimitRight = (int)WorldSize.X,
            LimitTop = -80,
            LimitBottom = (int)WorldSize.Y - 20 + 88,
            PositionSmoothingEnabled = true,
            PositionSmoothingSpeed = 8f
        });
    }

    private void BuildHud()
    {
        // On a layer of its own, so it stays in place on the screen while the camera moves.
        if (Weather.IsRainy(Session.DayNumber))
        {
            var sky = new CanvasLayer { Layer = 0 };
            sky.AddChild(new Rain());
            AddChild(sky);
        }

        // The prompt floats above everything in the street, and isn't darkened by the evening.
        var promptLayer = new CanvasLayer { Layer = 0, FollowViewportEnabled = true };
        AddChild(promptLayer);
        _prompt = UiFactory.CreateLabel();
        _prompt.Size = new Vector2(300, 32);
        _prompt.HorizontalAlignment = HorizontalAlignment.Center;
        UiFactory.AddOutline(_prompt);
        promptLayer.AddChild(_prompt);

        Hud = new GameHud { HasBars = true };
        AddChild(Hud);

        DialogueBox = new DialogueBox();
        Hud.AddChild(DialogueBox);
    }
}
