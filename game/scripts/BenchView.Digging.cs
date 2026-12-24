using System.Collections.Generic;
using Godot;
using RepairGame.Core.Repairs;

// Repair by hand: the brush is pushed into the port (or between the vents of a laptop) and digs the lint out.
public partial class BenchView
{
	/// <summary>How much of the brush goes in, in pixels of its picture. The hairs are 17 long.</summary>
	private const int ShallowestDig = 5;
	private const int DeepestDig = 15;

	/// <summary>One push in and out, in screen pixels of moving the mouse.</summary>
	private const float DigStroke = 70f;

	private const float LintEvery = 26f;
	private const float LintLife = 1.6f;

	private sealed class LintBit
	{
		public Vector2 Position;
		public Vector2 Speed;
		public float Size;
		public float Age;
	}

	private readonly List<LintBit> _lint = new();
	private float _sinceLint;

	// Kept in a field, or the texture is freed while it is shown.
	private AtlasTexture? _brushOutside;

	private static readonly Color LintColor = new("#c9c2b4");

	/// <summary>The brush is by the port and something is in there. Green contacts are scrubbed flat instead.</summary>
	private bool IsDigging(out Rect2 place)
	{
		var (type, spot) = BrushSpot;
		place = spot;
		return _selectedTool == Tool.Brush && Device.GetComponent(type) is { IsDirty: true, IsCorroded: false }
			&& spot.Grow(26).HasPoint(_pointer);
	}

	/// <summary>The part of the brush that is inside is cut off, so it looks like the hairs are down in the hole.</summary>
	private void MoveDiggingBrush(Rect2 place)
	{
		var whole = _heldToolPicture!;
		var stroke = 0.5f - 0.5f * Mathf.Cos(_scrubbed / DigStroke * Mathf.Tau);
		var inside = _isHolding ? Mathf.RoundToInt(Mathf.Lerp(ShallowestDig, DeepestDig, stroke)) : 0;
		var size = whole.GetSize() - new Vector2(inside, 0);

		_brushOutside ??= new AtlasTexture();
		_brushOutside.Atlas = whole;
		_brushOutside.Region = new Rect2(new Vector2(inside, 0), size);
		_heldTool.Texture = _brushOutside;
		_heldTool.Size = size * ToolScale;
		_heldTool.PivotOffset = new Vector2(0, _heldTool.Size.Y / 2);

		// The port is in the bottom edge, so there the brush stands up. The vents are dug from the side.
		var sway = Mathf.Clamp((_pointer.X - place.GetCenter().X) / 60, -1, 1);
		_heldTool.Rotation = IsLaptop && IsCovered ? sway * 0.1f : Mathf.Pi / 2 - sway * 0.2f;
		_heldTool.Position = DigMouth(place) + (_isHolding ? Vector2.Zero : RestingGap) - _heldTool.PivotOffset;
	}

	private Vector2 RestingGap => IsLaptop && IsCovered ? new Vector2(6, 0) : new Vector2(0, 6);

	/// <summary>Where the brush goes in. It follows the mouse, but never leaves the hole.</summary>
	private Vector2 DigMouth(Rect2 place)
	{
		if (IsLaptop && IsCovered)
			return new Vector2(place.GetCenter().X, Mathf.Clamp(_pointer.Y, place.Position.Y + 12, place.End.Y - 12));

		var middle = place.GetCenter().X;
		return new Vector2(Mathf.Clamp(_pointer.X, middle - 5, middle + 5), place.End.Y - 2);
	}

	/// <summary>Lint flies out in time with the digging.</summary>
	private void ThrowOutLint(float moved, Rect2 place)
	{
		_sinceLint += moved;
		while (_sinceLint >= LintEvery)
		{
			_sinceLint -= LintEvery;
			var direction = IsLaptop && IsCovered ? new Vector2(1, (float)GD.RandRange(-0.7, 0.7)) : new Vector2((float)GD.RandRange(-0.9, 0.9), 1);
			_lint.Add(new LintBit
			{
				Position = DigMouth(place),
				Speed = direction * (float)GD.RandRange(70, 150),
				Size = GD.RandRange(2, 4) * 2
			});
		}
	}

	private void MoveLint(float delta)
	{
		foreach (var bit in _lint)
		{
			bit.Age += delta;
			bit.Position += bit.Speed * delta;
			bit.Speed *= Mathf.Exp(-5 * delta); // it lands on the mat and stays there for a moment
		}
		_lint.RemoveAll(bit => bit.Age > LintLife);
	}

	private void DrawFlyingLint()
	{
		foreach (var bit in _lint)
			DrawSquare(bit.Position, bit.Size, new Color(LintColor, Mathf.Clamp((LintLife - bit.Age) * 2.5f, 0, 1)));
	}

	/// <summary>The tuft that is left in the opening. It gets smaller the more is dug out.</summary>
	private void DrawTuft(Rect2 place)
	{
		var left = 1 - _scrubbed / ScrubLength;
		for (var i = 0; i < Mathf.CeilToInt(6 * left); i++)
		{
			var side = (i % 2 == 0 ? 1 : -1) * (i + 1) / 2;
			var at = IsLaptop && IsCovered
				? new Vector2(place.GetCenter().X - 4 + i * 5 % 9, place.GetCenter().Y + side * 13)
				: new Vector2(place.GetCenter().X + side * 5, place.End.Y - 2 - i % 2 * 2);
			DrawSquare(at, 4, LintColor);
		}
	}
}
