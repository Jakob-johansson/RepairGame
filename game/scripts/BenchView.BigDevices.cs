using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using RepairGame.Core.Devices;

/// <summary>
/// Everything that isn't a phone, on the mat. They are drawn in code until there is a sprite in assets/sprites/devices/,
/// for example "laptop_battery.png" or "tablet_closed.png". All positions are in mat pixels.
/// </summary>
public partial class BenchView
{
    private const string DeviceFolder = "res://assets/sprites/devices/";

    /// <param name="Parking">Where the part is put down when it's taken out. Null if it just goes away.</param>
    private sealed record BigPart(Rect2 Slot, Vector2? Parking = null);

    private static readonly Rect2 TabletBody = new(50, 98, 140, 204);
    private static readonly Rect2 LaptopLid = new(50, 36, 210, 126);
    private static readonly Rect2 LaptopHinge = new(50, 160, 210, 10);
    private static readonly Rect2 LaptopBase = new(50, 168, 210, 138);

    private static readonly Rect2 TabletShield = new(56, 106, 128, 174);
    private static readonly Rect2 TabletPort = new(111, 294, 18, 8);

    /// <summary>In the right edge, where the fan inside blows out.</summary>
    private static readonly Rect2 LaptopVents = new(246, 184, 16, 52);

    private static readonly Dictionary<ComponentType, BigPart> TabletParts = new()
    {
        [ComponentType.Battery] = new(new Rect2(60, 150, 78, 126), new Vector2(352, 98)),
        [ComponentType.Motherboard] = new(new Rect2(144, 112, 38, 76), new Vector2(352, 228)),
        [ComponentType.ChargingPort] = new(new Rect2(110, 286, 20, 12), new Vector2(404, 230)),
        [ComponentType.Screen] = new(new Rect2(206, 98, 140, 204))
    };

    private static readonly Dictionary<ComponentType, BigPart> LaptopParts = new()
    {
        [ComponentType.Battery] = new(new Rect2(62, 254, 144, 40), new Vector2(272, 262)),
        [ComponentType.Motherboard] = new(new Rect2(62, 180, 120, 64), new Vector2(272, 98)),
        [ComponentType.Fan] = new(new Rect2(190, 182, 54, 54), new Vector2(400, 98)),
        [ComponentType.ChargingPort] = new(new Rect2(232, 266, 26, 14), new Vector2(426, 274)),
        [ComponentType.Keyboard] = new(new Rect2(268, 184, 176, 66)),
        [ComponentType.Screen] = new(LaptopLid)
    };

    /// <summary>Where everything is on one kind of device.</summary>
    /// <param name="Name">What its pictures start with.</param>
    /// <param name="Opening">What gets full of dust, seen from the outside.</param>
    /// <param name="Screwed">The screws sit along the edges of this.</param>
    /// <param name="Beside">How far a part that lies beside the device is moved when it's taken out.</param>
    private sealed record BigLayout(string Name, Rect2 Body, Rect2 Opening, Rect2 Screwed, Dictionary<ComponentType, BigPart> Parts, Vector2 Beside)
    {
        /// <summary>The screen of a laptop has a place of its own, away from the cover.</summary>
        public Vector2 BesideOffset(ComponentType type) =>
            type == ComponentType.Screen && Name == "laptop" ? Desk(24, -14) : Desk(Beside.X, Beside.Y);
    }

    private static readonly BigLayout TabletLayout = new("tablet", TabletBody, TabletPort, TabletShield, TabletParts, new Vector2(30, 10));
    private static readonly BigLayout LaptopLayout = new("laptop", LaptopBase, LaptopVents, LaptopBase, LaptopParts, new Vector2(8, -34));

    private static BigLayout LayoutOf(DeviceModel model) =>
        model.IsWatch ? WatchLayout
        : model.IsHandheld ? HandheldLayout
        : model.HasPaste ? TvConsoleLayout
        : model.IsScrewed ? LaptopLayout : TabletLayout;

    private void DrawBigDevice()
    {
        if (IsWatch)
        {
            DrawWatch();
            return;
        }

        var layout = LayoutOf(Device.Model);
        var isLaptop = layout == LaptopLayout;

        if (IsCovered)
        {
            if (isLaptop)
                DrawClosedLaptop();
            else if (layout == TabletLayout)
                DrawClosedTablet();
            else if (layout == HandheldLayout)
                DrawClosedHandheld();
            else
                DrawClosedTvConsole();
            return;
        }

        AddArt(layout.Body, $"{layout.Name}_frame", DrawFrame);
        foreach (var (type, part) in layout.Parts)
            DrawBigPart(layout.Name, type, part);

        if (isLaptop)
            DrawHinge();
        if (Device.Assembly.IsShieldOn || IsFittingShield)
            AddArt(TabletShield, "tablet_shield", DrawShield);
    }

    private void DrawBigPart(string prefix, ComponentType type, BigPart part)
    {
        var name = $"{prefix}_{type.ToString().ToLowerInvariant()}";
        var isSeenFromInside = IsWatch && type == ComponentType.Screen; // as long as it's in there
        var draw = PartArt(type);
        var assembly = Device.Assembly;
        var component = Device.GetComponent(type);

        var isInHand = IsInHand(type);
        if (assembly.IsInstalled(type) && !isInHand)
        {
            var area = AddArt(part.Slot, isSeenFromInside ? $"{name}_inside" : name, draw);
            if (type == ComponentType.Screen && !isSeenFromInside)
                AddCracks(area);
            ShowStuckDisc(type, area);
            if (!assembly.IsConnected(type))
                area.Modulate = new Color(1, 1, 1, 0.6f);
            if (!assembly.IsShieldOn)
                AddMark(component, area.Position + MarkOffset);
            return;
        }

        // The frame of a console or a watch already has holes, and below the fan of a console is the chip.
        if (Device.Model.Category is DeviceCategory.Tablet or DeviceCategory.Laptop)
            AddArt(part.Slot, $"{prefix}_empty_{type.ToString().ToLowerInvariant()}", (c, w, h) => c.Inset(0, 0, w, h, "#1c1f26"));

        if (isInHand)
            return;

        // Screens and keyboards are too big for a spot of their own, so they lie beside their place.
        var old = AddArt(new Rect2(part.Parking ?? part.Slot.Position, part.Slot.Size), name, draw);
        if (type == ComponentType.Screen)
            AddCracks(old);
        ShowStuckDisc(type, old);
        old.Position = RestingRect(type).Position;
        old.Modulate = MarkOf(component) == PartMark.Broken ? BrokenTint : Colors.White;
        AddMark(component, old.Position + MarkOffset, isOut: true);
    }

    private void DrawClosedTablet()
    {
        var screen = AddArt(TabletBody, "tablet_closed", DrawScreen);
        AddCracks(screen);
        if (Device.Assembly.IsHeated)
        {
            screen.Modulate = new Color(1f, 0.8f, 0.65f);
        }

        var isDirty = Device.GetComponent(ComponentType.ChargingPort).IsDirty;
        AddArt(TabletPort, "tablet_port_outside", (c, w, h) =>
        {
            c.Inset(0, 4, w, h - 4, "#1c1f26");
            if (isDirty)
                DrawDust(c, w, h);
        });
    }

    private void DrawClosedLaptop()
    {
        AddCracks(AddArt(LaptopLid, "laptop_screen", DrawScreen));
        AddArt(LaptopBase, "laptop_closed", (c, w, h) =>
        {
            c.Box(0, 0, w, h, "#9aa4ad").Box(32, 32, 352, 132, "#373636");
            DrawKeys(c, 40, 40, 336, 116);
            c.Inset(140, 180, 140, 68, "#868f98");
        });
        DrawHinge();

        var isDirty = Device.GetComponent(ComponentType.Fan).IsDirty;
        AddArt(LaptopVents, "laptop_vents", (c, w, h) =>
        {
            // Slots that are open to the side, so there is no edge on the right.
            for (var y = 0; y < h - 4; y += 8)
                c.Rect(4, y, w - 8, 4, "#1e1a32").Rect(4, y + 4, w - 8, 2, "#cfcbe4");
            if (isDirty)
                DrawDust(c, w, h);
        });
    }

    /// <summary>Holds the screen and the rest together. It stays when the screen is taken out.</summary>
    private void DrawHinge() => AddArt(LaptopHinge, "laptop_hinge", (c, w, h) =>
        c.Rect(8, 4, w - 16, h - 8, "#2f3338").Box(60, 0, 60, h, "#5d666f").Box(w - 120, 0, 60, h, "#5d666f"));

    /// <summary>The model's own picture, devices/&lt;model id&gt;/&lt;name&gt;.png, or the one that all tablets or laptops share.</summary>
    private static string? FindDevicePicture(DeviceModel model, string name) =>
        new[] { $"{DeviceFolder}{model.Id}/{name}.png", $"{DeviceFolder}{name}.png" }.FirstOrDefault(path => ResourceLoader.Exists(path));

    /// <summary>A part: the sprite if there is one, otherwise drawn. The drawing gets its size in canvas units.</summary>
    private ColorRect AddArt(Rect2 matRect, string name, Action<PixelCanvas, float, float> draw)
    {
        var area = AddPiece(
            new Rect2(MatPoint(matRect.Position.X, matRect.Position.Y), matRect.Size * PixelScale), Colors.Transparent, "");

        if (FindDevicePicture(Device.Model, name) is { } path)
        {
            AddSprite(area, path);
            return area;
        }

        // Scaled so one art pixel is as big as a pixel in the mat.
        var canvas = new PixelCanvas { Scale = Vector2.One * PixelScale / PixelCanvas.Pixel };
        draw(canvas, matRect.Size.X * PixelCanvas.Pixel, matRect.Size.Y * PixelCanvas.Pixel);
        area.AddChild(canvas);
        return area;
    }

    // --- Drawings ---

    private static Action<PixelCanvas, float, float> PartArt(ComponentType type) => type switch
    {
        ComponentType.Battery => (c, w, h) =>
            c.Box(0, 0, w, h, "#2f3338").Rect(8, 10, w - 16, 10, "#a00a0a").Rect(8, h - 24, w * 0.5f, 4, "#797979")
                .Rect(8, h - 16, w * 0.35f, 4, "#797979").Box(w - 34, -6, 22, 12, "#e6bd5a"),
        ComponentType.Motherboard => (c, w, h) =>
            c.Box(0, 0, w, h, "#2e6b3a").Box(12, 12, 32, 32, "#1c1f26").Box(w - 32, h - 40, 22, 28, "#797979")
                .Rect(12, h - 20, w - 56, 4, "#7fae68").Rect(12, h - 12, w - 60, 2, "#e6bd5a").Rect(w - 22, 12, 10, 6, "#e6bd5a"),
        ComponentType.ChargingPort => (c, w, h) =>
            c.Box(0, 0, w, h, "#9c9fa0").Inset(10, 8, w - 20, h - 14, "#1c1f26"),
        ComponentType.Stick => (c, w, h) =>
            c.Box(0, 0, w, h, "#77719a").Ellipse(w / 2, h / 2, w / 2 - 8, h / 2 - 8, new Color("#2f3338")).Blob(w / 2, h / 2, w / 2, h / 2, "#4a5478"),
        ComponentType.CartridgeSlot => (c, w, h) =>
            c.Box(0, 0, w, h, "#9c9fa0").Inset(8, 10, w - 16, h - 14, "#1c1f26").Rect(14, 14, w - 28, 4, "#e6bd5a"),
        ComponentType.PowerSupply => (c, w, h) =>
            c.Box(0, 0, w, h, "#a09cba").Rect(12, 12, w - 24, h * 0.3f, "#e8c050").Rect(12, h * 0.6f, w - 24, 4, "#2f3338").Rect(12, h * 0.7f, w - 24, 4, "#2f3338"),
        ComponentType.DiscDrive => (c, w, h) =>
            c.Box(0, 0, w, h, "#5c4348").Box(32, 18, w - 64, h - 36, "#b4b0cc").Ellipse(w / 2, h / 2, h * 0.32f, h * 0.32f, new Color("#5a5470")),
        ComponentType.Crown => (c, w, h) => c.Rect(0, h / 2 - 4, w / 2, 8, "#cfcbe4").Box(w / 2, 2, w / 2, h - 4, "#77719a"),
        ComponentType.Sensor => (c, w, h) =>
            c.Ellipse(w / 2, h / 2, w / 2, h / 2, new Color("#77719a")).Ellipse(w / 2, h / 2, w / 4, h / 4, new Color("#2f7258")),
        ComponentType.Fan => (c, w, h) =>
        {
            c.Box(0, 0, w, h, "#5d666f").Ellipse(w / 2, h / 2, w / 2 - 10, h / 2 - 10, new Color("#1c1f26"));
            foreach (var (x, y) in new[] { (0f, -1f), (1f, 0f), (0f, 1f), (-1f, 0f), (0.7f, -0.7f), (0.7f, 0.7f), (-0.7f, 0.7f), (-0.7f, -0.7f) })
                c.Rect(w / 2 + x * 24 - 6, h / 2 + y * 24 - 6, 12, 12, "#868f98");
            c.Blob(w / 2, h / 2, 14, 14, "#9aa4ad");
        },
        ComponentType.Keyboard => (c, w, h) =>
        {
            c.Rect(w / 2 - 20, -10, 40, 12, "#e6bd5a").Box(0, 0, w, h, "#373636");
            DrawKeys(c, 10, 10, w - 20, h - 20);
        },
        _ => DrawScreen
    };

    private static void DrawScreen(PixelCanvas c, float w, float h) =>
        c.Box(0, 0, w, h, "#2f3338").Rect(12, 12, w - 24, h - 24, "#141a26")
            .Rect(24, 24, 6, h * 0.35f, "#24324a").Rect(36, 24, 4, h * 0.2f, "#24324a");

    private static void DrawFrame(PixelCanvas c, float w, float h) =>
        c.Box(0, 0, w, h, "#797f88").Inset(12, 12, w - 24, h - 24, "#454b55");

    private static void DrawShield(PixelCanvas c, float w, float h)
    {
        c.Box(0, 0, w, h, "#9aa4ad").Rect(24, 24, w - 48, 4, "#868f98").Rect(24, h - 28, w - 48, 4, "#868f98");
        foreach (var (x, y) in new[] { (10f, 10f), (w - 20, 10f), (10f, h - 20), (w - 20, h - 20) })
            c.Box(x, y, 10, 10, "#5d666f");
    }

    private static void DrawKeys(PixelCanvas c, float x, float y, float w, float h)
    {
        var rows = (int)(h / 20);
        for (var row = 0; row < rows; row++)
            for (var keyX = x + row % 2 * 6; keyX + 16 <= x + w; keyX += 20)
                c.Rect(keyX, y + row * 20, 16, 14, "#5d5d5d").Rect(keyX, y + row * 20, 16, 2, "#797979");
    }

    private static void DrawDust(PixelCanvas c, float w, float h)
    {
        for (var i = 0; i < 7; i++)
            c.Rect(4 + i * 37 % (w - 12), 4 + i * 23 % (h - 8), 8, 4, "#b8b2b2");
    }
}
