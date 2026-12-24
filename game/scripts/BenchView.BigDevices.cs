using System;
using System.Collections.Generic;
using Godot;
using RepairGame.Core.Devices;

/// <summary>
/// Tablets and laptops on the mat. They are drawn in code until there is a sprite in assets/sprites/devices/,
/// for example "laptop_battery.png" or "tablet_closed.png". All positions are in mat pixels.
/// </summary>
public partial class BenchView
{
	private const string DeviceFolder = "res://assets/sprites/devices/";

	/// <param name="Parking">Where the part is put down when it's taken out. Null if it just goes away.</param>
	private sealed record BigPart(Rect2 Slot, Vector2? Parking = null);

	private static readonly Rect2 TabletBody = new(50, 98, 140, 204);
	private static readonly Rect2 LaptopLid = new(50, 96, 210, 92);
	private static readonly Rect2 LaptopBase = new(50, 192, 210, 114);

	private static readonly Rect2 TabletShield = new(56, 106, 128, 174);
	private static readonly Rect2 TabletPort = new(104, 290, 32, 12);
	private static readonly Rect2 LaptopVents = new(218, 198, 36, 58);

	private static readonly Dictionary<ComponentType, BigPart> TabletParts = new()
	{
		[ComponentType.Battery] = new(new Rect2(60, 150, 78, 126), new Vector2(352, 98)),
		[ComponentType.Motherboard] = new(new Rect2(144, 112, 38, 76), new Vector2(352, 228)),
		[ComponentType.ChargingPort] = new(new Rect2(106, 284, 28, 14), new Vector2(400, 230)),
		[ComponentType.Screen] = new(new Rect2(206, 98, 140, 204))
	};

	private static readonly Dictionary<ComponentType, BigPart> LaptopParts = new()
	{
		[ComponentType.Battery] = new(new Rect2(62, 262, 130, 36), new Vector2(272, 266)),
		[ComponentType.Motherboard] = new(new Rect2(62, 202, 112, 54), new Vector2(272, 98)),
		[ComponentType.Fan] = new(new Rect2(184, 202, 54, 54), new Vector2(390, 98)),
		[ComponentType.ChargingPort] = new(new Rect2(222, 268, 30, 16), new Vector2(410, 268)),
		[ComponentType.Keyboard] = new(new Rect2(272, 200, 150, 58)),
		[ComponentType.Screen] = new(LaptopLid)
	};

	private void DrawBigDevice()
	{
		var isLaptop = Device.Model.IsScrewed;

		if (IsCovered)
		{
			if (isLaptop)
				DrawClosedLaptop();
			else
				DrawClosedTablet();
			return;
		}

		if (isLaptop)
			AddArt(LaptopBase, "laptop_frame", DrawFrame, target: null);
		else
			AddArt(TabletBody, "tablet_frame", DrawFrame, target: null);

		var prefix = isLaptop ? "laptop" : "tablet";
		foreach (var (type, part) in isLaptop ? LaptopParts : TabletParts)
			DrawBigPart(prefix, type, part);

		if (Device.Assembly.IsShieldOn || IsFittingShield)
			AddArt(TabletShield, "tablet_shield", DrawShield, target: null);
	}

	private void DrawBigPart(string prefix, ComponentType type, BigPart part)
	{
		var name = $"{prefix}_{type.ToString().ToLowerInvariant()}";
		var draw = PartArt(type);
		var assembly = Device.Assembly;
		var component = Device.GetComponent(type);

		var isInHand = IsInHand(type);
		if (assembly.IsInstalled(type) && !isInHand)
		{
			var isConnected = assembly.IsConnected(type);
			var area = AddArt(part.Slot, name, draw, type);
			if (type == ComponentType.Screen)
				AddCracks(area);
			area.TooltipText = $"{type}{(isConnected ? "" : " (unplugged)")}{(component.IsReplaced ? " NEW" : "")}";
			if (!isConnected)
				area.Modulate = new Color(1, 1, 1, 0.6f);
			if (!assembly.IsShieldOn)
				AddMark(component, area.Position + MarkOffset);
			return;
		}

		var empty = AddArt(part.Slot, $"{prefix}_empty_{type.ToString().ToLowerInvariant()}", (c, w, h) => c.Inset(0, 0, w, h, "#1c1f26"), type);
		empty.TooltipText = $"{type} (empty)";

		AddGlow(type, new Rect2(empty.Position, empty.Size));

		if (isInHand)
			return;

		// Screens and keyboards are too big for a spot of their own, so they are only shown as taken out.
		// Repairing by hand, they lie beside their place so they can be dragged back.
		var old = AddArt(new Rect2(part.Parking ?? part.Slot.Position, part.Slot.Size), name, draw, target: null);
		if (type == ComponentType.Screen)
			AddCracks(old);
		if (UsesHands)
			old.Position = RestingRect(type).Position;
		old.MouseFilter = Control.MouseFilterEnum.Ignore;
		old.Modulate = MarkOf(component) == PartMark.Broken ? BrokenTint : Colors.White;
		if (part.Parking is null && !UsesHands)
			old.Modulate = new Color(old.Modulate, 0.3f);
		AddMark(component, old.Position + MarkOffset, isOut: true);
	}

	private void DrawClosedTablet()
	{
		var screen = AddArt(TabletBody, "tablet_closed", DrawScreen, target: null);
		AddCracks(screen);
		if (Device.Assembly.IsHeated)
		{
			screen.Modulate = new Color(1f, 0.8f, 0.65f);
			screen.TooltipText = "Adhesive warm";
		}

		var isDirty = Device.GetComponent(ComponentType.ChargingPort).IsDirty;
		AddArt(TabletPort, "tablet_port_outside", (c, w, h) =>
		{
			c.Inset(0, 4, w, h - 4, "#1c1f26");
			if (isDirty)
				DrawDust(c, w, h);
		}, ComponentType.ChargingPort).TooltipText = "ChargingPort";
	}

	private void DrawClosedLaptop()
	{
		AddCracks(AddArt(LaptopLid, "laptop_screen", DrawScreen, target: null));
		AddArt(LaptopBase, "laptop_closed", (c, w, h) =>
		{
			c.Box(0, 0, w, h, "#9aa4ad").Box(16, 12, 312, 116, "#373636");
			DrawKeys(c, 24, 20, 296, 100);
			c.Inset(136, 144, 120, 70, "#868f98");
		}, target: null);

		var isDirty = Device.GetComponent(ComponentType.Fan).IsDirty;
		AddArt(LaptopVents, "laptop_vents", (c, w, h) =>
		{
			c.Inset(0, 0, w, h, "#5d666f");
			for (var y = 12; y < h - 8; y += 12)
				c.Rect(10, y, w - 20, 4, "#1c1f26");
			if (isDirty)
				DrawDust(c, w, h);
		}, ComponentType.Fan).TooltipText = "Fan";
	}

	/// <summary>A clickable part: the sprite if there is one, otherwise drawn. The drawing gets its size in canvas units.</summary>
	private PixelHitArea AddArt(Rect2 matRect, string name, Action<PixelCanvas, float, float> draw, ComponentType? target)
	{
		var area = AddClickable(
			new Rect2(MatPoint(matRect.Position.X, matRect.Position.Y), matRect.Size * PixelScale), Colors.Transparent, "", target);

		var path = $"{DeviceFolder}{name}.png";
		if (ResourceLoader.Exists(path))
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
