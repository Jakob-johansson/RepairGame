using Godot;
using RepairGame.Core.Devices;
using RepairGame.Core.Repairs;

// Repair by hand: the flat cables to what lies beside the open device. A screen that has been folded out still hangs
// in its cable, and light runs through it as long as the power is in. It only comes out when the player pulls it away and lets go.
public partial class BenchView
{
    private const float CableWidth = 14f;

    /// <summary>How far the part can be pulled before letting go means that the cable comes out.</summary>
    private const float CableReach = 26f;
    private const float SparkSeconds = 0.9f;

    private static readonly Color CableEdge = new("#4a2416");
    private static readonly Color CableColor = new("#c06a2c");
    private static readonly Color CableTrace = new("#e8a558");
    private static readonly Color CableAlarm = new("#e84a3c");
    private static readonly Color CableLight = new("#fff0a0");
    private static readonly Color ContactGold = new("#ffd76a");

    private float _sparksLeft;

    /// <summary>A cable from its socket in the device to the edge of the part.</summary>
    private readonly record struct Cable(Vector2 Socket, Vector2 End, bool IsUpright);

    private bool HasCable(ComponentType type) => !IsWatch && IsBesideBody(type);

    private Cable CableOf(ComponentType type)
    {
        var body = IsPhone && PhonePath(PhoneFramePath, "phone_frame") is var frame && ResourceLoader.Exists(frame) ? DrawnRect(frame) : BodyRect;
        var part = PartRect(type);

        // The lid of a laptop sits right above the rest of it, and everything else to the right.
        if (type != CoverPart)
            return new Cable(new Vector2(body.GetCenter().X, body.Position.Y + 8), new Vector2(body.GetCenter().X, part.End.Y - 6), true);

        var left = IsPhone && TryGetSprite(type, out var path) ? part.Position.X + GetUsedRect(path, Files.Load<Texture2D>(path)).Position.X * PixelScale : part.Position.X;
        var height = Device.Model.Category switch
        {
            DeviceCategory.Phone => 0.2f,
            DeviceCategory.Tablet => 0.3f,
            _ => 0.54f
        };
        var y = body.Position.Y + body.Size.Y * height;
        return new Cable(new Vector2(body.End.X - 8, y), new Vector2(left + 2, y), false);
    }

    /// <summary>Near its place, or on the way over to the device to close it. Then the cable stays in.</summary>
    private bool IsWithinCable(ComponentType type, Vector2 center)
    {
        var place = PartRect(type).GetCenter();
        var nearest = type == CoverPart ? Geometry2D.GetClosestPointToSegment(center, BodyRect.GetCenter(), place) : place;
        return center.DistanceTo(nearest) < CableReach;
    }

    private bool IsPulling(ComponentType type) =>
        _draggedIcon is not null && _grabbed == type && _grabbedFrom == GrabbedFrom.Phone
        && !IsWithinCable(type, _draggedIcon.Position + _draggedIcon.Size / 2);

    // Says it while there is still time to put it back.
    private void WarnAboutCable()
    {
        if (_grabbed is { } type && HasCable(type) && !Device.Assembly.IsShieldOn && _repair.IsRisky(type) && IsPulling(type))
            ShowResult(new RepairResult(RepairOutcome.NotPossible,
                $"The {Device.Model.PowerPart.Name()} is still in. Let go here, and the {_repair.PartThatFries.Name()} can fry."));
    }

    private void DrawCables(float pulse)
    {
        if (IsCovered || IsWatch)
            return;

        foreach (var type in Device.Model.Components)
        {
            if (!HasCable(type))
                continue;

            var cable = CableOf(type);
            var isInHand = _draggedIcon is not null && _grabbed == type;
            var isIn = Device.Assembly.IsInstalled(type) && !(isInHand && _grabbedFrom != GrabbedFrom.Phone);
            var corner = isInHand ? _draggedIcon!.Position : isIn ? PartRect(type).Position : RestingRect(type).Position;
            var end = corner + cable.End - PartRect(type).Position;
            var hasPower = Device.Assembly.IsConnected(Device.Model.PowerPart);

            if (!Device.Assembly.IsShieldOn && !IsFittingShield)
                DrawSocket(cable, isIn && hasPower);

            if (!isIn)
            {
                // The loose end follows the part, with its row of gold.
                var tip = end - (cable.IsUpright ? new Vector2(0, -12) : new Vector2(12, 0));
                DrawRibbon(tip, end, cable.IsUpright, CableColor);
                DrawRibbon(tip, tip + (cable.IsUpright ? new Vector2(0, -4) : new Vector2(4, 0)), cable.IsUpright, ContactGold);
                continue;
            }

            DrawRibbon(cable.Socket, end, cable.IsUpright, IsPulling(type) && hasPower ? CableColor.Lerp(CableAlarm, pulse) : CableColor);
            if (hasPower)
                DrawPower(cable.Socket, end);
        }
    }

    /// <summary>The socket in the device, with a small lamp that is lit when there is power in the cable.</summary>
    private void DrawSocket(Cable cable, bool isLit)
    {
        var size = cable.IsUpright ? new Vector2(22, 10) : new Vector2(10, 22);
        var corner = ((cable.Socket - size / 2) / Dot).Floor() * Dot;
        _drawOn.DrawRect(new Rect2(corner, size), GuideShadow);
        _drawOn.DrawRect(new Rect2(corner + Vector2.One * Dot, size - Vector2.One * Dot * 2), new Color("#4a5160"));
        DrawDot(corner + Vector2.One * Dot, isLit ? CableLight : new Color("#2a2f3a"), Dot);
        var pins = cable.IsUpright ? new Vector2(Dot * 2, 0) : new Vector2(0, Dot * 2);
        for (var i = 1; i < 5; i++)
            DrawDot(cable.Socket - size / 2 + (cable.IsUpright ? new Vector2(Dot, size.Y / 2) : new Vector2(size.X / 2, Dot)) + pins * i, ContactGold);
    }

    /// <summary>A flat cable, drawn as thin slices so that it can lean and still have straight pixels.</summary>
    private void DrawRibbon(Vector2 from, Vector2 to, bool isUpright, Color color)
    {
        var (start, stop) = isUpright ? (from.Y, to.Y) : (from.X, to.X);
        var direction = stop < start ? -1 : 1;
        var steps = Mathf.CeilToInt(Mathf.Abs(stop - start) / Dot);

        // When it's pulled steeply the other way, the slices have to be longer to hang together.
        var across = isUpright ? to.X - from.X : to.Y - from.Y;
        var lean = steps == 0 ? 0 : Mathf.Abs(across) / steps;
        var half = CableWidth / 2 + lean / 2;

        for (var i = 0; i <= steps; i++)
        {
            var along = start + i * Dot * direction;
            var middle = (isUpright ? from.X : from.Y) + across * i / Mathf.Max(1, steps);
            Slice(along, middle, half, CableEdge);
            Slice(along, middle, half - Dot, color);
            if (color == ContactGold)
                continue;
            Slice(along, middle - 3, Dot / 2 + lean / 2, color.Lerp(CableTrace, 0.7f));
            Slice(along, middle + 3, Dot / 2 + lean / 2, color.Lerp(CableTrace, 0.7f));
        }

        void Slice(float along, float middle, float reach, Color fill)
        {
            var (a, m, r) = (Mathf.Floor(along / Dot) * Dot, Mathf.Floor(middle / Dot) * Dot, Mathf.Max(Dot, Mathf.Round(reach / Dot) * Dot));
            _drawOn.DrawRect(isUpright ? new Rect2(m - r, a, r * 2, Dot) : new Rect2(a, m - r, Dot, r * 2), fill);
        }
    }

    /// <summary>Small lights that run from the device out to the part.</summary>
    private void DrawPower(Vector2 from, Vector2 to)
    {
        var length = from.DistanceTo(to);
        const float apart = 26f;
        for (var at = Time.GetTicksMsec() / 40f % apart; at < length; at += apart)
        {
            var spot = from.Lerp(to, at / length);
            DrawDot(spot - Vector2.One * Dot, new Color(CableLight, 0.45f), Dot * 3);
            DrawDot(spot, CableLight);
        }
    }

    // --- When it goes wrong ---

    private void ThrowSparks() => _sparksLeft = SparkSeconds;

    private void DrawSparks()
    {
        if (_sparksLeft <= 0)
            return;

        var age = 1 - _sparksLeft / SparkSeconds;
        var center = PartRect(_repair.PartThatFries).GetCenter();
        var fade = Mathf.Clamp((1 - age) * 2.5f, 0, 1);

        // Smoke that rises from the board, behind the sparks.
        for (var i = 0; i < 7; i++)
            DrawDot(center + new Vector2(i * 17 % 44 - 22, i * 11 % 20 - 10 - age * (30 + i * 5)), new Color("#8a8698", 0.55f * fade), Dot * (3 + i % 3));

        for (var i = 0; i < 26; i++)
        {
            var way = Vector2.FromAngle(i * 2.4f) * (24 + i * 13 % 46);
            var at = center + way * Mathf.Sqrt(age) * 1.5f + new Vector2(0, 70 * age * age);
            var size = Dot * (1 + i % 3);
            DrawDot(at - Vector2.One * Dot, new Color(HintColor, 0.5f * fade), size + Dot * 2);
            DrawDot(at, new Color(i % 2 == 0 ? Colors.White : CableLight, fade), size);
        }
    }
}
